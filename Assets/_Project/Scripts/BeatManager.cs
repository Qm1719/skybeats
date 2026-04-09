using UnityEngine;

/// <summary>
/// Drives playback and exposes song time as a continuous beat index from BPM.
/// </summary>
public class BeatManager : MonoBehaviour
{
    [Header("Audio")]
    [SerializeField] private AudioSource _audioSource;

    [Header("Timing")]
    [Tooltip("Beats per minute.")]
    [SerializeField] private float _bpm = 120f;

    [Tooltip("Seconds into the clip that count as beat 0 (sync charts to the downbeat).")]
    [SerializeField] private float _beatZeroOffsetSeconds;

    [Header("Playback")]
    [SerializeField] private bool _playOnEnable = true;

    private void OnEnable()
    {
        if (_playOnEnable && Application.isPlaying && _audioSource != null && _audioSource.clip != null && !_audioSource.isPlaying)
            _audioSource.Play();
    }

    /// <summary>Playback time in seconds (from AudioSource), clamped to clip length when available.</summary>
    public float SongTime
    {
        get
        {
            if (_audioSource == null || _audioSource.clip == null)
                return 0f;

            float t = _audioSource.time;
            float len = _audioSource.clip.length;
            if (len > 0f)
                t = Mathf.Clamp(t, 0f, len);
            return Mathf.Max(0f, t);
        }
    }

    /// <summary>Fractional beat index: 0 = first beat after offset, 1 = next beat, etc.</summary>
    public float CurrentBeat
    {
        get
        {
            if (_bpm <= 0f)
                return 0f;

            float beatsPerSecond = _bpm / 60f;
            return (SongTime - _beatZeroOffsetSeconds) * beatsPerSecond;
        }
    }

    public AudioSource AudioSource => _audioSource;

    public float Bpm => _bpm;

    public void Play()
    {
        if (_audioSource != null && _audioSource.clip != null)
            _audioSource.Play();
    }

    public void Stop()
    {
        if (_audioSource != null)
            _audioSource.Stop();
    }

    public void Pause()
    {
        if (_audioSource != null)
            _audioSource.Pause();
    }
}
