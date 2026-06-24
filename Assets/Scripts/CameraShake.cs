using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// CameraShake.cs
/// Coroutine-based camera shake applied to the main camera.
/// Attach to the Main Camera GameObject.
/// </summary>
public class CameraShake : MonoBehaviour
{
    // ──────────────────────────────────────────────
    //  Singleton
    // ──────────────────────────────────────────────

    /// <summary>Global access point so other scripts can trigger shakes easily.</summary>
    public static CameraShake Instance { get; private set; }

    // ──────────────────────────────────────────────
    //  Inspector Fields
    // ──────────────────────────────────────────────

    [Header("Defaults (overridden per-call)")]
    [Tooltip("Default shake duration in seconds.")]
    [SerializeField] private float defaultDuration = 0.5f;

    [Tooltip("Default maximum displacement magnitude in world units.")]
    [SerializeField] private float defaultMagnitude = 0.3f;

    [Tooltip("How quickly the shake decays to zero over its duration.")]
    [SerializeField] private AnimationCurve decayCurve =
        AnimationCurve.EaseInOut(0f, 1f, 1f, 0f);

    // ──────────────────────────────────────────────
    //  Private State
    // ──────────────────────────────────────────────

    private Vector3 originalPosition;
    private Coroutine activeShake;

    // ──────────────────────────────────────────────
    //  Unity Lifecycle
    // ──────────────────────────────────────────────

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        originalPosition = transform.localPosition;
    }

    // ──────────────────────────────────────────────
    //  Public API
    // ──────────────────────────────────────────────

    /// <summary>
    /// Triggers a camera shake with default parameters.
    /// Any currently active shake is cancelled first.
    /// </summary>
    public void Shake() => Shake(defaultDuration, defaultMagnitude);

    /// <summary>
    /// Triggers a camera shake with explicit parameters.
    /// </summary>
    /// <param name="duration">How long the shake lasts in seconds.</param>
    /// <param name="magnitude">Maximum displacement in world units.</param>
    public void Shake(float duration, float magnitude)
    {
        if (activeShake != null) StopCoroutine(activeShake);
        activeShake = StartCoroutine(ShakeCoroutine(duration, magnitude));
    }

    // ──────────────────────────────────────────────
    //  Coroutine
    // ──────────────────────────────────────────────

    /// <summary>
    /// Moves the camera to random offsets each frame, decaying over time
    /// using the configured decay curve.
    /// </summary>
    private IEnumerator ShakeCoroutine(float duration, float magnitude)
    {
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float normalised = Mathf.Clamp01(elapsed / duration);
            float currentMagnitude = magnitude * decayCurve.Evaluate(normalised);

            Vector3 offset = new Vector3(
                UnityEngine.Random.Range(-1f, 1f) * currentMagnitude,
                UnityEngine.Random.Range(-1f, 1f) * currentMagnitude,
                0f);

            transform.localPosition = originalPosition + offset;
            yield return null;
        }

        transform.localPosition = originalPosition;
        activeShake = null;
    }
}
