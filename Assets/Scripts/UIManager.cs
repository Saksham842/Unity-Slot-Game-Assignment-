using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class UIManager : MonoBehaviour
{
    public static UIManager Instance { get; private set; }

    [Header("Core Displays")]
    [SerializeField] private TextMeshProUGUI balanceText;
    [SerializeField] private TextMeshProUGUI betText;
    [SerializeField] private TextMeshProUGUI winText;
    [SerializeField] private RectTransform winTextContainer;
    [SerializeField] private TextMeshProUGUI freeSpinsText;
    [SerializeField] private TextMeshProUGUI winStreakText;
    [SerializeField] private TextMeshProUGUI autoSpinCountText;
    [SerializeField] private TextMeshProUGUI insufficientFundsText;

    [Header("Buttons")]
    [SerializeField] private Button spinButton;
    [SerializeField] private Button betDownButton;
    [SerializeField] private Button betUpButton;
    [SerializeField] private Button autoSpinButton;
    [SerializeField] private Button stopAutoSpinButton;
    [SerializeField] private Button paytableButton;
    [SerializeField] private Button paytableCloseButton;

    [Header("Panels")]
    [SerializeField] private GameObject paytablePanel;
    [SerializeField] private GameObject winHistoryPanel;
    [SerializeField] private Transform winHistoryContent;
    [SerializeField] private GameObject winHistoryEntryPrefab;

    [Header("Payline VFX")]
    [SerializeField] private Image paylineHighlightImage;
    [SerializeField] private float paylineSweepDuration = 0.45f;

    [Header("Paytable")]
    [SerializeField] private Symbol[] paytableSymbols;
    [SerializeField] private Image[] paytableSymbolImages;
    [SerializeField] private TextMeshProUGUI[] paytableMultiplierTexts;

    [Header("Spin Button Idle Cycle")]
    [SerializeField] private Gradient spinButtonIdleGradient;
    [SerializeField] private float spinButtonCycleDuration = 3f;

    private int displayedBalance = 0;
    private Coroutine balanceCoroutine;
    private Coroutine winTextCoroutine;
    private Coroutine spinButtonCycleCoroutine;
    private bool spinButtonCycling = false;

    private readonly List<string> winHistory = new List<string>();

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

        stopAutoSpinButton?.onClick.AddListener(() => SlotMachine.Instance?.StopAutoSpin());

        if (insufficientFundsText != null)
            insufficientFundsText.gameObject.SetActive(false);
    }

    // Animates the count-up of the balance display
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

            if (AudioManager.Instance != null && to > from)
                AudioManager.Instance.PlayCoinTick();

            yield return null;
        }
        displayedBalance = to;
        if (balanceText != null)
            balanceText.text = $"🪙 {displayedBalance:N0}";
    }

    public void UpdateBet(int bet)
    {
        if (betText != null) betText.text = $"BET  {bet}";
    }

    public void ShowWin(int amount, int multiplier)
    {
        if (winTextCoroutine != null) StopCoroutine(winTextCoroutine);
        winTextCoroutine = StartCoroutine(AnimateWinText(amount, multiplier));
    }

    public void HideWinText()
    {
        if (winText != null) winText.gameObject.SetActive(false);
        if (winTextContainer != null) winTextContainer.localScale = Vector3.zero;
    }

    private IEnumerator AnimateWinText(int amount, int multiplier)
    {
        if (winText == null || winTextContainer == null) yield break;

        string label = multiplier >= 10 ? "🏆 MEGA WIN!" : multiplier >= 5 ? "💥 BIG WIN!" : "✨ WIN!";
        winText.text = $"{label}\n+{amount} COINS";
        winText.color = multiplier >= 10
            ? new Color(1f, 0.84f, 0f)
            : multiplier >= 5
                ? new Color(1f, 0f, 0.43f)
                : new Color(0f, 0.96f, 1f);

        winTextContainer.localScale = Vector3.zero;
        winText.gameObject.SetActive(true);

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

        foreach (Transform child in winHistoryContent)
            Destroy(child.gameObject);

        foreach (string entry in winHistory)
        {
            GameObject go = Instantiate(winHistoryEntryPrefab, winHistoryContent);
            TextMeshProUGUI lbl = go.GetComponentInChildren<TextMeshProUGUI>();
            if (lbl != null) lbl.text = entry;
        }
    }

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

    public void UpdateFreeSpins(int remaining)
    {
        if (freeSpinsText == null) return;
        freeSpinsText.gameObject.SetActive(remaining > 0);
        freeSpinsText.text = $"FREE SPINS: {remaining}";
    }

    public void UpdateAutoSpinCount(int remaining)
    {
        if (autoSpinCountText != null)
        {
            autoSpinCountText.gameObject.SetActive(remaining > 0);
            autoSpinCountText.text = $"AUTO ×{remaining}";
        }

        if (stopAutoSpinButton != null)
            stopAutoSpinButton.gameObject.SetActive(remaining > 0);
    }

    public void ShowInsufficientFundsToast()
    {
        if (insufficientFundsText == null) return;
        StopCoroutine(nameof(InsufficientFundsToastCoroutine));
        StartCoroutine(InsufficientFundsToastCoroutine());
    }

    private IEnumerator InsufficientFundsToastCoroutine()
    {
        const float displayDuration = 1.6f;
        const float fadeDuration = 0.4f;

        insufficientFundsText.text = "⚠️ NOT ENOUGH COINS!";
        insufficientFundsText.color = new Color(1f, 0.2f, 0.2f, 1f);
        insufficientFundsText.gameObject.SetActive(true);

        yield return new WaitForSeconds(displayDuration);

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
        float endX = rt.parent.GetComponent<RectTransform>().rect.xMax * 1.2f;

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

    public void ShowPaytable()
    {
        if (paytablePanel != null) paytablePanel.SetActive(true);
    }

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

    private static float EaseOutBack(float t)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
    }

    private static float EaseInOutQuad(float t) =>
        t < 0.5f ? 2f * t * t : 1f - Mathf.Pow(-2f * t + 2f, 2f) / 2f;
}
