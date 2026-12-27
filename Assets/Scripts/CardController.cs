using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class CardController : MonoBehaviour
{
    [Header("Card Data")]
    public CardData data;

    [Header("UI")]
    public Image artworkImage;

    public RectTransform tapVisual;
    [Header("Rest lowlight")]
    [SerializeField, Range(0f, 1f)] float restDarkness = 0.1f;
    [SerializeField, HideInInspector] Image restArtwork;
    [SerializeField, HideInInspector] Color artworkColorBeforeRest = Color.white;
    [SerializeField, HideInInspector] bool artworkIsDimmed;
    float restBlend,restBlendStart,restBlendTarget,restBlendElapsed;
    public float RestVisualBlend=>restBlend;
    float nineRestShadowStarted=float.NegativeInfinity;
    public const float NineRestShadowDuration=.68f;
    public static float NineRestShadow(float age)
    {
        if(age<0||age>=NineRestShadowDuration)return 0;
        float fadeIn=Mathf.SmoothStep(0,1,age/.16f);
        float fadeOut=1-Mathf.SmoothStep(0,1,(age-.16f)/.52f);
        return .52f*fadeIn*fadeOut;
    }
    public void TapFromNine()
    {
        if(!isTapped)nineRestShadowStarted=Time.unscaledTime;
        Tap();
    }
    public TextMeshProUGUI costText;
    public TextMeshProUGUI attackText;
    public TextMeshProUGUI hpText;

    [Header("Attack Glow")]
    public GameObject attackGlow;

    [SerializeField]
    private CardGlow cardGlow;

    [Header("State")]
    public bool isTapped = false;
    public bool hasSummonSickness = false;
    [SerializeField,HideInInspector] bool playedFromReverse;
    public bool PlayedFromReverse=>playedFromReverse;
    public static bool CanReceiveSummonSickness(CardData card)
    {
        if(card==null)return false;
        return card.effectTypes==null||!System.Array.Exists(card.effectTypes,e=>e==EffectType.CannotAttack||e==EffectType.NoSummonSickness||e==EffectType.DestroyOneEnemyBattle||e==EffectType.TapAllEnemyBattle||e==EffectType.InstantDestroySelf||e==EffectType.JokerClearBattleArea);
    }
    public void BeginNormalPlay(){playedFromReverse=false;GetComponent<CardReadinessVisual>()?.ResetPreparationTransition();}
    public void MarkPlayedFromReverse(){playedFromReverse=true;SetSummonSickness(false);}
    bool attackPresentationActive;
    int attackPresentationHolds;
    public bool AttackPresentationActive=>attackPresentationActive||attackPresentationHolds>0;
    // Guard previews and attack execution may overlap; neither may release the other's visual hold.
    public System.IDisposable HoldAttackPresentation()
    {
        attackPresentationHolds++;UpdateTapVisual();return new AttackVisualHold(this);
    }
    sealed class AttackVisualHold:System.IDisposable
    {
        CardController owner;
        public AttackVisualHold(CardController owner){this.owner=owner;}
        public void Dispose(){var card=owner;owner=null;if(card!=null){card.attackPresentationHolds=Mathf.Max(0,card.attackPresentationHolds-1);card.UpdateTapVisual();}}
    }
    public void SetAttackPresentationActive(bool value){if(attackPresentationActive==value)return;attackPresentationActive=value;UpdateTapVisual();}
    public void RefreshStateVisuals(){UpdateTapVisual();}
    // Battle proxies show the artwork before the logical rest tint was applied.
    public Color UnrestedArtworkColor => artworkIsDimmed ? artworkColorBeforeRest : artworkImage!=null ? artworkImage.color : Color.white;

    private float lastClickTime = 0f;
    private const float DOUBLE_CLICK_TIME = 0.3f;

    private bool isAttackable = false;


    void Awake()
    {
        if(GetComponent<CardBoundaryShadow>()==null)gameObject.AddComponent<CardBoundaryShadow>();
        RemoveLegacyRestOverlay();
        if(GetComponent<CardReadinessVisual>()==null)gameObject.AddComponent<CardReadinessVisual>();
        // CardGlowを自動取得
        if(cardGlow == null)
            cardGlow = GetComponentInChildren<CardGlow>(true);

        // 旧AttackGlowがある場合は最初にOFF
        if(attackGlow != null)
            attackGlow.SetActive(false);

        // CardGlowも最初はOFF
        if(cardGlow != null)
            cardGlow.gameObject.SetActive(false);
    }


    void Start()
    {
        // カード名からPowerを取得
        if(data != null)
        {
            string cardName = data.cardName;

            if(int.TryParse(cardName, out int power))
            {
                data.power = power;
            }
        }

        Refresh();
    }


    public void SetData(CardData newData)
    {
        data = newData;

        Refresh();
    }


    public void Refresh()
    {
        if(data == null)
            return;

        if (CardActionIcon.IsGuard(data) && GetComponent<CardGuardBadge>() == null)
            gameObject.AddComponent<CardGuardBadge>();
        if ((BattleAreaLayout.IsSpell(data)||SwiftPlayPresentation.IsJoker(this)) && GetComponent<CardActBadge>() == null)
            gameObject.AddComponent<CardActBadge>();
        if (CardSwiftBadge.IsSwift(data) && GetComponent<CardSwiftBadge>() == null)
            gameObject.AddComponent<CardSwiftBadge>();
        if (CardMonarchBadge.IsMonarch(data) && GetComponent<CardMonarchBadge>() == null)
            gameObject.AddComponent<CardMonarchBadge>();


        // =========================
        // Cost
        // =========================

        int cost;

        // Joker
        if(data.cardName == "Joker")
        {
            cost = 13;
        }
        // Ace
        else if(data.power == 1)
        {
            cost = 4;
        }
        else
        {
            cost = data.power;
        }

        if(costText != null)
            costText.text = cost.ToString();


        // =========================
        // Artwork
        // =========================

        if(artworkImage != null)
        {
            artworkImage.sprite = data.artwork;
        }


        // =========================
        // Attack / HP
        // =========================

        if(attackText != null)
            attackText.text = "";

        if(hpText != null)
            hpText.text = "";


        UpdateTapVisual();
        UpdateAttackGlow();
    }


    // ========================================
    // Tap
    // ========================================

    public void Tap()
    {
        isTapped = true;

        UpdateTapVisual();
        UpdateAttackGlow();
    }


    public void Untap()
    {
        isTapped = false;
        nineRestShadowStarted=float.NegativeInfinity;

        UpdateTapVisual();
        UpdateAttackGlow();
    }


    // ========================================
    // Attackable
    // ========================================

    public void SetAttackable(bool value)
    {
        isAttackable = value;

        UpdateAttackGlow();
    }


    public bool IsAttackable()
    {
        return isAttackable;
    }


    // ========================================
    // Attack Glow
    // ========================================

    void UpdateAttackGlow()
    {
        bool shouldGlow =
            isAttackable &&
            !isTapped &&
            !hasSummonSickness &&
            !SwiftPlayPresentation.IsPending(this) &&
            !CardActionIcon.IsGuard(data);


        // 旧AttackGlow
        if(attackGlow != null)
        {
            attackGlow.SetActive(shouldGlow);
        }


        // 新CardGlow
        if(cardGlow != null)
        {
            if(shouldGlow)
            {
                cardGlow.gameObject.SetActive(true);
                cardGlow.PlayGlow();
            }
            else
            {
                cardGlow.StopGlow();
                cardGlow.gameObject.SetActive(false);
            }
        }
    }


    // ========================================
    // Tap Visual
    // ========================================

    void UpdateTapVisual()
    {
        RectTransform target = tapVisual != null
            ? tapVisual : GetComponent<RectTransform>();
        if (target != null) target.localRotation = Quaternion.identity;
        // All visible cards in a raised stack share the King's rest tint.
        bool visuallyRested=isTapped;
        bool suppressRest=AttackPresentationActive;
        var parent=transform.parent;
        if(parent!=null&&parent.TryGetComponent<StackedCard>(out var parentStack)&&parentStack.baseCard==gameObject&&parent.TryGetComponent<CardController>(out var king)){
            visuallyRested|=king.isTapped;
            suppressRest|=king.AttackPresentationActive;
        }
        // Tint the sprite itself so its alpha, rounded edges and position stay exact.
        if (artworkIsDimmed && restArtwork != artworkImage)
        {
            if (restArtwork != null) restArtwork.color = artworkColorBeforeRest;
            artworkIsDimmed = false;restBlend=restBlendTarget=0;
        }
        if (visuallyRested && !suppressRest && artworkImage != null)
        {
            if (!artworkIsDimmed)
            {
                restArtwork = artworkImage;
                artworkColorBeforeRest = artworkImage.color;
                artworkIsDimmed = true;
            }
        }
        float next=visuallyRested&&!suppressRest?1:0;
        if(!Mathf.Approximately(next,restBlendTarget)){restBlendStart=restBlend;restBlendTarget=next;restBlendElapsed=0;}
        // Attack artwork is clean immediately; logical rest/ready changes use the fade below.
        if(suppressRest||!Application.isPlaying||!gameObject.activeInHierarchy)restBlend=restBlendTarget;
        ApplyRestBlend();
        if(TryGetComponent<StackedCard>(out var stack)&&stack.baseCard!=null&&stack.baseCard.TryGetComponent<CardController>(out var basis))
            basis.RefreshStateVisuals();
    }

    public void TickRestVisual(float deltaTime)
    {
        if(!artworkIsDimmed||restArtwork==null)return;
        var settings=CardReadinessSettings.Load();
        float duration=restBlendTarget>restBlend?settings.restFadeDuration:settings.readyFadeDuration;
        if(!Mathf.Approximately(restBlend,restBlendTarget)){
            restBlendElapsed+=Mathf.Max(0,deltaTime);
            restBlend=Mathf.Lerp(restBlendStart,restBlendTarget,duration<=0?1:Mathf.SmoothStep(0,1,Mathf.Clamp01(restBlendElapsed/duration)));
        }
        ApplyRestBlend();
    }
    void ApplyRestBlend()
    {
        if(!artworkIsDimmed||restArtwork==null)return;
        float brightness=1f-Mathf.Clamp01(CardReadinessSettings.Load().restDarkness)*restBlend;
        float shadowStarted=nineRestShadowStarted;
        bool suppressShadow=AttackPresentationActive;
        if(transform.parent!=null&&transform.parent.TryGetComponent<StackedCard>(out var stack)&&stack.baseCard==gameObject&&transform.parent.TryGetComponent<CardController>(out var king))
        {shadowStarted=king.nineRestShadowStarted;suppressShadow|=king.AttackPresentationActive;}
        if(!suppressShadow)brightness*=1-NineRestShadow(Time.unscaledTime-shadowStarted);
        var original=artworkColorBeforeRest;
        restArtwork.color=new Color(original.r*brightness,original.g*brightness,original.b*brightness,original.a);
        if(restBlendTarget==0&&restBlend<=.00001f){restArtwork.color=original;artworkIsDimmed=false;}
    }

    void RemoveLegacyRestOverlay()
    {
        foreach (Image image in GetComponentsInChildren<Image>(true))
        {
            if (image.gameObject.name != "RestLowlight") continue;
            image.gameObject.SetActive(false);
            Destroy(image.gameObject);
        }
    }
    // ========================================
    // Summon Sickness
    // ========================================

    public void SetSummonSickness(bool value)
    {
        bool wasPreparing=hasSummonSickness;
        hasSummonSickness=value&&!playedFromReverse&&CanReceiveSummonSickness(data);
        if(hasSummonSickness&&!wasPreparing)GetComponent<CardReadinessVisual>()?.ResetPreparationTransition();
        if(!hasSummonSickness)GetComponent<CardReadinessVisual>()?.ClearPreparationTransition();
        var layout=transform.parent!=null?transform.parent.GetComponent<BattleAreaLayout>():null;
        if(layout!=null)layout.MarkDirty();
        UpdateAttackGlow();
    }


    // ========================================
    // Double Click
    // ========================================

    public bool IsDoubleClick()
    {
        float currentTime = Time.time;

        bool isDouble =
            currentTime - lastClickTime <= DOUBLE_CLICK_TIME;

        lastClickTime = currentTime;

        return isDouble;
    }
}
