using System;
using UnityEngine;
using UnityEngine.UI;

// A non-interactive overlay: tap feedback never changes event routing or game locks.
[DisallowMultipleComponent]
public sealed class TapRipplePresentation : MonoBehaviour
{
    static TapRipplePresentation instance;
    public TapRippleSettings Settings { get; private set; }
    public int ActiveCount { get { int n = 0; if (pool != null) foreach (var p in pool) if (p.image.enabled) n++; return n; } }
    public int FrameCount => frames == null ? 0 : frames.Length;
    sealed class Puff { public RawImage image; public float age; public int frame = -1; }
    Texture2D[] frames;
    Puff[] pool;
    RectTransform root;
    Canvas canvas;
    Material frameMaterial;
    int next;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { instance = null; }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Install()
    {
        if (instance != null) return;
        var go = new GameObject("Tap ripple feedback", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(TapRipplePresentation));
        DontDestroyOnLoad(go);
    }
    void Awake()
    {
        if (instance != null && instance != this) { Destroy(gameObject); return; }
        instance = this;
        Settings = Resources.Load<TapRippleSettings>("TCardTap/TapRippleSettings");
        if (Settings == null) Settings = ScriptableObject.CreateInstance<TapRippleSettings>();
        frames = Resources.LoadAll<Texture2D>("TCardTap/Frames");
        Array.Sort(frames, (a, b) => StringComparer.Ordinal.Compare(a.name, b.name));
        root = (RectTransform)transform;
        canvas = GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = Settings.sortingOrder;
        var scaler = GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080, 1920); scaler.matchWidthOrHeight = .5f;
        var shader = Resources.Load<Shader>("TCardTap/TapRipple");
        if (shader != null) frameMaterial = new Material(shader);
        pool = new Puff[Mathf.Clamp(Settings.simultaneousTaps, 1, 24)];
        for (int i = 0; i < pool.Length; i++)
        {
            var go = new GameObject("AE tap ripple " + (i + 1), typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
            go.transform.SetParent(transform, false);
            var image = go.GetComponent<RawImage>(); image.raycastTarget = false; image.maskable = false; image.enabled = false;
            if (frameMaterial != null) image.material = frameMaterial;
            pool[i] = new Puff { image = image };
        }
    }
    void OnEnable(){if(canvas==null)Awake();}
    void Update()
    {
        canvas.sortingOrder = Settings.sortingOrder;
        foreach (var p in pool)
        {
            if (!p.image.enabled) continue;
            p.age += Time.unscaledDeltaTime * Mathf.Max(.1f, Settings.speed);
            int index = Mathf.FloorToInt(p.age * Mathf.Max(1f, Settings.frameRate));
            if (!Settings.enabledEffect || index >= frames.Length) { p.image.enabled = false; continue; }
            if (p.frame != index) { p.image.texture = frames[index]; p.frame = index; }
            p.image.color = new Color(Settings.tint.r, Settings.tint.g, Settings.tint.b, Settings.tint.a * Settings.opacity);
        }
        if (!Settings.enabledEffect) return;
        // Legacy input is enabled alongside Input System in this project; suppress simulated mouse duplicates on Android.
        if (Input.touchCount > 0)
        {
            for (int i = 0; i < Input.touchCount; i++)
            {
                var touch = Input.GetTouch(i);
                if (touch.phase == TouchPhase.Began) Play(touch.position);
            }
        }
        else if (Input.GetMouseButtonDown(0)) Play(Input.mousePosition);
    }
    public void Play(Vector2 screenPoint)
    {
        if (!Settings.enabledEffect || frames.Length == 0) return;
        Canvas.ForceUpdateCanvases();
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(root, screenPoint, null, out var local)) return;
        var p = pool[next]; next = (next + 1) % pool.Length;
        p.age = 0f; p.frame = 0; p.image.texture = frames[0];
        p.image.rectTransform.anchoredPosition = local;
        float size = Mathf.Min(root.rect.width, root.rect.height) * Settings.screenWidthFraction;
        p.image.rectTransform.sizeDelta = new Vector2(size, size);
        p.image.color = new Color(Settings.tint.r, Settings.tint.g, Settings.tint.b, Settings.tint.a * Settings.opacity);
        p.image.transform.SetAsLastSibling(); p.image.enabled = true;
    }
    void OnApplicationFocus(bool focus) { if (!focus && pool != null) foreach (var p in pool) p.image.enabled = false; }
    void OnDestroy() { if (frameMaterial != null) Destroy(frameMaterial); if (instance == this) instance = null; }
}
