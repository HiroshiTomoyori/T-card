using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent, DefaultExecutionOrder(520)]
public sealed class CardMonarchBadge : MonoBehaviour
{
    const int Frames = 120, Cells = 36, Grid = 6, Tile = 192, Pitch = 196, Sheet = 1176;
    const float FrameRate = 30f, ArtworkFit = 1.42f;
    static readonly Texture2D[] pages = new Texture2D[4];
    static HandDealer dealer;
    static Texture2D glowTexture;
    [SerializeField, Min(.1f)] float sizeMultiplier = 1f;
    [SerializeField] Vector2 offset;
    [SerializeField, Min(.1f)] float animationSpeed = 1f;
    [SerializeField, Range(0f, 2f)] float extraGlowStrength = .9f;
    [SerializeField, Range(.5f, 1.5f)] float extraGlowSpread = 1f;
    CardController card;
    CardDrag drag;
    RectTransform root;
    CanvasGroup group;
    RawImage image, halo;
    Material haloMaterial;
    bool wasInHand;
    float appearedAt = -1;
    int shownFrame = -1;
    public bool IsVisible => root != null && root.gameObject.activeInHierarchy;
    public RectTransform BadgeRect => root;
    internal static bool IsMonarch(CardData data) => data != null && data.effectTypes != null &&
        System.Array.IndexOf(data.effectTypes, EffectType.DoubleWallBreak) >= 0;

    void Awake() { card = GetComponent<CardController>(); TryGetComponent(out drag); }
    void LateUpdate()
    {
        if (dealer == null) dealer = FindFirstObjectByType<HandDealer>();
        bool inHand = dealer != null && transform.parent == dealer.handArea;
        bool inField = transform.parent != null && transform.parent.GetComponent<BattleAreaLayout>() != null;
        bool draggingFromHand = wasInHand && drag != null && drag.IsDragging;
        if (inHand) wasInHand = true;
        else if (!draggingFromHand) wasInHand = false;
        var source = card != null ? card.artworkImage : null;
        if ((!inField && !GameUISettings.ShowHandCardIcons) || !IsMonarch(card != null ? card.data : null) ||
            (!inField && !inHand && !draggingFromHand) || HandDealer.IsRedrawSelecting || source == null ||
            !source.isActiveAndEnabled || source.overrideSprite == null || source.overrideSprite != card.data.artwork)
        { Hide(); return; }
        // Rebuild the owned visual if a live script reload added the halo layer.
        if (root != null && (halo == null || image == null || group == null)) {
            root.gameObject.SetActive(false);Destroy(root.gameObject);root = null;shownFrame = -1;
            if (haloMaterial != null) Destroy(haloMaterial);
        }
        if (root == null && !Create(source)) return;
        if (root.parent != source.transform) root.SetParent(source.transform, false);
        root.gameObject.SetActive(true);
        var settings = CardActionGlowSettings.Load();
        var area = AttackMotionPresentation.ArtworkRect(source);
        root.anchorMin = root.anchorMax = source.rectTransform.pivot;
        root.pivot = Vector2.zero;
        root.anchoredPosition = area.min + Vector2.Scale(area.size, settings.guardBadgeInset) + offset;
        root.sizeDelta = Vector2.one * (area.width * settings.IdleGuardBadgeSize * sizeMultiplier * (inHand || draggingFromHand ? HandBadgeLayout.Scale : 1f));
        root.localScale = Vector3.one; root.localRotation = Quaternion.identity; root.SetAsLastSibling();
        if (appearedAt < 0 && source.canvasRenderer.GetInheritedAlpha() > .01f && source.color.a > .01f)
            appearedAt = Time.unscaledTime;
        float fade = settings.guardBadgeFadeIn <= 0 ? 1 : appearedAt < 0 ? 0 :
            Mathf.SmoothStep(0, 1, (Time.unscaledTime - appearedAt) / settings.guardBadgeFadeIn);
        group.alpha = source.color.a * fade;
        float wave = .5f - .5f * Mathf.Cos(Time.unscaledTime * animationSpeed * Mathf.PI * 2f / 4f);
        float extent = 4.45f * settings.guardIdleGlowSpread / 1.15f * extraGlowSpread;
        halo.rectTransform.anchorMin = Vector2.one * (.5f - extent * .5f);
        halo.rectTransform.anchorMax = Vector2.one * (.5f + extent * .5f);
        halo.rectTransform.offsetMin = halo.rectTransform.offsetMax = Vector2.zero;
        if (haloMaterial != null) {
            var tint = new Color(.39f, 0f, 1f,
                Mathf.Clamp01(settings.guardIdleGlowStrength * extraGlowStrength * Mathf.Lerp(.68f, .9f, wave)));
            haloMaterial.SetColor("_GlowColor", tint);
            haloMaterial.SetFloat("_Breath", wave);
        }
        Sample(Mathf.FloorToInt(Mathf.Repeat(Time.unscaledTime * animationSpeed, 4f) * FrameRate) % Frames);
    }
    internal static System.Collections.IEnumerator PreloadAssets()
    {
        for(int i=0;i<pages.Length;i++) {
            if(pages[i]!=null)continue;
            var request=Resources.LoadAsync<Texture2D>("TCardMonarch/Loop"+i);
            yield return request;pages[i]=request.asset as Texture2D;
        }
        if(glowTexture==null) {
            var request=Resources.LoadAsync<Texture2D>("TCardMonarch/GlowMask");
            yield return request;glowTexture=request.asset as Texture2D;
        }
    }
    bool Create(Image source)
    {
        for (int i = 0; i < pages.Length; i++) {
            if (pages[i] == null) pages[i] = Resources.Load<Texture2D>("TCardMonarch/Loop" + i);
            if (pages[i] == null) return false;
        }
        if (glowTexture == null) glowTexture = Resources.Load<Texture2D>("TCardMonarch/GlowMask");
        var shader = Resources.Load<Shader>("TCardAct/ActBadgeGlow");
        if (glowTexture == null || shader == null) return false;
        var go = new GameObject("Monarch badge - hand and field", typeof(RectTransform), typeof(CanvasGroup));
        go.layer = source.gameObject.layer;root = (RectTransform)go.transform;root.SetParent(source.transform, false);
        group = go.GetComponent<CanvasGroup>();group.interactable = group.blocksRaycasts = false;
        go = new GameObject("Additional purple gradient glow", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
        go.layer = source.gameObject.layer;go.transform.SetParent(root, false);
        halo = go.GetComponent<RawImage>();halo.texture = glowTexture;halo.raycastTarget = false;halo.maskable = false;
        haloMaterial = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };halo.material = haloMaterial;
        go = new GameObject("AE purple breathing crown v2", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
        go.layer = source.gameObject.layer;go.transform.SetParent(root, false);
        image = go.GetComponent<RawImage>();image.raycastTarget = false;image.maskable = false;
        var r = image.rectTransform;r.anchorMin = Vector2.one * (.5f - ArtworkFit * .5f);
        r.anchorMax = Vector2.one * (.5f + ArtworkFit * .5f);r.offsetMin = r.offsetMax = Vector2.zero;
        return true;
    }
    void Sample(int frame)
    {
        if (shownFrame == frame) return;shownFrame = frame;
        int cell = frame % Cells;image.texture = pages[frame / Cells];
        image.uvRect = new Rect(((cell % Grid) * Pitch + 2f) / Sheet,
            ((Grid - 1 - cell / Grid) * Pitch + 2f) / Sheet, Tile / (float)Sheet, Tile / (float)Sheet);
        image.color = Color.white;
    }
    void Hide() { if (root != null) root.gameObject.SetActive(false);appearedAt = -1; }
    void OnDisable() { wasInHand = false;Hide(); }
    void OnDestroy() { if (haloMaterial != null) Destroy(haloMaterial);if (root != null) Destroy(root.gameObject); }
}

