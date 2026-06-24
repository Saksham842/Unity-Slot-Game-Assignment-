using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// ParticleManager.cs
/// Object-pooled coin particle bursts, jackpot explosion, and ambient background
/// particle system management.
/// </summary>
public class ParticleManager : MonoBehaviour
{
    // ──────────────────────────────────────────────
    //  Singleton
    // ──────────────────────────────────────────────

    /// <summary>Global access point.</summary>
    public static ParticleManager Instance { get; private set; }

    // ──────────────────────────────────────────────
    //  Inspector Fields
    // ──────────────────────────────────────────────

    [Header("Coin Particle")]
    [Tooltip("Prefab for a single coin particle (uses RectTransform for UI space).")]
    [SerializeField] private GameObject coinParticlePrefab;

    [Tooltip("Parent canvas/panel the coin particles are spawned under.")]
    [SerializeField] private RectTransform coinSpawnParent;

    [Tooltip("World / canvas position from which coins launch (e.g. balance display).")]
    [SerializeField] private RectTransform coinOrigin;

    [Header("Win Explosion")]
    [Tooltip("ParticleSystem played on jackpot (can be a world-space PS).")]
    [SerializeField] private ParticleSystem jackpotExplosionPS;

    [Tooltip("ParticleSystem for a regular win burst.")]
    [SerializeField] private ParticleSystem winBurstPS;

    [Header("Ambient")]
    [Tooltip("Background particle systems (neon drifting grid / stars). " +
             "These play continuously.")]
    [SerializeField] private ParticleSystem[] ambientSystems;

    [Header("Coin Physics")]
    [Tooltip("Minimum launch speed for a coin particle (UI units/s).")]
    [SerializeField] private float coinMinSpeed = 400f;

    [Tooltip("Maximum launch speed for a coin particle.")]
    [SerializeField] private float coinMaxSpeed = 900f;

    [Tooltip("Gravity scale applied to coin particles (UI units/s²).")]
    [SerializeField] private float coinGravity = 1200f;

    [Tooltip("How long each coin particle lives before returning to pool.")]
    [SerializeField] private float coinLifetime = 1.2f;

    // ──────────────────────────────────────────────
    //  Private State
    // ──────────────────────────────────────────────

    private List<RectTransform> coinPool = new List<RectTransform>();
    private int coinPoolIndex = 0;

    // ──────────────────────────────────────────────
    //  Unity Lifecycle
    // ──────────────────────────────────────────────

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        BuildCoinPool();
    }

    private void Start()
    {
        PlayAmbient();
    }

    // ──────────────────────────────────────────────
    //  Pool
    // ──────────────────────────────────────────────

    /// <summary>
    /// Pre-instantiates <see cref="GameConstants.COIN_POOL_SIZE"/> coin prefabs
    /// and hides them.
    /// </summary>
    private void BuildCoinPool()
    {
        if (coinParticlePrefab == null || coinSpawnParent == null) return;

        for (int i = 0; i < GameConstants.COIN_POOL_SIZE; i++)
        {
            GameObject go = Instantiate(coinParticlePrefab, coinSpawnParent);
            go.SetActive(false);
            coinPool.Add(go.GetComponent<RectTransform>());
        }
    }

    /// <summary>Returns the next pooled coin (round-robin), resetting its state.</summary>
    private RectTransform GetPooledCoin()
    {
        RectTransform rt = coinPool[coinPoolIndex];
        coinPoolIndex = (coinPoolIndex + 1) % coinPool.Count;
        rt.gameObject.SetActive(false);
        return rt;
    }

    // ──────────────────────────────────────────────
    //  Public API
    // ──────────────────────────────────────────────

    /// <summary>
    /// Spawns a burst of coin particles from the balance display on a normal win.
    /// </summary>
    public void BurstCoinsNormal() => StartCoroutine(BurstCoins(GameConstants.COIN_BURST_NORMAL));

    /// <summary>
    /// Spawns a large burst of coin particles for jackpot wins.
    /// </summary>
    public void BurstCoinsJackpot() => StartCoroutine(BurstCoins(GameConstants.COIN_BURST_JACKPOT));

    /// <summary>
    /// Triggers the jackpot full-screen explosion particle system.
    /// </summary>
    public void PlayJackpotExplosion()
    {
        if (jackpotExplosionPS != null)
        {
            jackpotExplosionPS.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            jackpotExplosionPS.Play();
        }
    }

    /// <summary>
    /// Triggers the regular win burst particle system.
    /// </summary>
    public void PlayWinBurst()
    {
        if (winBurstPS != null)
        {
            winBurstPS.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            winBurstPS.Play();
        }
    }

    // ──────────────────────────────────────────────
    //  Coin Burst Coroutine
    // ──────────────────────────────────────────────

    /// <summary>
    /// Launches <paramref name="count"/> coin particles from
    /// <see cref="coinOrigin"/> in a fan arc upward.
    /// </summary>
    private IEnumerator BurstCoins(int count)
    {
        if (coinPool.Count == 0) yield break;

        Vector2 origin = coinOrigin != null
            ? coinOrigin.anchoredPosition
            : Vector2.zero;

        for (int i = 0; i < count; i++)
        {
            RectTransform coin = GetPooledCoin();
            coin.anchoredPosition = origin;
            coin.gameObject.SetActive(true);

            // Random upward angle in a 140° arc
            float angle = UnityEngine.Random.Range(20f, 160f) * Mathf.Deg2Rad;
            float speed = UnityEngine.Random.Range(coinMinSpeed, coinMaxSpeed);
            Vector2 velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed;

            StartCoroutine(AnimateCoin(coin, velocity));

            // Stagger spawning slightly
            yield return new WaitForSeconds(0.03f);
        }
    }

    /// <summary>
    /// Moves a single coin particle under simulated gravity,
    /// then returns it to the pool.
    /// </summary>
    private IEnumerator AnimateCoin(RectTransform coin, Vector2 velocity)
    {
        float elapsed = 0f;
        Vector2 startPos = coin.anchoredPosition;

        while (elapsed < coinLifetime)
        {
            elapsed += Time.deltaTime;
            velocity.y -= coinGravity * Time.deltaTime;
            coin.anchoredPosition += velocity * Time.deltaTime;

            // Fade out over the last 30% of lifetime
            float fadeT = Mathf.InverseLerp(coinLifetime * 0.7f, coinLifetime, elapsed);
            CanvasGroup cg = coin.GetComponent<CanvasGroup>();
            if (cg != null) cg.alpha = 1f - fadeT;

            yield return null;
        }

        coin.gameObject.SetActive(false);
    }

    // ──────────────────────────────────────────────
    //  Ambient
    // ──────────────────────────────────────────────

    /// <summary>Starts all ambient particle systems (called on scene load).</summary>
    private void PlayAmbient()
    {
        foreach (ParticleSystem ps in ambientSystems)
            if (ps != null && !ps.isPlaying) ps.Play();
    }
}
