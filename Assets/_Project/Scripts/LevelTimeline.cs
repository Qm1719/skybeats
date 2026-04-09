using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Drives level moments from a sorted time list (e.g. beat-mapped to a song).
/// Each entry fires once when timeline time crosses <see cref="LevelTimelineEvent.timeSeconds"/>.
/// </summary>
public class LevelTimeline : MonoBehaviour
{
    public enum EventKind
    {
        SpawnObstacle,
        CustomEffect
    }

    [Serializable]
    public class LevelTimelineEvent
    {
        [Tooltip("Seconds from timeline start (or AudioSource.time when syncing to music).")]
        public float timeSeconds;

        public EventKind kind = EventKind.SpawnObstacle;

        public ObstacleType obstacleType = ObstacleType.Default;

        [Tooltip("Viewport X (0 = left, 1 = right). Converted with ObstacleSpawner.GetSpawnWorldPosition.")]
        [Range(0f, 1f)]
        public float obstacleViewportX = 0.5f;

        [Tooltip("Invoked when kind is CustomEffect.")]
        public UnityEvent onCustomEffect;
    }

    [Header("Time")]
    [Tooltip("If set and Use Audio Time is true, timeline uses this clip's playback position (good for charting to a song).")]
    [SerializeField] private AudioSource _syncAudio;

    [SerializeField] private bool _useAudioTime = true;

    [Tooltip("Call AudioSource.Play() when Begin() runs (unless already playing).")]
    [SerializeField] private bool _playSyncAudioOnBegin;

    [Tooltip("When not using audio time: elapsed time since this component started (unscaled).")]
    [SerializeField] private bool _useUnscaledTime = true;

    [Header("Obstacle spawn")]
    [SerializeField] private ObstacleSpawner _obstacleSpawner;

    [Header("Events (sorted automatically at runtime)")]
    [SerializeField] private List<LevelTimelineEvent> _events = new List<LevelTimelineEvent>();

    [Header("Runtime")]
    [SerializeField] private bool _playOnEnable = true;

    private int _nextIndex;
    private float _timeStartUnscaled;
    private float _timeStartScaled;
    private bool _running;

    /// <summary>Current timeline time in seconds (read-only).</summary>
    public float CurrentTime { get; private set; }

    public IReadOnlyList<LevelTimelineEvent> Events => _events;

    private void OnEnable()
    {
        if (_playOnEnable && Application.isPlaying)
            Begin();
    }

    private void OnDisable()
    {
        _running = false;
    }

    /// <summary>
    /// Call from gameplay start (or rely on Play On Enable). Resets one-shot index and time anchors.
    /// </summary>
    public void Begin()
    {
        if (_playSyncAudioOnBegin && _syncAudio != null && _syncAudio.clip != null && !_syncAudio.isPlaying)
            _syncAudio.Play();

        _events.Sort((a, b) => a.timeSeconds.CompareTo(b.timeSeconds));
        _nextIndex = 0;
        _timeStartUnscaled = Time.unscaledTime;
        _timeStartScaled = Time.time;
        _running = true;
        CurrentTime = 0f;
    }

    private void Update()
    {
        if (!_running)
            return;

        if (LifeSystem.Instance != null && LifeSystem.Instance.IsGameOver)
            return;

        if (GamePauseState.IsPaused)
            return;

        CurrentTime = ComputeTimelineTime();
        while (_nextIndex < _events.Count && CurrentTime >= _events[_nextIndex].timeSeconds)
        {
            Fire(_events[_nextIndex]);
            _nextIndex++;
        }
    }

    private float ComputeTimelineTime()
    {
        bool wantAudio = _syncAudio != null && _useAudioTime && _syncAudio.clip != null;
        if (wantAudio)
            return Mathf.Max(0f, _syncAudio.time);

        if (_useUnscaledTime)
            return Time.unscaledTime - _timeStartUnscaled;

        return Time.time - _timeStartScaled;
    }

    private void Fire(LevelTimelineEvent e)
    {
        switch (e.kind)
        {
            case EventKind.SpawnObstacle:
                if (_obstacleSpawner != null)
                {
                    Vector3 p = _obstacleSpawner.GetSpawnWorldPosition(e.obstacleViewportX);
                    _obstacleSpawner.SpawnObstacle(e.obstacleType, p);
                }
                break;
            case EventKind.CustomEffect:
                e.onCustomEffect?.Invoke();
                break;
        }
    }
}
