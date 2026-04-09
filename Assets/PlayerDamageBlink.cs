using System.Collections;
using UnityEngine;

/// <summary>
/// Flashes the player sprite(s) off/on a number of times (e.g. after taking damage).
/// Uses real time so blinks continue if gameplay time is paused.
/// </summary>
public class PlayerDamageBlink : MonoBehaviour
{
    [SerializeField] private SpriteRenderer[] _sprites;

    [Tooltip("How many off→on blink cycles.")]
    [SerializeField] private int _blinkCount = 5;

    [Tooltip("Duration of each invisible or visible half-step.")]
    [SerializeField] private float _halfStepSeconds = 0.08f;

    private Coroutine _routine;

    private void Awake()
    {
        if (_sprites == null || _sprites.Length == 0)
            _sprites = GetComponentsInChildren<SpriteRenderer>(true);
    }

    /// <summary>Starts a blink sequence; restarts if already running.</summary>
    public void Play()
    {
        if (_sprites == null || _sprites.Length == 0)
            return;

        if (_routine != null)
            StopCoroutine(_routine);

        _routine = StartCoroutine(BlinkRoutine());
    }

    private IEnumerator BlinkRoutine()
    {
        float wait = Mathf.Max(0.02f, _halfStepSeconds);

        for (int i = 0; i < _blinkCount; i++)
        {
            SetSpritesVisible(false);
            yield return new WaitForSecondsRealtime(wait);
            SetSpritesVisible(true);
            yield return new WaitForSecondsRealtime(wait);
        }

        SetSpritesVisible(true);
        _routine = null;
    }

    private void SetSpritesVisible(bool visible)
    {
        for (int i = 0; i < _sprites.Length; i++)
        {
            if (_sprites[i] != null)
                _sprites[i].enabled = visible;
        }
    }

    private void OnDisable()
    {
        if (_routine != null)
        {
            StopCoroutine(_routine);
            _routine = null;
        }

        SetSpritesVisible(true);
    }
}
