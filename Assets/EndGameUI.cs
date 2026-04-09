using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Simple endgame overlay UI (runtime-built) that shows results and three sprite buttons.
/// Designed for portrait 9:18.
/// </summary>
[DisallowMultipleComponent]
public class EndGameUI : MonoBehaviour
{
    [Header("Sprites (assign in inspector or via Resources)")]
    [SerializeField] private Sprite _topArtSprite;       // e.g. endgame screen_0
    [SerializeField] private Sprite _panelSprite;        // e.g. endgame screen_2
    [SerializeField] private Sprite _rankStarSprite;     // unused: star is baked into panel art
    [SerializeField] private Sprite _coinIconSprite;     // endgame sprites_0
    [SerializeField] private Sprite _timeIconSprite;     // endgame sprites_3
    [SerializeField] private Sprite _livesIconSprite;    // endgame sprites_2
    [SerializeField] private Sprite _nextButtonSprite;   // endgame button_0
    [SerializeField] private Sprite _replayButtonSprite; // endgame button_1
    [SerializeField] private Sprite _quitButtonSprite;   // endgame button_2

    [Header("Scene flow")]
    [SerializeField] private string _replaySceneName = "SampleScene";
    [SerializeField] private string _menuSceneName = "MainMenu";

    [Header("Layout (manual tweak-friendly)")]
    [SerializeField] private Vector2 _panelSize = new Vector2(900f, 750f);
    [SerializeField] private Vector2 _panelPos = new Vector2(0f, -200f);
    [SerializeField] private Vector2 _topArtSize = new Vector2(900f, 640f);
    [SerializeField] private Vector2 _topArtPos = new Vector2(0f, -60f);

    [SerializeField] private Vector2 _rankTextPos = new Vector2(0f, 160f);
    [SerializeField] private int _rankFontSize = 120;

    [SerializeField] private Vector2 _coinsTextPos = new Vector2(0f, 0f);
    [SerializeField] private Vector2 _timeTextPos = new Vector2(0f, -100f);
    [SerializeField] private Vector2 _livesLostTextPos = new Vector2(0f, -200f);
    [SerializeField] private int _statFontSize = 58;
    [SerializeField] private Vector2 _statIconSize = new Vector2(64f, 64f);
    [SerializeField] private float _statIconSpacing = 14f;
    [SerializeField] private Vector3 _coinsIconScale = new Vector3(2.5f, 2.5f, 1f);
    [SerializeField] private Vector3 _timeIconScale = new Vector3(1.3f, 1.3f, 1f);
    [SerializeField] private Vector3 _livesIconScale = new Vector3(2f, 2f, 1f);

    [SerializeField] private Vector2 _buttonsRowPos = new Vector2(0f, 50f);
    [SerializeField] private Vector2 _buttonSize = new Vector2(260f, 240f);
    [SerializeField] private float _buttonSpacing = 44f;

    private CanvasGroup _cg;
    private Text _rankText;
    private Text _coinsText;
    private Text _timeText;
    private Text _livesLostText;

    private bool _built;

    public void ConfigureSprites(
        Sprite topArt,
        Sprite panel,
        Sprite rankStar,
        Sprite nextButton,
        Sprite replayButton,
        Sprite quitButton)
    {
        _topArtSprite = topArt != null ? topArt : _topArtSprite;
        _panelSprite = panel != null ? panel : _panelSprite;
        _rankStarSprite = rankStar != null ? rankStar : _rankStarSprite;
        _nextButtonSprite = nextButton != null ? nextButton : _nextButtonSprite;
        _replayButtonSprite = replayButton != null ? replayButton : _replayButtonSprite;
        _quitButtonSprite = quitButton != null ? quitButton : _quitButtonSprite;

        // If already built, allow a manual rebuild to reflect sprite changes.
    }

    public void Show(EndGameResults results)
    {
        BuildIfNeeded();
        ApplyResults(results);

        _cg.alpha = 1f;
        _cg.interactable = true;
        _cg.blocksRaycasts = true;
    }

    public void Hide()
    {
        if (_cg == null)
            return;
        _cg.alpha = 0f;
        _cg.interactable = false;
        _cg.blocksRaycasts = false;
    }

    private void Awake()
    {
        // Force-hide first so if UI building throws (eg missing built-in font),
        // the overlay never flashes or stays visible.
        _cg = GetComponent<CanvasGroup>();
        if (_cg == null) _cg = gameObject.AddComponent<CanvasGroup>();
        _cg.alpha = 0f;
        _cg.interactable = false;
        _cg.blocksRaycasts = false;

        try
        {
            BuildIfNeeded();
        }
        catch (Exception e)
        {
            Debug.LogError($"EndGameUI: failed to build UI: {e.GetType().Name}: {e.Message}", this);
            // Keep hidden; user can fix fonts/sprites and rebuild via context menu.
        }
    }

    [ContextMenu("Rebuild UI")]
    public void RebuildNow()
    {
        _built = false;
        foreach (Transform c in transform)
            Destroy(c.gameObject);
        BuildIfNeeded();
    }

    private void BuildIfNeeded()
    {
        if (_built)
            return;

        _built = true;

        // Root should be on UI layer.
        gameObject.layer = 5;

        var canvas = GetComponent<Canvas>();
        if (canvas == null) canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 200;

        var scaler = GetComponent<CanvasScaler>();
        if (scaler == null) scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        scaler.matchWidthOrHeight = 1f;

        if (GetComponent<GraphicRaycaster>() == null)
            gameObject.AddComponent<GraphicRaycaster>();

        _cg = GetComponent<CanvasGroup>();
        if (_cg == null) _cg = gameObject.AddComponent<CanvasGroup>();

        // Dim backdrop
        GameObject backdrop = CreateUi("Backdrop", transform);
        var backdropImg = backdrop.AddComponent<Image>();
        backdropImg.color = new Color(0f, 0f, 0f, 0.65f);
        var backdropRt = backdrop.GetComponent<RectTransform>();
        StretchFull(backdropRt);

        // Top art
        if (_topArtSprite != null)
        {
            GameObject top = CreateUi("TopArt", transform);
            var img = top.AddComponent<Image>();
            img.sprite = _topArtSprite;
            img.preserveAspect = true;
            var rt = top.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = _topArtPos;
            rt.sizeDelta = _topArtSize;
        }

        // Panel
        GameObject panel = CreateUi("Panel", transform);
        var panelImg = panel.AddComponent<Image>();
        panelImg.sprite = _panelSprite;
        panelImg.preserveAspect = true;
        var panelRt = panel.GetComponent<RectTransform>();
        panelRt.anchorMin = new Vector2(0.5f, 0.5f);
        panelRt.anchorMax = new Vector2(0.5f, 0.5f);
        panelRt.pivot = new Vector2(0.5f, 0.5f);
        panelRt.anchoredPosition = _panelPos;
        panelRt.sizeDelta = _panelSize;

        _rankText = CreateText(panel.transform, "RankText", _rankFontSize, _rankTextPos, TextAnchor.MiddleCenter);
        _coinsText = CreateIconTextRow(panel.transform, "CoinsRow", _coinIconSprite, _statIconSize, _coinsIconScale, _statIconSpacing, _statFontSize, _coinsTextPos);
        _timeText = CreateIconTextRow(panel.transform, "TimeRow", _timeIconSprite, _statIconSize, _timeIconScale, _statIconSpacing, _statFontSize, _timeTextPos);
        _livesLostText = CreateIconTextRow(panel.transform, "LivesRow", _livesIconSprite, _statIconSize, _livesIconScale, _statIconSpacing, _statFontSize, _livesLostTextPos);

        // Buttons row
        GameObject row = CreateUi("ButtonsRow", transform);
        var rowRt = row.GetComponent<RectTransform>();
        rowRt.anchorMin = rowRt.anchorMax = new Vector2(0.5f, 0f);
        rowRt.pivot = new Vector2(0.5f, 0f);
        rowRt.anchoredPosition = _buttonsRowPos;
        rowRt.sizeDelta = new Vector2(1080f, _buttonSize.y);

        float totalW = _buttonSize.x * 3f + _buttonSpacing * 2f;
        float startX = -totalW * 0.5f + _buttonSize.x * 0.5f;

        CreateSpriteButton(row.transform, "NextLevel", _nextButtonSprite, new Vector2(startX + 0f * (_buttonSize.x + _buttonSpacing), 0f), _buttonSize, OnClickNext);
        CreateSpriteButton(row.transform, "Replay", _replayButtonSprite, new Vector2(startX + 1f * (_buttonSize.x + _buttonSpacing), 0f), _buttonSize, OnClickReplay);
        CreateSpriteButton(row.transform, "Quit", _quitButtonSprite, new Vector2(startX + 2f * (_buttonSize.x + _buttonSpacing), 0f), _buttonSize, OnClickQuit);
    }

    private void ApplyResults(EndGameResults r)
    {
        if (_rankText != null) _rankText.text = r.Rank;
        if (_coinsText != null) _coinsText.text = $"Coins: {r.Coins}";
        if (_timeText != null) _timeText.text = $"Time: {FormatSeconds(r.TimeSeconds)}";
        if (_livesLostText != null) _livesLostText.text = $"Lives lost: {r.LivesLost}";
    }

    private static string FormatSeconds(float seconds)
    {
        seconds = Mathf.Max(0f, seconds);
        int total = Mathf.RoundToInt(seconds);
        int m = total / 60;
        int s = total % 60;
        return $"{m:00}:{s:00}";
    }

    private void OnClickNext()
    {
        // For now same as replay.
        OnClickReplay();
    }

    private void OnClickReplay()
    {
        Time.timeScale = 1f;
        GamePauseState.SetPaused(false);
        GameOverInputBlocker.BlockInput = false;
        SceneManager.LoadScene(_replaySceneName);
    }

    private void OnClickQuit()
    {
        Time.timeScale = 1f;
        GamePauseState.SetPaused(false);
        GameOverInputBlocker.BlockInput = false;
        SceneManager.LoadScene(_menuSceneName);
    }

    private static GameObject CreateUi(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.layer = 5;
        go.transform.SetParent(parent, false);
        return go;
    }

    private static void StretchFull(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    private static Text CreateText(Transform parent, string name, int fontSize, Vector2 pos, TextAnchor anchor)
    {
        GameObject go = CreateUi(name, parent);
        var t = go.AddComponent<Text>();
        // Unity versions differ in built-in font names; try a few safe defaults.
        t.font =
            Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf") ??
            Resources.GetBuiltinResource<Font>("Arial.ttf");
        t.fontSize = fontSize;
        t.color = Color.white;
        t.alignment = anchor;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;

        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(900f, fontSize * 1.3f);
        return t;
    }

    private static void CreateSpriteButton(Transform parent, string name, Sprite sprite, Vector2 pos, Vector2 size, UnityEngine.Events.UnityAction onClick)
    {
        GameObject go = CreateUi(name, parent);
        var img = go.AddComponent<Image>();
        img.sprite = sprite;
        img.preserveAspect = true;

        var btn = go.AddComponent<Button>();
        btn.targetGraphic = img;
        btn.onClick.AddListener(onClick);

        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
    }

    private static Text CreateIconTextRow(
        Transform parent,
        string name,
        Sprite iconSprite,
        Vector2 iconSize,
        Vector3 iconLocalScale,
        float spacing,
        int fontSize,
        Vector2 anchoredPos)
    {
        GameObject row = CreateUi(name, parent);
        var rt = row.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = new Vector2(900f, Mathf.Max(90f, fontSize * 1.4f));

        var h = row.AddComponent<HorizontalLayoutGroup>();
        h.childAlignment = TextAnchor.MiddleCenter;
        h.spacing = Mathf.Max(0f, spacing);
        h.childControlWidth = false;
        h.childControlHeight = false;
        h.childForceExpandWidth = false;
        h.childForceExpandHeight = false;

        if (iconSprite != null)
        {
            GameObject iconGo = CreateUi("Icon", row.transform);
            var img = iconGo.AddComponent<Image>();
            img.sprite = iconSprite;
            img.preserveAspect = true;
            img.raycastTarget = false;
            iconGo.transform.localScale = iconLocalScale;

            var iconRt = iconGo.GetComponent<RectTransform>();
            iconRt.sizeDelta = iconSize;

            var le = iconGo.AddComponent<LayoutElement>();
            le.preferredWidth = iconSize.x;
            le.preferredHeight = iconSize.y;
        }

        GameObject textGo = CreateUi("Text", row.transform);
        var t = textGo.AddComponent<Text>();
        t.font =
            Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf") ??
            Resources.GetBuiltinResource<Font>("Arial.ttf");
        t.fontSize = fontSize;
        t.color = Color.white;
        t.alignment = TextAnchor.MiddleCenter;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;

        var textRt = textGo.GetComponent<RectTransform>();
        textRt.sizeDelta = new Vector2(700f, fontSize * 1.3f);

        return t;
    }
}

[Serializable]
public struct EndGameResults
{
    public string Rank;
    public int Coins;
    public float TimeSeconds;
    public int LivesLost;
}

