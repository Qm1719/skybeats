using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

/// <summary>
/// Obstacle variants for <see cref="ObstacleSpawner.SpawnObstacle"/>. Add values as you add pools.
/// </summary>
public enum ObstacleType
{
    Default = 0,
}

/// <summary>
/// Spawns pooled obstacles at explicit world positions (e.g. from <see cref="LevelTimeline"/>).
/// Map each <see cref="ObstacleType"/> to a <see cref="GameObjectPool"/> in the inspector.
/// </summary>
public class ObstacleSpawner : MonoBehaviour
{
    [Serializable]
    public class ObstacleTypePoolEntry
    {
        public ObstacleType type;
        public GameObjectPool pool;
    }

    [FormerlySerializedAs("_pool")]
    [Tooltip("Used when no matching row exists in Type Pools (typically ObstacleType.Default).")]
    [SerializeField] private GameObjectPool _defaultPool;

    [Tooltip("Per-type pools. Matched before Default Pool. Add several rows with the same ObstacleType to pick a random prefab per spawn.")]
    [SerializeField] private List<ObstacleTypePoolEntry> _typePools = new List<ObstacleTypePoolEntry>();

    [Header("Viewport → world (charted spawn band)")]
    [Tooltip("Horizontal inset from left/right edges (0 = full width).")]
    [SerializeField] [Range(0f, 0.49f)] private float _horizontalViewportPadding = 0.05f;

    [Tooltip("Distance down from the top edge so spawns appear just inside the screen.")]
    [SerializeField] [Range(0f, 0.5f)] private float _topViewportInset = 0.02f;

    [Tooltip("Used with Camera.main for depth when converting viewport → world. Defaults to this object's position.")]
    [SerializeField] private Transform _depthReference;

    /// <summary>
    /// Spawns an instance from the pool registered for <paramref name="type"/> at <paramref name="position"/>.
    /// </summary>
    public void SpawnObstacle(ObstacleType type, Vector3 position)
    {
        GameObjectPool pool = ResolvePoolWithDifficulty(type);
        if (pool == null)
        {
            Debug.LogWarning($"ObstacleSpawner: no pool assigned for {type}.", this);
            return;
        }

        pool.Get(position, pool.PrefabSpawnRotation);
    }

    /// <summary>
    /// Spawns an obstacle at the top spawn band using a random viewport X.
    /// </summary>
    public void SpawnRandomObstacle(ObstacleType type)
    {
        float minX = _horizontalViewportPadding;
        float maxX = 1f - _horizontalViewportPadding;
        float vx = UnityEngine.Random.Range(minX, maxX);
        Vector3 p = GetSpawnWorldPosition(vx);
        SpawnObstacle(type, p);
    }

    /// <summary>
    /// World position at the top spawn band for a viewport X in 0–1 (clamped with horizontal padding).
    /// </summary>
    public Vector3 GetSpawnWorldPosition(float viewportX01)
    {
        Camera cam = Camera.main;
        Transform depthRef = _depthReference != null ? _depthReference : transform;
        if (cam == null)
            return depthRef.position;

        float z = cam.WorldToScreenPoint(depthRef.position).z;
        float minX = _horizontalViewportPadding;
        float maxX = 1f - _horizontalViewportPadding;
        float vx = Mathf.Clamp(viewportX01, minX, maxX);
        float vy = 1f - _topViewportInset;

        Vector3 world = cam.ViewportToWorldPoint(new Vector3(vx, vy, z));
        world.z = depthRef.position.z;
        return world;
    }

    private GameObjectPool ResolvePoolWithDifficulty(ObstacleType type)
    {
        // Special case: some projects use ObstacleSpawner pools to spawn collectibles (coins/hp/shield).
        // If this spawner has any pools with names containing "coin" and any containing "hp"/"shield",
        // use the same difficulty rule as collectibles: powerup chance vs coins.
        if (type == ObstacleType.Default && TryResolveDifficultyCollectiblePool(out GameObjectPool diffPool))
            return diffPool;

        return ResolvePool(type);
    }

    private bool TryResolveDifficultyCollectiblePool(out GameObjectPool pool)
    {
        pool = null;

        var coins = new List<GameObjectPool>();
        var powerups = new List<GameObjectPool>();

        void Consider(GameObjectPool p)
        {
            if (p == null) return;
            string n = p.name;
            if (n.IndexOf("coin", StringComparison.OrdinalIgnoreCase) >= 0)
                coins.Add(p);
            else if (n.IndexOf("shield", StringComparison.OrdinalIgnoreCase) >= 0 || n.IndexOf("hp", StringComparison.OrdinalIgnoreCase) >= 0)
                powerups.Add(p);
        }

        Consider(_defaultPool);
        for (int i = 0; i < _typePools.Count; i++)
            Consider(_typePools[i].pool);

        if (coins.Count == 0 || powerups.Count == 0)
            return false;

        bool wantPowerup = UnityEngine.Random.value < GameSettings.PowerupChance01;
        if (!wantPowerup)
        {
            pool = coins[UnityEngine.Random.Range(0, coins.Count)];
            return true;
        }

        pool = powerups[UnityEngine.Random.Range(0, powerups.Count)];
        return true;
    }

    private GameObjectPool ResolvePool(ObstacleType type)
    {
        int matches = 0;
        for (int i = 0; i < _typePools.Count; i++)
        {
            ObstacleTypePoolEntry e = _typePools[i];
            if (e.pool != null && e.type == type)
                matches++;
        }

        if (matches > 0)
        {
            int pick = UnityEngine.Random.Range(0, matches);
            int seen = 0;
            for (int i = 0; i < _typePools.Count; i++)
            {
                ObstacleTypePoolEntry e = _typePools[i];
                if (e.pool == null || e.type != type)
                    continue;
                if (seen == pick)
                    return e.pool;
                seen++;
            }
        }

        if (type == ObstacleType.Default && _defaultPool != null)
            return _defaultPool;

        return null;
    }
}
