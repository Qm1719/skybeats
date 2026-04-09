using UnityEngine;

/// <summary>
/// Very small decorative flipbook: swaps between two sprites on a timer.
/// </summary>
[DisallowMultipleComponent]
public class BgSpriteSwapAnimator : MonoBehaviour
{
    [SerializeField] private SpriteRenderer _renderer;
    [SerializeField] private Sprite _sprite0;
    [SerializeField] private Sprite _sprite1;

    [Tooltip("Seconds per frame (0/1/0/1...).")]
    [SerializeField] private float _secondsPerFrame = 0.4f;

    [Tooltip("Randomize initial frame timing so multiple actors don't sync.")]
    [SerializeField] private bool _randomizeStart = true;

    private float _t;
    private bool _state;

    private void Awake()
    {
        if (_renderer == null)
            _renderer = GetComponent<SpriteRenderer>();

        if (_randomizeStart)
            _t = Random.Range(0f, Mathf.Max(0.0001f, _secondsPerFrame));
    }

    private void OnEnable()
    {
        ApplySprite();
    }

    private void Update()
    {
        if (GamePauseState.IsPaused)
            return;

        if (_renderer == null || _secondsPerFrame <= 0.0001f)
            return;

        _t += Time.deltaTime;
        if (_t >= _secondsPerFrame)
        {
            _t -= _secondsPerFrame;
            _state = !_state;
            ApplySprite();
        }
    }

    private void ApplySprite()
    {
        if (_renderer == null)
            return;

        _renderer.sprite = _state ? _sprite1 : _sprite0;
    }
}

