/// <summary>
/// GameConstants.cs
/// Centralised constant definitions for the Cyberpunk Slot Machine.
/// Every number that drives game behaviour lives here — zero magic numbers
/// elsewhere in the codebase.
/// </summary>
public static class GameConstants
{
    // ──────────────────────────────────────────────
    //  Economy
    // ──────────────────────────────────────────────
    /// <summary>Coins the player starts with on a fresh session.</summary>
    public const int STARTING_COINS = 1000;

    /// <summary>Available bet amounts the player can choose from.</summary>
    public static readonly int[] BET_OPTIONS = { 10, 25, 50, 100 };

    /// <summary>Default bet index into BET_OPTIONS.</summary>
    public const int DEFAULT_BET_INDEX = 0;

    // ──────────────────────────────────────────────
    //  Grid
    // ──────────────────────────────────────────────
    /// <summary>Number of reels in the machine.</summary>
    public const int REEL_COUNT = 3;

    /// <summary>Number of visible symbol rows per reel.</summary>
    public const int VISIBLE_ROWS = 3;

    /// <summary>Index of the payline row (middle row).</summary>
    public const int PAYLINE_ROW = 1;

    // ──────────────────────────────────────────────
    //  Spin Timing
    // ──────────────────────────────────────────────
    /// <summary>Duration of the acceleration phase (seconds).</summary>
    public const float SPIN_ACCEL_DURATION = 0.35f;

    /// <summary>Duration of the constant fast-spin phase (seconds).</summary>
    public const float SPIN_FAST_DURATION = 1.2f;

    /// <summary>Duration of the deceleration / bounce phase (seconds).</summary>
    public const float SPIN_DECEL_DURATION = 0.55f;

    /// <summary>Delay between each reel stopping (seconds).</summary>
    public const float REEL_STOP_STAGGER = 0.4f;

    /// <summary>Overshoot distance for the snap-back bounce (UI units).</summary>
    public const float SNAP_OVERSHOOT = 18f;

    /// <summary>Duration of the overshoot snap-back (seconds).</summary>
    public const float SNAP_SETTLE_DURATION = 0.18f;

    // ──────────────────────────────────────────────
    //  Symbol scrolling
    // ──────────────────────────────────────────────
    /// <summary>Height of one symbol cell in UI units.</summary>
    public const float SYMBOL_HEIGHT = 180f;

    /// <summary>Pixels-per-second scroll speed during fast spin.</summary>
    public const float FAST_SPIN_SPEED = 2400f;

    // ──────────────────────────────────────────────
    //  Free Spins / Jackpot
    // ──────────────────────────────────────────────
    /// <summary>Minimum number of WILD symbols needed to award free spins.</summary>
    public const int WILDS_FOR_FREE_SPINS = 2;

    /// <summary>Number of free spins awarded.</summary>
    public const int FREE_SPIN_COUNT = 5;

    /// <summary>Number of WILDs needed for full JACKPOT mode.</summary>
    public const int WILDS_FOR_JACKPOT = 3;

    // ──────────────────────────────────────────────
    //  Auto-Spin
    // ──────────────────────────────────────────────
    /// <summary>Available auto-spin counts.</summary>
    public static readonly int[] AUTO_SPIN_OPTIONS = { 10, 25, 50 };

    /// <summary>Delay between consecutive auto-spins (seconds).</summary>
    public const float AUTO_SPIN_DELAY = 0.6f;

    // ──────────────────────────────────────────────
    //  Camera Shake
    // ──────────────────────────────────────────────
    /// <summary>Multiplier threshold above which the camera shakes.</summary>
    public const int BIG_WIN_MULTIPLIER_THRESHOLD = 5;

    /// <summary>Camera shake magnitude for a big win.</summary>
    public const float SHAKE_MAGNITUDE_BIG = 0.28f;

    /// <summary>Camera shake magnitude for a jackpot win.</summary>
    public const float SHAKE_MAGNITUDE_JACKPOT = 0.55f;

    /// <summary>Camera shake duration for a big win (seconds).</summary>
    public const float SHAKE_DURATION_BIG = 0.6f;

    /// <summary>Camera shake duration for jackpot (seconds).</summary>
    public const float SHAKE_DURATION_JACKPOT = 1.2f;

    // ──────────────────────────────────────────────
    //  Win History
    // ──────────────────────────────────────────────
    /// <summary>Maximum number of spin results kept in the win history panel.</summary>
    public const int WIN_HISTORY_MAX = 10;

    // ──────────────────────────────────────────────
    //  Particles
    // ──────────────────────────────────────────────
    /// <summary>Number of coin particles pre-instantiated in the pool.</summary>
    public const int COIN_POOL_SIZE = 40;

    /// <summary>How many coin particles to burst on a normal win.</summary>
    public const int COIN_BURST_NORMAL = 12;

    /// <summary>How many coin particles to burst on a jackpot.</summary>
    public const int COIN_BURST_JACKPOT = 40;

    // ──────────────────────────────────────────────
    //  UI Animation
    // ──────────────────────────────────────────────
    /// <summary>Duration of the win-text zoom-in animation (seconds).</summary>
    public const float WIN_TEXT_ANIM_DURATION = 0.5f;

    /// <summary>Duration of the balance count-up animation (seconds).</summary>
    public const float BALANCE_COUNTUP_DURATION = 0.8f;

    /// <summary>Speed at which the win-streak counter pulses (radians/sec).</summary>
    public const float STREAK_PULSE_SPEED = 4f;

    // ──────────────────────────────────────────────
    //  Audio
    // ──────────────────────────────────────────────
    /// <summary>Size of the AudioSource pool used by AudioManager.</summary>
    public const int AUDIO_POOL_SIZE = 8;
}
