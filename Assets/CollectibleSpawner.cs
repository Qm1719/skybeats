using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Spawns pooled collectibles at world positions (viewport helpers like <see cref="ObstacleSpawner"/>).
/// Add one <see cref="GameObjectPool"/> per prefab variant; random pick uses all entries.
/// </summary>
public class CollectibleSpawner : MonoBehaviour
{
    [Serializable]
    public class CollectiblePoolEntry
    {
        [Tooltip("Which pickup this pool represents (used by LevelGameplaySchedule).")]
        public CollectibleKind kind = CollectibleKind.Coin;

        public GameObjectPool pool;
    }

    [SerializeField] private List<CollectiblePoolEntry> _pools = new List<CollectiblePoolEntry>();

    [Header("Viewport → world (spawn band)")]
    [SerializeField] [Range(0f, 0.49f)] private float _horizontalViewportPadding = 0.05f;

    [SerializeField] [Range(0f, 0.5f)] private float _topViewportInset = 0.02f;

    [SerializeField] private Transform _depthReference;

    public void SpawnCollectible(Vector3 worldPosition)
    {
        GameObjectPool pool = ResolveRandomPoolWithDifficulty();
        if (pool == null)
        {
            Debug.LogWarning("CollectibleSpawner: no pool assigned.", this);
            return;
        }

        pool.Get(worldPosition, pool.PrefabSpawnRotation);
    }

    /// <summary>Spawns from the first matching pool row for <paramref name="kind"/> (random if several rows share that kind).</summary>
    public void SpawnCollectible(CollectibleKind kind, Vector3 worldPosition)
    {
        kind = ApplyDifficultyToKind(kind);
        GameObjectPool pool = ResolvePoolForKind(kind);
        if (pool == null)
        {
            Debug.LogWarning($"CollectibleSpawner: no pool for kind {kind}.", this);
            return;
        }

        pool.Get(worldPosition, pool.PrefabSpawnRotation);
    }

    private CollectibleKind ApplyDifficultyToKind(CollectibleKind requested)
    {
        // Difficulty controls the overall powerup/coin mix for collectible spawns.
        // Any non-coin kind counts as a powerup.
        float chance = GameSettings.PowerupChance01;

        bool wantPowerup = UnityEngine.Random.value < chance;
        if (!wantPowerup)
            return CollectibleKind.Coin;

        // If caller requested a powerup kind, keep it; otherwise pick a random powerup kind.
        if (requested != CollectibleKind.Coin)
            return requested;

        return ResolveRandomPowerupKind();
    }

    public void SpawnRandomAtViewportX(float viewportX01)
    {
        Vector3 p = GetSpawnWorldPosition(viewportX01);
        SpawnCollectible(p);
    }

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

    private GameObjectPool ResolveRandomPool()
    {
        int n = 0;
        for (int i = 0; i < _pools.Count; i++)
        {
            if (_pools[i].pool != null)
                n++;
        }

        if (n == 0)
            return null;

        int pick = UnityEngine.Random.Range(0, n);
        int seen = 0;
        for (int i = 0; i < _pools.Count; i++)
        {
            if (_pools[i].pool == null)
                continue;
            if (seen == pick)
                return _pools[i].pool;
            seen++;
        }

        return null;
    }

    private GameObjectPool ResolveRandomPoolWithDifficulty()
    {
        // If we have both coins and powerups, difficulty chooses the mix.
        bool hasCoin = false;
        bool hasPowerup = false;
        for (int i = 0; i < _pools.Count; i++)
        {
            var e = _pools[i];
            if (e.pool == null) continue;
            if (e.kind == CollectibleKind.Coin) hasCoin = true;
            else hasPowerup = true;
        }

        if (!hasCoin || !hasPowerup)
            return ResolveRandomPool();

        bool wantPowerup = UnityEngine.Random.value < GameSettings.PowerupChance01;
        CollectibleKind kind = wantPowerup ? ResolveRandomPowerupKind() : CollectibleKind.Coin;
        GameObjectPool pool = ResolvePoolForKind(kind);
        return pool != null ? pool : ResolveRandomPool();
    }

    private CollectibleKind ResolveRandomPowerupKind()
    {
        // Any non-coin kind counts as a powerup.
        int matches = 0;
        for (int i = 0; i < _pools.Count; i++)
        {
            var e = _pools[i];
            if (e.pool == null) continue;
            if (e.kind != CollectibleKind.Coin) matches++;
        }

        if (matches == 0)
            return CollectibleKind.Coin;

        int pick = UnityEngine.Random.Range(0, matches);
        int seen = 0;
        for (int i = 0; i < _pools.Count; i++)
        {
            var e = _pools[i];
            if (e.pool == null) continue;
            if (e.kind == CollectibleKind.Coin) continue;
            if (seen == pick) return e.kind;
            seen++;
        }

        return CollectibleKind.Coin;
    }

    private GameObjectPool ResolvePoolForKind(CollectibleKind kind)
    {
        int matches = 0;
        for (int i = 0; i < _pools.Count; i++)
        {
            if (_pools[i].pool != null && _pools[i].kind == kind)
                matches++;
        }

        if (matches == 0)
            return null;

        int pick = UnityEngine.Random.Range(0, matches);
        int seen = 0;
        for (int i = 0; i < _pools.Count; i++)
        {
            if (_pools[i].pool == null || _pools[i].kind != kind)
                continue;
            if (seen == pick)
                return _pools[i].pool;
            seen++;
        }

        return null;
    }
}
