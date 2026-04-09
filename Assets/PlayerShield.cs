using UnityEngine;

/// <summary>
/// Timed damage immunity (e.g. from a shield pickup). Add to the player.
/// <see cref="PlayerHazardContact"/> skips damage while the shield is active.
/// </summary>
public class PlayerShield : MonoBehaviour
{
    private float _shieldUntilUnscaled;

    public bool IsActive => Time.unscaledTime < _shieldUntilUnscaled;

    /// <summary>Extends or starts shield duration (seconds, unscaled).</summary>
    public void Activate(float durationSeconds)
    {
        if (durationSeconds <= 0f)
            return;

        float now = Time.unscaledTime;
        float end = now + durationSeconds;
        _shieldUntilUnscaled = Mathf.Max(_shieldUntilUnscaled, end);
    }

    public void Clear()
    {
        _shieldUntilUnscaled = 0f;
    }
}
