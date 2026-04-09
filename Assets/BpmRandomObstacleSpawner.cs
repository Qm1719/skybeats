using UnityEngine;

/// <summary>
/// Beat-driven obstacle spawner: every N beats spawns one pooled obstacle at a random X lane.
/// Time can be synced to an AudioSource (recommended) or fall back to unscaled time.
/// </summary>
public class BpmRandomObstacleSpawner : MonoBehaviour
{
    [Header("Spawn target")]
    [SerializeField] private ObstacleSpawner _spawner;
    [SerializeField] private ObstacleType _obstacleType = ObstacleType.Default;

    [Header("BPM")]
    [SerializeField] private float _bpm = 120f;
    [Tooltip("Seconds into the song that should be treated as beat 0.")]
    [SerializeField] private float _beatZeroOffsetSeconds;
    [Tooltip("Spawn once every N beats (1 = every beat).")]
    [SerializeField] private int _spawnEveryBeats = 1;

    [Header("Clock")]
    [SerializeField] private AudioSource _audioSource;
    [SerializeField] private bool _useAudioTime = true;
    [Tooltip("If true and using audio, calls AudioSource.Play() in Begin().")]
    [SerializeField] private bool _playAudioOnBegin;

    [Header("Runtime")]
    [SerializeField] private bool _beginOnEnable = true;
    [SerializeField] private bool _useUnscaledTimeFallback = true;

    private bool _running;
    private float _startUnscaledTime;
    private float _lastSpawnedEligibleBeatIndex;

    /// <summary>Current beat (fractional).</summary>
    public float CurrentBeat { get; private set; }

    private void OnEnable()
    {
        if (_beginOnEnable && Application.isPlaying)
            Begin();
    }

    public void Begin()
    {
        _running = true;
        _startUnscaledTime = Time.unscaledTime;

        // Use an "eligible beat" concept to prevent double-spawns.
        // If beat 0 is eligible, we want the first eligible beat to be 0.
        int beats = Mathf.Max(1, _spawnEveryBeats);
        _lastSpawnedEligibleBeatIndex = -beats;

        if (_useAudioTime && _playAudioOnBegin && _audioSource != null && _audioSource.clip != null && !_audioSource.isPlaying)
            _audioSource.Play();
    }

    private void OnDisable()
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

        if (_spawner == null)
            return;

        if (_bpm <= 0f)
            return;

        if (_spawnEveryBeats <= 0)
            return;

        float songTimeSeconds = ComputeSongTimeSeconds();
        if (songTimeSeconds < 0f)
            return;

        float beatsPerSecond = _bpm / 60f;
        float beat = (songTimeSeconds - _beatZeroOffsetSeconds) * beatsPerSecond;
        CurrentBeat = beat;

        if (beat < 0f)
            return;

        int beatIndex = Mathf.FloorToInt(beat);
        int beats = Mathf.Max(1, _spawnEveryBeats);

        // Eligible beat indices are those where (beatIndex % beats) == 0.
        int currentEligibleBeatIndex = beatIndex - (beatIndex % beats);
        int lastEligibleBeatIndex = Mathf.FloorToInt(_lastSpawnedEligibleBeatIndex);

        // If we missed frames, spawn all eligible beats up to the current one.
        int nextEligible = lastEligibleBeatIndex + beats;
        int guard = 0;
        while (nextEligible <= currentEligibleBeatIndex && guard++ < 64)
        {
            _spawner.SpawnRandomObstacle(_obstacleType);
            _lastSpawnedEligibleBeatIndex = nextEligible;
            nextEligible += beats;
        }
    }

    private float ComputeSongTimeSeconds()
    {
        if (_useAudioTime)
        {
            if (_audioSource == null || _audioSource.clip == null)
                return 0f;

            return _audioSource.time;
        }

        if (_useUnscaledTimeFallback)
            return Time.unscaledTime - _startUnscaledTime;

        return Time.time - Time.time; // 0
    }
}

