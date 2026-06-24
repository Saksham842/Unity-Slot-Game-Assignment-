using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// SlotMachine.cs
/// Central GameManager for the cyberpunk slot machine.
/// Coordinates reels, UI, audio, particles, and economy.
/// Uses the GameManager pattern with a persistent singleton.
/// </summary>
public class SlotMachine : MonoBehaviour
{
    // ──────────────────────────────────────────────
    //  Singleton
    // ──────────────────────────────────────────────

    /// <summary>Global access point.</summary>
    public static SlotMachine Instance { get; private set; }

    // ──────────────────────────────────────────────
    //  Events (loose coupling)
    // ──────────────────────────────────────────────

    /// <summary>Raised when all reels have stopped and results are known.</summary>
    public event Action<PaylineEvaluator.SpinResult> OnSpinComplete;

    /// <summary>Raised whenever the player wins (result.IsWin == true).</summary>
    public event Action<PaylineEvaluator.SpinResult> OnWin;

    /// <summary>Raised when all three wilds align (jackpot condition).</summary>
    public event Action OnJackpot;

    /// <summary>Raised when free spins are awarded.</summary>
    public event Action<int> OnFreeSpinsAwarded;

    // ──────────────────────────────────────────────
    //  Inspector Fields
    // ──────────────────────────────────────────────

    [Header("Reels")]
    [Tooltip("The three Reel components, left to right.")]
    [SerializeField] private Reel[] reels;

    [Header("Economy")]
    [Tooltip("Player's coin balance (runtime state, starts at STARTING_COINS).")]
    [SerializeField] private int balance = GameConstants.STARTING_COINS;

    [Tooltip("Index into GameConstants.BET_OPTIONS for the current bet.")]
    [SerializeField] private int betIndex = GameConstants.DEFAULT_BET_INDEX;

    [Header("UI Buttons (wire-up here for clarity)")]
    [SerializeField] private UnityEngine.UI.Button spinButton;
    [SerializeField] private UnityEngine.UI.Button betDownButton;
    [SerializeField] private UnityEngine.UI.Button betUpButton;
    [SerializeField] private UnityEngine.UI.Button autoSpin10Button;
    [SerializeField] private UnityEngine.UI.Button autoSpin25Button;
    [SerializeField] private UnityEngine.UI.Button autoSpin50Button;
    [SerializeField] private UnityEngine.UI.Button paytableButton;
    [SerializeField] private UnityEngine.UI.Button paytableCloseButton;

    // ──────────────────────────────────────────────
    //  Private State
    // ──────────────────────────────────────────────

    private bool isSpinning   = false;
    private int  freeSpins    = 0;
    private int  autoSpins    = 0;
    private int  winStreak    = 0;
    private int  totalSpins   = 0;

    private int reelsStopped  = 0;   // counter used during spin-stop coordination

    // ──────────────────────────────────────────────
    //  Unity Lifecycle
    // ──────────────────────────────────────────────

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    private void Start()
    {
        // Initial UI state
        UIManager.Instance?.UpdateBalance(balance);
        UIManager.Instance?.UpdateBet(CurrentBet);
        UIManager.Instance?.UpdateFreeSpins(0);
        UIManager.Instance?.UpdateWinStreak(0);
        UIManager.Instance?.SetSpinButtonInteractable(true);

        // Wire buttons
        spinButton?.onClick.AddListener(OnSpinButtonPressed);
        betDownButton?.onClick.AddListener(DecreaseBet);
        betUpButton?.onClick.AddListener(IncreaseBet);

        autoSpin10Button?.onClick.AddListener(() => StartAutoSpin(10));
        autoSpin25Button?.onClick.AddListener(() => StartAutoSpin(25));
        autoSpin50Button?.onClick.AddListener(() => StartAutoSpin(50));

        paytableButton?.onClick.AddListener(() => UIManager.Instance?.ShowPaytable());
        paytableCloseButton?.onClick.AddListener(() => UIManager.Instance?.HidePaytable());
    }

    // ──────────────────────────────────────────────
    //  Economy Helpers
    // ──────────────────────────────────────────────

    /// <summary>Current bet amount in coins.</summary>
    public int CurrentBet => GameConstants.BET_OPTIONS[betIndex];

    /// <summary>Increases the bet to the next available tier.</summary>
    public void IncreaseBet()
    {
        if (isSpinning) return;
        betIndex = Mathf.Min(betIndex + 1, GameConstants.BET_OPTIONS.Length - 1);
        UIManager.Instance?.UpdateBet(CurrentBet);
        AudioManager.Instance?.PlayButtonClick();
    }

    /// <summary>Decreases the bet to the previous available tier.</summary>
    public void DecreaseBet()
    {
        if (isSpinning) return;
        betIndex = Mathf.Max(betIndex - 1, 0);
        UIManager.Instance?.UpdateBet(CurrentBet);
        AudioManager.Instance?.PlayButtonClick();
    }

    // ──────────────────────────────────────────────
    //  Auto-Spin
    // ──────────────────────────────────────────────

    /// <summary>
    /// Queues <paramref name="count"/> automatic spins.
    /// Cancels any existing auto-spin sequence first.
    /// </summary>
    /// <param name="count">Number of auto-spins to queue.</param>
    public void StartAutoSpin(int count)
    {
        if (isSpinning) return;
        autoSpins = count;
        UIManager.Instance?.UpdateAutoSpinCount(autoSpins);
        AudioManager.Instance?.PlayButtonClick();
        StartCoroutine(AutoSpinCoroutine());
    }

    /// <summary>
    /// Cancels any running auto-spin sequence immediately.
    /// Safe to call even when no auto-spin is active.
    /// </summary>
    public void StopAutoSpin()
    {
        autoSpins = 0;
        UIManager.Instance?.UpdateAutoSpinCount(0);
        Debug.Log("[SlotMachine] Auto-spin cancelled by player.");
    }

    private IEnumerator AutoSpinCoroutine()
    {
        // Loop continues while spins remain AND the player can afford the bet.
        while (autoSpins > 0 && (balance >= CurrentBet || freeSpins > 0))
        {
            yield return StartCoroutine(ExecuteSpin());
            autoSpins--;
            UIManager.Instance?.UpdateAutoSpinCount(autoSpins);
            if (autoSpins > 0)
                yield return new WaitForSeconds(GameConstants.AUTO_SPIN_DELAY);
        }

        // If we exited early due to insufficient funds, notify the player.
        if (autoSpins > 0 && balance < CurrentBet && freeSpins == 0)
        {
            UIManager.Instance?.ShowInsufficientFundsToast();
            Debug.Log("[SlotMachine] Auto-spin stopped — insufficient funds.");
        }

        autoSpins = 0;
        UIManager.Instance?.UpdateAutoSpinCount(0);
    }

    // ──────────────────────────────────────────────
    //  Spin Entry Point
    // ──────────────────────────────────────────────

    /// <summary>
    /// Called by the SPIN button.  Guards against double-press,
    /// insufficient funds, and mid-spin presses.
    /// </summary>
    public void OnSpinButtonPressed()
    {
        if (isSpinning) return;
        if (freeSpins == 0 && balance < CurrentBet)
        {
            // Notify the player they cannot afford the current bet.
            UIManager.Instance?.ShowInsufficientFundsToast();
            Debug.Log("[SlotMachine] Not enough coins to spin.");
            return;
        }
        AudioManager.Instance?.PlayButtonClick();
        StartCoroutine(ExecuteSpin());
    }

    // ──────────────────────────────────────────────
    //  Core Spin Coroutine
    // ──────────────────────────────────────────────

    /// <summary>
    /// Complete spin lifecycle:
    /// deduct bet → start reels → stagger stops → evaluate → pay out → update UI.
    /// </summary>
    private IEnumerator ExecuteSpin()
    {
        isSpinning = true;
        reelsStopped = 0;
        UIManager.Instance?.SetSpinButtonInteractable(false);
        UIManager.Instance?.HideWinText();

        // ── Deduct bet (free spin = no deduction) ────────────
        if (freeSpins > 0)
        {
            freeSpins--;
            UIManager.Instance?.UpdateFreeSpins(freeSpins);
        }
        else
        {
            balance -= CurrentBet;
            UIManager.Instance?.UpdateBalance(balance);
        }

        totalSpins++;

        // ── Start all reels ───────────────────────────────────
        AudioManager.Instance?.StartSpinLoop();
        foreach (Reel reel in reels)
        {
            reel.OnReelStopped += HandleReelStopped;
            reel.StartSpin();
        }

        // ── Staggered stop requests ───────────────────────────
        yield return StartCoroutine(StaggeredStopCoroutine());
    }

    /// <summary>
    /// Sends stop requests to each reel with a configurable delay between them.
    /// </summary>
    private IEnumerator StaggeredStopCoroutine()
    {
        // Minimum spin time before stopping (accel + fast phase)
        float minSpinTime = GameConstants.SPIN_ACCEL_DURATION + GameConstants.SPIN_FAST_DURATION;
        yield return new WaitForSeconds(minSpinTime);

        for (int i = 0; i < reels.Length; i++)
        {
            reels[i].RequestStop();
            if (i < reels.Length - 1)
                yield return new WaitForSeconds(GameConstants.REEL_STOP_STAGGER);
        }
    }

    // ──────────────────────────────────────────────
    //  Reel Stop Callback
    // ──────────────────────────────────────────────

    /// <summary>
    /// Called by each Reel when it finishes its stop animation.
    /// When all three reels have stopped, evaluates the result.
    /// </summary>
    private void HandleReelStopped(Reel reel)
    {
        reel.OnReelStopped -= HandleReelStopped;
        reelsStopped++;

        AudioManager.Instance?.PlayReelStop();

        if (reelsStopped >= reels.Length)
            StartCoroutine(EvaluateResult());
    }

    // ──────────────────────────────────────────────
    //  Result Evaluation
    // ──────────────────────────────────────────────

    /// <summary>
    /// Collects payline symbols, runs <see cref="PaylineEvaluator"/>,
    /// triggers all appropriate feedback (audio, particles, UI), and pays out.
    /// </summary>
    private IEnumerator EvaluateResult()
    {
        AudioManager.Instance?.StopSpinLoop();

        // Collect payline symbols
        Symbol[] paylineSymbols = new Symbol[GameConstants.REEL_COUNT];
        for (int i = 0; i < reels.Length; i++)
            paylineSymbols[i] = reels[i].PaylineSymbol;

        PaylineEvaluator.SpinResult result =
            PaylineEvaluator.Evaluate(paylineSymbols, CurrentBet);

        OnSpinComplete?.Invoke(result);

        // ── Process outcome ───────────────────────────────────
        if (result.IsWin)
        {
            winStreak++;
            balance += result.Payout;
            OnWin?.Invoke(result);

            // Win history
            UIManager.Instance?.AddWinHistoryEntry(
                totalSpins, true, result.Payout,
                result.WinningSymbol?.SymbolName ?? "WILD");

            // Payline sweep
            Color glowColor = result.WinningSymbol?.WinGlowColor ?? Color.cyan;
            UIManager.Instance?.AnimatePaylineSweep(glowColor);
            yield return new WaitForSeconds(0.2f);

            // Win text
            UIManager.Instance?.ShowWin(result.Payout, result.WinMultiplier);

            // Audio
            if (result.IsJackpot)
            {
                AudioManager.Instance?.PlayJackpot();
                OnJackpot?.Invoke();
            }
            else if (result.WinMultiplier >= GameConstants.BIG_WIN_MULTIPLIER_THRESHOLD)
                AudioManager.Instance?.PlayBigWin();
            else
                AudioManager.Instance?.PlayWin();

            // Camera shake
            if (result.IsJackpot)
                CameraShake.Instance?.Shake(
                    GameConstants.SHAKE_DURATION_JACKPOT,
                    GameConstants.SHAKE_MAGNITUDE_JACKPOT);
            else if (result.WinMultiplier >= GameConstants.BIG_WIN_MULTIPLIER_THRESHOLD)
                CameraShake.Instance?.Shake(
                    GameConstants.SHAKE_DURATION_BIG,
                    GameConstants.SHAKE_MAGNITUDE_BIG);

            // Particles
            if (result.IsJackpot)
            {
                ParticleManager.Instance?.PlayJackpotExplosion();
                ParticleManager.Instance?.BurstCoinsJackpot();
            }
            else
            {
                ParticleManager.Instance?.PlayWinBurst();
                ParticleManager.Instance?.BurstCoinsNormal();
            }

            // Balance update
            UIManager.Instance?.UpdateBalance(balance);

            // Free spins
            if (result.AwardsFreeSpins && !result.IsJackpot)
            {
                freeSpins += GameConstants.FREE_SPIN_COUNT;
                UIManager.Instance?.UpdateFreeSpins(freeSpins);
                AudioManager.Instance?.PlayFreeSpins();
                OnFreeSpinsAwarded?.Invoke(freeSpins);
            }
        }
        else
        {
            winStreak = 0;
            UIManager.Instance?.AddWinHistoryEntry(totalSpins, false, 0, "");
        }

        UIManager.Instance?.UpdateWinStreak(winStreak);

        // Allow brief display before re-enabling
        yield return new WaitForSeconds(1.0f);

        isSpinning = false;
        UIManager.Instance?.SetSpinButtonInteractable(true);
    }
}
