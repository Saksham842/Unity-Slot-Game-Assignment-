using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class SlotMachine : MonoBehaviour
{
    public static SlotMachine Instance { get; private set; }

    public event Action<PaylineEvaluator.SpinResult> OnSpinComplete;
    public event Action<PaylineEvaluator.SpinResult> OnWin;
    public event Action OnJackpot;
    public event Action<int> OnFreeSpinsAwarded;

    [Header("Reels")]
    [SerializeField] private Reel[] reels;

    [Header("Economy")]
    [SerializeField] private int balance = GameConstants.STARTING_COINS;
    [SerializeField] private int betIndex = GameConstants.DEFAULT_BET_INDEX;

    [Header("UI Buttons")]
    [SerializeField] private UnityEngine.UI.Button spinButton;
    [SerializeField] private UnityEngine.UI.Button betDownButton;
    [SerializeField] private UnityEngine.UI.Button betUpButton;
    [SerializeField] private UnityEngine.UI.Button autoSpin10Button;
    [SerializeField] private UnityEngine.UI.Button autoSpin25Button;
    [SerializeField] private UnityEngine.UI.Button autoSpin50Button;
    [SerializeField] private UnityEngine.UI.Button paytableButton;
    [SerializeField] private UnityEngine.UI.Button paytableCloseButton;

    private bool isSpinning = false;
    private int freeSpins = 0;
    private int autoSpins = 0;
    private int winStreak = 0;
    private int totalSpins = 0;
    private int reelsStopped = 0;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    private void Start()
    {
        UIManager.Instance?.UpdateBalance(balance);
        UIManager.Instance?.UpdateBet(CurrentBet);
        UIManager.Instance?.UpdateFreeSpins(0);
        UIManager.Instance?.UpdateWinStreak(0);
        UIManager.Instance?.SetSpinButtonInteractable(true);

        spinButton?.onClick.AddListener(OnSpinButtonPressed);
        betDownButton?.onClick.AddListener(DecreaseBet);
        betUpButton?.onClick.AddListener(IncreaseBet);

        autoSpin10Button?.onClick.AddListener(() => StartAutoSpin(10));
        autoSpin25Button?.onClick.AddListener(() => StartAutoSpin(25));
        autoSpin50Button?.onClick.AddListener(() => StartAutoSpin(50));

        paytableButton?.onClick.AddListener(() => UIManager.Instance?.ShowPaytable());
        paytableCloseButton?.onClick.AddListener(() => UIManager.Instance?.HidePaytable());
    }

    public int CurrentBet => GameConstants.BET_OPTIONS[betIndex];

    public void IncreaseBet()
    {
        if (isSpinning) return;
        betIndex = Mathf.Min(betIndex + 1, GameConstants.BET_OPTIONS.Length - 1);
        UIManager.Instance?.UpdateBet(CurrentBet);
        AudioManager.Instance?.PlayButtonClick();
    }

    public void DecreaseBet()
    {
        if (isSpinning) return;
        betIndex = Mathf.Max(betIndex - 1, 0);
        UIManager.Instance?.UpdateBet(CurrentBet);
        AudioManager.Instance?.PlayButtonClick();
    }

    public void StartAutoSpin(int count)
    {
        if (isSpinning) return;
        autoSpins = count;
        UIManager.Instance?.UpdateAutoSpinCount(autoSpins);
        AudioManager.Instance?.PlayButtonClick();
        StartCoroutine(AutoSpinCoroutine());
    }

    public void StopAutoSpin()
    {
        autoSpins = 0;
        UIManager.Instance?.UpdateAutoSpinCount(0);
    }

    private IEnumerator AutoSpinCoroutine()
    {
        while (autoSpins > 0 && (balance >= CurrentBet || freeSpins > 0))
        {
            yield return StartCoroutine(ExecuteSpin());
            autoSpins--;
            UIManager.Instance?.UpdateAutoSpinCount(autoSpins);
            if (autoSpins > 0)
                yield return new WaitForSeconds(GameConstants.AUTO_SPIN_DELAY);
        }

        if (autoSpins > 0 && balance < CurrentBet && freeSpins == 0)
        {
            UIManager.Instance?.ShowInsufficientFundsToast();
        }

        autoSpins = 0;
        UIManager.Instance?.UpdateAutoSpinCount(0);
    }

    public void OnSpinButtonPressed()
    {
        if (isSpinning) return;
        if (freeSpins == 0 && balance < CurrentBet)
        {
            UIManager.Instance?.ShowInsufficientFundsToast();
            return;
        }
        AudioManager.Instance?.PlayButtonClick();
        StartCoroutine(ExecuteSpin());
    }

    private IEnumerator ExecuteSpin()
    {
        isSpinning = true;
        reelsStopped = 0;
        UIManager.Instance?.SetSpinButtonInteractable(false);
        UIManager.Instance?.HideWinText();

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

        AudioManager.Instance?.StartSpinLoop();
        foreach (Reel reel in reels)
        {
            reel.OnReelStopped += HandleReelStopped;
            reel.StartSpin();
        }

        yield return StartCoroutine(StaggeredStopCoroutine());
    }

    private IEnumerator StaggeredStopCoroutine()
    {
        float minSpinTime = GameConstants.SPIN_ACCEL_DURATION + GameConstants.SPIN_FAST_DURATION;
        yield return new WaitForSeconds(minSpinTime);

        for (int i = 0; i < reels.Length; i++)
        {
            reels[i].RequestStop();
            if (i < reels.Length - 1)
                yield return new WaitForSeconds(GameConstants.REEL_STOP_STAGGER);
        }
    }

    private void HandleReelStopped(Reel reel)
    {
        reel.OnReelStopped -= HandleReelStopped;
        reelsStopped++;

        AudioManager.Instance?.PlayReelStop();

        if (reelsStopped >= reels.Length)
            StartCoroutine(EvaluateResult());
    }

    private IEnumerator EvaluateResult()
    {
        AudioManager.Instance?.StopSpinLoop();

        Symbol[] paylineSymbols = new Symbol[GameConstants.REEL_COUNT];
        for (int i = 0; i < reels.Length; i++)
            paylineSymbols[i] = reels[i].PaylineSymbol;

        PaylineEvaluator.SpinResult result = PaylineEvaluator.Evaluate(paylineSymbols, CurrentBet);
        OnSpinComplete?.Invoke(result);

        if (result.IsWin)
        {
            winStreak++;
            balance += result.Payout;
            OnWin?.Invoke(result);

            UIManager.Instance?.AddWinHistoryEntry(
                totalSpins, true, result.Payout,
                result.WinningSymbol?.SymbolName ?? "WILD");

            Color glowColor = result.WinningSymbol?.WinGlowColor ?? Color.cyan;
            UIManager.Instance?.AnimatePaylineSweep(glowColor);
            yield return new WaitForSeconds(0.2f);

            UIManager.Instance?.ShowWin(result.Payout, result.WinMultiplier);

            if (result.IsJackpot)
            {
                AudioManager.Instance?.PlayJackpot();
                OnJackpot?.Invoke();
            }
            else if (result.WinMultiplier >= GameConstants.BIG_WIN_MULTIPLIER_THRESHOLD)
                AudioManager.Instance?.PlayBigWin();
            else
                AudioManager.Instance?.PlayWin();

            if (result.IsJackpot)
                CameraShake.Instance?.Shake(
                    GameConstants.SHAKE_DURATION_JACKPOT,
                    GameConstants.SHAKE_MAGNITUDE_JACKPOT);
            else if (result.WinMultiplier >= GameConstants.BIG_WIN_MULTIPLIER_THRESHOLD)
                CameraShake.Instance?.Shake(
                    GameConstants.SHAKE_DURATION_BIG,
                    GameConstants.SHAKE_MAGNITUDE_BIG);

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

            UIManager.Instance?.UpdateBalance(balance);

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

        yield return new WaitForSeconds(1.0f);

        isSpinning = false;
        UIManager.Instance?.SetSpinButtonInteractable(true);
    }
}
