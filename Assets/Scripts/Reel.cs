using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Reel.cs
/// Controls the spinning, symbol display, and stop animation of a single reel.
/// Each reel owns a vertical strip of symbol Image components that scroll upward.
/// </summary>
public class Reel : MonoBehaviour
{
    // ──────────────────────────────────────────────
    //  Inspector Fields
    // ──────────────────────────────────────────────

    [Header("Symbol Pool")]
    [Tooltip("All possible symbols this reel can display. Order does not matter; " +
             "rarity weights control frequency.")]
    [SerializeField] private Symbol[] symbolPool;

    [Header("UI References")]
    [Tooltip("The RectTransform that acts as the scrollable container for symbol cells.")]
    [SerializeField] private RectTransform stripRoot;

    [Tooltip("All visible symbol Image components top→bottom (3 cells).")]
    [SerializeField] private Image[] symbolImages;

    [Tooltip("Overlay Image used for the motion-blur effect during fast spin.")]
    [SerializeField] private Image blurOverlay;

    // ──────────────────────────────────────────────
    //  Private State
    // ──────────────────────────────────────────────

    /// <summary>Current symbol shown in each row (index 0 = top, 1 = middle, 2 = bottom).</summary>
    private Symbol[] currentSymbols;

    /// <summary>Pre-built weighted reel strip used for random selection.</summary>
    private Symbol[] reelStrip;

    /// <summary>True while a spin coroutine is running.</summary>
    private bool isSpinning;

    /// <summary>The symbol that will land on the payline when the reel stops.</summary>
    private Symbol pendingPaylineSymbol;

    // ──────────────────────────────────────────────
    //  Events
    // ──────────────────────────────────────────────

    /// <summary>Raised when this reel has fully stopped and settled.</summary>
    public event Action<Reel> OnReelStopped;

    // ──────────────────────────────────────────────
    //  Public Properties
    // ──────────────────────────────────────────────

    /// <summary>The symbol sitting on the middle payline after the reel stops.</summary>
    public Symbol PaylineSymbol => currentSymbols != null ? currentSymbols[GameConstants.PAYLINE_ROW] : null;

    /// <summary>True while a spin is in progress.</summary>
    public bool IsSpinning => isSpinning;

    // ──────────────────────────────────────────────
    //  Unity Lifecycle
    // ──────────────────────────────────────────────

    private void Awake()
    {
        currentSymbols = new Symbol[GameConstants.VISIBLE_ROWS];
        BuildReelStrip();
        RandomiseSymbols();
        RefreshDisplay(false);
    }

    // ──────────────────────────────────────────────
    //  Strip Building
    // ──────────────────────────────────────────────

    /// <summary>
    /// Builds a weighted array from symbolPool using each symbol's Rarity field.
    /// Higher rarity = appears more often on the strip.
    /// </summary>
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

    // ──────────────────────────────────────────────
    //  Display
    // ──────────────────────────────────────────────

    /// <summary>Picks random symbols for all three rows.</summary>
    private void RandomiseSymbols()
    {
        for (int i = 0; i < GameConstants.VISIBLE_ROWS; i++)
            currentSymbols[i] = PickRandom();
    }

    /// <summary>Picks a single random symbol from the weighted strip.</summary>
    private Symbol PickRandom() =>
        reelStrip[UnityEngine.Random.Range(0, reelStrip.Length)];

    /// <summary>
    /// Pushes current symbol data to the UI Image components.
    /// </summary>
    /// <param name="useBlur">If true, swaps in the blurred sprite for fast-spin effect.</param>
    private void RefreshDisplay(bool useBlur)
    {
        for (int i = 0; i < symbolImages.Length; i++)
        {
            if (currentSymbols[i] == null) continue;
            symbolImages[i].sprite = useBlur
                ? currentSymbols[i].BlurredSprite
                : currentSymbols[i].NormalSprite;
        }

        // Show/hide blur overlay
        if (blurOverlay != null)
            blurOverlay.gameObject.SetActive(useBlur);
    }

    // ──────────────────────────────────────────────
    //  Spin API
    // ──────────────────────────────────────────────

    /// <summary>
    /// Begins the full spin animation sequence for this reel.
    /// Call <see cref="RequestStop"/> to trigger the stop phase.
    /// </summary>
    public void StartSpin()
    {
        if (isSpinning) return;
        StartCoroutine(SpinCoroutine());
    }

    /// <summary>
    /// Signals the reel to pick its outcome and begin decelerating.
    ///
    /// Thread-safety note: Unity coroutines run on the main thread, so reading and
    /// writing <c>pendingPaylineSymbol</c> here is race-condition-free.
    /// Even if called before the fast-spin phase begins, the reel will complete
    /// at least <see cref="GameConstants.SPIN_FAST_DURATION"/> seconds of fast spin
    /// before decelerating — this minimum is intentional to ensure the animation
    /// always looks organic and never stops too abruptly.
    /// </summary>
    public void RequestStop()
    {
        // Pick the final outcome now; SpinCoroutine reads it to exit Phase 2.
        pendingPaylineSymbol = PickRandom();
    }

    // ──────────────────────────────────────────────
    //  Spin Coroutine
    // ──────────────────────────────────────────────

    /// <summary>
    /// Full spin animation: acceleration → fast-spin → deceleration → bounce settle.
    /// </summary>
    private IEnumerator SpinCoroutine()
    {
        isSpinning = true;
        pendingPaylineSymbol = null;

        // ── Phase 1: Acceleration ─────────────────────────────
        float elapsed = 0f;
        while (elapsed < GameConstants.SPIN_ACCEL_DURATION)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / GameConstants.SPIN_ACCEL_DURATION;
            float speed = Mathf.Lerp(0f, GameConstants.FAST_SPIN_SPEED, EaseInQuad(t));
            ScrollStrip(speed * Time.deltaTime);
            yield return null;
        }

        // Enable blur when we reach full speed
        RefreshDisplay(true);

        // ── Phase 2: Fast spin (until RequestStop is called) ──
        float fastElapsed = 0f;
        while (pendingPaylineSymbol == null || fastElapsed < GameConstants.SPIN_FAST_DURATION)
        {
            fastElapsed += Time.deltaTime;
            ScrollStrip(GameConstants.FAST_SPIN_SPEED * Time.deltaTime);
            // Swap displayed symbol every SYMBOL_HEIGHT scrolled for variety
            yield return null;
        }

        // ── Phase 3: Deceleration ─────────────────────────────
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

        // ── Snap final symbols into place ──────────────────────
        ApplyFinalSymbols();
        RefreshDisplay(false);

        // ── Phase 4: Bounce / Snap settle ────────────────────
        yield return StartCoroutine(BounceSettle());

        isSpinning = false;
        OnReelStopped?.Invoke(this);
    }

    /// <summary>
    /// Offsets the strip root downward by <paramref name="pixels"/> and
    /// wraps symbols when a full cell has scrolled off the top.
    /// </summary>
    private void ScrollStrip(float pixels)
    {
        if (stripRoot == null) return;
        Vector2 pos = stripRoot.anchoredPosition;
        pos.y -= pixels;                       // scroll downward in local space

        // Wrap: when we've moved a full symbol height, cycle the symbol array
        while (pos.y <= -GameConstants.SYMBOL_HEIGHT)
        {
            pos.y += GameConstants.SYMBOL_HEIGHT;
            CycleSymbols();
        }
        stripRoot.anchoredPosition = pos;
    }

    /// <summary>
    /// Shifts the symbol array upward by one and picks a new random bottom symbol.
    /// This simulates an infinitely scrolling reel strip.
    /// </summary>
    private void CycleSymbols()
    {
        for (int i = 0; i < GameConstants.VISIBLE_ROWS - 1; i++)
            currentSymbols[i] = currentSymbols[i + 1];
        currentSymbols[GameConstants.VISIBLE_ROWS - 1] = PickRandom();
        RefreshDisplay(isSpinning);
    }

    /// <summary>
    /// Writes the desired outcome into the middle row and randomises the other rows.
    /// Resets strip offset so symbols are perfectly aligned.
    /// </summary>
    private void ApplyFinalSymbols()
    {
        currentSymbols[1] = pendingPaylineSymbol;               // middle payline
        currentSymbols[0] = PickRandom();                       // top
        currentSymbols[2] = PickRandom();                       // bottom

        // Reset strip to zero so cells are perfectly aligned
        if (stripRoot != null)
            stripRoot.anchoredPosition = Vector2.zero;
    }

    // ──────────────────────────────────────────────
    //  Bounce / Snap Settle
    // ──────────────────────────────────────────────

    /// <summary>
    /// Animates a small downward overshoot then snaps back to centre,
    /// giving a satisfying mechanical "clunk" feel.
    /// </summary>
    private IEnumerator BounceSettle()
    {
        if (stripRoot == null) yield break;

        // Overshoot downward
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

        // Snap back to rest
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

    // ──────────────────────────────────────────────
    //  Easing Helpers
    // ──────────────────────────────────────────────

    private static float EaseInQuad(float t) => t * t;
    private static float EaseOutQuad(float t) => t * (2f - t);
}
