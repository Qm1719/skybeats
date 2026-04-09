using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Drives obstacle / world scroll speed either by level progress (0–100%) or by piecewise keyframes on <see cref="LevelClock"/> time.
/// </summary>
[DefaultExecutionOrder(-100)]
public class ObstacleScrollSpeedController : MonoBehaviour
{
    public enum ScrollSpeedDriveMode
    {
        ProgressLerp = 0,
        TimeKeyframes = 1,
    }

    [Serializable]
    public struct ScrollSpeedKeyframe
    {
        [Tooltip("When level clock reaches this time (seconds), speed switches to this value (and stays until the next keyframe).")]
        public float timeSeconds;

        public float speed;
    }

    public static ObstacleScrollSpeedController Instance { get; private set; }

    [Header("Drive mode")]
    [SerializeField] private ScrollSpeedDriveMode _driveMode = ScrollSpeedDriveMode.ProgressLerp;

    [Tooltip("Required when using Time Keyframes; should use the same sync as LevelGameplaySchedule.")]
    [SerializeField] private LevelClock _levelClock;

    [Tooltip("Scroll speed before the first keyframe time is reached.")]
    [SerializeField] private float _speedBeforeFirstKeyframe = 5f;

    [SerializeField] private List<ScrollSpeedKeyframe> _speedKeyframes = new List<ScrollSpeedKeyframe>();

    [Header("Progress mode")]
    [SerializeField] private ProgressSystem _progress;

    [Tooltip("Scroll speed at Progress 0%.")]
    [SerializeField] private float _speedAtProgress0 = 5f;

    [Tooltip("Scroll speed at Progress 100%.")]
    [SerializeField] private float _speedAtProgress1 = 12f;

    /// <summary>Speed for this frame (units/sec, same as <see cref="ScrollingMovement"/> / <see cref="WorldScroller"/>).</summary>
    public float CurrentSpeed { get; private set; }

    private List<ScrollSpeedKeyframe> _sortedKeyframes;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }

        Instance = this;
    }

    private void OnEnable()
    {
        RebuildSortedKeyframes();
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        RebuildSortedKeyframes();
    }
#endif

    private void RebuildSortedKeyframes()
    {
        if (_speedKeyframes == null || _speedKeyframes.Count == 0)
        {
            _sortedKeyframes = null;
            return;
        }

        _sortedKeyframes = new List<ScrollSpeedKeyframe>(_speedKeyframes);
        _sortedKeyframes.Sort((a, b) => a.timeSeconds.CompareTo(b.timeSeconds));
    }

    private void Update()
    {
        if (_driveMode == ScrollSpeedDriveMode.TimeKeyframes &&
            _levelClock != null &&
            _sortedKeyframes != null &&
            _sortedKeyframes.Count > 0)
        {
            CurrentSpeed = EvaluateSpeedAtTime(_levelClock.CurrentTime);
            return;
        }

        float t = 0f;
        if (_progress != null)
            t = Mathf.Clamp01(_progress.Progress01);

        CurrentSpeed = Mathf.Lerp(_speedAtProgress0, _speedAtProgress1, t);
    }

    private float EvaluateSpeedAtTime(float clockTime)
    {
        float s = _speedBeforeFirstKeyframe;
        for (int i = 0; i < _sortedKeyframes.Count; i++)
        {
            if (_sortedKeyframes[i].timeSeconds <= clockTime)
                s = _sortedKeyframes[i].speed;
            else
                break;
        }

        return s;
    }
}
