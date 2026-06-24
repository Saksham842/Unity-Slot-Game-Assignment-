public static class GameConstants
{
    // Economy
    public const int STARTING_COINS = 1000;
    public static readonly int[] BET_OPTIONS = { 10, 25, 50, 100 };
    public const int DEFAULT_BET_INDEX = 0;

    // Grid
    public const int REEL_COUNT = 3;
    public const int VISIBLE_ROWS = 3;
    public const int PAYLINE_ROW = 1;

    // Spin Timing
    public const float SPIN_ACCEL_DURATION = 0.35f;
    public const float SPIN_FAST_DURATION = 1.2f;
    public const float SPIN_DECEL_DURATION = 0.55f;
    public const float REEL_STOP_STAGGER = 0.4f;
    public const float SNAP_OVERSHOOT = 18f;
    public const float SNAP_SETTLE_DURATION = 0.18f;

    // Symbol scrolling
    public const float SYMBOL_HEIGHT = 180f;
    public const float FAST_SPIN_SPEED = 2400f;

    // Free Spins / Jackpot
    public const int WILDS_FOR_FREE_SPINS = 2;
    public const int FREE_SPIN_COUNT = 5;
    public const int WILDS_FOR_JACKPOT = 3;

    // Auto-Spin
    public static readonly int[] AUTO_SPIN_OPTIONS = { 10, 25, 50 };
    public const float AUTO_SPIN_DELAY = 0.6f;

    // Camera Shake
    public const int BIG_WIN_MULTIPLIER_THRESHOLD = 5;
    public const float SHAKE_MAGNITUDE_BIG = 0.28f;
    public const float SHAKE_MAGNITUDE_JACKPOT = 0.55f;
    public const float SHAKE_DURATION_BIG = 0.6f;
    public const float SHAKE_DURATION_JACKPOT = 1.2f;

    // Win History
    public const int WIN_HISTORY_MAX = 10;

    // Particles
    public const int COIN_POOL_SIZE = 40;
    public const int COIN_BURST_NORMAL = 12;
    public const int COIN_BURST_JACKPOT = 40;

    // UI Animation
    public const float WIN_TEXT_ANIM_DURATION = 0.5f;
    public const float BALANCE_COUNTUP_DURATION = 0.8f;
    public const float STREAK_PULSE_SPEED = 4f;

    // Audio
    public const int AUDIO_POOL_SIZE = 8;
}
