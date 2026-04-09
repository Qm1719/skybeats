using UnityEngine;
using UnityEngine.Audio;

/// <summary>
/// Plays a random main-menu music clip loaded from Resources.
/// Put your clips under: Assets/Resources/MainMenuMusic/
/// </summary>
[DisallowMultipleComponent]
public class MainMenuRandomMusic : MonoBehaviour
{
    [Header("Audio")]
    [SerializeField] private AudioSource _audio;

    [Tooltip("Optional: route this AudioSource to a mixer group (e.g. MainMixer/Music).")]
    [SerializeField] private AudioMixerGroup _outputMixerGroup;

    [Header("Resources")]
    [Tooltip("Folder under Assets/Resources to load from. Example: MainMenuMusic")]
    [SerializeField] private string _resourcesFolder = "MainMenuMusic";

    [Tooltip("If true, plays on enable.")]
    [SerializeField] private bool _playOnEnable = true;

    private AudioClip[] _clips;
    private int[] _order;
    private int _nextIndex;
    private bool _started;
    private bool _wasPlaying;

    private void Awake()
    {
        if (_audio == null)
            _audio = GetComponent<AudioSource>();
        if (_audio == null)
            _audio = gameObject.AddComponent<AudioSource>();

        if (_audio != null && _outputMixerGroup != null)
            _audio.outputAudioMixerGroup = _outputMixerGroup;
    }

    private void OnEnable()
    {
        if (_playOnEnable)
            PlayFromStart();
    }

    private void Update()
    {
        if (!_started || _audio == null)
            return;

        // When a clip finishes, AudioSource stops playing. Advance to next.
        if (_wasPlaying && !_audio.isPlaying)
            PlayNext();

        _wasPlaying = _audio.isPlaying;
    }

    [ContextMenu("Play random")]
    public void PlayFromStart()
    {
        EnsureLoadedAndShuffled(reset: true);
        PlayNext();
    }

    private void EnsureLoadedAndShuffled(bool reset)
    {
        if (_audio == null)
            _audio = GetComponent<AudioSource>();
        if (_audio == null)
            return;

        if (_clips == null || _clips.Length == 0)
        {
            _clips = Resources.LoadAll<AudioClip>(_resourcesFolder);
            if (_clips == null || _clips.Length == 0)
            {
                Debug.LogWarning($"MainMenuRandomMusic: no clips found in Resources/{_resourcesFolder}.", this);
                _order = null;
                return;
            }
        }

        if (_order == null || _order.Length != _clips.Length)
        {
            _order = new int[_clips.Length];
            for (int i = 0; i < _order.Length; i++) _order[i] = i;
            reset = true;
        }

        if (reset)
        {
            // Fisher–Yates shuffle
            for (int i = _order.Length - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (_order[i], _order[j]) = (_order[j], _order[i]);
            }
            _nextIndex = 0;
        }
    }

    private void PlayNext()
    {
        if (_audio == null)
            return;

        EnsureLoadedAndShuffled(reset: false);
        if (_clips == null || _clips.Length == 0 || _order == null || _order.Length == 0)
            return;

        if (_nextIndex >= _order.Length)
        {
            // Finished a full pass; reshuffle for next cycle.
            EnsureLoadedAndShuffled(reset: true);
        }

        int idx = _order[Mathf.Clamp(_nextIndex, 0, _order.Length - 1)];
        _nextIndex++;
        AudioClip pick = idx >= 0 && idx < _clips.Length ? _clips[idx] : null;
        if (pick == null)
            return;

        _audio.clip = pick;
        _audio.loop = false;
        _audio.Play();
        _started = true;
        _wasPlaying = true;
    }
}

