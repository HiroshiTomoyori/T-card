using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

// All graphics are non-interactive; the existing card selection and confirmation stay in charge.
public sealed class AceSelectionEffect : MonoBehaviour
{
    sealed class Target
    {
        public CardController card;
        public RectTransform root;
        public AceSpellRing rim, convergence, shadow;
        public Vector2 cardSize;
    }
    TurnManager owner;
    AudioSource sound;
    AudioClip waiting;
    AceSelectionSettings settings;
    float volume, age, nextChime = 1.5f, ending = -1f, confirmed = -1f;
    readonly List<Target> targets = new List<Target>();
    Target chosen;
    float previewStarted = -1f;
    Image original, proxy;
    bool originalEnabled;
    CanvasGroup hiddenCard;
    float savedAlpha;
    bool addedGroup;
    public RectTransform FocusArtwork(CardController card) => chosen != null && chosen.card == card && proxy != null ? proxy.rectTransform : card.artworkImage.rectTransform;
    PresentationSequenceLock.Lease confirmationLock;
    public bool IsConfirming => confirmed >= 0f;
    public float ConfirmationDuration => settings.confirmationDuration / Mathf.Max(.1f, settings.speed);
    public float ResolveDelay => ConfirmationDuration * (.5f / .85f);

    public void Initialize(TurnManager manager, Transform area, bool enemy, AudioClip cast, AudioClip idle, float level)
    {
        settings = AceSelectionSettings.Load();
        RectTransform overlay = (RectTransform)transform;
        overlay.anchorMin = Vector2.zero; overlay.anchorMax = Vector2.one;
        overlay.offsetMin = overlay.offsetMax = Vector2.zero; overlay.localScale = Vector3.one;
        Canvas parent = GetComponentInParent<Canvas>();
        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.overrideSorting = true;
        canvas.sortingLayerID = parent != null ? parent.sortingLayerID : 0;
        canvas.sortingOrder = (parent != null ? parent.sortingOrder : 0) + settings.sortingOffset;
        transform.SetAsLastSibling();
        owner = manager; waiting = idle; volume = level;
        sound = gameObject.AddComponent<AudioSource>(); GameAudioSettings.AssignEffect(sound);
        sound.playOnAwake = false; sound.spatialBlend = 0f;
        if (cast != null) sound.PlayOneShot(cast, volume);
        Texture rim = Resources.Load<Texture2D>("TCardAceSelection/idle");
        Texture convergence = Resources.Load<Texture2D>("TCardAceSelection/confirm");
        if (area == null) return;
        foreach (Transform child in area)
        {
            var card = child.GetComponent<CardController>();
            if (card == null || card.data == null || !child.gameObject.activeInHierarchy) continue;
            var root = NewRect("ACE | Crimson card contour", transform);
            var item = new Target { card = card, root = root,
                shadow = NewLight("ACE | Dark separation", root, Resources.Load<Texture2D>("TCardAceSelection/shadow")),
                rim = NewLight("AE | Breathing edge", root, rim),
                convergence = NewLight("AE | Inward confirmation", root, convergence) };
            item.convergence.gameObject.SetActive(false);
            targets.Add(item); Align(item);
        }
    }
    static RectTransform NewRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform)); go.layer = parent.gameObject.layer;
        go.transform.SetParent(parent, false); var r = (RectTransform)go.transform;
        r.anchorMin = r.anchorMax = new Vector2(.5f,.5f); return r;
    }
    static AceSpellRing NewLight(string name, Transform parent, Texture texture)
    {
        var light = NewRect(name, parent).gameObject.AddComponent<AceSpellRing>();
        light.Configure(texture); return light;
    }
    void Align(Target item)
    {
        Image art = item.card.artworkImage;
        var source = art != null ? art.rectTransform : item.card.transform as RectTransform;
        if (source == null) return;
        Rect area = art != null ? AttackMotionPresentation.ArtworkRect(art) : source.rect;
        Vector3 right = transform.InverseTransformVector(source.TransformVector(Vector3.right));
        Vector3 up = transform.InverseTransformVector(source.TransformVector(Vector3.up));
        item.cardSize = new Vector2(area.width * right.magnitude, area.height * up.magnitude);
        Vector3 center = transform.InverseTransformPoint(source.TransformPoint(area.center));
        item.root.localPosition = center + (Vector3)settings.offset;
        item.root.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(right.y, right.x) * Mathf.Rad2Deg);
        item.root.localScale = Vector3.one;
        item.rim.rectTransform.sizeDelta = Vector2.Scale(item.cardSize, new Vector2(800f/600f,1160f/922f)) * settings.size;
    }
    public void Confirm(CardController target)
    {
        if (IsConfirming) return;
        if (chosen == null || chosen.card != target)
        {
            ClearPreview(); chosen = targets.Find(t => t.card == target);
            if (chosen != null) Align(chosen);
        }
        if (chosen == null) return;
        confirmed = age; sound.Stop();
        confirmationLock = PresentationSequenceLock.Acquire(this); confirmationLock.PauseGame();
        chosen.convergence.gameObject.SetActive(true);
    }
    public void Preview(CardController target)
    {
        if (IsConfirming) return;
        ClearPreview();
        chosen = targets.Find(t => t.card == target);
        if (chosen == null) return;
        Align(chosen); previewStarted = age; lastLift = 0f;
        original = target.artworkImage;
        if (original != null)
        {
            originalEnabled = original.enabled;
            proxy = NewRect("ACE | Selected card lift", chosen.root).gameObject.AddComponent<Image>();
            proxy.sprite = original.overrideSprite; proxy.color = original.color;
            proxy.material = original.material; proxy.raycastTarget = false;
            proxy.rectTransform.sizeDelta = chosen.cardSize;
            CardFaceFit.Ensure(proxy);
            proxy.transform.SetAsFirstSibling(); original.enabled = false;
            hiddenCard = target.GetComponent<CanvasGroup>(); addedGroup = hiddenCard == null;
            if (addedGroup) hiddenCard = target.gameObject.AddComponent<CanvasGroup>();
            savedAlpha = hiddenCard.alpha; hiddenCard.alpha = 0f;
        }
    }
    public void ClearPreview()
    {
        ReleaseCardVisual();
        if (chosen != null && chosen.card != null) Align(chosen);
        chosen = null; previewStarted = -1f; lastLift = 0f;
    }
    // Restore the real artwork before the normal graveyard transfer; never leave a card hidden.
    public void ReleaseCardVisual()
    {
        if (original != null) original.enabled = originalEnabled;
        original = null;
        if (hiddenCard != null) { hiddenCard.alpha = savedAlpha; if (addedGroup) Destroy(hiddenCard); }
        hiddenCard = null; addedGroup = false;
        if (proxy != null) Destroy(proxy.gameObject);
        proxy = null;
    }
    void LateUpdate()
    {
        if (settings == null) return;
        age += Time.unscaledDeltaTime * Mathf.Max(.1f, settings.speed);
        if (owner == null || !owner.isActiveAndEnabled || owner.IsBattleEnded) { Destroy(gameObject); return; }
        bool selecting = owner.IsSelectingDestroyTarget();
        if (!selecting && !IsConfirming && ending < 0f) { ending = age; sound.Stop(); }
        float fade = ending < 0f ? 1f : 1f - (age-ending)/.35f;
        if (fade <= 0f || (IsConfirming && age-confirmed >= settings.confirmationDuration)) { Destroy(gameObject); return; }
        if (selecting && !IsConfirming && waiting != null && age >= nextChime)
        { sound.PlayOneShot(waiting, volume*.22f); nextChime = age + Mathf.Max(1.8f,waiting.length); }
        float intro = Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.08f,settings.introDuration,age));
        float breath = Mathf.Lerp(settings.minimumBreath,1f,(1f-Mathf.Cos(age*2f*Mathf.PI/settings.breathPeriod))*.5f);
        float progress = IsConfirming ? (age-confirmed)/settings.confirmationDuration : 0f;
        foreach (var item in targets)
        {
            if (!IsConfirming)
            {
                bool valid = item.card != null && item.card.gameObject.activeInHierarchy;
                item.root.gameObject.SetActive(valid); if (!valid) continue;
                if (item != chosen) Align(item);
            }
            item.shadow.rectTransform.sizeDelta = item.rim.rectTransform.sizeDelta;
            item.shadow.SetReveal(IsConfirming ? 1f : intro);
            item.rim.SetReveal(IsConfirming ? 1f : intro);
            float alpha = intro * breath * fade;
            if (IsConfirming) alpha *= item == chosen ? 1f-Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.59f,1f,progress)) : 1f-Mathf.SmoothStep(0f,1f,Mathf.Clamp01(progress*1.9f));
            Color tint = settings.tint; tint.a *= alpha; item.rim.color = tint;
            item.shadow.color = new Color(0f,0f,0f,.92f * alpha);
        }
        if (chosen != null && previewStarted >= 0f)
        {
            float lift = Mathf.SmoothStep(0f,1f,Mathf.Clamp01((age-previewStarted)/.3f));
            chosen.root.localScale = Vector3.one * Mathf.Lerp(1f,settings.confirmationScale,lift);
            chosen.root.anchoredPosition += Vector2.up * (settings.confirmationLift * chosen.cardSize.x / 600f * (lift-lastLift)); lastLift = lift;
        }
        if (IsConfirming && chosen != null)
        {
            float d = settings.confirmationExpansion * (1f-Mathf.SmoothStep(0f,1f,Mathf.Clamp01(progress/.55f)));
            Vector2 size = chosen.cardSize + Vector2.one * (d*chosen.cardSize.x/600f);
            chosen.convergence.rectTransform.sizeDelta = Vector2.Scale(size,new Vector2(800f/600f,1160f/922f))*settings.size;
            Color tint = settings.tint;
            tint.a *= Mathf.SmoothStep(0f,1f,Mathf.Clamp01(progress/.23f))*(1f-Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.55f,1f,progress)));
            chosen.convergence.color = tint;
        }
    }
    float lastLift;
    void OnDisable() { ReleaseCardVisual(); confirmationLock?.Dispose(); confirmationLock = null; }
}
