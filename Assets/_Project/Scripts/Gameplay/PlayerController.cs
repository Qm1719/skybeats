using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerController : MonoBehaviour
{
    [Header("Visual")]
    [Tooltip("Optional override. If empty, uses SpriteRenderer on the same GameObject.")]
    [SerializeField] private SpriteRenderer _spriteRenderer;

    [Tooltip("When lift input is held, temporarily force the player sprite to this.")]
    [SerializeField] private Sprite _holdSprite;

    [Header("Horizontal")]
    [SerializeField] private float _horizontalSmoothTime;

    [Header("Vertical")]
    [SerializeField] private bool _manualVertical = true;
    [FormerlySerializedAs("_liftForce")]
    [SerializeField] private float _liftAcceleration = 38f;
    [SerializeField] private float _fallAcceleration = -34f;
    [SerializeField] private float _maxRiseSpeed;
    [SerializeField] private float _maxFallSpeed;
    [SerializeField] private bool _clearLinearDampingWhenManual = true;

    [Header("Startup")]
    [Tooltip("For this many unscaled seconds after the level loads, downward pull (fall/gravity) is off so the player can prepare. Lift still works.")]
    [SerializeField] private float _gravityPullStartupGraceSeconds = 1f;

    [Header("Camera bounds")]
    [SerializeField] [Range(0f, 1f)] private float _maxViewportY = 0.2f;
    [SerializeField] private float _horizontalEdgePadding = 0.05f;

    [Tooltip("Lets the plane go slightly below the bottom edge before clamping (viewport units).")]
    [SerializeField] [Range(0f, 0.6f)] private float _lowerViewportExtend = 0.18f;

    [Header("Fail if below screen")]
    [Tooltip("If viewport Y stays below 0 for this long, game over (bottom only — win flight off top is allowed).")]
    [SerializeField] private float _offscreenFailDelaySeconds = 0.5f;

    [SerializeField] private float _offscreenViewportMargin = 0.02f;

    [Header("Rigidbody")]
    [Tooltip("Stops collisions from spinning the player (2D rotation). Colliders still work.")]
    [SerializeField] private bool _freezeRotation = true;

    private Rigidbody2D _rb;
    private float _horizontalSmoothVelocity;
    private float _targetWorldX;
    private float _baseRotationDeg;
    private float _levelStartUnscaledTime;
    private float _savedGravityScale;
    private float _offscreenTimer;
    private Sprite _defaultSprite;

    private void Awake()
    {
        _rb = GetComponent<Rigidbody2D>();
        if (_spriteRenderer == null)
            _spriteRenderer = GetComponent<SpriteRenderer>();
        if (_spriteRenderer != null)
            _defaultSprite = _spriteRenderer.sprite;
        _savedGravityScale = _rb.gravityScale;
        _levelStartUnscaledTime = Time.unscaledTime;
        _rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        if (_rb.interpolation == RigidbodyInterpolation2D.None)
            _rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        if (_freezeRotation)
            _rb.constraints |= RigidbodyConstraints2D.FreezeRotation;
        _targetWorldX = _rb.position.x;

        if (!_manualVertical)
            return;

        _rb.gravityScale = 0f;
        if (_clearLinearDampingWhenManual)
            _rb.linearDamping = 0f;

        if ((_rb.constraints & RigidbodyConstraints2D.FreezePositionY) != 0)
            Debug.LogWarning("PlayerController: Freeze Position Y is on — player cannot fall.", this);

        _baseRotationDeg = _rb.rotation;
        _offscreenTimer = 0f;
    }

    private void Update()
    {
        if (GameOverInputBlocker.BlockInput || GamePauseState.IsPaused)
            return;

        _targetWorldX = GetMouseWorldX();

        TickHoldSpriteOverride();
    }

    private void FixedUpdate()
    {
        if (GameOverInputBlocker.BlockInput || GamePauseState.IsPaused)
            return;

        bool hasBounds = TryGetCameraBounds(Camera.main, out CameraBounds bounds);
        float targetX = hasBounds ? ClampHorizontal(_targetWorldX, bounds) : _targetWorldX;

        float newX = _horizontalSmoothTime <= 0.0001f
            ? targetX
            : Mathf.SmoothDamp(
                _rb.position.x,
                targetX,
                ref _horizontalSmoothVelocity,
                _horizontalSmoothTime,
                Mathf.Infinity,
                Time.fixedDeltaTime);

        if (hasBounds)
            newX = ClampHorizontal(newX, bounds);

        if (_manualVertical)
            ApplyManualVerticalIntegrated(newX);
        else
        {
            if (IsGravityPullDisabledByStartupGrace())
                _rb.gravityScale = 0f;
            else
                _rb.gravityScale = _savedGravityScale;

            _rb.MovePosition(new Vector2(newX, _rb.position.y));
            if (IsLiftInputHeld())
                _rb.AddForce(Vector2.up * (_liftAcceleration * _rb.mass), ForceMode2D.Force);
        }

        ApplyGravityFlipRotation();
    }

    private void TickHoldSpriteOverride()
    {
        if (_spriteRenderer == null || _holdSprite == null)
            return;

        bool held = IsLiftInputHeld() || (IsGravityPullDisabledByStartupGrace() && IsLeftMouseHeld());
        if (held)
        {
            if (_spriteRenderer.sprite != _holdSprite)
                _spriteRenderer.sprite = _holdSprite;
        }
        else
        {
            if (_defaultSprite != null && _spriteRenderer.sprite != _defaultSprite)
                _spriteRenderer.sprite = _defaultSprite;
        }
    }

    private void LateUpdate()
    {
        if (GameOverInputBlocker.BlockInput || GamePauseState.IsPaused)
            return;

        if (!TryGetCameraBounds(Camera.main, out CameraBounds b))
            return;

        GetHorizontalExtents(b, out float hxLo, out float hxHi);

        Vector2 pos = _rb.position;
        pos.x = Mathf.Clamp(pos.x, hxLo, hxHi);
        pos.y = Mathf.Clamp(pos.y, b.MinY, b.MaxY);
        _rb.position = pos;

        Vector2 v = _rb.linearVelocity;
        if (pos.x <= hxLo && v.x < 0f) v.x = 0f;
        if (pos.x >= hxHi && v.x > 0f) v.x = 0f;
        if (pos.y <= b.MinY && v.y < 0f) v.y = 0f;
        if (pos.y >= b.MaxY && v.y > 0f) v.y = 0f;
        _rb.linearVelocity = v;

        TickFailIfOffscreen(Camera.main);
    }

    private void ApplyManualVerticalIntegrated(float newX)
    {
        float dt = Time.fixedDeltaTime;
        float ay;
        // During startup grace, use raw mouse for lift vs no vertical force. Gravity-flip inversion
        // would otherwise treat "held" as fall and still pull the player down at level start.
        if (IsGravityPullDisabledByStartupGrace())
        {
            ay = IsLeftMouseHeld() ? _liftAcceleration : 0f;
        }
        else if (IsLiftInputHeld())
            ay = _liftAcceleration;
        else
            ay = GetEffectiveFallAcceleration();
        float vy = _rb.linearVelocity.y + ay * dt;

        if (_maxRiseSpeed > 0f)
            vy = Mathf.Min(vy, _maxRiseSpeed);
        if (_maxFallSpeed > 0f)
            vy = Mathf.Max(vy, -_maxFallSpeed);

        Vector2 p = _rb.position;
        p.x = newX;
        p.y += vy * dt;
        _rb.MovePosition(p);
        _rb.linearVelocity = new Vector2(0f, vy);
    }

    private float GetEffectiveFallAcceleration()
    {
        if (_fallAcceleration < -0.01f)
            return _fallAcceleration;
        float g = Physics2D.gravity.y;
        return g < -0.01f ? g : -32f;
    }

    private bool IsGravityPullDisabledByStartupGrace()
    {
        return Time.unscaledTime - _levelStartUnscaledTime < Mathf.Max(0f, _gravityPullStartupGraceSeconds);
    }

    private void TickFailIfOffscreen(Camera cam)
    {
        if (cam == null)
            return;
        if (LifeSystem.Instance == null || LifeSystem.Instance.IsGameOver)
            return;
        if (GamePauseState.IsPaused)
            return;

        Vector3 vp = cam.WorldToViewportPoint(_rb.position);
        if (vp.z < 0f)
            return;

        float m = Mathf.Max(0f, _offscreenViewportMargin);
        if (vp.y >= -m)
        {
            _offscreenTimer = 0f;
            return;
        }

        _offscreenTimer += Time.deltaTime;
        if (_offscreenTimer >= Mathf.Max(0.01f, _offscreenFailDelaySeconds))
        {
            int toLose = Mathf.Max(1, LifeSystem.Instance.Lives);
            LifeSystem.Instance.LoseLife(toLose);
        }
    }

    private readonly struct CameraBounds
    {
        public readonly float MinX;
        public readonly float MaxX;
        public readonly float MinY;
        public readonly float MaxY;

        public CameraBounds(float minX, float maxX, float minY, float maxY)
        {
            if (minX > maxX)
                (minX, maxX) = (maxX, minX);
            if (minY > maxY)
                (minY, maxY) = (maxY, minY);
            MinX = minX;
            MaxX = maxX;
            MinY = minY;
            MaxY = maxY;
        }
    }

    private void GetHorizontalExtents(in CameraBounds b, out float lo, out float hi)
    {
        lo = b.MinX + _horizontalEdgePadding;
        hi = b.MaxX - _horizontalEdgePadding;
        if (lo > hi)
        {
            lo = b.MinX;
            hi = b.MaxX;
        }
    }

    private float ClampHorizontal(float x, in CameraBounds b)
    {
        GetHorizontalExtents(b, out float lo, out float hi);
        return Mathf.Clamp(x, lo, hi);
    }

    private bool TryGetCameraBounds(Camera cam, out CameraBounds bounds)
    {
        bounds = default;
        if (cam == null)
            return false;

        float z = cam.WorldToScreenPoint(transform.position).z;
        float vyMin = -Mathf.Max(0f, _lowerViewportExtend);
        Vector3 v00 = cam.ViewportToWorldPoint(new Vector3(0f, vyMin, z));
        Vector3 v10 = cam.ViewportToWorldPoint(new Vector3(1f, 0f, z));
        Vector3 v11 = cam.ViewportToWorldPoint(new Vector3(1f, 1f, z));
        Vector3 v01 = cam.ViewportToWorldPoint(new Vector3(0f, 1f, z));
        float minX = Mathf.Min(Mathf.Min(v00.x, v10.x), Mathf.Min(v11.x, v01.x));
        float maxX = Mathf.Max(Mathf.Max(v00.x, v10.x), Mathf.Max(v11.x, v01.x));
        float minY = Mathf.Min(v00.y, v10.y);
        float maxY = cam.ViewportToWorldPoint(new Vector3(0.5f, _maxViewportY, z)).y;

        bounds = new CameraBounds(minX, maxX, minY, maxY);
        return true;
    }

    private float GetMouseWorldX()
    {
        Camera cam = Camera.main;
        if (cam == null || !TryGetPointerScreen(out Vector2 screen))
            return _rb.position.x;

        Ray ray = cam.ScreenPointToRay(new Vector3(screen.x, screen.y, 0f));
        Vector3 origin = transform.position;
        var plane = new Plane(cam.transform.forward, origin);
        if (plane.Raycast(ray, out float enter))
            return ray.GetPoint(enter).x;
        plane = new Plane(-cam.transform.forward, origin);
        if (plane.Raycast(ray, out enter))
            return ray.GetPoint(enter).x;

        Vector3 sp = screen;
        sp.z = cam.WorldToScreenPoint(origin).z;
        return cam.ScreenToWorldPoint(sp).x;
    }

    private static bool TryGetPointerScreen(out Vector2 screen)
    {
        if (Mouse.current != null)
        {
            screen = Mouse.current.position.ReadValue();
            return true;
        }

        if (Pointer.current != null)
        {
            screen = Pointer.current.position.ReadValue();
            return true;
        }

        screen = default;
        return false;
    }

    private static bool IsLeftMouseHeld()
    {
        if (Mouse.current != null)
            return Mouse.current.leftButton.isPressed;
        return Pointer.current != null && Pointer.current.press.isPressed;
    }

    /// <summary>During <see cref="GravityFlipEffect"/>, lift is when the button is released instead of held.</summary>
    private static bool IsLiftInputHeld()
    {
        bool held = IsLeftMouseHeld();
        if (GravityFlipEffect.Instance != null && GravityFlipEffect.Instance.IsActive)
            held = !held;
        return held;
    }

    private void ApplyGravityFlipRotation()
    {
        bool flip = GravityFlipEffect.Instance != null && GravityFlipEffect.Instance.IsActive;
        float target = _baseRotationDeg + (flip ? 180f : 0f);
        _rb.MoveRotation(target);
    }
}
