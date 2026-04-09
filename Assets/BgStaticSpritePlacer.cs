using UnityEngine;

/// <summary>
/// For decorative background characters: assign a sprite and a tile coordinate, and it will place it on the scrolling map.
/// Tile coordinates use TOP-LEFT origin. Placement uses bottom-right of sprite bounds as anchor by default.
/// </summary>
[DisallowMultipleComponent]
public class BgStaticSpritePlacer : MonoBehaviour
{
    [SerializeField] private BackgroundMapSpace _map;
    [SerializeField] private SpriteRenderer _renderer;

    [Header("Sprite")]
    [SerializeField] private Sprite _sprite;

    [Header("Tile coordinate (TOP-LEFT origin)")]
    [SerializeField] private Vector2Int _tileXY = new Vector2Int(0, 0);

    [SerializeField] private BgMapAnchor.AnchorCorner _anchorCorner = BgMapAnchor.AnchorCorner.BottomRight;

    [Header("Runtime")]
    [Tooltip("If true, continuously re-anchors each LateUpdate so it never drifts from the scrolling/looping background.")]
    [SerializeField] private bool _followBackgroundContinuously = true;

    [Tooltip("When playing, which background segment to attach to (0 = primary, 1 = secondary).")]
    [SerializeField] private int _segmentIndex = 0;

    [Tooltip("If true, automatically chooses the closest background segment each frame.")]
    [SerializeField] private bool _autoSegment = true;

    private void Awake()
    {
        if (_map == null)
            _map = FindAnyObjectByType<BackgroundMapSpace>();

        if (_renderer == null)
            _renderer = GetComponentInChildren<SpriteRenderer>();
    }

    private void Start()
    {
        Apply();
    }

    private void LateUpdate()
    {
        if (!_followBackgroundContinuously)
            return;

        if (GamePauseState.IsPaused)
            return;

        ApplyAbsolute();
    }

    [ContextMenu("Apply placement now")]
    public void Apply()
    {
        ApplyAbsolute();
    }

    private void ApplyAbsolute()
    {
        if (_map == null || _renderer == null)
            return;

        if (_sprite != null)
            _renderer.sprite = _sprite;

        if (_renderer.sprite == null)
            return;

        // Compute world position directly from current background bounds (no drift).
        int seg = _segmentIndex;
        if (Application.isPlaying && _autoSegment)
            seg = ChooseClosestSegmentIndex();

        Vector2 target = Application.isPlaying ? _map.TileBottomRightWorld(_tileXY, seg) : _map.TileBottomRightWorld(_tileXY);
        Bounds rb = _renderer.bounds;

        Vector2 anchorPoint;
        switch (_anchorCorner)
        {
            case BgMapAnchor.AnchorCorner.BottomRight: anchorPoint = new Vector2(rb.max.x, rb.min.y); break;
            case BgMapAnchor.AnchorCorner.BottomLeft: anchorPoint = new Vector2(rb.min.x, rb.min.y); break;
            case BgMapAnchor.AnchorCorner.TopRight: anchorPoint = new Vector2(rb.max.x, rb.max.y); break;
            case BgMapAnchor.AnchorCorner.TopLeft: anchorPoint = new Vector2(rb.min.x, rb.max.y); break;
            default: anchorPoint = new Vector2(rb.max.x, rb.min.y); break;
        }

        Vector2 delta = target - anchorPoint;
        transform.position += new Vector3(delta.x, delta.y, 0f);
    }

    private int ChooseClosestSegmentIndex()
    {
        if (_map == null)
            return _segmentIndex;

        if (!_map.TryGetBoundsForSegment(0, out Bounds b0))
            return _segmentIndex;

        if (!_map.TryGetBoundsForSegment(1, out Bounds b1))
            return 0;

        float y = transform.position.y;
        float d0 = Mathf.Abs(y - b0.center.y);
        float d1 = Mathf.Abs(y - b1.center.y);
        return d1 < d0 ? 1 : 0;
    }
}

