using UnityEngine;

/// <summary>
/// Moves this object downward (or along <see cref="_direction"/>) every physics step.
/// Put on pooled obstacle prefabs so they scroll without being children of <see cref="WorldScroller"/>.
/// Match <see cref="_speed"/> to your <see cref="WorldScroller"/> speed for consistent pacing.
/// </summary>
public class ScrollingMovement : MonoBehaviour
{
    [SerializeField] private float _speed = 5f;
    [SerializeField] private Vector3 _direction = Vector3.down;

    [Tooltip("If a ObstacleScrollSpeedController exists in the scene, use level scroll speed (with multiplier below). Off = use Speed only (fixed custom speed for this prefab).")]
    [SerializeField] private bool _useGlobalScrollSpeed = true;

    [Tooltip("Applied when Use Global Scroll Speed is on: level speed × this (e.g. 0.7 slower, 1.5 faster).")]
    [SerializeField] private float _globalSpeedMultiplier = 1f;

    private void FixedUpdate()
    {
        float speed;
        if (_useGlobalScrollSpeed && ObstacleScrollSpeedController.Instance != null)
        {
            float m = _globalSpeedMultiplier <= 0f ? 1f : _globalSpeedMultiplier;
            speed = ObstacleScrollSpeedController.Instance.CurrentSpeed * m;
        }
        else
            speed = _speed;

        Vector3 dir = _direction.sqrMagnitude < 0.0001f ? Vector3.down : _direction.normalized;
        Vector3 delta = dir * (speed * Time.fixedDeltaTime);

        Rigidbody2D rb = GetComponent<Rigidbody2D>();
        if (rb != null)
            rb.MovePosition(rb.position + new Vector2(delta.x, delta.y));
        else
            transform.position += delta;
    }
}
