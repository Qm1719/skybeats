using UnityEngine;

/// <summary>
/// Moves a child object between two offsets (ping-pong) while the parent is scrolled/wrapped separately.
/// </summary>
[DisallowMultipleComponent]
public class BgPingPongLocalMover : MonoBehaviour
{
    [SerializeField] private Transform _moving;

    [Tooltip("Local-space offset at end point (start is zero).")]
    [SerializeField] private Vector3 _endLocalOffset = new Vector3(0f, -1f, 0f);

    [Tooltip("Seconds to go from A to B (and same back).")]
    [SerializeField] private float _secondsOneWay = 2.5f;

    [Tooltip("Use unscaled time (stays moving if Time.timeScale changes).")]
    [SerializeField] private bool _useUnscaledTime = false;

    [SerializeField] private bool _randomizeStart = true;

    private float _phase;

    private void Awake()
    {
        if (_moving == null)
            _moving = transform;

        if (_randomizeStart)
            _phase = Random.value;
    }

    private void Update()
    {
        if (GamePauseState.IsPaused)
            return;

        if (_moving == null || _secondsOneWay <= 0.0001f)
            return;

        float dt = _useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
        _phase += dt / _secondsOneWay;

        float t = Mathf.PingPong(_phase, 1f);
        _moving.localPosition = Vector3.LerpUnclamped(Vector3.zero, _endLocalOffset, t);
    }
}

