using UnityEngine;

/// <summary>
/// Shared level time in seconds for charting: same source as <see cref="LevelTimeline"/> (audio clip time or elapsed time).
/// Reference this from <see cref="LevelGameplaySchedule"/> and <see cref="ObstacleScrollSpeedController"/> so spawns and scroll speed stay in sync.
/// </summary>
[DefaultExecutionOrder(-200)]
public class LevelClock : MonoBehaviour
{
    [Header("Time source")]
    [Tooltip("If set and Use Audio Time is true, time follows this source's playback position.")]
    [SerializeField] private AudioSource _syncAudio;

    [SerializeField] private bool _useAudioTime = true;

    [Tooltip("Call Play() on Sync Audio when Begin() runs (unless already playing).")]
    [SerializeField] private bool _playAudioOnBegin;

    [Tooltip("When not using audio time: elapsed since Begin from unscaled time.")]
    [SerializeField] private bool _useUnscaledTime = true;

    [Header("Runtime")]
    [SerializeField] private bool _beginOnEnable = true;

    private float _timeStartUnscaled;
    private float _timeStartScaled;
    private bool _begun;

    /// <summary>Seconds on the level clock (read-only).</summary>
    public float CurrentTime { get; private set; }

    private void OnEnable()
    {
        if (_beginOnEnable && Application.isPlaying)
            Begin();
    }

    /// <summary>Resets anchors and optionally starts audio. Call when restarting the level.</summary>
    public void Begin()
    {
        if (_playAudioOnBegin && _syncAudio != null && _syncAudio.clip != null && !_syncAudio.isPlaying)
            _syncAudio.Play();

        _timeStartUnscaled = Time.unscaledTime;
        _timeStartScaled = Time.time;
        _begun = true;
        CurrentTime = 0f;
    }

    private void Update()
    {
        if (!_begun)
            return;

        if (LifeSystem.Instance != null && LifeSystem.Instance.IsGameOver)
            return;

        if (GamePauseState.IsPaused)
            return;

        CurrentTime = ComputeTime();
    }

    private float ComputeTime()
    {
        bool wantAudio = _syncAudio != null && _useAudioTime && _syncAudio.clip != null;
        if (wantAudio)
            return Mathf.Max(0f, _syncAudio.time);

        if (_useUnscaledTime)
            return Mathf.Max(0f, Time.unscaledTime - _timeStartUnscaled);

        return Mathf.Max(0f, Time.time - _timeStartScaled);
    }
}
