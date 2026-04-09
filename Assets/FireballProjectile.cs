using UnityEngine;

/// <summary>
/// Pooled hazard: warning flashes at a random edge of the play zone (left or right, random height),
/// then a fireball shoots straight across the screen. Does not use level scroll — stays in screen space.
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class FireballProjectile : MonoBehaviour
{
    [Header("Sprites")]
    [SerializeField] private Sprite _warningSprite;

    [SerializeField] private Sprite _fireballSprite;

    [Header("Visual scale (uniform)")]
    [SerializeField] private float _warningVisualScale = 2f;

    [SerializeField] private float _fireballVisualScale = 1.25f;

    [Header("Timing")]
    [SerializeField] private float _warningDurationSeconds = 2f;

    [Tooltip("Full on/off cycles per second during warning.")]
    [SerializeField] private float _flashFrequency = 6f;

    [SerializeField] [Range(0.1f, 1f)] private float _flashMinAlpha = 0.2f;

    [Header("Placement (viewport 0–1)")]
    [Tooltip("Random warning height is chosen between these viewport Y values (bottom = 0, top = 1).")]
    [SerializeField] private float _playZoneViewportYMin = 0.08f;

    [SerializeField] private float _playZoneViewportYMax = 0.42f;

    [Tooltip("How far past the left/right edge the warning sits (viewport units).")]
    [SerializeField] private float _edgeViewportOvershoot = -0.06f;

    [Tooltip("Depth passed to Camera.ViewportToWorldPoint.")]
    [SerializeField] private float _viewportZ = 10f;

    [Header("Shot")]
    [Tooltip("When not using Randomize Side, true = spawn on the left and shoot right.")]
    [SerializeField] private bool _shootRight = true;

    [Tooltip("If true, each spawn picks a random side (left→shoot right, or right→shoot left).")]
    [SerializeField] private bool _randomizeSide = true;

    [SerializeField] private float _horizontalSpeed = 22f;

    [Header("Despawn")]
    [SerializeField] private float _despawnViewportMargin = 0.1f;

    private enum Phase
    {
        Warning,
        Flying,
    }

    private Phase _phase;
    private float _warningTimer;
    private SpriteRenderer _sr;
    private CircleCollider2D _collider;
    private ObstacleHazard _hazard;
    private PooledObject _pooled;
    private Color _baseColor;
    private int _moveSign;
    private bool _spawnOnLeft;

    private float? _scheduledViewportY01;
    private bool _hasScheduledSpawnSide;
    private bool _scheduledSpawnOnLeft;

    private void Awake()
    {
        _sr = GetComponent<SpriteRenderer>();
        _collider = GetComponent<CircleCollider2D>();
        _hazard = GetComponent<ObstacleHazard>();
        _pooled = GetComponent<PooledObject>();
        _baseColor = _sr.color;
    }

    /// <summary>Call from <see cref="GameObjectPool.Get"/> before activate. <paramref name="viewportY01"/> null = random height. <paramref name="spawnOnLeft"/> null = use Randomize Side / Shoot Right on prefab.</summary>
    public void PrepareScheduledSpawn(float? viewportY01, bool? spawnOnLeft)
    {
        _scheduledViewportY01 = viewportY01.HasValue ? Mathf.Clamp01(viewportY01.Value) : (float?)null;
        if (spawnOnLeft.HasValue)
        {
            _hasScheduledSpawnSide = true;
            _scheduledSpawnOnLeft = spawnOnLeft.Value;
        }
        else
            _hasScheduledSpawnSide = false;
    }

    private void OnEnable()
    {
        if (_hasScheduledSpawnSide)
            _spawnOnLeft = _scheduledSpawnOnLeft;
        else if (_randomizeSide)
            _spawnOnLeft = Random.value >= 0.5f;
        else
            _spawnOnLeft = _shootRight;

        _hasScheduledSpawnSide = false;

        _moveSign = _spawnOnLeft ? 1 : -1;
        _sr.flipX = !_spawnOnLeft;

        PlaceWarningAtPlayZoneEdge();
        ApplyVisualScale(_warningVisualScale);
        _phase = Phase.Warning;
        _warningTimer = _warningDurationSeconds;

        _sr.sprite = _warningSprite != null ? _warningSprite : _sr.sprite;
        _sr.enabled = true;
        ApplyColorAlpha(1f);

        if (_collider != null)
            _collider.enabled = false;
        if (_hazard != null)
            _hazard.enabled = false;
    }

    private void FixedUpdate()
    {
        if (LifeSystem.Instance != null && LifeSystem.Instance.IsGameOver)
            return;

        if (_phase == Phase.Flying)
        {
            float dx = _horizontalSpeed * _moveSign * Time.fixedDeltaTime;
            Vector3 p = transform.position;
            p.x += dx;
            transform.position = p;
        }

        TryDespawnIfOffCamera();
    }

    private void Update()
    {
        if (_phase != Phase.Warning)
            return;

        _warningTimer -= Time.deltaTime;
        float hz = Mathf.Max(0.01f, _flashFrequency);
        float wave = (Mathf.Sin(Time.time * Mathf.PI * 2f * hz) + 1f) * 0.5f;
        ApplyColorAlpha(Mathf.Lerp(_flashMinAlpha, 1f, wave));

        if (_warningTimer <= 0f)
            BeginFlying();
    }

    private void BeginFlying()
    {
        _phase = Phase.Flying;
        ApplyColorAlpha(1f);
        ApplyVisualScale(_fireballVisualScale);

        if (_fireballSprite != null)
            _sr.sprite = _fireballSprite;

        if (_collider != null)
            _collider.enabled = true;
        if (_hazard != null)
            _hazard.enabled = true;
    }

    private void PlaceWarningAtPlayZoneEdge()
    {
        Camera cam = Camera.main;
        if (cam == null)
            return;

        float yMin = Mathf.Clamp01(Mathf.Min(_playZoneViewportYMin, _playZoneViewportYMax));
        float yMax = Mathf.Clamp01(Mathf.Max(_playZoneViewportYMin, _playZoneViewportYMax));
        float vy = _scheduledViewportY01.HasValue
            ? Mathf.Clamp(_scheduledViewportY01.Value, yMin, yMax)
            : Random.Range(yMin, yMax);
        _scheduledViewportY01 = null;

        float edgeX = _spawnOnLeft ? -_edgeViewportOvershoot : 1f + _edgeViewportOvershoot;
        Vector3 world = cam.ViewportToWorldPoint(new Vector3(edgeX, vy, _viewportZ));
        world.z = 0f;
        transform.position = world;
    }

    private void TryDespawnIfOffCamera()
    {
        Camera cam = Camera.main;
        if (cam == null || _pooled == null)
            return;

        Vector3 vp = cam.WorldToViewportPoint(transform.position);
        if (vp.z < 0f)
            return;

        bool past;
        if (_spawnOnLeft)
            past = vp.x > 1f + _despawnViewportMargin;
        else
            past = vp.x < -_despawnViewportMargin;

        if (past)
            _pooled.ReturnToPool();
    }

    private void ApplyColorAlpha(float a)
    {
        Color c = _baseColor;
        c.a = a;
        _sr.color = c;
    }

    private void ApplyVisualScale(float uniform)
    {
        float s = Mathf.Max(0.01f, uniform);
        transform.localScale = new Vector3(s, s, s);
    }
}
