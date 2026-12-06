using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Interactive reproduction of the approved layered Photoshop / AE artwork.
// Existing buttons and their onClick handlers remain the input owners.
[DisallowMultipleComponent]
public sealed class MenuParchmentItem : MonoBehaviour,
    IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    public int itemIndex;
    public MenuParchmentSettings settings;
    public Image Panel { get; private set; }
    public Image Suit { get; private set; }
    public Image Lettering { get; private set; }
    public float HoverAmount => hover;
    RectTransform root, surface;
    Image shadow;
    Material material, suitMaterial, maskMaterial;
    Vector2 origin;
    Vector3 originalScale;
    Quaternion originalRotation;
    bool pointerOver, pressed, built;
    float hover;
    MenuBackdropAdaptation adaptation;
    static readonly string[] Names = { "PlayButtonParent", "CustomButtonParent", "OptionButtonParent", "CreditsButtonParent" };
    static readonly float[] Angles = { -1f, -1.5f, 1f, -1f };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset() { SceneManager.sceneLoaded -= SceneLoaded; }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register() { SceneManager.sceneLoaded -= SceneLoaded; SceneManager.sceneLoaded += SceneLoaded; }
    static void SceneLoaded(Scene scene, LoadSceneMode mode) => Install();
    public static void Install()
    {
        var config = Resources.Load<MenuParchmentSettings>("TCardMenu/MenuParchmentSettings");
        if (config == null) return;
        foreach (var old in Object.FindObjectsByType<MenuButtonHover>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            int index = System.Array.IndexOf(Names, old.name);
            if (index < 0 || old.GetComponent<MenuParchmentItem>() != null) continue;
            // Disable before Start so the former hover script cannot overwrite the new pose.
            old.enabled = false;
            var item = old.gameObject.AddComponent<MenuParchmentItem>();
            item.itemIndex = index; item.settings = config; item.Build();
        }
        foreach(var image in Object.FindObjectsByType<Image>(FindObjectsInactive.Include,FindObjectsSortMode.None))
            if(image.name=="MainMenuText")
            {
                var heading=image.GetComponent<MenuHeadingLayout>();
                if(heading==null)heading=image.gameObject.AddComponent<MenuHeadingLayout>();
                heading.settings=config;
            }
    }
    static Sprite Sprite(int row, string part) => Resources.Load<Sprite>("TCardMenu/Row" + row + "-" + part);
    Image CreateImage(string name, Transform parent, Sprite sprite, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.layer = gameObject.layer; go.transform.SetParent(parent, false);
        var image = go.GetComponent<Image>(); image.sprite = sprite; image.raycastTarget = false;
        image.rectTransform.anchorMin = image.rectTransform.anchorMax = new Vector2(.5f, .5f);
        image.rectTransform.sizeDelta = size;
        return image;
    }
    public void Build()
    {
        if (built) return;
        settings = settings != null ? settings : Resources.Load<MenuParchmentSettings>("TCardMenu/MenuParchmentSettings");
        var oldPanel = transform.Find("ButtonImage")?.GetComponent<Image>();
        if (settings == null || oldPanel == null || Sprite(itemIndex, "Panel") == null) return;
        root = (RectTransform)transform; origin = root.anchoredPosition;
        originalScale = root.localScale; originalRotation = root.localRotation;
        Vector2 size = oldPanel.rectTransform.sizeDelta;
        foreach (var graphic in GetComponentsInChildren<Graphic>(true))
            if (graphic.transform != transform) graphic.enabled = false;
        // The former root graphic still receives pointer/click events.
        var button = GetComponent<Button>();
        if (button != null) button.transition = Selectable.Transition.None;
        shadow = CreateImage("Salon soft shadow", transform, Sprite(itemIndex, "Shadow"), size + Vector2.one * (100f / 1.35f));
        shadow.rectTransform.anchoredPosition = new Vector2(4, -8);
        Panel = CreateImage("Salon parchment", transform, Sprite(itemIndex, "Panel"), size);
        surface = Panel.rectTransform;
        var shader = Resources.Load<Shader>("TCardMenu/MenuParchment");
        if (shader != null) { material = new Material(shader); Panel.material = material; }
        // A separate standard UI stencil keeps clipping independent of the backdrop sampling.
        var clip = CreateImage("Salon silhouette mask", surface, Panel.sprite, size);
        var mask = clip.gameObject.AddComponent<Mask>(); mask.showMaskGraphic = false;
        clip.gameObject.AddComponent<RectMask2D>();
        Suit = CreateImage("Salon suit", clip.transform, Sprite(itemIndex, "Suit"), size);
        // Scale about the artwork, rather than about the center of its padded texture.
        // Centers of the visible artwork in each padded sprite, measured in texture UVs.
        Vector2[] centers = { new Vector2(.758f,.542f), new Vector2(.220f,.564f),
                              new Vector2(.728f,.414f), new Vector2(.273f,.424f) };
        Vector2 center = centers[itemIndex];
        Suit.rectTransform.pivot = new Vector2(center.x, 1-center.y);
        Suit.rectTransform.anchoredPosition = Vector2.Scale(Suit.rectTransform.pivot - Vector2.one*.5f, size);
        var suitShader = Resources.Load<Shader>("TCardMenu/MenuSuit");
        if(suitShader != null)
        {
            suitMaterial = new Material(suitShader); Suit.material = suitMaterial;
            maskMaterial = new Material(suitShader);
            maskMaterial.SetFloat("_Cutoff", .42f);
            clip.material = maskMaterial;
        }
        Lettering = CreateImage("Salon original lettering", clip.transform, Sprite(itemIndex, "Lettering"), size);
        var font = Resources.Load<Font>("TCardResource/Lora-Regular");
        if(font != null)
        {
            Lettering.enabled = false;
            var label = new GameObject("Salon elegant lettering", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            label.layer = gameObject.layer; label.transform.SetParent(clip.transform, false);
            var text = label.GetComponent<Text>();
            text.font = font; text.text = new[] { "Play", "Customize", "Options", "Shop" }[itemIndex];
            // Keep atlas glyph sizes within the legacy font rasterizer's reliable range.
            const float letteringResolution = 1.5f;
            float[] wordWidths = {1.777f, 3.849f, 2.415f, 1.916f};
            float letteringSize = Mathf.Min(size.y * (itemIndex == 0 ? .72f : .66f), size.x*.86f/wordWidths[itemIndex]);
            font.RequestCharactersInTexture(text.text,96,FontStyle.Normal);float measured=0;foreach(char c in text.text){if(font.GetCharacterInfo(c,out var info,96,FontStyle.Normal))measured+=info.advance/96f;}
            letteringSize=Mathf.Min(size.y*.66f,size.x*.84f/Mathf.Max(.1f,measured));
            text.fontSize = Mathf.RoundToInt(letteringSize * letteringResolution * (itemIndex==2?.84f:itemIndex==3?.76f:1f));
            label.AddComponent<MenuLetterGlow>();
            text.color = new Color(59/255f,43/255f,32/255f);
            text.alignment = TextAnchor.MiddleCenter;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            text.rectTransform.sizeDelta = size * letteringResolution;
            text.rectTransform.localScale = Vector3.one / letteringResolution;
            text.rectTransform.anchoredPosition = Vector2.up * size.y * .04f;
        }
        built = true; Apply(0);
    }
    void OnEnable() { pointerOver = pressed = false; hover = 0; }
    void Update()
    {
        if (!built) { Build(); if (!built) return; }
        float target = pointerOver || pressed ? 1 : 0;
        hover = Mathf.Lerp(hover, target, 1 - Mathf.Exp(-settings.response * Time.unscaledDeltaTime));
        Apply(hover);
    }
    void Apply(float h)
    {
        MenuReferenceGeometry.ItemPose(root,Panel,itemIndex,settings,out var position,out var scale);
        root.localPosition = position + Vector3.up * settings.lift * h;
        root.localRotation = Quaternion.Euler(0, 0, Angles[itemIndex] * (1-h));
        root.localScale = scale * Mathf.Lerp(1, settings.hoverScale, h) * (pressed ? .99f : 1);
        Suit.rectTransform.localScale = Vector3.one * (itemIndex == 0 ? settings.playSuitScale : .9f) * Mathf.Lerp(1, settings.suitHoverScale, h);
        if(suitMaterial != null)
        {
            SetSuitColor(suitMaterial, h);
            var renderedSuit = Suit.materialForRendering;
            if(renderedSuit != null && renderedSuit != suitMaterial) SetSuitColor(renderedSuit, h);
        }
        if(adaptation==null)adaptation=new MenuBackdropAdaptation(itemIndex);
        adaptation.Update(Panel,settings);
        shadow.color = new Color(0, 0, 0, Mathf.Clamp01(Mathf.Lerp(settings.shadowOpacity, settings.hoverShadowOpacity, h)*adaptation.Shadow));
        shadow.rectTransform.anchoredPosition = new Vector2(4, -8 - h * 7);
        shadow.rectTransform.localScale = Vector3.one * (1 + h * .025f);
        if (material != null)
        {
            SetPanelAppearance(material);
            // UI masks use a stencil-material copy, so update that instance too.
            var rendered = Panel.materialForRendering;
            if (rendered != null && rendered != material)
            {
                SetPanelAppearance(rendered);
            }
        }
    }
    void SetPanelAppearance(Material target)
    {
        target.SetVector("_PaperBounds",itemIndex==0?new Vector4(6f/675,31f/297,642f/675,291f/297):itemIndex==1?new Vector4(6f/675,25f/243,642f/675,239f/243):new Vector4(6f/594,25f/243,565f/594,239f/243));
        target.SetColor("_AdaptiveTint",adaptation!=null?adaptation.Tint:Color.white);
        target.SetFloat("_AdaptiveOpacity",adaptation!=null?adaptation.Opacity:0);
        target.SetFloat("_Blur",Mathf.Min(30,settings.backdropBlur*(adaptation!=null?adaptation.Blur:1))*Screen.width/720f);
        target.SetFloat("_Opacity",Mathf.Clamp(settings.paperOpacity,0,.8f));
        target.SetFloat("_CenterOpacity",Mathf.Clamp(settings.centerOpacity,0,Mathf.Min(.8f,settings.paperOpacity)));
        MenuReferenceGeometry.BindBackdrop(target);
    }
    public void OnPointerEnter(PointerEventData e) { pointerOver = true; }
    void SetSuitColor(Material target, float h)
    {
        target.SetFloat("_Saturation", Mathf.Lerp(1, settings.suitHoverSaturation, h));
        target.SetFloat("_AlphaGain", Mathf.Lerp(1, settings.suitHoverAlpha, h));
    }
    public void OnPointerExit(PointerEventData e) { pointerOver = false; }
    public void OnPointerDown(PointerEventData e) { pressed = true; }
    public void OnPointerUp(PointerEventData e) { pressed = false; }
    void OnDisable()
    {
        pointerOver = pressed = false; hover = 0;
        if (built) Apply(0);
    }
    void OnDestroy()
    {
        adaptation?.Dispose();
        if (material != null) Destroy(material);
        if (suitMaterial != null) Destroy(suitMaterial);
        if (maskMaterial != null) Destroy(maskMaterial);
        if (built && root != null) { root.anchoredPosition = origin; root.localScale = originalScale; root.localRotation = originalRotation; }
    }
}

