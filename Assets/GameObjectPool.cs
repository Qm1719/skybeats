using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Pool for one prefab type. Pre-warms inactive copies and reuses them.
/// Add one <see cref="GameObjectPool"/> per obstacle/collectible prefab variant.
/// </summary>
public class GameObjectPool : MonoBehaviour
{
    [SerializeField] private GameObject _prefab;
    [SerializeField] private int _initialSize = 16;
    [Tooltip("Inactive instances are parented here. Defaults to this transform.")]
    [SerializeField] private Transform _poolRoot;

    private Queue<GameObject> _available;

    /// <summary>World rotation of the prefab root — use when spawning so edits on the prefab apply.</summary>
    public Quaternion PrefabSpawnRotation => _prefab != null ? _prefab.transform.rotation : Quaternion.identity;

    private void Awake()
    {
        _available = new Queue<GameObject>();
        if (_poolRoot == null)
            _poolRoot = transform;

        // Scene-placed "template" objects stay visible unless hidden; project prefabs are not in a loaded scene.
        if (_prefab != null && _prefab.scene.IsValid() && _prefab.scene.isLoaded)
            _prefab.SetActive(false);
    }

    private void Start()
    {
        if (_prefab == null)
        {
            Debug.LogWarning("GameObjectPool: assign a Prefab on this component.", this);
            return;
        }

        int count = Mathf.Clamp(_initialSize, 0, 200);
        for (int i = 0; i < count; i++)
            CreateInactiveInstance();
    }

    private GameObject CreateInactiveInstance()
    {
        GameObject instance = Instantiate(_prefab, _poolRoot);
        instance.SetActive(false);
        EnsurePooledObject(instance);
        _available.Enqueue(instance);
        return instance;
    }

    private static void EnsurePooledObject(GameObject instance)
    {
        PooledObject po = instance.GetComponent<PooledObject>();
        if (po == null)
            po = instance.AddComponent<PooledObject>();
    }

    /// <summary>
    /// Activates an instance at the given pose. Call <see cref="PooledObject.ReturnToPool"/> or rely on despawn scripts.
    /// </summary>
    /// <param name="onBeforeActivate">Runs after pose is set while the instance is still inactive (e.g. schedule viewport for lightning/fireball).</param>
    public GameObject Get(Vector3 position, Quaternion rotation, Action<GameObject> onBeforeActivate = null)
    {
        GameObject instance;
        if (_available.Count > 0)
            instance = _available.Dequeue();
        else
        {
            instance = Instantiate(_prefab, _poolRoot);
            EnsurePooledObject(instance);
        }

        instance.GetComponent<PooledObject>().Initialize(this);
        instance.transform.SetPositionAndRotation(position, rotation);
        onBeforeActivate?.Invoke(instance);
        instance.SetActive(true);

        // Pooled Animator + SpriteRenderer: first sampled frame can leave sprite null and
        // collapsed bounds (instant despawn / invisible). Force bind + sample at t=0.
        Animator[] animators = instance.GetComponentsInChildren<Animator>(true);
        for (int i = 0; i < animators.Length; i++)
        {
            animators[i].Rebind();
            animators[i].Update(0f);
        }

        return instance;
    }

    public void Return(GameObject instance)
    {
        if (instance == null)
            return;

        Rigidbody2D rb = instance.GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.angularVelocity = 0f;
        }

        instance.SetActive(false);
        instance.transform.SetParent(_poolRoot);
        _available.Enqueue(instance);
    }
}
