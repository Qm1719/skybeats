using UnityEngine;

/// <summary>
/// Simple looping background that scrolls downward with the level.
/// Assign a Sprite on the SpriteRenderer; the script will create a 2nd copy and loop them.
/// </summary>
[DisallowMultipleComponent]
[DefaultExecutionOrder(-320)]
public class ScrollingBackground : MonoBehaviour
{
    /// <summary>Last world-space delta applied to the background copies this frame.</summary>
    public Vector3 LastDeltaWorld { get; private set; }

    /// <summary>Height in world units of one background copy (used for wrapping).</summary>
    public float LoopHeightWorld => _a != null ? _a.bounds.size.y : 0f;

    /// <summary>Primary renderer for bounds/size queries.</summary>
    public SpriteRenderer PrimaryRenderer => _a;

    /// <summary>Secondary renderer (the 2nd stacked copy), available at runtime.</summary>
    public SpriteRenderer SecondaryRenderer => _b;

    [Header("Scroll")]
    [Tooltip("Uses ObstacleScrollSpeedController.CurrentSpeed when enabled.")]
    [SerializeField] private bool _useGlobalScrollSpeed = true;

    [Tooltip("Fallback speed (units/sec) when not using global scroll speed.")]
    [SerializeField] private float _speed = 2f;

    [Tooltip("Multiplier applied to the chosen scroll speed.")]
    [SerializeField] private float _speedMultiplier = 0.35f;

    [Header("Sizing / looping")]
    [Tooltip("If true, sizes each SpriteRenderer to cover the camera view height.")]
    [SerializeField] private bool _autoSizeToCamera = true;

    [Tooltip("Extra vertical overlap to hide seams.")]
    [SerializeField] private float _overlapWorld = 0.1f;

    [Header("Rendering")]
    [SerializeField] private int _sortingOrder = -1000;

    private SpriteRenderer _a;
    private SpriteRenderer _b;
    private Transform _aT;
    private Transform _bT;
    private Camera _cam;
    private float _tileHeightWorld;
    private bool _built;

    private void Awake()
    {
        _cam = Camera.main;
        BuildIfNeeded();
    }

    private void OnEnable()
    {
        BuildIfNeeded();
        RefreshLayout();
    }

    /// <summary>
    /// Forces a re-sync/re-anchor of the two background copies to the camera.
    /// Useful when freezing the level and you want the background aligned cleanly.
    /// </summary>
    public void RefreshLayoutNow()
    {
        BuildIfNeeded();
        RefreshLayout();
    }

    private void Start()
    {
        // Sprite assignment often happens via inspector serialization; refresh once on Start.
        RefreshLayout();
    }

    private void LateUpdate()
    {
        // Reset so dependents never reuse a stale delta.
        LastDeltaWorld = Vector3.zero;

        if (!_built || _a == null || _b == null)
            return;

        if (GamePauseState.IsPaused)
            return;

        float speed = _speed;
        if (_useGlobalScrollSpeed && ObstacleScrollSpeedController.Instance != null)
            speed = ObstacleScrollSpeedController.Instance.CurrentSpeed;

        float dy = (speed * _speedMultiplier) * Time.deltaTime;
        if (Mathf.Abs(dy) < 0.00001f)
            return;

        Vector3 delta = new Vector3(0f, -dy, 0f);
        LastDeltaWorld = delta;
        _aT.position += delta;
        _bT.position += delta;

        LoopIfNeeded();
    }

    private void BuildIfNeeded()
    {
        if (_built)
            return;

        // Source renderer is whatever is already on this object (so scene assignment still works),
        // but we render/move using two child objects to avoid double-applying parent motion.
        SpriteRenderer src = GetComponent<SpriteRenderer>();
        if (src == null)
            src = gameObject.AddComponent<SpriteRenderer>();

        // Create / reuse child A.
        Transform aChild = transform.Find("BG_A");
        if (aChild == null)
        {
            var go = new GameObject("BG_A");
            aChild = go.transform;
            aChild.SetParent(transform, false);
        }
        _aT = aChild;
        _a = aChild.GetComponent<SpriteRenderer>();
        if (_a == null)
            _a = aChild.gameObject.AddComponent<SpriteRenderer>();

        // Create / reuse child B.
        Transform bChild = transform.Find("BG_B");
        if (bChild == null)
        {
            var go = new GameObject("BG_B");
            bChild = go.transform;
            bChild.SetParent(transform, false);
        }
        _bT = bChild;
        _b = bChild.GetComponent<SpriteRenderer>();
        if (_b == null)
            _b = bChild.gameObject.AddComponent<SpriteRenderer>();

        // Copy settings + sprite from source into A (and then A -> B).
        CopyRendererSettings(src, _a);
        _a.sortingOrder = _sortingOrder;
        _b.sortingOrder = _sortingOrder;
        SyncBFromA();

        // Disable the source renderer so we don't render a 3rd copy.
        src.enabled = false;

        _built = true;
    }

    private void RefreshLayout()
    {
        SyncBFromA();

        if (_cam == null)
            _cam = Camera.main;

        if (_a == null || _a.sprite == null)
            return;

        if (_autoSizeToCamera && _cam != null && _cam.orthographic)
        {
            float viewHeight = _cam.orthographicSize * 2f;
            float viewWidth = viewHeight * _cam.aspect;

            // If the SpriteRenderer is Tiled, fill by setting its size (best for 16x16 tiles).
            // Otherwise, scale the transform to cover the view.
            if (_a.drawMode == SpriteDrawMode.Tiled)
            {
                // Use child-local sizing (keep parent at 1 so motion/wrap stays stable).
                // Do NOT add _overlapWorld to height here: overlap is only for stacking the two
                // copies in PlaceAbove. Baking overlap into size stretches the texture vertically,
                // so bounds.height/tilesY no longer matches the authored tile grid (visible as a
                // constant multi-tile offset between BG_A and BG_B / decorations).
                transform.localScale = Vector3.one;
                _a.size = new Vector2(viewWidth, viewHeight);
                _b.size = _a.size;
            }
            else
            {
                float spriteWorldWidth = _a.sprite.bounds.size.x;
                float spriteWorldHeight = _a.sprite.bounds.size.y;
                if (spriteWorldWidth > 0.0001f && spriteWorldHeight > 0.0001f)
                {
                    float sx = viewWidth / spriteWorldWidth;
                    float sy = viewHeight / spriteWorldHeight;
                    float s = Mathf.Max(sx, sy);
                    transform.localScale = new Vector3(s, s, 1f);
                }
            }
        }

        // Place A and B using actual rendered bounds so sprite pivots don't cause seams.
        if (_cam != null && _cam.orthographic)
        {
            float camBottomY = _cam.transform.position.y - _cam.orthographicSize;

            // Anchor A so its bottom edge matches the camera bottom (quad height == view height).
            Vector3 aPos = _aT.position;
            aPos.y += camBottomY - _a.bounds.min.y;
            _aT.position = aPos;

            PlaceAbove(_a, _b);
        }
        else
        {
            // Fallback: stack by measured height.
            _tileHeightWorld = Mathf.Max(0.0001f, _a.bounds.size.y);
            Vector3 p = transform.position;
            _aT.position = p;
            _bT.position = p + new Vector3(0f, _tileHeightWorld - _overlapWorld, 0f);
        }

        _tileHeightWorld = Mathf.Max(0.0001f, _a.bounds.size.y);
    }

    private void LoopIfNeeded()
    {
        if (_cam == null)
            _cam = Camera.main;

        if (_cam != null && _cam.orthographic)
        {
            float camBottomY = _cam.transform.position.y - _cam.orthographicSize;
            // Safety loop: if scroll speed is very high, we may need to wrap more than once in a frame.
            for (int i = 0; i < 3; i++)
            {
                // Determine which copy is currently above by comparing top edges.
                SpriteRenderer top = _a.bounds.max.y >= _b.bounds.max.y ? _a : _b;
                SpriteRenderer bottom = top == _a ? _b : _a;

                // When the bottom copy is fully below the camera, move it above the top copy.
                if (bottom.bounds.max.y < camBottomY - _overlapWorld)
                {
                    PlaceAbove(top, bottom);
                    continue;
                }

                break;
            }
        }
        else
        {
            // Fallback: loop based on relative ordering.
            SpriteRenderer top = _a.transform.position.y >= _b.transform.position.y ? _a : _b;
            SpriteRenderer bottom = top == _a ? _b : _a;
            if (bottom.transform.position.y < top.transform.position.y - (_tileHeightWorld + 0.5f))
                bottom.transform.position = top.transform.position + new Vector3(0f, _tileHeightWorld - _overlapWorld, 0f);
        }
    }

    private void PlaceAbove(SpriteRenderer lower, SpriteRenderer toMove)
    {
        // Move 'toMove' so its bottom edge lines up with 'lower' top edge (minus overlap).
        Vector3 p = toMove.transform.position;
        p.x = lower.transform.position.x;
        toMove.transform.position = p;

        float targetMinY = lower.bounds.max.y - _overlapWorld;
        Vector3 pos = toMove.transform.position;
        pos.y += targetMinY - toMove.bounds.min.y;
        toMove.transform.position = pos;
    }

    private void SyncBFromA()
    {
        if (_a == null || _b == null)
            return;

        _b.sprite = _a.sprite;
        _b.color = _a.color;
        _b.flipX = _a.flipX;
        _b.flipY = _a.flipY;
        _b.drawMode = _a.drawMode;
        _b.size = _a.size;
        _b.sharedMaterial = _a.sharedMaterial;
    }

    private static void CopyRendererSettings(SpriteRenderer src, SpriteRenderer dst)
    {
        if (src == null || dst == null)
            return;

        dst.sprite = src.sprite;
        dst.color = src.color;
        dst.flipX = src.flipX;
        dst.flipY = src.flipY;
        dst.drawMode = src.drawMode;
        dst.size = src.size;
        dst.sharedMaterial = src.sharedMaterial;
        dst.sortingLayerID = src.sortingLayerID;
        dst.sortingLayerName = src.sortingLayerName;
        dst.maskInteraction = src.maskInteraction;
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        if (!Application.isPlaying)
        {
            if (_a == null) _a = GetComponent<SpriteRenderer>();
            if (_a != null) _a.sortingOrder = _sortingOrder;
            if (_b != null) _b.sortingOrder = _sortingOrder;
        }
    }
#endif
}

