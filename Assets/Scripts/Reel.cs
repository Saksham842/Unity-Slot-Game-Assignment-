using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class Reel : MonoBehaviour
{
    [Header("Symbol Pool")]
    [SerializeField] private Symbol[] symbolPool;

    [Header("UI References")]
    [SerializeField] private RectTransform stripRoot;
    [SerializeField] private Image[] symbolImages;
    [SerializeField] private Image blurOverlay;

    private Symbol[] currentSymbols;
    private Symbol[] reelStrip;
    private bool isSpinning;
    private Symbol pendingPaylineSymbol;

    public event Action<Reel> OnReelStopped;

    public Symbol PaylineSymbol => currentSymbols != null ? currentSymbols[GameConstants.PAYLINE_ROW] : null;
    public bool IsSpinning => isSpinning;

    private void Awake()
    {
        currentSymbols = new Symbol[GameConstants.VISIBLE_ROWS];
        BuildReelStrip();
        RandomiseSymbols();
        RefreshDisplay(false);
    }

    // Build the weighted strip list based on rarity
    private void BuildReelStrip()
    {
        int totalWeight = 0;
        foreach (Symbol s in symbolPool) totalWeight += s.Rarity;

        reelStrip = new Symbol[totalWeight];
        int idx = 0;
        foreach (Symbol s in symbolPool)
            for (int i = 0; i < s.Rarity; i++)
                reelStrip[idx++] = s;
    }

    private void RandomiseSymbols()
    {
        for (int i = 0; i < GameConstants.VISIBLE_ROWS; i++)
            currentSymbols[i] = PickRandom();
    }

    private Symbol PickRandom() =>
        reelStrip[UnityEngine.Random.Range(0, reelStrip.Length)];

    private void RefreshDisplay(bool useBlur)
    {
        for (int i = 0; i < symbolImages.Length; i++)
        {
            if (currentSymbols[i] == null) continue;
            symbolImages[i].sprite = useBlur
                ? currentSymbols[i].BlurredSprite
                : currentSymbols[i].NormalSprite;
        }

        if (blurOverlay != null)
            blurOverlay.gameObject.SetActive(useBlur);
    }

    public void StartSpin()
    {
        if (isSpinning) return;
        StartCoroutine(SpinCoroutine());
    }

    // Signals the reel to stop and decelerate. Minimum fast duration is enforced in coroutine.
    public void RequestStop()
    {
        pendingPaylineSymbol = PickRandom();
    }

    private IEnumerator SpinCoroutine()
    {
        isSpinning = true;
        pendingPaylineSymbol = null;

        // Acceleration
        float elapsed = 0f;
        while (elapsed < GameConstants.SPIN_ACCEL_DURATION)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / GameConstants.SPIN_ACCEL_DURATION;
            float speed = Mathf.Lerp(0f, GameConstants.FAST_SPIN_SPEED, EaseInQuad(t));
            ScrollStrip(speed * Time.deltaTime);
            yield return null;
        }

        RefreshDisplay(true);

        // Fast spin
        float fastElapsed = 0f;
        while (pendingPaylineSymbol == null || fastElapsed < GameConstants.SPIN_FAST_DURATION)
        {
            fastElapsed += Time.deltaTime;
            ScrollStrip(GameConstants.FAST_SPIN_SPEED * Time.deltaTime);
            yield return null;
        }

        // Deceleration
        RefreshDisplay(false);
        elapsed = 0f;
        while (elapsed < GameConstants.SPIN_DECEL_DURATION)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / GameConstants.SPIN_DECEL_DURATION;
            float speed = Mathf.Lerp(GameConstants.FAST_SPIN_SPEED, 0f, EaseOutQuad(t));
            ScrollStrip(speed * Time.deltaTime);
            yield return null;
        }

        ApplyFinalSymbols();
        RefreshDisplay(false);

        // Bounce settle
        yield return StartCoroutine(BounceSettle());

        isSpinning = false;
        OnReelStopped?.Invoke(this);
    }

    private void ScrollStrip(float pixels)
    {
        if (stripRoot == null) return;
        Vector2 pos = stripRoot.anchoredPosition;
        pos.y -= pixels;

        while (pos.y <= -GameConstants.SYMBOL_HEIGHT)
        {
            pos.y += GameConstants.SYMBOL_HEIGHT;
            CycleSymbols();
        }
        stripRoot.anchoredPosition = pos;
    }

    // Shift array and add new random symbol at the bottom
    private void CycleSymbols()
    {
        for (int i = 0; i < GameConstants.VISIBLE_ROWS - 1; i++)
            currentSymbols[i] = currentSymbols[i + 1];
        currentSymbols[GameConstants.VISIBLE_ROWS - 1] = PickRandom();
        RefreshDisplay(isSpinning);
    }

    private void ApplyFinalSymbols()
    {
        currentSymbols[1] = pendingPaylineSymbol;
        currentSymbols[0] = PickRandom();
        currentSymbols[2] = PickRandom();

        if (stripRoot != null)
            stripRoot.anchoredPosition = Vector2.zero;
    }

    // Satisfaction overshoot and bounce back
    private IEnumerator BounceSettle()
    {
        if (stripRoot == null) yield break;

        float elapsed = 0f;
        float half = GameConstants.SNAP_SETTLE_DURATION * 0.5f;

        while (elapsed < half)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / half;
            stripRoot.anchoredPosition = new Vector2(0f,
                Mathf.Lerp(0f, -GameConstants.SNAP_OVERSHOOT, EaseOutQuad(t)));
            yield return null;
        }

        elapsed = 0f;
        while (elapsed < half)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / half;
            stripRoot.anchoredPosition = new Vector2(0f,
                Mathf.Lerp(-GameConstants.SNAP_OVERSHOOT, 0f, EaseOutQuad(t)));
            yield return null;
        }

        stripRoot.anchoredPosition = Vector2.zero;
    }

    private static float EaseInQuad(float t) => t * t;
    private static float EaseOutQuad(float t) => t * (2f - t);
}
