using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent, DefaultExecutionOrder(520)]
public sealed class CardActBadge : MonoBehaviour
{
    const float GuardExtent = 4.45f;
    // Compensate for the rose silhouette margins so its visible size matches the Guard badge.
    const float ArtworkFit = 1.02f;
    static HandDealer dealer;
    static Texture2D artworkTexture, glowTexture;
    CardController card;
    CardDrag drag;
    RectTransform root;
    CanvasGroup group;
    RawImage glow;
    Material glowMaterial;
    float appearedAt = -1f;

    public bool IsVisible => root != null && root.gameObject.activeInHierarchy;
    public RectTransform BadgeRect => root;

    void Awake()
    {
        card = GetComponent<CardController>();
        TryGetComponent(out drag);
    }

    void LateUpdate()
    {
        if (!GameUISettings.ShowHandCardIcons) { Hide(); return; }
        var source = card != null ? card.artworkImage : null;
        if (dealer == null) dealer = FindFirstObjectByType<HandDealer>();
        if (card == null || !(BattleAreaLayout.IsSpell(card.data)||SwiftPlayPresentation.IsJoker(card)) || dealer == null ||
            (transform.parent != dealer.handArea && (drag == null || !drag.IsDragging)) || HandDealer.IsRedrawSelecting ||
            source == null || !source.isActiveAndEnabled || source.overrideSprite == null ||
            source.overrideSprite != card.data.artwork)
        {
            Hide();
            return;
        }
        if (root == null && !Create(source)) return;
        if (root.parent != source.transform) root.SetParent(source.transform, false);
        root.gameObject.SetActive(true);
        var settings = CardActionGlowSettings.Load();
        var area = AttackMotionPresentation.ArtworkRect(source);
        root.anchorMin = root.anchorMax = source.rectTransform.pivot;
        root.pivot = Vector2.zero;
        root.anchoredPosition = area.min + Vector2.Scale(area.size, settings.guardBadgeInset) + settings.actBadgeOffset + HandBadgeLayout.Offset(card.data, HandBadgeLayout.Kind.Act, area.width, settings);
        root.sizeDelta = Vector2.one * (area.width * settings.IdleGuardBadgeSize * settings.actBadgeSizeMultiplier * HandBadgeLayout.Scale);
        root.localScale = Vector3.one;
        root.localRotation = Quaternion.identity;
        root.SetAsLastSibling();

        if (appearedAt < 0f && source.canvasRenderer.GetInheritedAlpha() > .01f && source.color.a > .01f)
            appearedAt = Time.unscaledTime;
        float fade = settings.guardBadgeFadeIn <= 0f ? 1f : appearedAt < 0f ? 0f :
            Mathf.SmoothStep(0f, 1f, (Time.unscaledTime - appearedAt) / settings.guardBadgeFadeIn);
        group.alpha = source.color.a * fade;
        float wave = .5f - .5f * Mathf.Cos(Time.unscaledTime / Mathf.Max(.2f, settings.actBreathPeriod) * Mathf.PI * 2f);
        float pulse = Mathf.Lerp(settings.actIdleMinimum, 1f, wave);
        float extent = GuardExtent * settings.guardIdleGlowSpread / 1.15f * settings.actGlowSpreadMultiplier;
        glow.rectTransform.anchorMin = Vector2.one * (.5f - extent * .5f);
        glow.rectTransform.anchorMax = Vector2.one * (.5f + extent * .5f);
        glow.rectTransform.offsetMin = glow.rectTransform.offsetMax = Vector2.zero;
        // Match the dominant red in the supplied rose artwork.
        var color = new Color(175f / 255f, 0f, 0f, settings.actGlowColor.a);
        color.a *= Mathf.Clamp01(settings.guardIdleGlowStrength * settings.actGlowStrength * pulse);
        glow.color = Color.white;
        if (glowMaterial != null)
        {
            glowMaterial.SetColor("_GlowColor", color);
            glowMaterial.SetFloat("_Breath", wave);
        }
    }

    bool Create(Image source)
    {
        if (artworkTexture == null) artworkTexture = Resources.Load<Texture2D>("TCardAct/ActBadge-Rose");
        if (glowTexture == null) glowTexture = Resources.Load<Texture2D>("TCardAct/ActBadge-Glow");
        if (artworkTexture == null || glowTexture == null) return false;
        var obj = new GameObject("Act badge - hand only", typeof(RectTransform), typeof(CanvasGroup));
        obj.layer = source.gameObject.layer;
        root = (RectTransform)obj.transform;
        root.SetParent(source.transform, false);
        group = obj.GetComponent<CanvasGroup>();
        group.interactable = group.blocksRaycasts = false;
        glow = Layer("AE breathing rose glow", glowTexture);
        glow.maskable = false;
        var shader = Resources.Load<Shader>("TCardAct/ActBadgeGlow");
        if (shader != null)
        {
            glowMaterial = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            glow.material = glowMaterial;
        }
        var artwork = Layer("Act rose artwork", artworkTexture);
        artwork.rectTransform.anchorMin = Vector2.one * (.5f - ArtworkFit * .5f);
        artwork.rectTransform.anchorMax = Vector2.one * (.5f + ArtworkFit * .5f);
        return true;
    }

    RawImage Layer(string name, Texture2D texture)
    {
        var obj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
        obj.layer = gameObject.layer;
        var rect = (RectTransform)obj.transform;
        rect.SetParent(root, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        var image = obj.GetComponent<RawImage>();
        image.texture = texture;
        image.raycastTarget = false;
        return image;
    }

    void Hide()
    {
        if (root != null) root.gameObject.SetActive(false);
        appearedAt = -1f;
    }
    void OnDisable() => Hide();
    void OnDestroy()
    {
        if (glowMaterial != null) Destroy(glowMaterial);
        if (root != null) Destroy(root.gameObject);
    }
}
