using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Triggers an end-of-level sequence a few seconds before the main music ends:
/// freezes scrolling (via GamePauseState) and forces the plane to fly out the top,
/// then shows an endgame results overlay.
/// </summary>
[DisallowMultipleComponent]
public class EndGameSequence : MonoBehaviour
{
    [Header("Trigger")]
    [Tooltip("Seconds before the music ends that endgame triggers.")]
    [SerializeField] private float _triggerSecondsBeforeEnd = 10f;

    [Header("References (optional; auto-found if null)")]
    [SerializeField] private AudioSource _music;
    [SerializeField] private ScrollingBackground _background;
    [SerializeField] private PlayerController _playerController;
    [SerializeField] private Rigidbody2D _playerBody;

    [Header("Flight through top")]
    [SerializeField] private float _autoFlyUpSpeed = 8.5f;
    [SerializeField] private float _offscreenViewportY = 1.15f;

    [Header("UI")]
    [SerializeField] private EndGameUI _ui;

    [Header("Sprites (auto-loaded if empty)")]
    [SerializeField] private Sprite _endTopArt;
    [SerializeField] private Sprite _endPanel;
    [SerializeField] private Sprite _endRankStar;
    [SerializeField] private Sprite _btn0Next;
    [SerializeField] private Sprite _btn1Replay;
    [SerializeField] private Sprite _btn2Quit;

    private bool _triggered;
    private bool _flying;
    private float _songLength;

    private void Awake()
    {
        AutoFindReferences();
        EnsureUi();
        CacheSongLength();
    }

    private void Update()
    {
        if (_triggered)
        {
            if (_flying)
                TickAutoFlight();
            return;
        }

        if (_music == null || _music.clip == null)
            return;

        if (_music.clip.length <= _triggerSecondsBeforeEnd + 0.25f)
            return;

        float remain = _music.clip.length - _music.time;
        if (remain <= _triggerSecondsBeforeEnd)
            BeginEndSequence();
    }

    private void BeginEndSequence()
    {
        _triggered = true;

        GamePauseState.SetPaused(true);
        GameOverInputBlocker.BlockInput = true;

        if (_background != null)
            _background.RefreshLayoutNow();

        if (_playerController != null)
            _playerController.enabled = false;

        if (_playerBody != null)
        {
            _playerBody.linearVelocity = Vector2.zero;
            _playerBody.angularVelocity = 0f;
            _playerBody.simulated = false;
        }

        _flying = true;
    }

    private void TickAutoFlight()
    {
        Transform playerT = _playerController != null ? _playerController.transform : (_playerBody != null ? _playerBody.transform : null);
        if (playerT == null)
        {
            ShowEndGameUi();
            return;
        }

        float dy = _autoFlyUpSpeed * Time.unscaledDeltaTime;
        playerT.position += new Vector3(0f, dy, 0f);

        Camera cam = Camera.main;
        if (cam == null)
            return;

        Vector3 v = cam.WorldToViewportPoint(playerT.position);
        if (v.y >= _offscreenViewportY)
        {
            _flying = false;
            ShowEndGameUi();
        }
    }

    private void ShowEndGameUi()
    {
        EnsureUi();

        EndGameResults r = new EndGameResults
        {
            Rank = "S",
            Coins = CoinCounter.Instance != null ? CoinCounter.Instance.Coins : 0,
            TimeSeconds = _songLength > 0.01f ? _songLength : (_music != null && _music.clip != null ? _music.clip.length : 0f),
            LivesLost = LifeSystem.Instance != null ? LifeSystem.Instance.LivesLost : 0,
        };

        _ui.Show(r);
    }

    private void CacheSongLength()
    {
        if (_music != null && _music.clip != null)
            _songLength = _music.clip.length;
    }

    private void AutoFindReferences()
    {
        if (_music == null)
            _music = FindGameplayMusic();

        if (_background == null)
            _background = FindAnyObjectByType<ScrollingBackground>();

        if (_playerController == null)
            _playerController = FindAnyObjectByType<PlayerController>();

        if (_playerBody == null && _playerController != null)
            _playerBody = _playerController.GetComponent<Rigidbody2D>();
    }

    private AudioSource FindGameplayMusic()
    {
        GameObject musicGo = GameObject.Find("Music");
        if (musicGo != null)
        {
            AudioSource a = musicGo.GetComponent<AudioSource>();
            if (IsUsableMusicSource(a))
                return a;
        }

        AudioSource[] sources = Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None);
        AudioSource best = null;
        float bestLen = -1f;
        for (int i = 0; i < sources.Length; i++)
        {
            var a = sources[i];
            if (!IsUsableMusicSource(a))
                continue;

            if (a.clip.length > bestLen)
            {
                best = a;
                bestLen = a.clip.length;
            }
        }
        return best;
    }

    private bool IsUsableMusicSource(AudioSource a)
    {
        if (a == null || a.clip == null)
            return false;

        if (!a.isPlaying)
            return false;

        if (a.clip.length <= _triggerSecondsBeforeEnd + 0.25f)
            return false;

        return true;
    }

    private void EnsureUi()
    {
        if (_ui == null)
            _ui = FindAnyObjectByType<EndGameUI>();

        if (_ui == null)
        {
            GameObject go = new GameObject("EndGameUI");
            _ui = go.AddComponent<EndGameUI>();
        }

        TryAutoLoadSpritesIfMissing();
        _ui.ConfigureSprites(_endTopArt, _endPanel, _endRankStar, _btn0Next, _btn1Replay, _btn2Quit);
    }

    private void TryAutoLoadSpritesIfMissing()
    {
        if (_endTopArt == null)
            _endTopArt = Resources.Load<Sprite>("bg/endgame/endgame screen_0");
        if (_endPanel == null)
            _endPanel = Resources.Load<Sprite>("bg/endgame/endgame screen_2");

        if (_btn0Next == null)
            _btn0Next = Resources.Load<Sprite>("bg/endgame/endgame button_0");
        if (_btn1Replay == null)
            _btn1Replay = Resources.Load<Sprite>("bg/endgame/endgame button_1");
        if (_btn2Quit == null)
            _btn2Quit = Resources.Load<Sprite>("bg/endgame/endgame button_2");
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoCreateIfNeeded()
    {
        Scene s = SceneManager.GetActiveScene();
        if (s.IsValid() && s.name == "MainMenu")
            return;

        if (FindAnyObjectByType<EndGameSequence>() != null)
            return;

        if (FindAnyObjectByType<PlayerController>() == null)
            return;

        GameObject go = new GameObject("EndGameSequence");
        go.AddComponent<EndGameSequence>();
    }
}
