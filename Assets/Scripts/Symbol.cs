using UnityEngine;

[CreateAssetMenu(fileName = "NewSymbol", menuName = "SlotMachine/Symbol")]
public class Symbol : ScriptableObject
{
    [Header("Identity")]
    [SerializeField] private string symbolName;
    [SerializeField] private Sprite normalSprite;
    [SerializeField] private Sprite blurredSprite;

    [Header("Gameplay")]
    [SerializeField] private int multiplier = 1;
    [SerializeField] private bool isWild = false;
    [Range(1, 20)]
    [SerializeField] private int rarity = 5;

    [Header("Visual Feedback")]
    [SerializeField] private Color winGlowColor = Color.cyan;

    // Public properties
    public string SymbolName => symbolName;
    public Sprite NormalSprite => normalSprite;
    public Sprite BlurredSprite => blurredSprite;
    public int Multiplier => multiplier;
    public bool IsWild => isWild;
    public int Rarity => rarity;
    public Color WinGlowColor => winGlowColor;
}
