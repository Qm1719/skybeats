using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// ESC toggles a Craftpix-style pause panel: Retry (reload scene), Choose level (optional scene or placeholder), Quit.
/// Creates its own overlay canvas, <see cref="EventSystem"/>, and <see cref="InputSystemUIInputModule"/> if missing.
/// </summary>
[DisallowMultipleComponent]
public class PauseMenuUI : MonoBehaviour
{
    [Header("Craftpix — Pause folder")]
    [SerializeField] private Sprite _windowSprite;

    [SerializeField] private Sprite _buttonBarSprite;

    [Header("Pause menu button art (baked text)")]
    [Tooltip("Pause menu button sprite #0 from bg/pause menu button.png (usually Resume).")]
    [SerializeField] private Sprite _pauseButton0Sprite;

    [Tooltip("Pause menu button sprite #1 from bg/pause menu button.png (usually Retry).")]
    [SerializeField] private Sprite _pauseButton1Sprite;

    [Tooltip("Pause menu button sprite #2 from bg/pause menu button.png (usually Quit).")]
    [SerializeField] private Sprite _pauseButton2Sprite;

    [Header("Craftpix — button icons (optional, shown left of label)")]
    [SerializeField] private Sprite _retryIconSprite;

    [SerializeField] private Sprite _chooseLevelIconSprite;

    [SerializeField] private Sprite _quitIconSprite;

    [Header("Audio")]
    [Tooltip("Same clip as gameplay music; paused while the menu is open so beats/timeline do not run ahead.")]
    [SerializeField] private AudioSource _gameplayMusic;

    [Header("Level select")]
    [Tooltip("When set, Choose level loads this scene by name (add it to Build Settings). Leave empty for a placeholder message.")]
    [SerializeField] private string _levelSelectSceneName;

    [Header("Layout (1080p reference space)")]
    [SerializeField] private float _windowWidth = 520f;

    [SerializeField] private float _buttonWidth = 400f;

    [SerializeField] private float _buttonHeight = 72f;

    [SerializeField] private float _buttonSpacing = 16f;

    private GameObject _root;
    private float _timeScaleBeforePause;
    private bool _musicWasPlaying;
    private Text _footerText;
    private bool _uiBuilt;
    private Button _resumeButton;
    private bool _forcedGameOverMenu;
    private LifeSystem _life;

    private void Awake()
    {
        EnsureUiBuilt();
        SetRootVisible(false);
    }

    private void OnEnable()
    {
        HookLifeSystem();
    }

    private void OnDisable()
    {
        UnhookLifeSystem();
    }

    private void HookLifeSystem()
    {
        // LifeSystem might be created after this component enables.
        _life = LifeSystem.Instance != null ? LifeSystem.Instance : FindAnyObjectByType<LifeSystem>();
        if (_life != null)
            _life.GameOver += OnGameOver;
    }

    private void UnhookLifeSystem()
    {
        if (_life != null)
            _life.GameOver -= OnGameOver;
        _life = null;
    }

    private void Update()
    {
        if (Keyboard.current == null)
            return;

        if (!Keyboard.current.escapeKey.wasPressedThisFrame)
            return;

        // If the menu is being used as a forced "game over" overlay, don't allow ESC to close it.
        if (_forcedGameOverMenu)
            return;

        TogglePause();
    }

    private void TogglePause()
    {
        if (_root != null && _root.activeSelf)
            ClosePause();
        else
            OpenPause();
    }

    public void OpenPause()
    {
        _forcedGameOverMenu = false;
        EnsureUiBuilt();
        if (_root == null)
            return;

        _timeScaleBeforePause = Time.timeScale;
        Time.timeScale = 0f;
        GamePauseState.SetPaused(true);

        if (_gameplayMusic != null)
        {
            _musicWasPlaying = _gameplayMusic.isPlaying;
            if (_musicWasPlaying)
                _gameplayMusic.Pause();
        }

        if (_footerText != null)
            _footerText.text = string.Empty;

        SetRootVisible(true);
    }

    public void ClosePause()
    {
        if (_forcedGameOverMenu)
            return;

        if (_root != null)
            SetRootVisible(false);

        if (_gameplayMusic != null && _musicWasPlaying)
            _gameplayMusic.UnPause();

        Time.timeScale = _timeScaleBeforePause;
        GamePauseState.SetPaused(false);
    }

    public void OnClickRetry()
    {
        Time.timeScale = 1f;
        GamePauseState.SetPaused(false);
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void OnClickChooseLevel()
    {
        if (!string.IsNullOrEmpty(_levelSelectSceneName))
        {
            Time.timeScale = 1f;
            GamePauseState.SetPaused(false);
            SceneManager.LoadScene(_levelSelectSceneName);
            return;
        }

        if (_footerText != null)
            _footerText.text = "Level select — coming soon.";
    }

    public void OnClickQuit()
    {
        Time.timeScale = 1f;
        GamePauseState.SetPaused(false);
        // In-game "Quit" returns to main menu.
        string scene = !string.IsNullOrEmpty(_levelSelectSceneName) ? _levelSelectSceneName : "MainMenu";
        SceneManager.LoadScene(scene);
    }

    private void SetRootVisible(bool visible)
    {
        if (_root != null)
            _root.SetActive(visible);
    }

    private void EnsureUiBuilt()
    {
        if (_uiBuilt)
            return;

        _uiBuilt = true;
        EnsureEventSystem();

        _root = new GameObject("PauseMenuRoot");
        _root.transform.SetParent(transform, false);

        var canvas = _root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 400;

        var scaler = _root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 1f;

        _root.AddComponent<GraphicRaycaster>();

        GameObject dim = CreateUiObject("Dim", _root.transform);
        StretchFullScreen(dim.GetComponent<RectTransform>());
        var dimImg = dim.AddComponent<Image>();
        dimImg.color = new Color(0f, 0f, 0f, 0.65f);
        dimImg.raycastTarget = true;

        // Full-screen dim only (no window background). Buttons are centered over the dim.
        GameObject content = CreateUiObject("Content", _root.transform);
        var contentRt = content.GetComponent<RectTransform>();
        contentRt.anchorMin = new Vector2(0.5f, 0.5f);
        contentRt.anchorMax = new Vector2(0.5f, 0.5f);
        contentRt.pivot = new Vector2(0.5f, 0.5f);
        contentRt.anchoredPosition = Vector2.zero;
        contentRt.sizeDelta = new Vector2(760f, 700f);

        var vlg = content.AddComponent<VerticalLayoutGroup>();
        vlg.spacing = _buttonSpacing;
        vlg.childAlignment = TextAnchor.UpperCenter;
        vlg.childControlWidth = true;
        vlg.childControlHeight = false;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;
        vlg.padding = new RectOffset(8, 8, 0, 0);

        // Use baked-text pause button sprites if assigned; otherwise fall back to bar+text buttons.
        if (_pauseButton0Sprite != null || _pauseButton1Sprite != null || _pauseButton2Sprite != null)
        {
            _resumeButton = AddSpriteButton(content.transform, "Resume", _pauseButton0Sprite, ClosePause);
            AddSpriteButton(content.transform, "Retry", _pauseButton1Sprite, OnClickRetry);
            AddSpriteButton(content.transform, "Quit", _pauseButton2Sprite, OnClickQuit);
        }
        else
        {
            AddMenuButton(content.transform, "Retry", _retryIconSprite, OnClickRetry);
            AddMenuButton(content.transform, "Choose level", _chooseLevelIconSprite, OnClickChooseLevel);
            AddMenuButton(content.transform, "Quit", _quitIconSprite, OnClickQuit);
        }
    }

    private static void CreateTitle(Transform parent, string line)
    {
        GameObject go = CreateUiObject("Title", parent);
        var le = go.AddComponent<LayoutElement>();
        le.minHeight = 48f;
        le.preferredHeight = 48f;
        var t = go.AddComponent<Text>();
        t.text = line;
        t.alignment = TextAnchor.MiddleCenter;
        t.fontSize = 38;
        t.fontStyle = FontStyle.Bold;
        t.color = new Color(0.75f, 0.95f, 1f, 1f);
        t.raycastTarget = false;
    }

    private void AddMenuButton(Transform parent, string label, Sprite icon, UnityEngine.Events.UnityAction onClick)
    {
        GameObject row = CreateUiObject(label + "Row", parent);
        var rowLe = row.AddComponent<LayoutElement>();
        rowLe.minHeight = _buttonHeight;
        rowLe.preferredHeight = _buttonHeight;

        var h = row.AddComponent<HorizontalLayoutGroup>();
        h.spacing = 14f;
        h.childAlignment = TextAnchor.MiddleCenter;
        h.childControlWidth = false;
        h.childControlHeight = true;
        h.childForceExpandHeight = true;
        h.padding = new RectOffset(12, 12, 4, 4);

        GameObject bar = CreateUiObject(label + "Bar", row.transform);
        var barRt = bar.GetComponent<RectTransform>();
        barRt.sizeDelta = new Vector2(_buttonWidth, _buttonHeight);
        var barImg = bar.AddComponent<Image>();
        barImg.sprite = _buttonBarSprite;
        barImg.type = Image.Type.Simple;
        barImg.preserveAspect = true;
        var barLe = bar.AddComponent<LayoutElement>();
        barLe.minWidth = _buttonWidth;
        barLe.preferredWidth = _buttonWidth;
        barLe.flexibleWidth = 1f;

        var btn = bar.AddComponent<Button>();
        btn.targetGraphic = barImg;
        var cb = btn.colors;
        cb.highlightedColor = new Color(1.1f, 1.1f, 1.1f, 1f);
        cb.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
        btn.colors = cb;
        btn.onClick.AddListener(onClick);

        if (icon != null)
        {
            GameObject iconGo = CreateUiObject(label + "Icon", bar.transform);
            var iconRt = iconGo.GetComponent<RectTransform>();
            iconRt.anchorMin = new Vector2(0f, 0.5f);
            iconRt.anchorMax = new Vector2(0f, 0.5f);
            iconRt.pivot = new Vector2(0f, 0.5f);
            iconRt.anchoredPosition = new Vector2(16f, 0f);
            float s = _buttonHeight * 0.62f;
            iconRt.sizeDelta = new Vector2(s, s);
            var iconImg = iconGo.AddComponent<Image>();
            iconImg.sprite = icon;
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;
        }

        GameObject textGo = CreateUiObject(label + "Text", bar.transform);
        var textRt = textGo.GetComponent<RectTransform>();
        StretchFullScreen(textRt);
        var txt = textGo.AddComponent<Text>();
        txt.text = label;
        txt.alignment = TextAnchor.MiddleCenter;
        txt.fontSize = 26;
        txt.fontStyle = FontStyle.Bold;
        txt.color = Color.white;
        txt.raycastTarget = false;
    }

    private void OnGameOver()
    {
        // Treat game over as a forced pause menu.
        EnsureUiBuilt();
        _forcedGameOverMenu = true;

        if (_root == null)
            return;

        // LifeSystem may already pause time; be robust.
        _timeScaleBeforePause = Time.timeScale;
        Time.timeScale = 0f;
        GamePauseState.SetPaused(true);

        if (_gameplayMusic != null)
        {
            _musicWasPlaying = _gameplayMusic.isPlaying;
            if (_musicWasPlaying)
                _gameplayMusic.Pause();
        }

        // Disable resume/continue.
        if (_resumeButton != null)
        {
            _resumeButton.interactable = false;
            var img = _resumeButton.GetComponent<Image>();
            if (img != null)
                img.color = new Color(1f, 1f, 1f, 0.35f);
        }

        SetRootVisible(true);
    }

    private Button AddSpriteButton(Transform parent, string id, Sprite sprite, UnityEngine.Events.UnityAction onClick)
    {
        GameObject go = CreateUiObject(id + "SpriteButton", parent);
        var le = go.AddComponent<LayoutElement>();
        le.minHeight = 140f;
        le.preferredHeight = 140f;

        var img = go.AddComponent<Image>();
        img.sprite = sprite != null ? sprite : _buttonBarSprite;
        img.preserveAspect = true;
        img.raycastTarget = true;

        var btn = go.AddComponent<Button>();
        btn.targetGraphic = img;
        btn.onClick.AddListener(onClick);
        return btn;
    }

    private static GameObject CreateUiObject(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        go.layer = 5;
        return go;
    }

    private static void StretchFullScreen(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    private void EnsureEventSystem()
    {
        if (FindAnyObjectByType<EventSystem>() != null)
            return;

        GameObject es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
        es.AddComponent<InputSystemUIInputModule>();
    }
}
