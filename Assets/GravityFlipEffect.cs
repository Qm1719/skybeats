using UnityEngine;

/// <summary>
/// Gravity flip: a pink horizontal line sweeps from the top of the screen toward the player;
/// when it intersects the player's collider, the flip runs (inverted lift/hold, rotation) for a fixed time.
/// </summary>
public class GravityFlipEffect : MonoBehaviour
{
    public static GravityFlipEffect Instance { get; private set; }

    private enum Phase
    {
        Idle,
        Sweeping,
        Flipping,
    }

    [SerializeField] private float _durationSeconds = 1f;

    [SerializeField] private float _lineWidthWorld = 0.06f;

    [SerializeField] private Color _lineColor = new Color(1f, 0.4f, 0.85f, 0.95f);

    [Tooltip("Viewport→world depth passed to Camera.ViewportToWorldPoint (typical 2D: distance from camera to z=0 plane).")]
    [SerializeField] private float _viewportPointZ = 10f;

    [Header("Sweep (before flip)")]
    [Tooltip("World units per unscaled second — line moves along Y toward the player until it hits their collider.")]
    [SerializeField] private float _sweepSpeedWorld = 10f;

    [Tooltip("Viewport Y (0–1) where the sweep starts; 1 = top edge.")]
    [SerializeField] [Range(0f, 1f)] private float _sweepStartViewportY = 1f;

    [Header("Auto repeat")]
    [SerializeField] private bool _repeatOnInterval;

    [Tooltip("Unscaled seconds between automatic triggers while idle (count resets when Trigger runs).")]
    [SerializeField] private float _intervalSeconds = 30f;

    private Phase _phase = Phase.Idle;
    private float _flipTimeRemaining;
    private float _intervalElapsed;
    private float _sweepWorldY;
    private float _lockedLineWorldY;
    private float _flipDurationToApply = 1f;

    private LineRenderer _line;

    /// <summary>True only during the flip phase (after the line has touched the player).</summary>
    public bool IsActive => _phase == Phase.Flipping && _flipTimeRemaining > 0f;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        BuildLineRenderer();
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    private void Update()
    {
        if (LifeSystem.Instance != null && LifeSystem.Instance.IsGameOver)
        {
            StopEffect();
            return;
        }

        if (GamePauseState.IsPaused)
            return;

        switch (_phase)
        {
            case Phase.Sweeping:
                TickSweeping();
                break;
            case Phase.Flipping:
                TickFlipping();
                break;
        }

        if (_repeatOnInterval && _intervalSeconds > 0f && _phase == Phase.Idle)
        {
            _intervalElapsed += Time.unscaledDeltaTime;
            if (_intervalElapsed >= _intervalSeconds)
            {
                _intervalElapsed = 0f;
                Trigger();
            }
        }
    }

    /// <summary>Begins sweep from the top toward the player; flip starts only after the line hits them.</summary>
    public void Trigger(float durationSeconds = -1f)
    {
        if (LifeSystem.Instance != null && LifeSystem.Instance.IsGameOver)
            return;

        _intervalElapsed = 0f;
        _flipDurationToApply = durationSeconds > 0f ? durationSeconds : _durationSeconds;

        Camera cam = Camera.main;
        if (cam == null || !TryGetPlayerCollider(out _))
        {
            _phase = Phase.Idle;
            SetLineVisible(false);
            return;
        }

        _sweepWorldY = ViewportToWorldY(cam, _sweepStartViewportY);
        _phase = Phase.Sweeping;
        SetLineVisible(true);
        SetLineWorldY(_sweepWorldY);
    }

    [ContextMenu("Debug / Trigger gravity flip")]
    private void DebugTrigger()
    {
        if (Application.isPlaying)
            Trigger();
    }

    private void StopEffect()
    {
        _phase = Phase.Idle;
        _flipTimeRemaining = 0f;
        SetLineVisible(false);
    }

    private void TickSweeping()
    {
        Camera cam = Camera.main;
        if (cam == null || !TryGetPlayerCollider(out Collider2D playerCol))
        {
            StopEffect();
            return;
        }

        Bounds b = playerCol.bounds;
        float targetY = b.center.y;
        float dt = Time.unscaledDeltaTime;
        float prevY = _sweepWorldY;
        float step = _sweepSpeedWorld * dt;
        float nextY = Mathf.MoveTowards(_sweepWorldY, targetY, step);

        if (VerticalSegmentHitsBounds(prevY, nextY, b))
        {
            _lockedLineWorldY = Mathf.Clamp(nextY, b.min.y, b.max.y);
            _phase = Phase.Flipping;
            _flipTimeRemaining = _flipDurationToApply;
            SetLineWorldY(_lockedLineWorldY);
            return;
        }

        _sweepWorldY = nextY;
        SetLineWorldY(_sweepWorldY);

        float bottomY = ViewportToWorldY(cam, 0f);
        float topY = ViewportToWorldY(cam, 1f);
        float minVisible = Mathf.Min(bottomY, topY);
        float maxVisible = Mathf.Max(bottomY, topY);
        if (_sweepWorldY < minVisible - 2f || _sweepWorldY > maxVisible + 2f)
            StopEffect();
    }

    private void TickFlipping()
    {
        _flipTimeRemaining -= Time.unscaledDeltaTime;
        SetLineWorldY(_lockedLineWorldY);

        if (_flipTimeRemaining <= 0f)
            StopEffect();
    }

    private static bool VerticalSegmentHitsBounds(float y0, float y1, Bounds b)
    {
        float lo = Mathf.Min(y0, y1);
        float hi = Mathf.Max(y0, y1);
        return hi >= b.min.y && lo <= b.max.y;
    }

    private float ViewportToWorldY(Camera cam, float viewportY)
    {
        Vector3 w = cam.ViewportToWorldPoint(new Vector3(0.5f, viewportY, _viewportPointZ));
        return w.y;
    }

    private static bool TryGetPlayerCollider(out Collider2D col)
    {
        col = null;
        PlayerController pc = Object.FindAnyObjectByType<PlayerController>();
        if (pc == null)
            return false;

        col = pc.GetComponent<Collider2D>();
        if (col == null)
            col = pc.GetComponentInChildren<Collider2D>();
        return col != null;
    }

    private void BuildLineRenderer()
    {
        var go = new GameObject("GravityFlipLine");
        go.transform.SetParent(transform, false);
        _line = go.AddComponent<LineRenderer>();
        _line.positionCount = 2;
        _line.startWidth = _lineWidthWorld;
        _line.endWidth = _lineWidthWorld;
        _line.numCapVertices = 4;
        _line.useWorldSpace = true;
        _line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        _line.receiveShadows = false;

        Shader shader = Shader.Find("Sprites/Default");
        if (shader == null)
            shader = Shader.Find("Unlit/Color");
        if (shader != null)
            _line.material = new Material(shader);

        _line.startColor = _lineColor;
        _line.endColor = _lineColor;
        _line.sortingOrder = 500;
        SetLineVisible(false);
    }

    private void SetLineVisible(bool on)
    {
        if (_line != null)
            _line.enabled = on;
    }

    private void SetLineWorldY(float worldY)
    {
        Camera cam = Camera.main;
        if (cam == null || _line == null)
            return;

        float z = _viewportPointZ;
        Vector3 a = cam.ViewportToWorldPoint(new Vector3(0f, 0.5f, z));
        Vector3 b = cam.ViewportToWorldPoint(new Vector3(1f, 0.5f, z));
        a.y = worldY;
        b.y = worldY;
        a.z = 0f;
        b.z = 0f;
        _line.SetPosition(0, a);
        _line.SetPosition(1, b);
    }
}
