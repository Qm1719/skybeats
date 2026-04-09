using UnityEngine;

/// <summary>
/// When the obstacle has moved fully below the bottom of <see cref="Camera.main"/>, returns it to its pool.
/// Uses sprite/collider bounds when available so "fully off" matches the PDF-style requirement.
/// </summary>
[RequireComponent(typeof(PooledObject))]
public class DespawnOffScreenBottom : MonoBehaviour
{
    [SerializeField] private float _viewportMargin = 0.02f;

    private void Update()
    {
        Camera cam = Camera.main;
        if (cam == null)
            return;

        float topEdgeViewportY = GetTopEdgeViewportY(cam);
        if (topEdgeViewportY < -_viewportMargin)
            GetComponent<PooledObject>().ReturnToPool();
    }

    private float GetTopEdgeViewportY(Camera cam)
    {
        Renderer renderer = GetComponent<Renderer>();
        if (renderer != null)
        {
            if (renderer is SpriteRenderer sr &&
                (sr.sprite == null || sr.bounds.extents.sqrMagnitude < 1e-12f))
            {
                return cam.WorldToViewportPoint(transform.position).y;
            }

            float wy = renderer.bounds.max.y;
            Vector3 p = new Vector3(renderer.bounds.center.x, wy, transform.position.z);
            return cam.WorldToViewportPoint(p).y;
        }

        Collider2D col = GetComponent<Collider2D>();
        if (col != null)
        {
            float wy = col.bounds.max.y;
            Vector3 p = new Vector3(col.bounds.center.x, wy, transform.position.z);
            return cam.WorldToViewportPoint(p).y;
        }

        return cam.WorldToViewportPoint(transform.position).y;
    }
}
