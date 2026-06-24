using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// UIManager.cs
/// Drives every UI element: balance display, win text, streak counter,
/// bet selector, auto-spin controls, paytable, and win history panel.
/// Uses coroutines for all timed animations.
/// </summary>
public class UIManager : MonoBehaviour
{
    // ──────────────────────────────────────────────
    //  Singleton
    // ──────────────────────────────────────────────

    /// <summary>Global access point.</summary>
    public static UIManager Instance { get; private set; }

    // ──────────────────────────────────────────────
    //  Inspector – Core Displays
    // ──────────────────────────────────────────────

    [Header("Core Displays")]
    [Tooltip("Large balance readout.")]
    [SerializeField] private TextMeshProUGUI balanceText;

    [Tooltip("Current bet amount label.")]
    [SerializeField] private TextMeshProUGUI betText;

    [Tooltip("Win amount label (hidden when not winning).")]
    [SerializeField] private TextMeshProUGUI winText;

    [Tooltip("Win text container RectTransform — used for zoom animation.")]
    [SerializeField] private RectTransform winTextContainer;

    [Tooltip("Free-spins remaining label.")]
    [SerializeField] private TextMeshProUGUI freeSpinsText;

    [Tooltip("Win-streak counter label.")]
    [SerializeField] private TextMeshProUGUI winStreakText;

    [Tooltip("Auto-spin remaining count label.")]
    [SerializeField] private TextMeshProUGUI autoSpinCountText;

    [Tooltip("Toast message shown when the player cannot afford the current bet.")]
    [SerializeField] private TextMeshProUGUI insufficientFundsText;

    // ──────────────────────────────────────────────
    //  Inspector – Buttons
    // ──────────────────────────────────────────────

    [Header("Buttons")]
    [SerializeField] private Button spinButton;
    [SerializeField] private Button betDownButton;
    [SerializeField] private Button betUpButton;
    [SerializeField] private Button autoSpinButton;
    [SerializeField] private Button stopAutoSpinButton;  // wires to SlotMachine.StopAutoSpin
    [SerializeField] private Button paytableButton;
    [SerializeField] private Button paytableCloseButton;

    // ──────────────────────────────────────────────
    //  Inspector – Panels
    // ──────────────────────────────────────────────

    [Header("Panels")]
    [SerializeField] private GameObject paytablePanel;
    [SerializeField] private GameObject winHistoryPanel;
    [SerializeField] private Transform  winHistoryContent; // scroll view content
    [SerializeField] private GameObject winHistoryEntryPrefab;

    [Header("Payline VFX")]
    [Tooltip("Image that slides across the middle row on a win.")]
    [SerializeField] private Image paylineHighlightImage;

    [Tooltip("Duration of the payline sweep animation.")]
    [SerializeField] private float paylineSweepDuration = 0.45f;

    // ──────────────────────────────────────────────
    //  Inspector – Paytable Rows
    // ──────────────────────────────────────────────

    [Header("Paytable")]
    [Tooltip("All symbols in display order for the paytable screen.")]
    [SerializeField] private Symbol[] paytableSymbols;

    [Tooltip("Image components in the paytable panel to fill (top→bottom).")]
    [SerializeField] private Image[] paytableSymbolImages;

    [Tooltip("TextMeshPro labels for multiplier values in the paytable.")]
    [SerializeField] private TextMeshProUGUI[] paytableMultiplierTexts;

    // ──────────────────────────────────────────────
    //  Inspector – Spin Button Idle Glow
    // ──────────────────────────────────────────────

    [Header("Spin Button Idle Cycle")]
    [Tooltip("Gradient of colors the SPIN button cycles through when idle.")]
    [SerializeField] private Gradient spinButtonIdleGradient;

    [Tooltip("How many seconds for one full color cycle.")]
    [SerializeField] private float spinButtonCycleDuration = 3f;

    // ──────────────────────────────────────────────
    //  Private State
    // ──────────────────────────────────────────────

    private int displayedBalance = 0;
    private Coroutine balanceCoroutine;
    private Coroutine winTextCoroutine;
    private Coroutine spinButtonCycleCoroutine;
    private bool spinButtonCycling = false;

    private readonly List<string> winHistory = new List<string>();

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
        InitPaytable();
        HideWinText();
        SetPaylineHighlightVisible(false);
        BeginSpinButtonIdleCycle();

        // Wire the stop-auto-spin button to the game manager.
        stopAutoSpinButton?.onClick.AddListener(() => SlotMachine.Instance?.StopAutoSpin());

        // Ensure the insufficient-funds toast starts hidden.
        if (insufficientFundsText != null)
            insufficientFundsText.gameObject.SetActive(false);
    }

    // ──────────────────────────────────────────────
    //  Balance
    // ──────────────────────────────────────────────

    /// <summary>
    /// Animates the balance display from its current value to <paramref name="newBalance"/>.
    /// </summary>
    /// <param name="newBalance">Target balance in coins.</param>
    public void UpdateBalance(int newBalance)
    {
        if (balanceCoroutine != null) StopCoroutine(balanceCoroutine);
        balanceCoroutine = StartCoroutine(CountUpBalance(displayedBalance, newBalance));
    }

    private IEnumerator CountUpBalance(int from, int to)
    {
        float elapsed = 0f;
        while (elapsed < GameConstants.BALANCE_COUNTUP_DURATION)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, elapsed / GameConstants.BALANCE_COUNTUP_DURATION);
            displayedBalance = Mathf.RoundToInt(Mathf.Lerp(from, to, t));
            if (balanceText != null)
                balanceText.text = $"🪙 {displayedBalance:N0}";

            // Play coin tick during count-up
            if (AudioManager.Instance != null && to > from)
                AudioManager.Instance.PlayCoinTick();

            yield return null;
        }
        displayedBalance = to;
        if (balanceText != null)
            balanceText.text = $"🪙 {displayedBalance:N0}";
    }

    // ──────────────────────────────────────────────
    //  Bet Display
    // ──────────────────────────────────────────────

    /// <summary>Updates the bet label.</summary>
    /// <param name="bet">Current bet amount in coins.</param>
    public void UpdateBet(int bet)
    {
        if (betText != null) betText.text = $"BET  {bet}";
    }

    // ──────────────────────────────────────────────
    //  Win Display
    // ──────────────────────────────────────────────

    /// <summary>
    /// Shows the win text with a zoom-in + shockwave animation.
    /// </summary>
    /// <param name="amount">Total coins won.</param>
    /// <param name="multiplier">Win multiplier for colouring.</param>
    public void ShowWin(int amount, int multiplier)
    {
        if (winTextCoroutine != null) StopCoroutine(winTextCoroutine);
        winTextCoroutine = StartCoroutine(AnimateWinText(amount, multiplier));
    }

    /// <summary>Hides the win text immediately.</summary>
    public void HideWinText()
    {
        if (winText != null) winText.gameObject.SetActive(false);
        if (winTextContainer != null) winTextContainer.localScale = Vector3.zero;
    }

    private IEnumerator AnimateWinText(int amount, int multiplier)
    {
        if (winText == null || winTextContainer == null) yield break;

        string label = multiplier >= 10 ? "🏆 MEGA WIN!" : multiplier >= 5 ? "💥 BIG WIN!" : "✨ WIN!";
        winText.text  = $"{label}\n+{amount} COINS";
        winText.color = multiplier >= 10
            ? new Color(1f, 0.84f, 0f)       // gold for mega
            : multiplier >= 5
                ? new Color(1f, 0f, 0.43f)   // hot pink for big win
                : new Color(0f, 0.96f, 1f);  // cyan for normal

        winTextContainer.localScale = Vector3.zero;
        winText.gameObject.SetActive(true);

        // Zoom in with overshoot
        float elapsed = 0f;
        while (elapsed < GameConstants.WIN_TEXT_ANIM_DURATION)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / GameConstants.WIN_TEXT_ANIM_DURATION;
            float scale = EaseOutBack(t);
            winTextContainer.localScale = Vector3.one * scale;
            yield return null;
        }
        winTextContainer.localScale = Vector3.one;
    }

    // ──────────────────────────────────────────────
    //  Win History
    // ──────────────────────────────────────────────

    /// <summary>
    /// Adds an entry to the scrollable win history panel.
    /// </summary>
    /// <param name="spinNumber">Sequential spin number.</param>
    /// <param name="isWin">True if the spin was a winner.</param>
    /// <param name="amount">Coins won (0 if not a win).</param>
    /// <param name="symbolName">Name of the winning symbol, or empty.</param>
    public void AddWinHistoryEntry(int spinNumber, bool isWin, int amount, string symbolName)
    {
        string entry = isWin
            ? $"Spin {spinNumber}: {symbolName} × 3  +{amount} 🪙"
            : $"Spin {spinNumber}: No win";

        winHistory.Insert(0, entry);
        if (winHistory.Count > GameConstants.WIN_HISTORY_MAX)
            winHistory.RemoveAt(winHistory.Count - 1);

        RefreshWinHistoryUI();
    }

    private void RefreshWinHistoryUI()
    {
        if (winHistoryContent == null || winHistoryEntryPrefab == null) return;

        // Clear existing children
        foreach (Transform child in winHistoryContent)
            Destroy(child.gameObject);

        foreach (string entry in winHistory)
        {
            GameObject go = Instantiate(winHistoryEntryPrefab, winHistoryContent);
            TextMeshProUGUI lbl = go.GetComponentInChildren<TextMeshProUGUI>();
            if (lbl != null) lbl.text = entry;
        }
    }

    // ──────────────────────────────────────────────
    //  Streak
    // ──────────────────────────────────────────────

    /// <summary>
    /// Updates the win-streak counter with a pulse effect.
    /// </summary>
    /// <param name="streak">Current consecutive win count (0 resets the display).</param>
    public void UpdateWinStreak(int streak)
    {
        if (winStreakText == null) return;
        winStreakText.text = streak > 0 ? $"🔥 STREAK ×{streak}" : "STREAK ×0";
        if (streak > 0) StartCoroutine(PulseText(winStreakText));
    }

    private IEnumerator PulseText(TextMeshProUGUI label)
    {
        float elapsed = 0f;
        float duration = 0.4f;
        Vector3 original = label.transform.localScale;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            float s = 1f + 0.25f * Mathf.Sin(t * Mathf.PI);
            label.transform.localScale = original * s;
            yield return null;
        }
        label.transform.localScale = original;
    }

    // ──────────────────────────────────────────────
    //  Free Spins
    // ──────────────────────────────────────────────

    /// <summary>
    /// Updates the free-spins remaining label.
    /// Hides the label when remaining == 0.
    /// </summary>
    /// <param name="remaining">Free spins left (0 hides the display).</param>
    public void UpdateFreeSpins(int remaining)
    {
        if (freeSpinsText == null) return;
        freeSpinsText.gameObject.SetActive(remaining > 0);
        freeSpinsText.text = $"FREE SPINS: {remaining}";
    }

    // ──────────────────────────────────────────────
    //  Auto-Spin
    // ──────────────────────────────────────────────

    /// <summary>
    /// Updates the auto-spin remaining count label.
    /// Hides the label when remaining == 0 and shows the Stop button only
    /// while auto-spin is active.
    /// </summary>
    /// <param name="remaining">Auto-spins left (0 hides label).</param>
    public void UpdateAutoSpinCount(int remaining)
    {
        if (autoSpinCountText != null)
        {
            autoSpinCountText.gameObject.SetActive(remaining > 0);
            autoSpinCountText.text = $"AUTO ×{remaining}";
        }

        // Show the "Stop" button only while auto-spin is running.
        if (stopAutoSpinButton != null)
            stopAutoSpinButton.gameObject.SetActive(remaining > 0);
    }

    // ──────────────────────────────────────────────
    //  Insufficient-Funds Toast
    // ──────────────────────────────────────────────

    /// <summary>
    /// Briefly displays a "NOT ENOUGH COINS!" message then fades it out.
    /// Safe to call while a previous toast is still showing; it restarts.
    /// </summary>
    public void ShowInsufficientFundsToast()
    {
        if (insufficientFundsText == null) return;
        StopCoroutine(nameof(InsufficientFundsToastCoroutine));  // cancel if running
        StartCoroutine(InsufficientFundsToastCoroutine());
    }

    private IEnumerator InsufficientFundsToastCoroutine()
    {
        const float displayDuration = 1.6f;
        const float fadeDuration    = 0.4f;

        insufficientFundsText.text  = "⚠️ NOT ENOUGH COINS!";
        insufficientFundsText.color = new Color(1f, 0.2f, 0.2f, 1f);   // bright red
        insufficientFundsText.gameObject.SetActive(true);

        // Hold
        yield return new WaitForSeconds(displayDuration);

        // Fade out
        float elapsed = 0f;
        Color start = insufficientFundsText.color;
        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;
            float alpha = Mathf.Lerp(1f, 0f, elapsed / fadeDuration);
            insufficientFundsText.color = new Color(start.r, start.g, start.b, alpha);
            yield return null;
        }

        insufficientFundsText.gameObject.SetActive(false);
    }

    // ──────────────────────────────────────────────
    //  Spin Button Interactability
    // ──────────────────────────────────────────────

    /// <summary>
    /// Enables or disables the SPIN button and stops/starts its idle colour cycle.
    /// </summary>
    public void SetSpinButtonInteractable(bool interactable)
    {
        if (spinButton != null) spinButton.interactable = interactable;

        if (interactable && !spinButtonCycling)
            BeginSpinButtonIdleCycle();
        else if (!interactable)
            StopSpinButtonIdleCycle();
    }

    private void BeginSpinButtonIdleCycle()
    {
        spinButtonCycling = true;
        if (spinButtonCycleCoroutine != null) StopCoroutine(spinButtonCycleCoroutine);
        spinButtonCycleCoroutine = StartCoroutine(SpinButtonColorCycle());
    }

    private void StopSpinButtonIdleCycle()
    {
        spinButtonCycling = false;
        if (spinButtonCycleCoroutine != null)
        {
            StopCoroutine(spinButtonCycleCoroutine);
            spinButtonCycleCoroutine = null;
        }
    }

    private IEnumerator SpinButtonColorCycle()
    {
        if (spinButton == null) yield break;
        Image btnImage = spinButton.GetComponent<Image>();
        if (btnImage == null) yield break;

        float t = 0f;
        while (spinButtonCycling)
        {
            t += Time.deltaTime / spinButtonCycleDuration;
            if (t > 1f) t -= 1f;
            btnImage.color = spinButtonIdleGradient.Evaluate(t);
            yield return null;
        }
    }

    // ──────────────────────────────────────────────
    //  Payline Highlight
    // ──────────────────────────────────────────────

    /// <summary>
    /// Animates the neon payline sweep across the middle row on a win.
    /// </summary>
    /// <param name="glowColor">Colour tint matching the winning symbol.</param>
    public void AnimatePaylineSweep(Color glowColor)
    {
        StartCoroutine(PaylineSweep(glowColor));
    }

    private IEnumerator PaylineSweep(Color glowColor)
    {
        if (paylineHighlightImage == null) yield break;

        paylineHighlightImage.color = glowColor;
        SetPaylineHighlightVisible(true);

        RectTransform rt = paylineHighlightImage.rectTransform;
        float startX = rt.parent.GetComponent<RectTransform>().rect.xMin * 1.2f;
        float endX   = rt.parent.GetComponent<RectTransform>().rect.xMax * 1.2f;

        float elapsed = 0f;
        while (elapsed < paylineSweepDuration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / paylineSweepDuration;
            float x = Mathf.Lerp(startX, endX, EaseInOutQuad(t));
            rt.anchoredPosition = new Vector2(x, rt.anchoredPosition.y);
            yield return null;
        }

        yield return new WaitForSeconds(0.3f);
        SetPaylineHighlightVisible(false);
    }

    private void SetPaylineHighlightVisible(bool visible)
    {
        if (paylineHighlightImage != null)
            paylineHighlightImage.gameObject.SetActive(visible);
    }

    // ──────────────────────────────────────────────
    //  Paytable
    // ──────────────────────────────────────────────

    /// <summary>Populates and shows the paytable panel.</summary>
    public void ShowPaytable()
    {
        if (paytablePanel != null) paytablePanel.SetActive(true);
    }

    /// <summary>Hides the paytable panel.</summary>
    public void HidePaytable()
    {
        if (paytablePanel != null) paytablePanel.SetActive(false);
    }

    private void InitPaytable()
    {
        if (paytableSymbols == null) return;
        for (int i = 0; i < paytableSymbols.Length && i < paytableSymbolImages.Length; i++)
        {
            paytableSymbolImages[i].sprite = paytableSymbols[i].NormalSprite;
            if (i < paytableMultiplierTexts.Length)
                paytableMultiplierTexts[i].text = $"×{paytableSymbols[i].Multiplier}";
        }
        if (paytablePanel != null) paytablePanel.SetActive(false);
    }

    // ──────────────────────────────────────────────
    //  Easing
    // ──────────────────────────────────────────────

    private static float EaseOutBack(float t)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
    }

    private static float EaseInOutQuad(float t) =>
        t < 0.5f ? 2f * t * t : 1f - Mathf.Pow(-2f * t + 2f, 2f) / 2f;
}
