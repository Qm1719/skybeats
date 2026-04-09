using UnityEngine;

/// <summary>
/// Continuously moves obstacle objects downward to create a scrolling world effect.
/// Add this component to a parent GameObject that contains your obstacle children.
/// </summary>
public class WorldScroller : MonoBehaviour
{
    [Header("Movement")]
    [Tooltip("Units per second.")]
    [SerializeField] private float _speed = 5f;

    [Tooltip("World direction to move obstacles (typically Vector3.down). Normalized automatically.")]
    [SerializeField] private Vector3 _direction = Vector3.down;

    [Header("Targets")]
    [Tooltip("If true, moves every child Transform under this object (recursively).")]
    [SerializeField] private bool _includeChildren = true;

    [Tooltip("If a ObstacleScrollSpeedController exists in the scene, use its CurrentSpeed instead of Speed.")]
    [SerializeField] private bool _useGlobalScrollSpeed = true;

    // Cache transforms for performance.
    private Transform[] _targets = new Transform[0];

    private void Awake()
    {
        RefreshTargets();
    }

    /// <summary>
    /// Call this if you spawn obstacles at runtime and want them to be included.
    /// </summary>
    public void RefreshTargets()
    {
        if (!_includeChildren)
        {
            _targets = new Transform[0];
            return;
        }

        Transform[] all = GetComponentsInChildren<Transform>(true);
        // Exclude this object itself.
        _targets = new Transform[all.Length - 1];
        int idx = 0;
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i] == transform)
                continue;
            _targets[idx++] = all[i];
        }
    }

    private void FixedUpdate()
    {
        if (_targets == null || _targets.Length == 0)
            return;

        float speed = _speed;
        if (_useGlobalScrollSpeed && ObstacleScrollSpeedController.Instance != null)
            speed = ObstacleScrollSpeedController.Instance.CurrentSpeed;

        Vector3 dir = _direction.sqrMagnitude < 0.0001f ? Vector3.down : _direction.normalized;
        Vector3 delta = dir * (speed * Time.fixedDeltaTime);

        for (int i = 0; i < _targets.Length; i++)
        {
            Transform t = _targets[i];
            if (!t) continue;

            // If the obstacle has Rigidbody2D, move it via physics to avoid jitter.
            Rigidbody2D rb2d = t.GetComponent<Rigidbody2D>();
            if (rb2d != null)
            {
                Vector2 newPos = rb2d.position + new Vector2(delta.x, delta.y);
                rb2d.MovePosition(newPos);
            }
            else
            {
                t.position += delta;
            }
        }
    }
}

