using UnityEngine;

/// <summary>
/// Converts tile coordinates (top-left origin) into world positions on the scrolling background.
/// Designed for decorative background actors that should align to a 30x60 tile map on a 480x960 texture.
/// </summary>
[DisallowMultipleComponent]
public class BackgroundMapSpace : MonoBehaviour
{
    [SerializeField] private ScrollingBackground _scrollingBackground;

    [Header("Map grid")]
    [Tooltip("Number of tiles horizontally in the background texture.")]
    [SerializeField] private int _tilesX = 30;

    [Tooltip("Number of tiles vertically in the background texture.")]
    [SerializeField] private int _tilesY = 60;

    public int TilesX => _tilesX;
    public int TilesY => _tilesY;

    private void Awake()
    {
        if (_scrollingBackground == null)
            _scrollingBackground = GetComponent<ScrollingBackground>();

        if (_scrollingBackground == null)
            _scrollingBackground = FindAnyObjectByType<ScrollingBackground>();
    }

    public bool TryGetPrimaryBounds(out Bounds b)
    {
        b = default;
        if (_scrollingBackground == null)
            return false;

        // In edit mode the scroller's runtime renderers may not exist yet, so fall back to the
        // SpriteRenderer on the same GameObject as the scroller (the authored background sprite).
        if (!Application.isPlaying)
        {
            SpriteRenderer authored = _scrollingBackground.GetComponent<SpriteRenderer>();
            if (authored != null && authored.sprite != null && authored.enabled)
            {
                b = authored.bounds;
                return b.size.sqrMagnitude > 0.00001f;
            }
        }

        if (_scrollingBackground.PrimaryRenderer == null)
            return false;

        b = _scrollingBackground.PrimaryRenderer.bounds;
        return b.size.sqrMagnitude > 0.00001f;
    }

    public bool TryGetBoundsForSegment(int segmentIndex, out Bounds b)
    {
        b = default;
        if (_scrollingBackground == null)
            return false;

        if (!Application.isPlaying)
            return TryGetPrimaryBounds(out b);

        SpriteRenderer r = segmentIndex == 0 ? _scrollingBackground.PrimaryRenderer : _scrollingBackground.SecondaryRenderer;
        if (r == null)
            return false;

        b = r.bounds;
        return b.size.sqrMagnitude > 0.00001f;
    }

    public Vector2 TileSizeWorld
    {
        get
        {
            if (_scrollingBackground == null)
                return Vector2.one * (1f / 6f);

            if (!Application.isPlaying)
            {
                SpriteRenderer authored = _scrollingBackground.GetComponent<SpriteRenderer>();
                if (authored != null && authored.sprite != null)
                    return TileSizeWorldFromRenderer(authored);
            }

            if (_scrollingBackground.PrimaryRenderer == null || _scrollingBackground.PrimaryRenderer.sprite == null)
                return Vector2.one * (1f / 6f);

            return TileSizeWorldFromRenderer(_scrollingBackground.PrimaryRenderer);
        }
    }

    public Vector2 TileSizeWorldForSegment(int segmentIndex)
    {
        SpriteRenderer r = GetSegmentRenderer(segmentIndex);
        if (r == null || r.sprite == null)
            return Vector2.one * (1f / 6f);

        return TileSizeWorldFromRenderer(r);
    }

    /// <summary>
    /// Returns the world point for the bottom-right corner of the given tile cell,
    /// using (0,0) as the TOP-LEFT tile.
    /// </summary>
    public Vector2 TileBottomRightWorld(Vector2Int tileXY)
    {
        if (_scrollingBackground == null)
            return Vector2.zero;

        if (!Application.isPlaying)
        {
            SpriteRenderer authored = _scrollingBackground.GetComponent<SpriteRenderer>();
            if (authored != null && authored.sprite != null)
                return TileBottomRightWorldForRenderer(authored, tileXY);
        }

        if (_scrollingBackground.PrimaryRenderer == null)
            return Vector2.zero;

        return TileBottomRightWorldForRenderer(_scrollingBackground.PrimaryRenderer, tileXY);
    }

    public Vector2 TileBottomRightWorld(Vector2Int tileXY, int segmentIndex)
    {
        SpriteRenderer r = GetSegmentRenderer(segmentIndex);
        if (r == null || r.sprite == null)
            return Vector2.zero;

        return TileBottomRightWorldForRenderer(r, tileXY);
    }

    private SpriteRenderer GetSegmentRenderer(int segmentIndex)
    {
        if (_scrollingBackground == null)
            return null;

        if (!Application.isPlaying)
            return _scrollingBackground.GetComponent<SpriteRenderer>();

        return segmentIndex == 0 ? _scrollingBackground.PrimaryRenderer : _scrollingBackground.SecondaryRenderer;
    }

    /// <summary>
    /// Uses <see cref="Sprite.bounds"/> (pivot space) + <see cref="Transform.TransformPoint"/> — not
    /// <see cref="Renderer.bounds"/> (world AABB), which can disagree with the authored tile grid
    /// after pivot/scale and cause large constant offsets between BG_A and BG_B.
    /// </summary>
    private Vector2 TileBottomRightWorldForRenderer(SpriteRenderer sr, Vector2Int tileXY)
    {
        Vector3 local = TileBottomRightLocal(sr.sprite, tileXY, _tilesX, _tilesY);
        if (sr.flipX) local.x = -local.x;
        if (sr.flipY) local.y = -local.y;
        Vector3 world = sr.transform.TransformPoint(local);
        return new Vector2(world.x, world.y);
    }

    private static Vector3 TileBottomRightLocal(Sprite sprite, Vector2Int tileXY, int tilesX, int tilesY)
    {
        Bounds sb = sprite.bounds;
        float tw = tilesX > 0 ? sb.size.x / tilesX : sb.size.x;
        float th = tilesY > 0 ? sb.size.y / tilesY : sb.size.y;
        Vector2 topLeft = new Vector2(sb.min.x, sb.max.y);
        Vector2 local = topLeft + new Vector2((tileXY.x + 1) * tw, -((tileXY.y + 1) * th));
        return new Vector3(local.x, local.y, 0f);
    }

    private Vector2 TileSizeWorldFromRenderer(SpriteRenderer r)
    {
        Sprite sprite = r.sprite;
        if (sprite == null)
            return Vector2.one * (1f / 6f);

        Bounds sb = sprite.bounds;
        float tw = _tilesX > 0 ? sb.size.x / _tilesX : sb.size.x;
        float th = _tilesY > 0 ? sb.size.y / _tilesY : sb.size.y;
        if (r.flipX) tw = -tw;
        if (r.flipY) th = -th;
        Vector3 wx = r.transform.TransformVector(new Vector3(tw, 0f, 0f));
        Vector3 wy = r.transform.TransformVector(new Vector3(0f, -th, 0f));
        return new Vector2(wx.magnitude, wy.magnitude);
    }
}

