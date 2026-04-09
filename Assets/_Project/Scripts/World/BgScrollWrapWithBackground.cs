using UnityEngine;

/// <summary>
/// Scrolls this actor with the current <see cref="ScrollingBackground"/> delta and wraps it upward
/// when it leaves the camera view, so decorative actors can loop with the map.
/// </summary>
[DisallowMultipleComponent]
[DefaultExecutionOrder(-310)]
public class BgScrollWrapWithBackground : MonoBehaviour
{
    [SerializeField] private ScrollingBackground _background;
    [SerializeField] private Camera _camera;

    [Tooltip("Extra vertical overlap so actors don't pop when wrapping.")]
    [SerializeField] private float _wrapOverlapWorld = 0.1f;

    [Tooltip("Renderer used to test visibility/wrap threshold. If null, searches in children.")]
    [SerializeField] private SpriteRenderer _boundsRenderer;

    private Transform _bgRefTransform;
    private Vector3 _prevBgRefPos;
    private bool _hasPrev;

    private void Awake()
    {
        if (_background == null)
            _background = FindAnyObjectByType<ScrollingBackground>();

        if (_camera == null)
            _camera = Camera.main;

        if (_boundsRenderer == null)
            _boundsRenderer = GetComponentInChildren<SpriteRenderer>();

        CacheBgRefTransform();
    }

    private void LateUpdate()
    {
        if (GamePauseState.IsPaused)
            return;

        if (_background == null)
            return;

        // If camera reference was lost (scene reload / deleted camera), recover gracefully.
        if (_camera == null)
            _camera = Camera.main;

        if (_bgRefTransform == null)
            CacheBgRefTransform();

        // Sync by measuring actual background movement (robust to dynamic speed jumps and script order).
        if (_bgRefTransform != null)
        {
            Vector3 p = _bgRefTransform.position;
            if (_hasPrev)
            {
                Vector3 delta = p - _prevBgRefPos;
                if (delta.sqrMagnitude > 0.0000001f)
                    transform.position += delta;
            }

            _prevBgRefPos = p;
            _hasPrev = true;
        }

        WrapIfNeeded();
    }

    private void CacheBgRefTransform()
    {
        _bgRefTransform = null;
        _hasPrev = false;

        if (_background == null)
            return;

        // Prefer runtime renderer (BG_A) when playing, else use authored SpriteRenderer on Background.
        if (Application.isPlaying && _background.PrimaryRenderer != null)
        {
            _bgRefTransform = _background.PrimaryRenderer.transform;
            return;
        }

        SpriteRenderer authored = _background.GetComponent<SpriteRenderer>();
        if (authored != null)
            _bgRefTransform = authored.transform;
    }

    private void WrapIfNeeded()
    {
        if (_camera == null || !_camera.orthographic)
            return;

        if (_boundsRenderer == null)
            return;

        float loopH = _background.LoopHeightWorld;
        if (loopH <= 0.0001f)
            return;

        float camBottomY = _camera.transform.position.y - _camera.orthographicSize;
        if (_boundsRenderer.bounds.max.y < camBottomY - _wrapOverlapWorld)
            transform.position += new Vector3(0f, loopH, 0f);
    }
}

