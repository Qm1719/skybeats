using UnityEngine;

/// <summary>
/// Attach to prefab roots that are managed by <see cref="GameObjectPool"/>.
/// </summary>
public class PooledObject : MonoBehaviour
{
    private GameObjectPool _pool;

    public void Initialize(GameObjectPool pool)
    {
        _pool = pool;
    }

    public void ReturnToPool()
    {
        if (_pool != null)
            _pool.Return(gameObject);
        else
            gameObject.SetActive(false);
    }
}
