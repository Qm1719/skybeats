using UnityEngine;

/// <summary>
/// Decorative war ship: moves ping-pong from tile A to tile B (top-left origin), and swaps facing sprite by direction.
/// Does NOT scroll itself; pair with <see cref="BgScrollWrapWithBackground"/> to move with the looping map.
/// </summary>
[DisallowMultipleComponent]
public class BgWarShipTileMover : MonoBehaviour
{
    [SerializeField] private BackgroundMapSpace _map;
    [SerializeField] private LevelClock _clock;
    [SerializeField] private Transform _moving;
    [SerializeField] private SpriteRenderer _renderer;

    [Header("Facing sprites (0/1/2/3 = left/up/down/right)")]
    [SerializeField] private Sprite _faceLeft;  // 0
    [SerializeField] private Sprite _faceUp;    // 1
    [SerializeField] private Sprite _faceDown;  // 2
    [SerializeField] private Sprite _faceRight; // 3

    [Header("Tile coordinates (TOP-LEFT origin)")]
    [SerializeField] private Vector2Int _fromTile = new Vector2Int(1, 5);
    [SerializeField] private Vector2Int _toTile = new Vector2Int(1, 1);

    [Tooltip("Anchor the ship by this corner of its rendered bounds onto the tile corner.")]
    [SerializeField] private BgMapAnchor.AnchorCorner _anchorCorner = BgMapAnchor.AnchorCorner.BottomRight;

    [Header("Motion")]
    [Tooltip("Seconds to travel from From->To (and same back).")]
    [SerializeField] private float _secondsOneWay = 3f;

    // [SerializeField] private bool _randomizeStart = true;

    [Tooltip("Optional deterministic phase offset (0..1). Used when Randomize Start is false so Seg0/Seg1 match.")]
    [Range(0f, 1f)]
    [SerializeField] private float _startPhase01;

    [Header("Runtime")]
    [Tooltip("When playing, which background segment to attach to (0 = primary, 1 = secondary).")]
    [SerializeField] private int _segmentIndex = 0;

    [Tooltip("If true, automatically chooses the closest background segment each frame.")]
    [SerializeField] private bool _autoSegment = true;

    private float _phaseOffset01;
    private Vector3 _endLocalOffset;
    private Vector3 _prevLocalPos;
    private Vector2 _prevTileSize;
    private float _fallbackClockTime;

    // ── Debug ──────────────────────────────────────────────────────────────
    // [Header("Debug")]
    // [Tooltip("Enable verbose console logging.")]
    // [SerializeField] private bool _debugLog = true;

    // [Tooltip("How often (seconds) to print the per-frame summary. 0 = every frame.")]
    // [SerializeField] private float _debugLogInterval = 0.5f;

    // private float _debugNextLogTime = 0f;
    // private int   _lastSegmentIndex = -1;
    // ──────────────────────────────────────────────────────────────────────

    private void Awake()
    {
        if (_map == null)
            _map = FindAnyObjectByType<BackgroundMapSpace>();

        if (_clock == null)
            _clock = FindAnyObjectByType<LevelClock>();

        if (_moving == null)
            _moving = transform.Find("Visual") ?? transform;

        if (_renderer == null)
            _renderer = GetComponentInChildren<SpriteRenderer>();

        // if (_randomizeStart)
        //     _phaseOffset01 = Random.value;
        else
            _phaseOffset01 = _startPhase01;

        // if (_debugLog)
        // {
        //     Debug.Log($"[WarShip:{name}] Awake ─────────────────────────────────\n" +
        //               $"  _map      = {(_map      != null ? _map.name      : "NULL  ← assign BackgroundMapSpace!")}\n" +
        //               $"  _clock    = {(_clock    != null ? _clock.name    : "NULL  (fallback clock will be used)")}\n" +
        //               $"  _moving   = {(_moving   != null ? _moving.name   : "NULL  ← movement won't work!")}\n" +
        //               $"  _moving == transform? {_moving == transform}  ← if true, no Visual child found — anchoring may drift!\n" +
        //               $"  _renderer = {(_renderer != null ? _renderer.name : "NULL  ← sprite won't show!")}\n" +
        //               $"  phaseOffset01 = {_phaseOffset01:F4}  (randomize={_randomizeStart})");
        // }
    }

    private void Start()
    {
        RecomputeEndOffset();
        AnchorAtFromAbsolute();
        _prevLocalPos = _moving.localPosition;
        SetInitialFacingFromPath();

        // if (_debugLog)
        // {
        //     Debug.Log($"[WarShip:{name}] Start ─────────────────────────────────\n" +
        //               $"  fromTile={_fromTile}  toTile={_toTile}\n" +
        //               $"  _endLocalOffset = {_endLocalOffset}  (length={_endLocalOffset.magnitude:F3})\n" +
        //               $"  anchorCorner = {_anchorCorner}\n" +
        //               $"  transform.position after anchor = {transform.position}\n" +
        //               $"  _moving.localPosition = {_moving.localPosition}\n" +
        //               $"  parent = {(transform.parent != null ? transform.parent.name : "none")}\n" +
        //               $"  parent.localScale = {(transform.parent != null ? transform.parent.lossyScale.ToString() : "n/a")}");
        // }
    }

    private void Update()
    {
        if (_secondsOneWay <= 0.0001f || _moving == null)
            return;

        // float tClock = GetClockSeconds();
        float tClock = (_clock != null) ? _clock.CurrentTime : Time.time;
        float phase = (tClock / _secondsOneWay) + _phaseOffset01;
        float t = Mathf.PingPong(phase, 1f);

        Vector3 next = Vector3.LerpUnclamped(Vector3.zero, _endLocalOffset, t);
        Vector3 vel = next - _prevLocalPos;
        _moving.localPosition = next;
        _prevLocalPos = next;

        UpdateFacing(vel);

        // ── Per-frame debug summary (throttled) ──────────────────────────
        // if (_debugLog && Time.time >= _debugNextLogTime)
        // {
        //     _debugNextLogTime = Time.time + Mathf.Max(_debugLogInterval, Time.deltaTime);
        //     Debug.Log($"[WarShip:{name}] Update t={t:F3} | phase={phase:F3} | clock={tClock:F2}s\n" +
        //               $"  _moving.localPos = {_moving.localPosition}\n" +
        //               $"  vel = {vel}  (sqrMag={vel.sqrMagnitude:F6})\n" +
        //               $"  _endLocalOffset = {_endLocalOffset}\n" +
        //               $"  segmentIndex = {_segmentIndex}");
        // }
        // ─────────────────────────────────────────────────────────────────
    }
// private bool _lateUpdateRanOnce = false;
    // private void LateUpdate()
    // {
    //     if (_debugLog && !_lateUpdateRanOnce)
    // {
    //     _lateUpdateRanOnce = true;
    //     Debug.Log($"[WarShip:{name}] LATEUPDATE FIRST RUN\n" +
    //               $"  enabled={enabled}\n" +
    //               $"  gameObject.activeInHierarchy={gameObject.activeInHierarchy}\n" +
    //               $"  _map={(_map != null ? "ok" : "NULL")}\n" +
    //               $"  _renderer={(_renderer != null ? "ok" : "NULL")}\n" +
    //               $"  _renderer.sprite={(_renderer != null && _renderer.sprite != null ? _renderer.sprite.name : "NULL")}\n" +
    //               $"  parent={( transform.parent != null ? transform.parent.name : "none")}\n" +
    //               $"  parent.pos={( transform.parent != null ? transform.parent.position.ToString() : "none")}\n" +
    //               $"  transform.pos={transform.position}\n" +
    //               $"  transform.localPos={transform.localPosition}");
    // }
                  
    //     if (_map == null || _renderer == null || _renderer.sprite == null)
    //         return;

    //     if (_debugLog && Time.time >= _debugNextLogTime)
    //     {
    //         _debugNextLogTime = Time.time + Mathf.Max(_debugLogInterval, Time.deltaTime);
    //         Debug.Log($"[WarShip:{name}] LateUpdate parent check\n" +
    //                   $"  parent.position = {(transform.parent != null ? transform.parent.position.ToString() : "none")}\n" +
    //                   $"  transform.position BEFORE anchor = {transform.position}\n" +
    //                   $"  transform.localPosition = {transform.localPosition}");
    //     }

    //     AnchorAtFromAbsolute();

    //     int seg = _segmentIndex;
    //     if (Application.isPlaying && _autoSegment)
    //         seg = ChooseClosestSegmentIndex();

    //     // ── Log segment switches ─────────────────────────────────────────
    //     if (_debugLog && seg != _lastSegmentIndex)
    //     {
    //         Debug.LogWarning($"[WarShip:{name}] SEGMENT SWITCHED {_lastSegmentIndex} → {seg} " +
    //                          $"at transform.position={transform.position}  ← if this flickers, see fix #2");
    //         _lastSegmentIndex = seg;
    //     }
    //     // ─────────────────────────────────────────────────────────────────

    //     Vector2 ts = _map.TileSizeWorld;
    //     if ((ts - _prevTileSize).sqrMagnitude > 0.0000001f)
    //     {
    //         if (_debugLog)
    //             Debug.Log($"[WarShip:{name}] TileSize changed: {_prevTileSize} → {ts}  — recomputing end offset");

    //         _prevTileSize = ts;
    //         RecomputeEndOffset();
    //     }
    // }

    [ContextMenu("Recompute + anchor now")]
    public void RecomputeAndAnchor()
    {
        if (_moving != null)
            _moving.localPosition = Vector3.zero;
        RecomputeEndOffset();
        AnchorAtFromAbsolute();
        _prevLocalPos = Vector3.zero;
    }

    private void RecomputeEndOffset()
    {
        if (_map == null)
            return;

        int seg = _segmentIndex;
        if (Application.isPlaying && _autoSegment)
            seg = ChooseClosestSegmentIndex();

        Vector2 from = _map.TileBottomRightWorld(_fromTile, seg);
        Vector2 to   = _map.TileBottomRightWorld(_toTile,   seg);
        _endLocalOffset = new Vector3(to.x - from.x, to.y - from.y, 0f);

        // if (_debugLog)
        //     Debug.Log($"[WarShip:{name}] RecomputeEndOffset (seg={seg})\n" +
        //               $"  fromTile={_fromTile} → world {from}\n" +
        //               $"  toTile={_toTile}   → world {to}\n" +
        //               $"  _endLocalOffset = {_endLocalOffset}\n" +
        //               $"  NOTE: this is a WORLD delta — if parent has non-unit scale, localPos math will be wrong!");
    }

    // private float GetClockSeconds()
    // {
    //     if (_clock != null)
    //     {
    //         // if (_debugLog)
    //             // Debug.Log($"[WarShip:{name}] GetClockSeconds: _clock.CurrentTime = {_clock.CurrentTime}");
    //         return _clock.CurrentTime;
    //     }
    //     _fallbackClockTime += Time.deltaTime;
    //     Debug.Log($"[WarShip:{name}] GetClockSeconds: _fallbackClockTime = {_fallbackClockTime}");
    //     return _fallbackClockTime;
    // }

    private bool RendererBoundsAreValid()
    {
        if (_renderer == null || _renderer.sprite == null) return false;
        // Bounds are at world origin before the first render — extents will be near-zero or center at 0,0,0
        // but extents alone aren't enough; check that the transform position matches bounds center roughly.
        Bounds rb = _renderer.bounds;
        // If bounds center is at exactly world zero but transform isn't, sprite hasn't rendered yet.
        if (rb.center == Vector3.zero && transform.position != Vector3.zero)
            return false;
        return true;
    }
    private void AnchorAtFromAbsolute()
    {
        if (_map == null || _renderer == null || _renderer.sprite == null)
            return;
        if (!RendererBoundsAreValid())
        {
            // if (_debugLog)
            //     Debug.LogWarning($"[WarShip:{name}] AnchorAtFromAbsolute SKIPPED — bounds not ready yet (pre-render).");
            return;
        }
        Vector3 savedLocal = Vector3.zero;
        bool canRestoreLocal = _moving != null && _moving != transform;
        if (canRestoreLocal)
        {
            savedLocal = _moving.localPosition;
            _moving.localPosition = Vector3.zero;
        }

        int seg = _segmentIndex;
        if (Application.isPlaying && _autoSegment)
            seg = ChooseClosestSegmentIndex();

        Vector2 target  = Application.isPlaying ? _map.TileBottomRightWorld(_fromTile, seg) : _map.TileBottomRightWorld(_fromTile);
        Bounds  rb      = _renderer.bounds;

        Vector2 current;
        switch (_anchorCorner)
        {
            case BgMapAnchor.AnchorCorner.BottomRight: current = new Vector2(rb.max.x, rb.min.y); break;
            case BgMapAnchor.AnchorCorner.BottomLeft:  current = new Vector2(rb.min.x, rb.min.y); break;
            case BgMapAnchor.AnchorCorner.TopRight:    current = new Vector2(rb.max.x, rb.max.y); break;
            case BgMapAnchor.AnchorCorner.TopLeft:     current = new Vector2(rb.min.x, rb.max.y); break;
            default:                                    current = new Vector2(rb.max.x, rb.min.y); break;
        }

        Vector2 delta = target - current;
        transform.localPosition += new Vector3(delta.x, delta.y, 0f);

        // ── Debug anchor ─────────────────────────────────────────────────
        // if (_debugLog && Time.time >= _debugNextLogTime - _debugLogInterval + 0.01f)
        // {
        //     Debug.Log($"[WarShip:{name}] AnchorAtFromAbsolute (seg={seg})\n" +
        //               $"  canRestoreLocal={canRestoreLocal}  ← FALSE means _moving==transform (no Visual child!)\n" +
        //               $"  anchorCorner={_anchorCorner}  cornerWorld={current}\n" +
        //               $"  targetTileWorld={target}\n" +
        //               $"  delta applied = {delta}\n" +
        //               $"  transform.position after = {transform.position}\n" +
        //               $"  renderer.bounds = {rb}");
        // }
        // ─────────────────────────────────────────────────────────────────

        if (canRestoreLocal)
            _moving.localPosition = savedLocal;
    }

    private void SetInitialFacingFromPath()
    {
        if (_renderer == null)
            return;

        Vector2Int d  = _toTile - _fromTile;
        int        ax = Mathf.Abs(d.x);
        int        ay = Mathf.Abs(d.y);

        if (ax == 0 && ay == 0)
        {
            if (_faceRight != null) _renderer.sprite = _faceRight;
            // if (_debugLog) Debug.Log($"[WarShip:{name}] SetInitialFacing: from==to, defaulting to faceRight");
            return;
        }

        if (ax >= ay)
        {
            _renderer.sprite = d.x < 0 ? (_faceLeft ?? _renderer.sprite) : (_faceRight ?? _renderer.sprite);
            // if (_debugLog) Debug.Log($"[WarShip:{name}] SetInitialFacing: HORIZONTAL  d={d}  sprite={(d.x < 0 ? "faceLeft" : "faceRight")}");
        }
        else
        {
            // ⚠ Tile-space Y is top-left origin (Y increases downward), but UpdateFacing uses world Y (increases upward).
            // These two are intentionally opposite. Log makes this visible.
            _renderer.sprite = d.y < 0 ? (_faceUp ?? _renderer.sprite) : (_faceDown ?? _renderer.sprite);
            // if (_debugLog) Debug.Log($"[WarShip:{name}] SetInitialFacing: VERTICAL  d={d}  sprite={(d.y < 0 ? "faceUp (tile Y<0 = world up)" : "faceDown (tile Y>0 = world down)")}\n" +
            //                          $"  ⚠ If sprite looks wrong, your tile Y origin may be flipped vs world Y.");
        }
    }

    private int ChooseClosestSegmentIndex()
    {
        if (_map == null)
            return _segmentIndex;

        if (!_map.TryGetBoundsForSegment(0, out Bounds b0))
            return _segmentIndex;

        if (!_map.TryGetBoundsForSegment(1, out Bounds b1))
            return 0;

        float y  = transform.position.y;
        float d0 = Mathf.Abs(y - b0.center.y);
        float d1 = Mathf.Abs(y - b1.center.y);
        return d1 < d0 ? 1 : 0;
    }

    private void UpdateFacing(Vector3 localVelocity)
    {
        if (_renderer == null)
            return;

        if (localVelocity.sqrMagnitude < 0.0000001f)
            return;

        float ax = Mathf.Abs(localVelocity.x);
        float ay = Mathf.Abs(localVelocity.y);

        if (ax >= ay)
            _renderer.sprite = localVelocity.x < 0f ? (_faceLeft  != null ? _faceLeft  : _renderer.sprite)
                                                     : (_faceRight != null ? _faceRight : _renderer.sprite);
        else
            _renderer.sprite = localVelocity.y > 0f ? (_faceUp    != null ? _faceUp    : _renderer.sprite)
                                                     : (_faceDown  != null ? _faceDown  : _renderer.sprite);
    }
}