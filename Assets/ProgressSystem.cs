using UnityEngine;

/// <summary>
/// Tracks level progress as elapsed time over a fixed duration (0–100%).
/// Optionally derives time from an <see cref="AudioSource"/> when the level is music-driven.
/// </summary>
public class ProgressSystem : MonoBehaviour
{
    [Header("Duration")]
    [Tooltip("Used when not syncing to an audio clip (or clip has no length).")]
    [SerializeField] private float _totalDurationSeconds = 120f;

    [Header("Clock")]
    [Tooltip("If set and Use Audio Time is true while the clip is playing, elapsed/total follow the song.")]
    [SerializeField] private AudioSource _syncAudio;

    [SerializeField] private bool _useAudioTime = true;

    [Tooltip("When not using audio time: elapsed since Begin from unscaled time.")]
    [SerializeField] private bool _useUnscaledTime = true;

    [Header("Runtime")]
    [SerializeField] private bool _beginOnEnable = true;

    private float _startUnscaled;
    private float _startScaled;
    private bool _running;

    /// <summary>Configured or clip length (seconds).</summary>
    public float TotalDuration { get; private set; }

    /// <summary>Elapsed time in seconds (clamped to 0–TotalDuration when progress is derived).</summary>
    public float ElapsedTime { get; private set; }

    /// <summary>Normalized progress in 0–1.</summary>
    public float Progress01 { get; private set; }

    /// <summary>Progress as a percentage 0–100.</summary>
    public float ProgressPercent { get; private set; }

    private void OnEnable()
    {
        if (_beginOnEnable && Application.isPlaying)
            Begin();
    }

    /// <summary>Resets anchors and recomputes duration from the current audio clip (if any).</summary>
    public void Begin()
    {
        _startUnscaled = Time.unscaledTime;
        _startScaled = Time.time;
        _running = true;
        RefreshTotalDuration();
        ElapsedTime = 0f;
        Progress01 = 0f;
        ProgressPercent = 0f;
    }

    public void Stop()
    {
        _running = false;
    }

    private void Update()
    {
        if (!_running)
            return;

        if (LifeSystem.Instance != null && LifeSystem.Instance.IsGameOver)
            return;

        if (GamePauseState.IsPaused)
            return;

        RefreshTotalDuration();
        ElapsedTime = ComputeElapsed();
        if (TotalDuration > 0f)
        {
            Progress01 = Mathf.Clamp01(ElapsedTime / TotalDuration);
            ProgressPercent = Progress01 * 100f;
        }
        else
        {
            Progress01 = 0f;
            ProgressPercent = 0f;
        }
    }

    private void RefreshTotalDuration()
    {
        if (_syncAudio != null && _useAudioTime && _syncAudio.clip != null && _syncAudio.clip.length > 0f)
            TotalDuration = _syncAudio.clip.length;
        else
            TotalDuration = Mathf.Max(0f, _totalDurationSeconds);
    }

    private float ComputeElapsed()
    {
        bool wantAudio = _syncAudio != null && _useAudioTime && _syncAudio.clip != null;
        if (wantAudio)
        {
            float cap = TotalDuration > 0f ? TotalDuration : float.MaxValue;
            return Mathf.Clamp(_syncAudio.time, 0f, cap);
        }

        if (_useUnscaledTime)
            return Mathf.Max(0f, Time.unscaledTime - _startUnscaled);

        return Mathf.Max(0f, Time.time - _startScaled);
    }
}
