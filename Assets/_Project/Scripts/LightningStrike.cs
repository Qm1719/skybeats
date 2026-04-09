using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Pooled hazard: warning flashes at a random screen column, then a full-height vertical lightning
/// strike along that column for <see cref="_strikeDurationSeconds"/> (no movement — column fills the view).
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class LightningStrike : MonoBehaviour
{
    [Header("Sprites")]
    [SerializeField] private Sprite _warningSprite;

    [Tooltip("Sprites played in order during the strike (e.g. shock_5 … shock_8). If empty, Lightning Sprite is used alone.")]
    [SerializeField] private Sprite[] _strikeFrameSprites;

    [Tooltip("Single bolt sprite when Strike Frame Sprites has no usable entries.")]
    [SerializeField] private Sprite _lightningSprite;

    [Header("Visual — warning")]
    [SerializeField] private float _warningVisualScale = 2f;

    [Header("Visual — strike")]
    [Tooltip("World-units half-width of the bolt and damage column (total width = 2 × this).")]
    [SerializeField] private float _strikeColumnHalfWidthWorld = 0.12f;

    [Header("Timing")]
    [SerializeField] private float _warningDurationSeconds = 2f;

    [Tooltip("How long the full-height strike stays active after the warning.")]
    [SerializeField] private float _strikeDurationSeconds = 0.5f;

    [Tooltip("How fast to advance through strike frames (frames per second).")]
    [SerializeField] private float _strikeAnimationFrameRate = 16f;

    [Tooltip("Full on/off cycles per second during warning.")]
    [SerializeField] private float _flashFrequency = 6f;

    [SerializeField] [Range(0.1f, 1f)] private float _flashMinAlpha = 0.2f;

    [Header("Placement (viewport 0–1)")]
    [Tooltip("Random strike column X is chosen between these values.")]
    [SerializeField] private float _playZoneViewportXMin = 0.12f;

    [SerializeField] private float _playZoneViewportXMax = 0.88f;

    [Tooltip("Viewport Y where the warning icon appears during the telegraph.")]
    [SerializeField] [Range(0f, 1f)] private float _warningViewportY = 0.06f;

    [Tooltip("Inset from top/bottom of the screen when sizing the bolt (viewport units).")]
    [SerializeField] private float _strikeViewportVerticalInset = 0.02f;

    [SerializeField] private float _viewportZ = 10f;

    private enum Phase
    {
        Warning,
        Striking,
    }

    private Phase _phase;
    private float _warningTimer;
    private float _strikeTimeRemaining;
    private float _strikeViewportX;

    /// <summary>Set while instance is inactive; consumed on enable for <see cref="LevelGameplaySchedule"/> charting.</summary>
    private float? _scheduledViewportX01;

    private SpriteRenderer _sr;
    private BoxCollider2D _boxCollider;
    private ObstacleHazard _hazard;
    private PooledObject _pooled;
    private Color _baseColor;
    private readonly List<Sprite> _strikeFramesRuntime = new List<Sprite>(8);
    private int _strikeVisualFrameIndex = -1;

    private void Awake()
    {
        _sr = GetComponent<SpriteRenderer>();
        _boxCollider = GetComponent<BoxCollider2D>();
        _hazard = GetComponent<ObstacleHazard>();
        _pooled = GetComponent<PooledObject>();
        _baseColor = _sr.color;
    }

    /// <summary>Call from <see cref="GameObjectPool.Get"/> callback before the instance is activated.</summary>
    public void PrepareScheduledSpawn(float viewportX01)
    {
        _scheduledViewportX01 = Mathf.Clamp01(viewportX01);
    }

    private void OnEnable()
    {
        float xMin = Mathf.Clamp01(Mathf.Min(_playZoneViewportXMin, _playZoneViewportXMax));
        float xMax = Mathf.Clamp01(Mathf.Max(_playZoneViewportXMin, _playZoneViewportXMax));
        if (_scheduledViewportX01.HasValue)
        {
            _strikeViewportX = Mathf.Clamp(_scheduledViewportX01.Value, xMin, xMax);
            _scheduledViewportX01 = null;
        }
        else
            _strikeViewportX = Random.Range(xMin, xMax);

        PlaceWarning();
        ApplyUniformScale(_warningVisualScale);
        _sr.flipY = false;

        _phase = Phase.Warning;
        _warningTimer = _warningDurationSeconds;
        _strikeTimeRemaining = 0f;

        _sr.sprite = _warningSprite != null ? _warningSprite : _sr.sprite;
        _sr.enabled = true;
        ApplyColorAlpha(1f);

        if (_boxCollider != null)
            _boxCollider.enabled = false;
        if (_hazard != null)
            _hazard.enabled = false;
    }

    private void Update()
    {
        if (LifeSystem.Instance != null && LifeSystem.Instance.IsGameOver)
            return;

        if (_phase == Phase.Warning)
        {
            _warningTimer -= Time.deltaTime;
            float hz = Mathf.Max(0.01f, _flashFrequency);
            float wave = (Mathf.Sin(Time.time * Mathf.PI * 2f * hz) + 1f) * 0.5f;
            ApplyColorAlpha(Mathf.Lerp(_flashMinAlpha, 1f, wave));

            if (_warningTimer <= 0f)
                BeginStrike();
            return;
        }

        if (_phase == Phase.Striking)
        {
            _strikeTimeRemaining -= Time.deltaTime;
            UpdateStrikeVisual(Camera.main);
            if (_strikeTimeRemaining <= 0f && _pooled != null)
                _pooled.ReturnToPool();
        }
    }

    private void PlaceWarning()
    {
        Camera cam = Camera.main;
        if (cam == null)
            return;

        float vy = Mathf.Clamp01(_warningViewportY);
        Vector3 world = cam.ViewportToWorldPoint(new Vector3(_strikeViewportX, vy, _viewportZ));
        world.z = 0f;
        transform.position = world;
    }

    private void BeginStrike()
    {
        Camera cam = Camera.main;
        BuildStrikeFrameList();
        if (cam == null || _strikeFramesRuntime.Count == 0)
        {
            if (_pooled != null)
                _pooled.ReturnToPool();
            return;
        }

        _phase = Phase.Striking;
        _strikeTimeRemaining = Mathf.Max(0.01f, _strikeDurationSeconds);
        ApplyColorAlpha(1f);

        _strikeVisualFrameIndex = -1;
        UpdateStrikeVisual(cam);

        if (_hazard != null)
            _hazard.enabled = true;
    }

    private void BuildStrikeFrameList()
    {
        _strikeFramesRuntime.Clear();
        if (_strikeFrameSprites != null)
        {
            for (int i = 0; i < _strikeFrameSprites.Length; i++)
            {
                if (_strikeFrameSprites[i] != null)
                    _strikeFramesRuntime.Add(_strikeFrameSprites[i]);
            }
        }

        if (_strikeFramesRuntime.Count == 0 && _lightningSprite != null)
            _strikeFramesRuntime.Add(_lightningSprite);
    }

    private void UpdateStrikeVisual(Camera cam)
    {
        if (cam == null || _strikeFramesRuntime.Count == 0 || _phase != Phase.Striking)
            return;

        float elapsed = _strikeDurationSeconds - _strikeTimeRemaining;
        float rate = Mathf.Max(0.01f, _strikeAnimationFrameRate);
        int n = _strikeFramesRuntime.Count;
        int idx = n <= 1 ? 0 : Mathf.FloorToInt(elapsed * rate) % n;
        if (idx == _strikeVisualFrameIndex)
            return;

        _strikeVisualFrameIndex = idx;
        Sprite sprite = _strikeFramesRuntime[idx];
        _sr.sprite = sprite;
        ApplyStrikeColumnLayout(sprite, cam);
    }

    private void ApplyStrikeColumnLayout(Sprite sprite, Camera cam)
    {
        float z = _viewportZ;
        float vLow = Mathf.Clamp01(_strikeViewportVerticalInset);
        float vHigh = Mathf.Clamp01(1f - _strikeViewportVerticalInset);
        if (vLow >= vHigh)
        {
            vLow = 0f;
            vHigh = 1f;
        }

        Vector3 bottom = cam.ViewportToWorldPoint(new Vector3(_strikeViewportX, vLow, z));
        Vector3 top = cam.ViewportToWorldPoint(new Vector3(_strikeViewportX, vHigh, z));
        float minY = Mathf.Min(bottom.y, top.y);
        float maxY = Mathf.Max(bottom.y, top.y);

        float targetCenterX = cam.ViewportToWorldPoint(new Vector3(_strikeViewportX, 0.5f, z)).x;
        float worldW = Mathf.Max(0.02f, _strikeColumnHalfWidthWorld * 2f);

        Bounds b = sprite.bounds;
        float localW = Mathf.Max(0.0001f, b.size.x);
        float localH = Mathf.Max(0.0001f, b.size.y);
        
        float scaleX = worldW / localW;
        float scaleY = (maxY - minY) / localH;

        transform.localScale = new Vector3(scaleX, scaleY, 1f);

        float px = targetCenterX - b.center.x * scaleX;
        float py = maxY - b.max.y * scaleY;
        transform.position = new Vector3(px, py, 0f);

        if (_boxCollider != null)
        {
            _boxCollider.offset = b.center;
            _boxCollider.size = b.size;
            _boxCollider.enabled = true;
        }
    }

    private void ApplyColorAlpha(float a)
    {
        Color c = _baseColor;
        c.a = a;
        _sr.color = c;
    }

    private void ApplyUniformScale(float uniform)
    {
        float s = Mathf.Max(0.01f, uniform);
        transform.localScale = new Vector3(s, s, s);
    }
}
