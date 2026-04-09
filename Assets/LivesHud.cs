using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Screen HUD: shows remaining lives as plane icons (same sprite as the player), tilted for a cockpit-style readout.
/// Subscribes to <see cref="LifeSystem.LivesChanged"/>; can build its Canvas at runtime (space-shooter–style frame).
/// </summary>
[DisallowMultipleComponent]
public class LivesHud : MonoBehaviour
{
    [SerializeField] private LifeSystem _lifeSystem;

    [Tooltip("Optional: copy sprite from this renderer (e.g. Player).")]
    [SerializeField] private SpriteRenderer _planeSpriteSource;

    [Tooltip("If set, overrides the sprite from the player renderer.")]
    [SerializeField] private Sprite _planeSpriteOverride;

    [Header("Layout")]
    [SerializeField] private bool _buildUiAtRuntime = true;

    [Tooltip("Assign when Build UI At Runtime is off; left-to-right = life 1..N.")]
    [SerializeField] private Image[] _lifeIconImages;

    [SerializeField] private int _lifeIconCount = 3;

    [SerializeField] private float _iconSize = 56f;

    [SerializeField] private float _iconSpacing = 10f;

    [SerializeField] private float _panelPadding = 14f;

    [Tooltip("Degrees around Z; negative = clockwise (nose to the right on screen).")]
    [SerializeField] private float _iconRotationDegrees = -45f;

    [Header("Panel (Craftpix-style: dark panel + bright edge)")]
    [Tooltip("Optional: e.g. Loading_Bar/Table.png from the Craftpix pack for the inner strip.")]
    [SerializeField] private Sprite _craftpixTableSprite;

    [SerializeField] private Color _panelBorderColor = new Color(0.15f, 0.75f, 0.95f, 0.65f);

    [SerializeField] private Color _panelFaceColor = new Color(0.04f, 0.07f, 0.14f, 0.94f);

    [SerializeField] private float _borderThickness = 3f;

    [Header("Lost life")]
    [SerializeField] private Color _lifeActiveColor = Color.white;

    [SerializeField] private Color _lifeLostColor = new Color(0.35f, 0.38f, 0.45f, 0.28f);

    private Image[] _runtimeImages;
    private Sprite _cachedPlaneSprite;

    private void Awake()
    {
        if (_lifeSystem == null)
            _lifeSystem = FindAnyObjectByType<LifeSystem>();

        _cachedPlaneSprite = ResolvePlaneSprite();

        if (_buildUiAtRuntime)
            BuildRuntimeUi();
        else
            _runtimeImages = _lifeIconImages;
    }

    private void OnEnable()
    {
        if (_lifeSystem == null)
            return;

        _lifeSystem.LivesChanged += OnLivesChanged;
        Refresh(_lifeSystem.Lives);
    }

    private void OnDisable()
    {
        if (_lifeSystem != null)
            _lifeSystem.LivesChanged -= OnLivesChanged;
    }

    private void OnLivesChanged(int lives) => Refresh(lives);

    private void Refresh(int lives)
    {
        if (_runtimeImages == null)
            return;

        for (int i = 0; i < _runtimeImages.Length; i++)
        {
            if (_runtimeImages[i] == null)
                continue;

            bool active = lives > i;
            _runtimeImages[i].color = active ? _lifeActiveColor : _lifeLostColor;
        }
    }

    private Sprite ResolvePlaneSprite()
    {
        if (_planeSpriteOverride != null)
            return _planeSpriteOverride;

        if (_planeSpriteSource != null && _planeSpriteSource.sprite != null)
            return _planeSpriteSource.sprite;

        PlayerController player = FindAnyObjectByType<PlayerController>();
        if (player != null)
        {
            SpriteRenderer sr = player.GetComponent<SpriteRenderer>();
            if (sr != null && sr.sprite != null)
                return sr.sprite;
        }

        return null;
    }

    private void BuildRuntimeUi()
    {
        int count = Mathf.Max(1, _lifeIconCount);
        var canvasGo = new GameObject("HUDCanvas", typeof(RectTransform));
        canvasGo.transform.SetParent(transform, false);
        canvasGo.layer = LayerMask.NameToLayer("UI");
        if (canvasGo.layer == -1)
            canvasGo.layer = 5;

        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 200;

        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 1f;

        canvasGo.AddComponent<GraphicRaycaster>();

        float rowW = _panelPadding * 2f + count * _iconSize + Mathf.Max(0, count - 1) * _iconSpacing;
        float rowH = _panelPadding * 2f + _iconSize;
        float edge = _borderThickness + 4f;
        Vector2 panelSize = new Vector2(rowW + edge * 2f, rowH + edge * 2f);

        GameObject panel = new GameObject("LivesPanel", typeof(RectTransform));
        panel.transform.SetParent(canvasGo.transform, false);
        var panelRt = panel.GetComponent<RectTransform>();
        panelRt.anchorMin = new Vector2(0f, 1f);
        panelRt.anchorMax = new Vector2(0f, 1f);
        panelRt.pivot = new Vector2(0f, 1f);
        panelRt.anchoredPosition = new Vector2(28f, -28f);
        panelRt.sizeDelta = panelSize;

        var borderImg = panel.AddComponent<Image>();
        borderImg.color = _panelBorderColor;
        borderImg.raycastTarget = false;

        GameObject face = new GameObject("Face", typeof(RectTransform));
        face.transform.SetParent(panel.transform, false);
        var faceRt = face.GetComponent<RectTransform>();
        faceRt.anchorMin = Vector2.zero;
        faceRt.anchorMax = Vector2.one;
        float inset = _borderThickness;
        faceRt.offsetMin = new Vector2(inset, inset);
        faceRt.offsetMax = new Vector2(-inset, -inset);
        var faceImg = face.AddComponent<Image>();
        if (_craftpixTableSprite != null)
        {
            faceImg.sprite = _craftpixTableSprite;
            faceImg.type = Image.Type.Simple;
            faceImg.preserveAspect = true;
            faceImg.color = Color.white;
        }
        else
            faceImg.color = _panelFaceColor;

        faceImg.raycastTarget = false;

        GameObject row = new GameObject("Icons", typeof(RectTransform));
        row.transform.SetParent(face.transform, false);
        var rowRt = row.GetComponent<RectTransform>();
        rowRt.anchorMin = Vector2.zero;
        rowRt.anchorMax = Vector2.one;
        rowRt.offsetMin = new Vector2(_panelPadding, _panelPadding);
        rowRt.offsetMax = new Vector2(-_panelPadding, -_panelPadding);

        var h = row.AddComponent<HorizontalLayoutGroup>();
        h.spacing = _iconSpacing;
        h.childAlignment = TextAnchor.MiddleLeft;
        h.childControlWidth = false;
        h.childControlHeight = false;
        h.childForceExpandWidth = false;
        h.childForceExpandHeight = false;
        h.padding = new RectOffset(0, 0, 0, 0);

        _runtimeImages = new Image[count];
        for (int i = 0; i < count; i++)
        {
            var slot = new GameObject($"LifeIcon_{i}", typeof(RectTransform));
            slot.transform.SetParent(row.transform, false);
            var rt = slot.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(_iconSize, _iconSize);
            rt.localEulerAngles = new Vector3(0f, 0f, _iconRotationDegrees);

            var img = slot.AddComponent<Image>();
            img.sprite = _cachedPlaneSprite;
            img.preserveAspect = true;
            img.raycastTarget = false;
            img.color = _lifeActiveColor;

            if (_cachedPlaneSprite == null)
                Debug.LogWarning("LivesHud: No plane sprite (assign override or player SpriteRenderer). Icons will be empty.", this);

            _runtimeImages[i] = img;
        }
    }
}
