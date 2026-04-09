using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Inspector-friendly list of decorative background actors (static sprites and war ships).
/// Spawns child objects under this GameObject and keeps them synced with the looping background.
/// </summary>
[DisallowMultipleComponent]
public class BgActorsList : MonoBehaviour
{
    [SerializeField] private BackgroundMapSpace _map;
    [SerializeField] private ScrollingBackground _background;
    [SerializeField] private Camera _camera;

    [Header("Defaults")]
    [SerializeField] private int _defaultSortingOrder = -950;
    // [SerializeField] private BgMapAnchor.AnchorCorner _defaultAnchorCorner = BgMapAnchor.AnchorCorner.BottomRight;

    [Header("Editor")]
    [Tooltip("If enabled, spawns a live preview in edit mode. Off by default to avoid spawning while you type.")]
    [SerializeField] private bool _previewInEditor = false;

    [Header("Cleanup")]
    [Tooltip("If enabled, disables old one-off actor objects (ArthaxActor/WarShipActor/etc) so you don't see duplicates.")]
    [SerializeField] private bool _disableLegacyActors = true;

    [Header("Actors")]
    [SerializeField] private List<StaticActor> _staticActors = new List<StaticActor>();
    [SerializeField] private List<WarShipActor> _warShips = new List<WarShipActor>();

    [Serializable]
    public class StaticActor
    {
        public string name = "Static";
        public Sprite sprite;
        public Vector2Int tileXY;
        public BgMapAnchor.AnchorCorner anchorCorner = BgMapAnchor.AnchorCorner.BottomRight;
        public int sortingOrder = -950;
    }

    [Serializable]
    public class WarShipActor
    {
        public string name = "WarShip";

        [Header("Facing sprites (0/1/2/3 = left/up/down/right)")]
        public Sprite faceLeft;
        public Sprite faceUp;
        public Sprite faceDown;
        public Sprite faceRight;

        [Header("Path (TOP-LEFT origin). Initial position is From.")]
        public Vector2Int fromTile;
        public Vector2Int toTile;

        public BgMapAnchor.AnchorCorner anchorCorner = BgMapAnchor.AnchorCorner.BottomRight;
        public float secondsOneWay = 3f;
        public int sortingOrder = -950;

        [Header("Sync")]
        [Range(0f, 1f)]
        public float startPhase01 = 0f;
    }

    private const string RootName = "SpawnedActors";
    private Transform _root;

#if UNITY_EDITOR
    private bool _editorRebuildQueued;
#endif

    private void Start()
    {
        if (Application.isPlaying)
        {
            // Wait until map bounds are valid (scrolling background builds its runtime renderers on play).
            StartCoroutine(RebuildWhenReady());
        }
    }

    private void Awake()
    {
        ResolveRefs();
        EnsureRoot();
    }

    private void OnEnable()
    {
        ResolveRefs();
        EnsureRoot();
#if UNITY_EDITOR
        if (!Application.isPlaying)
            QueueEditorRefresh();
#endif
    }

    private void OnValidate()
    {
        ResolveRefs();
        EnsureRoot();
#if UNITY_EDITOR
        if (!Application.isPlaying)
            QueueEditorRefresh();
#endif
    }

#if UNITY_EDITOR
    private void QueueEditorRefresh()
    {
        if (_editorRebuildQueued)
            return;

        _editorRebuildQueued = true;
        UnityEditor.EditorApplication.delayCall += EditorRefreshNow;
    }

    private void EditorRefreshNow()
    {
        _editorRebuildQueued = false;
        if (this == null)
            return;

        // If object got disabled/destroyed between queue and execution, bail safely.
        if (!isActiveAndEnabled)
            return;

        ResolveRefs();
        EnsureRoot();

        if (_previewInEditor)
            Rebuild();
        else
            ClearPreview();
    }
#endif

    private void ResolveRefs()
    {
        if (_map == null)
            _map = FindAnyObjectByType<BackgroundMapSpace>();

        if (_background == null)
            _background = FindAnyObjectByType<ScrollingBackground>();

        if (_camera == null)
            _camera = Camera.main;
    }

    private void EnsureRoot()
    {
        // Destroy any duplicate roots like "SpawnedActors (1)" that can appear after domain reloads.
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            Transform c = transform.GetChild(i);
            if (c == null) continue;
            if (c.name == RootName) continue;
            if (c.name.StartsWith(RootName, StringComparison.Ordinal))
            {
                if (Application.isPlaying)
                    Destroy(c.gameObject);
                else
                    DestroyImmediate(c.gameObject);
            }
        }

        Transform t = transform.Find(RootName);
        if (t == null)
        {
            var go = new GameObject(RootName);
            t = go.transform;
            t.SetParent(transform, false);
        }

        _root = t;
    }

    private void Rebuild()
    {
        if (_root == null)
            return;

        if (_disableLegacyActors)
            DisableLegacyActors();

        // Clear previous spawned children.
        ClearRootChildren(_root);

        // In play mode, attach actors to BOTH background segments so they never "switch" mid-screen.
        // In edit mode, we only have the authored background, so we attach to our root.
        Transform seg0 = _root;
        Transform seg1 = null;
        if (Application.isPlaying && _background != null)
        {
            if (_background.PrimaryRenderer != null)
                seg0 = EnsureSegmentRoot(_background.PrimaryRenderer.transform, "BG_Actors_Seg0");
            if (_background.SecondaryRenderer != null)
                seg1 = EnsureSegmentRoot(_background.SecondaryRenderer.transform, "BG_Actors_Seg1");

            // Also clear any previous children on segment roots.
            if (seg0 != null && seg0 != _root) ClearRootChildren(seg0);
            if (seg1 != null) ClearRootChildren(seg1);
        }

        // Static actors.
        foreach (var a in _staticActors)
        {
            if (a == null || a.sprite == null)
                continue;

            SpawnStatic(a, seg0, 0);
            if (seg1 != null)
                SpawnStatic(a, seg1, 1);
        }

        // War ships.
        foreach (var s in _warShips)
        {
            if (s == null || (s.faceLeft == null && s.faceUp == null && s.faceDown == null && s.faceRight == null))
                continue;

            SpawnWarShip(s, seg0, 0);
            if (seg1 != null)
                SpawnWarShip(s, seg1, 1);
        }
    }

    private void SpawnStatic(StaticActor a, Transform parent, int segmentIndex)
    {
        string baseName = string.IsNullOrWhiteSpace(a.name) ? "Static" : a.name;
        string name = Application.isPlaying ? $"{baseName}_Seg{segmentIndex}" : baseName;

        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = a.sprite;
        sr.sortingOrder = a.sortingOrder == 0 ? _defaultSortingOrder : a.sortingOrder;

        var placer = go.AddComponent<BgStaticSpritePlacer>();
        SetPrivateField(placer, "_map", _map);
        SetPrivateField(placer, "_renderer", sr);
        SetPrivateField(placer, "_sprite", a.sprite);
        SetPrivateField(placer, "_tileXY", a.tileXY);
        SetPrivateField(placer, "_anchorCorner", a.anchorCorner);
        SetPrivateField(placer, "_followBackgroundContinuously", true);
        SetPrivateField(placer, "_autoSegment", false);
        SetPrivateField(placer, "_segmentIndex", segmentIndex);
        placer.Apply();
    }

    private void SpawnWarShip(WarShipActor s, Transform parent, int segmentIndex)
    {
        string baseName = string.IsNullOrWhiteSpace(s.name) ? "WarShip" : s.name;
        string name = Application.isPlaying ? $"{baseName}_Seg{segmentIndex}" : baseName;

        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);

        // Visual child so anchoring the parent doesn't kill ping-pong movement.
        var visual = new GameObject("Visual");
        visual.transform.SetParent(go.transform, false);

        var sr = visual.AddComponent<SpriteRenderer>();
        sr.sprite = s.faceLeft != null ? s.faceLeft : (s.faceRight != null ? s.faceRight : (s.faceUp != null ? s.faceUp : s.faceDown));
        sr.sortingOrder = s.sortingOrder == 0 ? _defaultSortingOrder : s.sortingOrder;

        var mover = go.AddComponent<BgWarShipTileMover>();
        SetPrivateField(mover, "_map", _map);
        SetPrivateField(mover, "_moving", visual.transform);
        SetPrivateField(mover, "_renderer", sr);
        SetPrivateField(mover, "_faceLeft", s.faceLeft);
        SetPrivateField(mover, "_faceUp", s.faceUp);
        SetPrivateField(mover, "_faceDown", s.faceDown);
        SetPrivateField(mover, "_faceRight", s.faceRight);
        SetPrivateField(mover, "_fromTile", s.fromTile);
        SetPrivateField(mover, "_toTile", s.toTile);
        SetPrivateField(mover, "_anchorCorner", s.anchorCorner);
        SetPrivateField(mover, "_secondsOneWay", s.secondsOneWay);
        SetPrivateField(mover, "_randomizeStart", false);
        SetPrivateField(mover, "_startPhase01", s.startPhase01);
        SetPrivateField(mover, "_autoSegment", false);
        SetPrivateField(mover, "_segmentIndex", segmentIndex);
        mover.RecomputeAndAnchor();
    }

    private static void ClearRootChildren(Transform root)
    {
        if (root == null) return;
        for (int i = root.childCount - 1; i >= 0; i--)
        {
            Transform c = root.GetChild(i);
            if (Application.isPlaying)
                Destroy(c.gameObject);
            else
                DestroyImmediate(c.gameObject);
        }
    }

    private static Transform EnsureSegmentRoot(Transform parent, string name)
    {
        if (parent == null) return null;
        Transform t = parent.Find(name);
        if (t != null) return t;
        var go = new GameObject(name);
        t = go.transform;
        t.SetParent(parent, false);
        return t;
    }

    private void ClearPreview()
    {
        if (_root == null)
            return;

        for (int i = _root.childCount - 1; i >= 0; i--)
        {
            Transform c = _root.GetChild(i);
            DestroyImmediate(c.gameObject);
        }
    }

    private System.Collections.IEnumerator RebuildWhenReady()
    {
        // Try for up to ~1 second.
        float tEnd = Time.realtimeSinceStartup + 1.0f;
        while (Time.realtimeSinceStartup < tEnd)
        {
            ResolveRefs();
            EnsureRoot();

            if (_map != null && _map.TryGetPrimaryBounds(out _))
                break;

            yield return null;
        }

        ResolveRefs();
        EnsureRoot();
        Rebuild();
    }

    private void DisableLegacyActors()
    {
        for (int i = 0; i < transform.childCount; i++)
        {
            Transform c = transform.GetChild(i);
            if (c == null) continue;
            string n = c.name;
            if (n == "ArthaxActor" || n == "TransportShipActor" || n == "WarShipActor")
                c.gameObject.SetActive(false);
        }
    }

    // Unity won't serialize private fields on added components unless you author them in scene/prefab.
    // For edit-time spawning, we set them via reflection.
    private static void SetPrivateField<T>(object obj, string fieldName, T value)
    {
        if (obj == null) return;
        var f = obj.GetType().GetField(fieldName, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        if (f != null) f.SetValue(obj, value);
    }
}

