using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Top-of-screen level progress bar driven by <see cref="ProgressSystem.Progress01"/>.
/// Uses a horizontal <see cref="Image.FillMethod.Horizontal"/> fill so a capsule-shaped sprite stays rounded on the left while the bar grows.
/// </summary>
[DisallowMultipleComponent]
public class LevelProgressBarUI : MonoBehaviour
{
    [SerializeField] private ProgressSystem _progress;
    [Tooltip("Optional: when the level is frozen via GamePauseState (endgame), the bar can still follow music time.")]
    [SerializeField] private AudioSource _music;

    [Header("Visual")]
    [Tooltip("Capsule / loading-bar style sprite (rounded ends). Craftpix Loading_Bar_1_1 works well.")]
    [SerializeField] private Sprite _barSprite;

    [SerializeField] private Color _trackTint = new Color(0.08f, 0.12f, 0.22f, 0.88f);

    [SerializeField] private Color _fillTint = new Color(0.25f, 0.92f, 1f, 0.95f);

    [Header("Layout (portrait 9:18 — match MainMenu)")]
    [SerializeField] private bool _buildAtRuntime = true;

    [SerializeField] private float _topEdgeInset = 12f;

    [SerializeField] private float _horizontalPadding = 56f;

    [SerializeField] private float _barHeight = 18f;

    [SerializeField] private int _canvasSortOrder = 205;

    private Image _fillImage;
    private bool _built;

    private void Awake()
    {
        if (_progress == null)
            _progress = FindAnyObjectByType<ProgressSystem>();
        if (_music == null)
        {
            GameObject go = GameObject.Find("Music");
            if (go != null)
                _music = go.GetComponent<AudioSource>();
        }

        if (_buildAtRuntime)
            Build();
    }

    private void LateUpdate()
    {
        if (_fillImage == null)
            return;

        // During the endgame freeze we pause the ProgressSystem (it respects GamePauseState),
        // but we still want the bar to keep filling until the song ends.
        if (GamePauseState.IsPaused && _music != null && _music.clip != null && _music.clip.length > 0.01f)
        {
            _fillImage.fillAmount = Mathf.Clamp01(_music.time / _music.clip.length);
            return;
        }

        if (_progress == null)
            return;

        _fillImage.fillAmount = _progress.Progress01;
    }

    private void Build()
    {
        if (_built)
            return;

        _built = true;

        var canvasGo = new GameObject("LevelProgressCanvas", typeof(RectTransform));
        canvasGo.transform.SetParent(transform, false);
        canvasGo.layer = 5;

        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = _canvasSortOrder;

        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 1f;

        canvasGo.AddComponent<GraphicRaycaster>();

        GameObject root = CreateUi("ProgressBarRoot", canvasGo.transform);
        var rootRt = root.GetComponent<RectTransform>();
        rootRt.anchorMin = new Vector2(0f, 1f);
        rootRt.anchorMax = new Vector2(1f, 1f);
        rootRt.pivot = new Vector2(0.5f, 1f);
        rootRt.offsetMin = new Vector2(_horizontalPadding, -(_topEdgeInset + _barHeight));
        rootRt.offsetMax = new Vector2(-_horizontalPadding, -_topEdgeInset);

        GameObject trackGo = CreateUi("Track", root.transform);
        StretchParent(trackGo.GetComponent<RectTransform>());
        var trackImg = trackGo.AddComponent<Image>();
        trackImg.sprite = _barSprite;
        trackImg.type = Image.Type.Simple;
        trackImg.preserveAspect = false;
        trackImg.color = _trackTint;
        trackImg.raycastTarget = false;

        GameObject fillGo = CreateUi("Fill", root.transform);
        StretchParent(fillGo.GetComponent<RectTransform>());
        _fillImage = fillGo.AddComponent<Image>();
        _fillImage.sprite = _barSprite;
        _fillImage.type = Image.Type.Filled;
        _fillImage.fillMethod = Image.FillMethod.Horizontal;
        _fillImage.fillOrigin = (int)Image.OriginHorizontal.Left;
        _fillImage.fillAmount = 0f;
        _fillImage.color = _fillTint;
        _fillImage.preserveAspect = false;
        _fillImage.raycastTarget = false;

        fillGo.transform.SetAsLastSibling();
    }

    private static GameObject CreateUi(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        go.layer = 5;
        return go;
    }

    private static void StretchParent(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }
}
