using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Fires gameplay events at scheduled times (same clock as scroll speed keyframes via <see cref="LevelClock"/>).
/// Supports obstacles, collectibles by kind, lightning/fireball pools, gravity flip, and optional UnityEvents.
/// </summary>
[DefaultExecutionOrder(-150)]
public class LevelGameplaySchedule : MonoBehaviour
{
    public enum ScheduledAction
    {
        SpawnObstacle = 0,
        SpawnCollectible = 1,
        Lightning = 2,
        Fireball = 3,
        GravityFlip = 4,
        CustomEvent = 5,
    }

    [Serializable]
    public class ScheduledEvent
    {
        [Tooltip("Seconds on the level clock when this runs once.")]
        public float timeSeconds;

        public ScheduledAction action = ScheduledAction.SpawnObstacle;

        [Header("Obstacle / collectible / lightning (viewport X 0–1)")]
        public ObstacleType obstacleType = ObstacleType.Default;

        public CollectibleKind collectibleKind = CollectibleKind.Coin;

        [Range(0f, 1f)]
        public float viewportX01 = 0.5f;

        [Header("Fireball")]
        [Tooltip("If false, height uses prefab random range.")]
        public bool fireballUseViewportY;

        [Range(0f, 1f)]
        public float fireballViewportY01 = 0.25f;

        [Tooltip("If false, prefab Randomize Side / Shoot Right applies.")]
        public bool fireballOverrideSpawnSide;

        [Tooltip("True = warning on left, shot toward right.")]
        public bool fireballSpawnOnLeft = true;

        [Header("Gravity flip")]
        [Tooltip("If false, uses default duration on GravityFlipEffect.")]
        public bool gravityFlipOverrideDuration;

        public float gravityFlipDurationSeconds = 1f;

        [Header("Custom")]
        public UnityEvent onCustomEvent;
    }

    [Header("Clock")]
    [SerializeField] private LevelClock _clock;

    [Header("Spawners")]
    [SerializeField] private ObstacleSpawner _obstacleSpawner;

    [SerializeField] private CollectibleSpawner _collectibleSpawner;

    [Header("Hazard pools (prefab roots must have LightningStrike / FireballProjectile)")]
    [SerializeField] private GameObjectPool _lightningPool;

    [SerializeField] private GameObjectPool _fireballPool;

    [Header("Gravity flip")]
    [SerializeField] private GravityFlipEffect _gravityFlip;

    [Header("Events (sorted at runtime)")]
    [SerializeField] private List<ScheduledEvent> _events = new List<ScheduledEvent>();

    [SerializeField] private bool _playOnEnable = true;

    private int _nextIndex;
    private float _prevClockTime;
    private bool _running;

    public IReadOnlyList<ScheduledEvent> Events => _events;

    private void OnEnable()
    {
        if (_playOnEnable && Application.isPlaying)
            StartSchedule();
    }

    private void OnDisable()
    {
        _running = false;
    }

    /// <summary>Sorts events and resets the cursor. Call after editing the list at runtime or when the clock restarts.</summary>
    public void StartSchedule()
    {
        _events.Sort((a, b) => a.timeSeconds.CompareTo(b.timeSeconds));
        _nextIndex = 0;
        _prevClockTime = -1f;
        _running = _clock != null;
    }

    private void Start()
    {
        if (_playOnEnable && _clock != null && !_running)
            StartSchedule();
    }

    private void Update()
    {
        if (!_running || _clock == null)
            return;

        if (LifeSystem.Instance != null && LifeSystem.Instance.IsGameOver)
            return;

        if (GamePauseState.IsPaused)
            return;

        float t = _clock.CurrentTime;
        if (_prevClockTime >= 0f && t + 0.2f < _prevClockTime)
            _nextIndex = 0;
        _prevClockTime = t;

        while (_nextIndex < _events.Count && t >= _events[_nextIndex].timeSeconds)
        {
            Fire(_events[_nextIndex]);
            _nextIndex++;
        }
    }

    private void Fire(ScheduledEvent e)
    {
        switch (e.action)
        {
            case ScheduledAction.SpawnObstacle:
                if (_obstacleSpawner != null)
                {
                    Vector3 p = _obstacleSpawner.GetSpawnWorldPosition(e.viewportX01);
                    _obstacleSpawner.SpawnObstacle(e.obstacleType, p);
                }
                break;

            case ScheduledAction.SpawnCollectible:
                if (_collectibleSpawner != null)
                {
                    Vector3 p = _collectibleSpawner.GetSpawnWorldPosition(e.viewportX01);
                    _collectibleSpawner.SpawnCollectible(e.collectibleKind, p);
                }
                break;

            case ScheduledAction.Lightning:
                SpawnLightning(e.viewportX01);
                break;

            case ScheduledAction.Fireball:
                SpawnFireball(e);
                break;

            case ScheduledAction.GravityFlip:
                if (_gravityFlip == null)
                    _gravityFlip = GravityFlipEffect.Instance;
                if (_gravityFlip != null)
                {
                    if (e.gravityFlipOverrideDuration && e.gravityFlipDurationSeconds > 0f)
                        _gravityFlip.Trigger(e.gravityFlipDurationSeconds);
                    else
                        _gravityFlip.Trigger();
                }
                break;

            case ScheduledAction.CustomEvent:
                e.onCustomEvent?.Invoke();
                break;
        }
    }

    private void SpawnLightning(float viewportX01)
    {
        if (_lightningPool == null)
        {
            Debug.LogWarning("LevelGameplaySchedule: Lightning action but Lightning Pool is not assigned.", this);
            return;
        }

        Quaternion rot = _lightningPool.PrefabSpawnRotation;
        _lightningPool.Get(Vector3.zero, rot, go =>
        {
            LightningStrike ls = go.GetComponent<LightningStrike>();
            if (ls != null)
                ls.PrepareScheduledSpawn(viewportX01);
        });
    }

    private void SpawnFireball(ScheduledEvent e)
    {
        if (_fireballPool == null)
        {
            Debug.LogWarning("LevelGameplaySchedule: Fireball action but Fireball Pool is not assigned.", this);
            return;
        }

        Quaternion rot = _fireballPool.PrefabSpawnRotation;
        _fireballPool.Get(Vector3.zero, rot, go =>
        {
            FireballProjectile fb = go.GetComponent<FireballProjectile>();
            if (fb != null)
            {
                float? y = e.fireballUseViewportY ? e.fireballViewportY01 : (float?)null;
                bool? left = e.fireballOverrideSpawnSide ? e.fireballSpawnOnLeft : (bool?)null;
                fb.PrepareScheduledSpawn(y, left);
            }
        });
    }
}
