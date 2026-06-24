using UnityEngine;

/// <summary>
/// Symbol.cs
/// ScriptableObject that describes a single slot symbol.
/// Create via  Assets → Create → SlotMachine → Symbol
/// </summary>
[CreateAssetMenu(fileName = "NewSymbol", menuName = "SlotMachine/Symbol")]
public class Symbol : ScriptableObject
{
    // ──────────────────────────────────────────────
    //  Inspector Fields
    // ──────────────────────────────────────────────

    [Header("Identity")]
    [Tooltip("Human-readable name displayed in the paytable.")]
    [SerializeField] private string symbolName;

    [Tooltip("Normal sprite shown when the reel is stationary.")]
    [SerializeField] private Sprite normalSprite;

    [Tooltip("Blurred / motion-blur version swapped in during fast spin.")]
    [SerializeField] private Sprite blurredSprite;

    [Header("Gameplay")]
    [Tooltip("Win multiplier applied to the current bet when 3-of-a-kind lands.")]
    [SerializeField] private int multiplier = 1;

    [Tooltip("If true this symbol substitutes for any other symbol in a payline.")]
    [SerializeField] private bool isWild = false;

    [Tooltip("Relative probability weight used when building the reel strip.")]
    [Range(1, 20)]
    [SerializeField] private int rarity = 5;

    [Header("Visual Feedback")]
    [Tooltip("Glow / outline colour shown when this symbol is part of a winning payline.")]
    [SerializeField] private Color winGlowColor = Color.cyan;

    // ──────────────────────────────────────────────
    //  Public Properties
    // ──────────────────────────────────────────────

    /// <summary>Human-readable display name.</summary>
    public string SymbolName => symbolName;

    /// <summary>Sprite used when the reel is idle or stopped.</summary>
    public Sprite NormalSprite => normalSprite;

    /// <summary>Blurred sprite swapped in while the reel spins fast.</summary>
    public Sprite BlurredSprite => blurredSprite;

    /// <summary>Payout multiplier when three of this symbol align.</summary>
    public int Multiplier => multiplier;

    /// <summary>True if this symbol acts as a wild-card substitute.</summary>
    public bool IsWild => isWild;

    /// <summary>
    /// Relative probability weight.
    /// Higher values make the symbol appear more often on the reel strip.
    /// </summary>
    public int Rarity => rarity;

    /// <summary>Colour applied to the win-line highlight for this symbol.</summary>
    public Color WinGlowColor => winGlowColor;
}
