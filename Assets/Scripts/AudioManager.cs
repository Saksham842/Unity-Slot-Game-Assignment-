using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// AudioManager.cs
/// Manages all game audio via an AudioSource pool.
/// Attach to a persistent AudioManager GameObject.
/// </summary>
public class AudioManager : MonoBehaviour
{
    // ──────────────────────────────────────────────
    //  Singleton
    // ──────────────────────────────────────────────

    /// <summary>Global access point.</summary>
    public static AudioManager Instance { get; private set; }

    // ──────────────────────────────────────────────
    //  Inspector Fields
    // ──────────────────────────────────────────────

    [Header("Clips")]
    [Tooltip("Short tick played on each reel stop.")]
    [SerializeField] private AudioClip reelStopClip;

    [Tooltip("Looping spin whoosh played during fast spin.")]
    [SerializeField] private AudioClip spinLoopClip;

    [Tooltip("Coins-dropping sound for a small/medium win.")]
    [SerializeField] private AudioClip winClip;

    [Tooltip("Big-win fanfare played for 5x+ wins.")]
    [SerializeField] private AudioClip bigWinClip;

    [Tooltip("Jackpot siren / explosion sound.")]
    [SerializeField] private AudioClip jackpotClip;

    [Tooltip("Button-click UI sound.")]
    [SerializeField] private AudioClip buttonClickClip;

    [Tooltip("Free-spin award jingle.")]
    [SerializeField] private AudioClip freeSpinClip;

    [Tooltip("Coin tick during balance count-up.")]
    [SerializeField] private AudioClip coinTickClip;

    [Header("Volumes")]
    [Range(0f, 1f)]
    [SerializeField] private float sfxVolume = 0.9f;

    [Range(0f, 1f)]
    [SerializeField] private float musicVolume = 0.5f;

    [Header("References")]
    [Tooltip("Dedicated AudioSource for the looping spin sound.")]
    [SerializeField] private AudioSource spinLoopSource;

    // ──────────────────────────────────────────────
    //  Private State
    // ──────────────────────────────────────────────

    private List<AudioSource> pool = new List<AudioSource>();
    private int poolIndex = 0;

    // ──────────────────────────────────────────────
    //  Unity Lifecycle
    // ──────────────────────────────────────────────

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        BuildPool();
    }

    // ──────────────────────────────────────────────
    //  Pool
    // ──────────────────────────────────────────────

    /// <summary>Pre-creates <see cref="GameConstants.AUDIO_POOL_SIZE"/> AudioSources.</summary>
    private void BuildPool()
    {
        for (int i = 0; i < GameConstants.AUDIO_POOL_SIZE; i++)
        {
            AudioSource src = gameObject.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.volume = sfxVolume;
            pool.Add(src);
        }
    }

    /// <summary>Returns the next available pooled AudioSource (round-robin).</summary>
    private AudioSource GetPooled()
    {
        AudioSource src = pool[poolIndex];
        poolIndex = (poolIndex + 1) % pool.Count;
        src.Stop();
        src.loop = false;
        src.volume = sfxVolume;
        return src;
    }

    // ──────────────────────────────────────────────
    //  Public Playback API
    // ──────────────────────────────────────────────

    /// <summary>Plays the reel-stop tick sound.</summary>
    public void PlayReelStop()  => Play(reelStopClip);

    /// <summary>Plays the button-click UI sound.</summary>
    public void PlayButtonClick() => Play(buttonClickClip);

    /// <summary>Plays the small/medium win jingle.</summary>
    public void PlayWin()       => Play(winClip);

    /// <summary>Plays the big-win fanfare (5x+ multiplier).</summary>
    public void PlayBigWin()    => Play(bigWinClip);

    /// <summary>Plays the jackpot siren.</summary>
    public void PlayJackpot()   => Play(jackpotClip);

    /// <summary>Plays the free-spin award jingle.</summary>
    public void PlayFreeSpins() => Play(freeSpinClip);

    /// <summary>Plays a single coin-tick sound (used during count-up).</summary>
    public void PlayCoinTick()  => Play(coinTickClip);

    /// <summary>Starts the looping spin-whoosh sound.</summary>
    public void StartSpinLoop()
    {
        if (spinLoopSource == null || spinLoopClip == null) return;
        spinLoopSource.clip   = spinLoopClip;
        spinLoopSource.loop   = true;
        spinLoopSource.volume = sfxVolume;
        spinLoopSource.Play();
    }

    /// <summary>Stops the looping spin-whoosh sound.</summary>
    public void StopSpinLoop()
    {
        if (spinLoopSource == null) return;
        spinLoopSource.Stop();
    }

    // ──────────────────────────────────────────────
    //  Internal Helper
    // ──────────────────────────────────────────────

    /// <summary>Plays a one-shot clip on the next pooled AudioSource.</summary>
    private void Play(AudioClip clip)
    {
        if (clip == null) return;
        AudioSource src = GetPooled();
        src.clip = clip;
        src.Play();
    }
}
