using UnityEngine;

/// <summary>
/// Places an actor so a chosen corner of its sprite bounds aligns to a tile corner in <see cref="BackgroundMapSpace"/>.
/// </summary>
[DisallowMultipleComponent]
public class BgMapAnchor : MonoBehaviour
{
    public enum AnchorCorner
    {
        BottomRight = 0,
        BottomLeft = 1,
        TopRight = 2,
        TopLeft = 3,
    }

    [SerializeField] private BackgroundMapSpace _map;
    [SerializeField] private SpriteRenderer _targetRenderer;

    [Header("Tile coordinate (TOP-LEFT origin)")]
    [SerializeField] private Vector2Int _tileXY = new Vector2Int(0, 0);

    [SerializeField] private AnchorCorner _anchorCorner = AnchorCorner.BottomRight;

    private void Awake()
    {
        if (_map == null)
            _map = FindAnyObjectByType<BackgroundMapSpace>();

        if (_targetRenderer == null)
            _targetRenderer = GetComponentInChildren<SpriteRenderer>();
    }

    private void Start()
    {
        Apply();
    }

    [ContextMenu("Apply anchor now")]
    public void Apply()
    {
        if (_map == null || _targetRenderer == null || _targetRenderer.sprite == null)
            return;

        Vector2 tilePoint = _map.TileBottomRightWorld(_tileXY);
        Bounds rb = _targetRenderer.bounds;

        Vector2 current;
        switch (_anchorCorner)
        {
            case AnchorCorner.BottomRight: current = new Vector2(rb.max.x, rb.min.y); break;
            case AnchorCorner.BottomLeft: current = new Vector2(rb.min.x, rb.min.y); break;
            case AnchorCorner.TopRight: current = new Vector2(rb.max.x, rb.max.y); break;
            case AnchorCorner.TopLeft: current = new Vector2(rb.min.x, rb.max.y); break;
            default: current = new Vector2(rb.max.x, rb.min.y); break;
        }

        Vector2 delta = tilePoint - current;
        transform.position += new Vector3(delta.x, delta.y, 0f);
    }
}

