using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Main menu: Play / Settings / Quit.
/// </summary>
/// <remarks>
/// If you use additive scenes in the editor (MainMenu + SampleScene both open), Unity plays <b>all</b> of them at once.
/// This component unloads every scene except the one it lives in so only the menu runs until you pick Play / a level.
/// </remarks>
[DisallowMultipleComponent]
public class MainMenuUI : MonoBehaviour
{
    [Serializable]
    public class LevelEntry
    {
        public string displayName = "Level 1";

        [Tooltip("Scene must be in Build Settings (File → Build Profiles).")]
        public string sceneName = "SampleScene";
    }

    [Header("Menu art")]
    [Tooltip("Full-screen background image (e.g. bg/menu1.png).")]
    [SerializeField] private Sprite _menuBackgroundSprite;

    [Tooltip("Main button sprite #1 (e.g. button_1).")]
    [SerializeField] private Sprite _mainButton1Sprite;

    [Tooltip("Main button sprite #2 (e.g. button_2).")]
    [SerializeField] private Sprite _mainButton2Sprite;

    [Tooltip("Main button sprite #3 (e.g. button_3).")]
    [SerializeField] private Sprite _mainButton3Sprite;

    [Header("Settings art")]
    [Tooltip("Settings header/button sprite (e.g. setting_button_0).")]
    [SerializeField] private Sprite _settingsHeaderSprite;

    [Tooltip("Difficulty button sprites (e.g. setting_button_0..3).")]
    [SerializeField] private Sprite _difficultyButton0Sprite;
    [SerializeField] private Sprite _difficultyButton1Sprite;
    [SerializeField] private Sprite _difficultyButton2Sprite;
    [SerializeField] private Sprite _difficultyButton3Sprite;

    [Tooltip("Music bar sprite (from music bar and icon.png).")]
    [SerializeField] private Sprite _musicBarSprite;

    [Tooltip("Music icon sprite (from music bar and icon.png).")]
    [SerializeField] private Sprite _musicIconSprite;

    [Tooltip("SFX bar sprite (from sfx bar and icon.png).")]
    [SerializeField] private Sprite _sfxBarSprite;

    [Tooltip("SFX icon sprite (from sfx bar and icon.png).")]
    [SerializeField] private Sprite _sfxIconSprite;

    [Header("Fallback UI (levels/settings)")]
    [SerializeField] private Sprite _windowSprite;
    [SerializeField] private Sprite _buttonBarSprite;
    [SerializeField] private Sprite _settingsIconSprite;
    [SerializeField] private Sprite _quitIconSprite;
    [SerializeField] private Sprite _backIconSprite;

    [Header("Levels")]
    [SerializeField] private List<LevelEntry> _levels = new List<LevelEntry>
    {
        new LevelEntry { displayName = "Level 1", sceneName = "SampleScene" },
    };

    [Header("Canvas (portrait 9:18)")]
    [SerializeField] private Vector2 _referenceResolution = new Vector2(1080f, 1920f);
    [Range(0f, 1f)]
    [SerializeField] private float _matchWidthOrHeight = 1f;

    [Header("Main layout (reference space)")]
    [SerializeField] private float _mainButtonsWidth = 620f;
    [SerializeField] private float _mainButtonHeight = 120f;
    [SerializeField] private float _mainButtonSpacing = 20f;
    [SerializeField] private float _mainButtonsTopOffset = 620f;
    [SerializeField] private int _mainButtonFontSize = 34;

    [Header("Window layout (reference space)")]
    [SerializeField] private float _windowWidth = 680f;
    [SerializeField] private float _windowButtonWidth = 560f;
    [SerializeField] private float _windowButtonHeight = 96f;
    [SerializeField] private float _windowButtonSpacing = 14f;
    [SerializeField] private float _windowIconSize = 56f;
    [SerializeField] private int _windowTitleFontSize = 44;
    [SerializeField] private int _windowSubtitleFontSize = 24;
    [SerializeField] private int _windowButtonFontSize = 30;

    private GameObject _canvasRoot;
    private GameObject _mainWindow;
    private GameObject _settingsWindow;
    private Text _volumeValueText;
    private bool _uiBuilt;
    private CanvasGroup _settingsCanvasGroup;
    private Image _difficulty0Img;
    private Image _difficulty1Img;
    private Image _difficulty2Img;
    private Image _difficulty3Img;
    private Slider _musicSlider;
    private Slider _sfxSlider;

    private static Font _uiFont;

    private const string DefaultTitle = "Rhythm Plane";
    private const string DefaultSubtitle = "Tap to the beat.";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void UnloadGameplayScenesIfMainMenuIsPresent()
    {
        MainMenuUI menu = FindAnyObjectByType<MainMenuUI>();
        if (menu == null)
            return;

        UnloadAllScenesExcept(menu.gameObject.scene);
    }

    private void Awake()
    {
        UnloadAllScenesExcept(gameObject.scene);

        Time.timeScale = 1f;
        GamePauseState.SetPaused(false);
        GameSettings.ApplyMasterVolume();
        EnsureUiBuilt();
        ShowMain();
        StartCoroutine(UnlockMenuInputAfterWarmup());
    }

    private static void UnloadAllScenesExcept(Scene keep)
    {
        if (!keep.IsValid() || !keep.isLoaded)
            return;

        var extra = new List<Scene>();
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            Scene s = SceneManager.GetSceneAt(i);
            if (s.isLoaded && s != keep)
                extra.Add(s);
        }

        for (int i = 0; i < extra.Count; i++)
            SceneManager.UnloadSceneAsync(extra[i]);

        if (SceneManager.GetActiveScene() != keep)
            SceneManager.SetActiveScene(keep);
    }

    private IEnumerator UnlockMenuInputAfterWarmup()
    {
        CanvasGroup cg = _canvasRoot != null ? _canvasRoot.GetComponent<CanvasGroup>() : null;
        if (cg == null)
            yield break;

        cg.interactable = false;
        cg.blocksRaycasts = false;

        yield return null;
        yield return null;

        float wait = 0.2f;
        while (wait > 0f)
        {
            wait -= Time.unscaledDeltaTime;
            yield return null;
        }

        cg.interactable = true;
        cg.blocksRaycasts = true;
    }

    private void ShowMain()
    {
        if (_mainWindow != null)
            _mainWindow.SetActive(true);
        if (_settingsWindow != null)
            _settingsWindow.SetActive(false);
    }

    private void ShowSettings()
    {
        if (_mainWindow != null)
            _mainWindow.SetActive(false);
        if (_settingsWindow != null)
        {
            // Prevent the opening click from immediately hitting the backdrop and closing the overlay.
            if (_settingsCanvasGroup != null)
            {
                _settingsCanvasGroup.interactable = false;
                _settingsCanvasGroup.blocksRaycasts = false;
            }

            _settingsWindow.SetActive(true);
            _settingsWindow.transform.SetAsLastSibling();
        }

        RefreshVolumeLabel();
        RefreshDifficultyVisuals();
        RefreshAudioSliders();
        StartCoroutine(UnlockSettingsInputAfterWarmup());
    }

    private IEnumerator UnlockSettingsInputAfterWarmup()
    {
        if (_settingsCanvasGroup == null)
            yield break;

        _settingsCanvasGroup.interactable = false;
        _settingsCanvasGroup.blocksRaycasts = false;

        yield return null;
        yield return null;

        // Small extra delay helps with touch/mouse-up events.
        float wait = 0.1f;
        while (wait > 0f)
        {
            wait -= Time.unscaledDeltaTime;
            yield return null;
        }

        _settingsCanvasGroup.interactable = true;
        _settingsCanvasGroup.blocksRaycasts = true;
    }

    private void LoadLevelScene(string sceneName)
    {
        if (string.IsNullOrEmpty(sceneName))
        {
            Debug.LogWarning("MainMenuUI: empty scene name.", this);
            return;
        }

        SceneManager.LoadScene(sceneName);
    }

    private void OnClickPlayFirstLevel()
    {
        if (_levels == null || _levels.Count == 0)
        {
            Debug.LogWarning("MainMenuUI: no levels defined.", this);
            return;
        }

        LoadLevelScene(_levels[0].sceneName);
    }

    private void EnsureUiBuilt()
    {
        if (_uiBuilt)
            return;

        _uiBuilt = true;
        EnsureEventSystem();

        // If Enter Play Mode Options disables scene/domain reload, runtime-created UI can persist.
        // Destroy any previous roots so we never stack the old/new settings overlays.
        DestroyIfExists("MainMenuCanvas");
        DestroyIfExists("SettingsOverlay");

        _canvasRoot = new GameObject("MainMenuCanvas");
        _canvasRoot.transform.SetParent(transform, false);

        var canvas = _canvasRoot.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 0;

        var scaler = _canvasRoot.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = _referenceResolution;
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = _matchWidthOrHeight;

        _canvasRoot.AddComponent<GraphicRaycaster>();

        var canvasGroup = _canvasRoot.AddComponent<CanvasGroup>();
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;

        GameObject bg = CreateUiObject("Background", _canvasRoot.transform);
        StretchFullScreen(bg.GetComponent<RectTransform>());
        var bgImg = bg.AddComponent<Image>();
        bgImg.sprite = _menuBackgroundSprite;
        bgImg.color = _menuBackgroundSprite != null ? Color.white : new Color(0.02f, 0.05f, 0.14f, 1f);
        bgImg.preserveAspect = true;
        bgImg.raycastTarget = true;

        _mainWindow = BuildMainMenuRoot(_canvasRoot.transform);

        _settingsWindow = BuildSettingsOverlay(_canvasRoot.transform);

        _settingsWindow.SetActive(false);
    }

    private GameObject BuildSettingsOverlay(Transform parent)
    {
        // Dedicated overlay canvas so it always appears (and dims) above the menu art.
        DestroyIfExists("SettingsOverlay");
        GameObject root = new GameObject("SettingsOverlay", typeof(RectTransform));
        root.layer = 5;
        root.transform.SetParent(transform, false);
        var rootRt = root.GetComponent<RectTransform>();
        rootRt.anchorMin = Vector2.zero;
        rootRt.anchorMax = Vector2.one;
        rootRt.offsetMin = Vector2.zero;
        rootRt.offsetMax = Vector2.zero;

        var canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;
        var scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = _referenceResolution;
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = _matchWidthOrHeight;
        root.AddComponent<GraphicRaycaster>();

        _settingsCanvasGroup = root.AddComponent<CanvasGroup>();
        _settingsCanvasGroup.interactable = false;
        _settingsCanvasGroup.blocksRaycasts = false;

        // Backdrop that closes when clicking outside the panel.
        var backdropImg = root.AddComponent<Image>();
        backdropImg.color = new Color(0f, 0f, 0f, 0.72f);
        backdropImg.raycastTarget = true;
        var backdropBtn = root.AddComponent<Button>();
        backdropBtn.targetGraphic = backdropImg;
        backdropBtn.onClick.AddListener(ShowMain);

        // Center panel (blocks clicks so backdrop doesn't close).
        GameObject panel = CreateUiObject("Panel", root.transform);
        var panelRt = panel.GetComponent<RectTransform>();
        panelRt.anchorMin = new Vector2(0.5f, 0.5f);
        panelRt.anchorMax = new Vector2(0.5f, 0.5f);
        panelRt.pivot = new Vector2(0.5f, 0.5f);
        // Slight left bias (matches background art composition).
        panelRt.anchoredPosition = new Vector2(0f, 0f);
        // Wider so the audio bars sit comfortably inside the box.
        panelRt.sizeDelta = new Vector2(960f, 720f);

        var panelImg = panel.AddComponent<Image>();
        panelImg.color = new Color(0f, 0f, 0f, 0.25f);
        panelImg.raycastTarget = true;

        var v = panel.AddComponent<VerticalLayoutGroup>();
        v.childAlignment = TextAnchor.UpperCenter;
        // v.childControlWidth = true;
        // v.childControlHeight = false;
        // v.childForceExpandWidth = true;
        // v.childForceExpandHeight = false;
        v.spacing = 18f;
        v.padding = new RectOffset(24, 24, 22, 22);

        // Header sprite removed: your `setting_button.png` is the difficulty buttons sheet,
        // so using it as a header just shows one of the difficulty labels.

        // Difficulty buttons (4).
        // Use a 2x2 grid so nothing overflows/clips on narrow screens.
        GameObject diffGrid = CreateUiObject("DifficultyGrid", panel.transform);
        var diffLe = diffGrid.AddComponent<LayoutElement>();
        diffLe.minHeight = 320f;
        diffLe.preferredHeight = 320f;

        var grid = diffGrid.AddComponent<GridLayoutGroup>();
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 2;
        grid.spacing = new Vector2(18f, 18f);
        grid.startAxis = GridLayoutGroup.Axis.Horizontal;
        grid.startCorner = GridLayoutGroup.Corner.UpperLeft;
        grid.childAlignment = TextAnchor.MiddleCenter;
        grid.cellSize = new Vector2(470f, 140f);

        _difficulty0Img = AddDifficultyButton(diffGrid.transform, "Diff0", _difficultyButton0Sprite, GameSettings.Difficulty.Easy);
        _difficulty1Img = AddDifficultyButton(diffGrid.transform, "Diff1", _difficultyButton1Sprite, GameSettings.Difficulty.Medium);
        _difficulty2Img = AddDifficultyButton(diffGrid.transform, "Diff2", _difficultyButton2Sprite, GameSettings.Difficulty.Hard);
        _difficulty3Img = AddDifficultyButton(diffGrid.transform, "Diff3", _difficultyButton3Sprite, GameSettings.Difficulty.Asian);

        // Note: your blue bar art corresponds to MUSIC, orange to SFX.
        _musicSlider = AddAudioSliderRow(panel.transform, "Music", _musicBarSprite, _musicIconSprite, GameSettings.MusicVolume, v01 =>
        {
            GameSettings.MusicVolume = v01;
        });

        _sfxSlider = AddAudioSliderRow(panel.transform, "SFX", _sfxBarSprite, _sfxIconSprite, GameSettings.SfxVolume, v01 =>
        {
            GameSettings.SfxVolume = v01;
        });

        // Prevent panel clicks from falling through to backdrop button.
        var blocker = panel.AddComponent<Button>();
        blocker.targetGraphic = panelImg;
        blocker.onClick.AddListener(() => { });

        return root;
    }

    private void DestroyIfExists(string name)
    {
        Transform t = transform.Find(name);
        if (t == null)
            return;

        if (Application.isPlaying)
            Destroy(t.gameObject);
        else
            DestroyImmediate(t.gameObject);
    }

    private Slider AddAudioSliderRow(
        Transform parent,
        string name,
        Sprite barSprite,
        Sprite iconSprite,
        float initialValue01,
        UnityEngine.Events.UnityAction<float> onChanged)
    {
        GameObject row = CreateUiObject(name + "Row", parent);
        var le = row.AddComponent<LayoutElement>();
        // le.minHeight = 220f;
        // le.preferredHeight = 220f;
        // le.minWidth = 680f;
        // le.preferredWidth = 680f;

        var h = row.AddComponent<HorizontalLayoutGroup>();
        h.childAlignment = TextAnchor.MiddleLeft;
        // h.childControlWidth = false;
        // h.childControlHeight = true;
        // h.childForceExpandWidth = false;
        // h.childForceExpandHeight = false;
        h.spacing = 16f;
        h.padding = new RectOffset(8, 8, 0, 0);

        if (iconSprite != null)
        {
            GameObject iconGo = CreateUiObject("Icon", row.transform);
            var iconLe = iconGo.AddComponent<LayoutElement>();
            // Slightly smaller icons.
            iconLe.minWidth = 110f;
            iconLe.preferredWidth = 110f;
            iconLe.minHeight = 110f;
            iconLe.preferredHeight = 110f;
            var iconImg = iconGo.AddComponent<Image>();
            iconImg.sprite = iconSprite;
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;
        }

        GameObject sliderGo = CreateUiObject("Slider", row.transform);
        var sliderLe = sliderGo.AddComponent<LayoutElement>();
        // Longer bars.
        sliderLe.minWidth = 600f;
        sliderLe.preferredWidth = 940f;
        sliderLe.minHeight = 160f;
        sliderLe.preferredHeight = 160f;

        var slider = sliderGo.AddComponent<Slider>();
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.wholeNumbers = false;
        slider.direction = Slider.Direction.LeftToRight;

        // Background (track)
        GameObject bgGo = CreateUiObject("Background", sliderGo.transform);
        StretchFullScreen(bgGo.GetComponent<RectTransform>());
        var bgImg = bgGo.AddComponent<Image>();
        bgImg.sprite = barSprite != null ? barSprite : _buttonBarSprite;
        bgImg.preserveAspect = true;
        bgImg.raycastTarget = true;

        // Fill Area + Fill (Slider will resize fillRect).
        GameObject fillAreaGo = CreateUiObject("Fill Area", sliderGo.transform);
        StretchFullScreen(fillAreaGo.GetComponent<RectTransform>());

        GameObject fillGo = CreateUiObject("Fill", fillAreaGo.transform);
        var fillRt = fillGo.GetComponent<RectTransform>();
        fillRt.anchorMin = new Vector2(0f, 0f);
        fillRt.anchorMax = new Vector2(1f, 1f);
        fillRt.offsetMin = Vector2.zero;
        fillRt.offsetMax = Vector2.zero;

        var fillImg = fillGo.AddComponent<Image>();
        fillImg.sprite = barSprite != null ? barSprite : _buttonBarSprite;
        fillImg.preserveAspect = true;
        fillImg.color = new Color(1f, 1f, 1f, 0.45f);
        fillImg.raycastTarget = false;

        // Invisible handle area (keeps dragging stable).
        GameObject handleAreaGo = CreateUiObject("Handle Slide Area", sliderGo.transform);
        StretchFullScreen(handleAreaGo.GetComponent<RectTransform>());
        GameObject handleGo = CreateUiObject("Handle", handleAreaGo.transform);
        var handleRt = handleGo.GetComponent<RectTransform>();
        handleRt.anchorMin = new Vector2(0f, 0.5f);
        handleRt.anchorMax = new Vector2(0f, 0.5f);
        handleRt.pivot = new Vector2(0.5f, 0.5f);
        handleRt.sizeDelta = new Vector2(10f, 10f);

        var handleImg = handleGo.AddComponent<Image>();
        handleImg.color = new Color(1f, 1f, 1f, 0.0001f);
        handleImg.raycastTarget = true;

        slider.targetGraphic = handleImg;
        slider.fillRect = fillRt;
        slider.handleRect = handleRt;

        slider.SetValueWithoutNotify(Mathf.Clamp01(initialValue01));
        slider.onValueChanged.AddListener(v01 =>
        {
            onChanged?.Invoke(v01);
        });

        return slider;
    }

    private void RefreshAudioSliders()
    {
        if (_musicSlider != null)
            _musicSlider.SetValueWithoutNotify(GameSettings.MusicVolume);
        if (_sfxSlider != null)
            _sfxSlider.SetValueWithoutNotify(GameSettings.SfxVolume);
    }

    private Image AddDifficultyButton(Transform parent, string name, Sprite sprite, GameSettings.Difficulty difficulty)
    {
        if (sprite == null)
            return null;

        GameObject go = CreateUiObject(name, parent);
        var img = go.AddComponent<Image>();
        img.sprite = sprite;
        img.preserveAspect = true;
        img.raycastTarget = true;

        var btn = go.AddComponent<Button>();
        btn.targetGraphic = img;
        btn.onClick.AddListener(() =>
        {
            GameSettings.CurrentDifficulty = difficulty;
            RefreshDifficultyVisuals();
        });

        return img;
    }

    private void RefreshDifficultyVisuals()
    {
        Color on = Color.white;
        Color off = new Color(1f, 1f, 1f, 0.45f);

        GameSettings.Difficulty d = GameSettings.CurrentDifficulty;
        if (_difficulty0Img != null) _difficulty0Img.color = d == GameSettings.Difficulty.Easy ? on : off;
        if (_difficulty1Img != null) _difficulty1Img.color = d == GameSettings.Difficulty.Medium ? on : off;
        if (_difficulty2Img != null) _difficulty2Img.color = d == GameSettings.Difficulty.Hard ? on : off;
        if (_difficulty3Img != null) _difficulty3Img.color = d == GameSettings.Difficulty.Asian ? on : off;
    }

    private GameObject BuildMainMenuRoot(Transform parent)
    {
        GameObject root = CreateUiObject("MainRoot", parent);
        var rt = root.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        // Buttons stack
        GameObject stack = CreateUiObject("Buttons", root.transform);
        var stackRt = stack.GetComponent<RectTransform>();
        stackRt.anchorMin = new Vector2(0.5f, 1f);
        stackRt.anchorMax = new Vector2(0.5f, 1f);
        stackRt.pivot = new Vector2(0.5f, 1f);
        stackRt.anchoredPosition = new Vector2(0f, -_mainButtonsTopOffset);
        stackRt.sizeDelta = new Vector2(_mainButtonsWidth, 0f);

        var v = stack.AddComponent<VerticalLayoutGroup>();
        v.spacing = _mainButtonSpacing;
        v.childAlignment = TextAnchor.UpperCenter;
        // v.childControlWidth = true;
        // v.childControlHeight = false;
        // v.childForceExpandWidth = true;
        // v.childForceExpandHeight = false;
        v.padding = new RectOffset(0, 0, 0, 0);

        // These sprites already contain text (Play / Setting / Quit).
        AddMainSpriteButton(stack.transform, _mainButton1Sprite, OnClickPlayFirstLevel);
        AddMainSpriteButton(stack.transform, _mainButton2Sprite, ShowSettings);
        AddMainSpriteButton(stack.transform, _mainButton3Sprite, OnClickQuit);

        return root;
    }

    private GameObject BuildMenuWindow(string id, Transform parent, string title, string subtitle, Action<Transform> buildContent)
    {
        GameObject window = CreateUiObject(id + "Window", parent);
        var winRt = window.GetComponent<RectTransform>();
        winRt.anchorMin = new Vector2(0.5f, 0.5f);
        winRt.anchorMax = new Vector2(0.5f, 0.5f);
        winRt.pivot = new Vector2(0.5f, 0.5f);
        winRt.anchoredPosition = Vector2.zero;
        float aspect = _windowSprite != null ? _windowSprite.rect.height / Mathf.Max(1f, _windowSprite.rect.width) : 1.1f;
        winRt.sizeDelta = new Vector2(_windowWidth, _windowWidth * aspect);

        var winImg = window.AddComponent<Image>();
        winImg.sprite = _windowSprite;
        winImg.preserveAspect = true;
        winImg.raycastTarget = false;

        GameObject content = CreateUiObject("Content", window.transform);
        var contentRt = content.GetComponent<RectTransform>();
        contentRt.anchorMin = new Vector2(0.06f, 0.12f);
        contentRt.anchorMax = new Vector2(0.94f, 0.88f);
        contentRt.offsetMin = Vector2.zero;
        contentRt.offsetMax = Vector2.zero;

        var vlg = content.AddComponent<VerticalLayoutGroup>();
        vlg.spacing = _windowButtonSpacing;
        vlg.childAlignment = TextAnchor.UpperCenter;
        // vlg.childControlWidth = true;
        // vlg.childControlHeight = false;
        // vlg.childForceExpandWidth = true;
        // vlg.childForceExpandHeight = false;
        vlg.padding = new RectOffset(12, 12, 8, 12);

        CreateHeader(content.transform, title, subtitle);
        buildContent(content.transform);

        return window;
    }

    private void AddVolumeRow(Transform parent)
    {
        GameObject row = CreateUiObject("VolumeRow", parent);
        var rowLe = row.AddComponent<LayoutElement>();
        rowLe.minHeight = 100f;
        rowLe.preferredHeight = 100f;

        var v = row.AddComponent<VerticalLayoutGroup>();
        v.spacing = 10f;
        v.childAlignment = TextAnchor.UpperCenter;
        // v.childControlWidth = true;
        // v.childControlHeight = false;
        v.padding = new RectOffset(12, 12, 4, 4);

        GameObject capGo = CreateUiObject("VolCaption", row.transform);
        var capLe = capGo.AddComponent<LayoutElement>();
        capLe.minHeight = 28f;
        var capTxt = capGo.AddComponent<Text>();
        ApplyUiText(capTxt, "Master volume", TextAnchor.MiddleCenter, _windowSubtitleFontSize, FontStyle.Normal);
        capTxt.color = new Color(0.85f, 0.93f, 1f, 1f);

        GameObject controls = CreateUiObject("VolControls", row.transform);
        var ctrlLe = controls.AddComponent<LayoutElement>();
        ctrlLe.minHeight = 60f;
        ctrlLe.preferredHeight = 60f;
        var h = controls.AddComponent<HorizontalLayoutGroup>();
        h.spacing = 16f;
        h.childAlignment = TextAnchor.MiddleCenter;
        // h.childControlWidth = false;
        // h.childControlHeight = true;
        h.childForceExpandHeight = true;
        h.padding = new RectOffset(8, 8, 0, 0);

        AddCompactBarButton(controls.transform, "−", () =>
        {
            GameSettings.MasterVolume = Mathf.Max(0f, GameSettings.MasterVolume - 0.1f);
            RefreshVolumeLabel();
        });

        GameObject valGo = CreateUiObject("VolValue", controls.transform);
        var valLe = valGo.AddComponent<LayoutElement>();
        valLe.minWidth = 120f;
        valLe.preferredWidth = 160f;
        valLe.flexibleWidth = 1f;
        _volumeValueText = valGo.AddComponent<Text>();
        ApplyUiText(_volumeValueText, "100%", TextAnchor.MiddleCenter, _windowButtonFontSize, FontStyle.Bold);
        _volumeValueText.color = Color.white;
        RefreshVolumeLabel();

        AddCompactBarButton(controls.transform, "+", () =>
        {
            GameSettings.MasterVolume = Mathf.Min(1f, GameSettings.MasterVolume + 0.1f);
            RefreshVolumeLabel();
        });
    }

    private void RefreshVolumeLabel()
    {
        if (_volumeValueText != null)
            _volumeValueText.text = $"{Mathf.RoundToInt(GameSettings.MasterVolume * 100f)}%";
    }

    private void AddCompactBarButton(Transform parent, string label, UnityEngine.Events.UnityAction onClick)
    {
        GameObject bar = CreateUiObject(label + "Mini", parent);
        var barLe = bar.AddComponent<LayoutElement>();
        barLe.minWidth = 80f;
        barLe.preferredWidth = 80f;
        var barImg = bar.AddComponent<Image>();
        barImg.sprite = _buttonBarSprite;
        barImg.preserveAspect = true;
        var btn = bar.AddComponent<Button>();
        btn.targetGraphic = barImg;
        btn.onClick.AddListener(onClick);

        GameObject textGo = CreateUiObject("Txt", bar.transform);
        StretchFullScreen(textGo.GetComponent<RectTransform>());
        var txt = textGo.AddComponent<Text>();
        ApplyUiText(txt, label, TextAnchor.MiddleCenter, 34, FontStyle.Bold);
        txt.color = Color.white;
    }

    private void OnClickQuit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void CreateHeader(Transform parent, string title, string subtitle)
    {
        GameObject titleGo = CreateUiObject("Title", parent);
        var tLe = titleGo.AddComponent<LayoutElement>();
        tLe.minHeight = 56f;
        tLe.preferredHeight = 56f;
        var t = titleGo.AddComponent<Text>();
        ApplyUiText(t, title, TextAnchor.MiddleCenter, _windowTitleFontSize, FontStyle.Bold);
        t.color = new Color(0.75f, 0.95f, 1f, 1f);

        if (!string.IsNullOrEmpty(subtitle))
        {
            GameObject subGo = CreateUiObject("Subtitle", parent);
            var sLe = subGo.AddComponent<LayoutElement>();
            sLe.minHeight = 40f;
            sLe.preferredHeight = 40f;
            var st = subGo.AddComponent<Text>();
            ApplyUiText(st, subtitle, TextAnchor.MiddleCenter, _windowSubtitleFontSize, FontStyle.Normal);
            st.color = new Color(0.55f, 0.78f, 0.95f, 0.95f);
        }
    }

    private void AddMenuButton(Transform parent, string label, Sprite icon, UnityEngine.Events.UnityAction onClick)
    {
        GameObject bar = CreateUiObject(label + "Bar", parent);
        var barLe = bar.AddComponent<LayoutElement>();
        barLe.minHeight = _windowButtonHeight;
        barLe.preferredHeight = _windowButtonHeight;
        barLe.minWidth = _windowButtonWidth;
        barLe.flexibleWidth = 1f;

        var barImg = bar.AddComponent<Image>();
        barImg.sprite = _buttonBarSprite;
        barImg.type = Image.Type.Simple;
        barImg.preserveAspect = true;

        var btn = bar.AddComponent<Button>();
        btn.targetGraphic = barImg;
        var cb = btn.colors;
        cb.highlightedColor = new Color(1.05f, 1.05f, 1.05f, 1f);
        cb.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
        btn.colors = cb;
        btn.onClick.AddListener(onClick);

        GameObject inner = CreateUiObject("Inner", bar.transform);
        StretchFullScreen(inner.GetComponent<RectTransform>());
        var h = inner.AddComponent<HorizontalLayoutGroup>();
        h.padding = new RectOffset(20, 24, 8, 8);
        h.spacing = 14f;
        h.childAlignment = TextAnchor.MiddleLeft;
        // h.childControlWidth = true;
        // h.childControlHeight = true;
        // h.childForceExpandHeight = true;
        // h.childForceExpandWidth = false;

        if (icon != null)
        {
            GameObject iconGo = CreateUiObject("Icon", inner.transform);
            var iconLe = iconGo.AddComponent<LayoutElement>();
            float sz = Mathf.Min(_windowIconSize, _windowButtonHeight - 16f);
            iconLe.preferredWidth = sz;
            iconLe.preferredHeight = sz;
            iconLe.minWidth = sz;
            iconLe.minHeight = sz;
            var iconImg = iconGo.AddComponent<Image>();
            iconImg.sprite = icon;
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;
        }

        GameObject textGo = CreateUiObject("Txt", inner.transform);
        var textLe = textGo.AddComponent<LayoutElement>();
        textLe.flexibleWidth = 1f;
        textLe.minWidth = 80f;
        var txt = textGo.AddComponent<Text>();
        ApplyUiText(txt, label, TextAnchor.MiddleLeft, _windowButtonFontSize, FontStyle.Bold);
        txt.color = Color.white;
    }

    private void AddMainSpriteButton(Transform parent, Sprite sprite, UnityEngine.Events.UnityAction onClick)
    {
        GameObject bar = CreateUiObject((sprite != null ? sprite.name : "MainButton") + "Main", parent);
        var le = bar.AddComponent<LayoutElement>();
        le.minHeight = _mainButtonHeight;
        le.preferredHeight = _mainButtonHeight;
        le.minWidth = _mainButtonsWidth;
        le.preferredWidth = _mainButtonsWidth;
        le.flexibleWidth = 1f;

        var img = bar.AddComponent<Image>();
        img.sprite = sprite != null ? sprite : _buttonBarSprite;
        img.preserveAspect = true;
        img.raycastTarget = true;

        var btn = bar.AddComponent<Button>();
        btn.targetGraphic = img;
        btn.onClick.AddListener(onClick);
    }

    private static void ApplyUiText(Text t, string text, TextAnchor anchor, int size, FontStyle style)
    {
        t.font = GetUiFont();
        t.text = text;
        t.alignment = anchor;
        t.fontSize = size;
        t.fontStyle = style;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Truncate;
        t.raycastTarget = false;
    }

    private static Font GetUiFont()
    {
        if (_uiFont != null)
            return _uiFont;

        _uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        return _uiFont;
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
