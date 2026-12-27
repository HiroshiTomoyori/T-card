using System;
using System.Collections.Generic;
using UnityEngine;
using DG.Tweening;

[RequireComponent(typeof(CCP.CardGroup))]
public class BattleAreaLayout : MonoBehaviour, UnityEngine.EventSystems.IDropHandler
{
    [Serializable]
    public class LayoutSetting
    {
        [Tooltip("表示するカード画像の横幅")]
        public float cardWidth;

        [Tooltip("カード画像同士の間隔。負数なら重なります")]
        public float gap;

        public LayoutSetting(float width, float spacing)
        {
            cardWidth = width;
            gap = spacing;
        }
    }

    [Header("フィールド")]
    [Range(1, 6)]
    public int maxCards = 6;

    public void OnDrop(UnityEngine.EventSystems.PointerEventData data) =>
        FieldDropPresentation.ForwardFieldCardDrop(transform, data);

    public static bool IsSpell(CardData data)
    {
        return data != null && data.effectTypes != null && Array.Exists(data.effectTypes,
            effect => effect == EffectType.DestroyOneEnemyBattle || effect == EffectType.TapAllEnemyBattle);
    }

    public static bool CanAccept(Transform area, CardController replacedCard = null)
    {
        if(area == null) return false;
        BattleAreaLayout layout = area.GetComponent<BattleAreaLayout>();
        int limit = layout != null ? Mathf.Clamp(layout.maxCards, 1, 6) : 6;
        int count = 0;
        foreach(Transform child in area)
        {
            CardController card = child.GetComponent<CardController>();
            if(card != null && card.data != null && child.gameObject.activeInHierarchy && card != replacedCard && !IsSpell(card.data)) count++;
        }
        return count < limit;
    }

    [Min(1f)]
    public float fieldWidth = 900f;

    public Vector2 layoutCenter = Vector2.zero;

    [Header("カード自体のサイズ")]
    [Tooltip("1 = 基準サイズ、0.8 = 80%、1.2 = 120%。配置間隔は変わりません")]
    [Min(0.01f)]
    public float cardSize = 1f;

    [Header("枚数ごとのサイズ・間隔")]
    [Tooltip("Element 0 = 1枚、Element 6 = 7枚")]
    public LayoutSetting[] layouts =
    {
        new LayoutSetting(190f, 30f),
        new LayoutSetting(190f, 30f),
        new LayoutSetting(180f, 25f),
        new LayoutSetting(165f, 20f),
        new LayoutSetting(150f, 15f),
        new LayoutSetting(135f, 12f),
        new LayoutSetting(120f, 10f)
    };

    [Header("アニメーション")]
    [Min(0.01f)]
    public float animationDuration = 0.25f;

    public Ease animationEase = Ease.OutCubic;

    private CCP.CardGroup group;

    private readonly List<CardController> fieldCards =
        new List<CardController>();

    private readonly List<CardController> previousCards =
        new List<CardController>();

    private readonly List<bool> previousTapped =
        new List<bool>();

    private readonly List<bool> previousSnapping =
        new List<bool>();

    private readonly List<bool> previousSickness=new List<bool>();
    TurnManager turnManager;float lastRearOffset,lastPreparingScale;
    public void MarkDirty(){dirty=true;}
    void ApplyReadiness(CardController card,ref Vector3 position,ref float scale,bool immediate=false)
    {
        if(!card.hasSummonSickness)return;
        var visual=card.GetComponent<CardReadinessVisual>();if(visual==null||!visual.PreparationLanded)return;
        float blend=immediate?visual.PreparationBlend:1;
        if(turnManager==null)turnManager=FindFirstObjectByType<TurnManager>();
        var settings=CardReadinessSettings.Load();
        position.y+=(turnManager!=null&&transform==turnManager.enemyBattleArea?1:-1)*settings.rearOffset*blend;
        scale*=Mathf.Lerp(1,settings.preparingScale,blend);
    }
    private bool dirty = true;
    private bool lastFourCardBaseline;

    public int CardCount
    {
        get
        {
            CollectCards();
            int count = 0;
            foreach(CardController card in fieldCards)
                if(!IsSpell(card.data)) count++;
            return count;
        }
    }

    public bool IsFull
    {
        get { return !CanAccept(transform); }
    }

    private void Awake()
    {
        PrepareGroup();
    }

    private void OnEnable()
    {
        dirty = true;
    }

    private void OnValidate()
    {
        maxCards = Mathf.Clamp(maxCards, 1, 6);
        fieldWidth = Mathf.Max(1f, fieldWidth);
        animationDuration =
            Mathf.Max(0.01f, animationDuration);

        dirty = true;
    }

    struct HeldCardPose
    {
        public Transform card;
        public Vector3 position, scale;
        public Quaternion rotation;
    }
    readonly List<HeldCardPose> destructionPoses = new List<HeldCardPose>();
    public bool IsDestructionLayoutHeld => destructionPoses.Count > 0;

    // Capture once before any victim leaves the field. Simultaneous destructions
    // share this snapshot until the final effect reaches its last 0.8 seconds.
    public void FreezeForDestruction()
    {
        if (destructionPoses.Count > 0) return;
        foreach (Transform child in transform)
        {
            if (!child.gameObject.activeInHierarchy || child.GetComponent<CardController>() == null) continue;
            destructionPoses.Add(new HeldCardPose { card=child, position=child.localPosition,
                rotation=child.localRotation, scale=child.localScale });
            child.DOKill();
        }
        dirty = true;
    }
    bool HoldDestructionLayout()
    {
        if (PetalDestructionPresentation.LayoutHoldCount <= 0)
        {
            if (destructionPoses.Count > 0) { destructionPoses.Clear(); dirty = true; }
            return false;
        }
        if (destructionPoses.Count == 0) FreezeForDestruction();
        foreach (var pose in destructionPoses)
        {
            if (pose.card == null || pose.card.parent != transform) continue;
            pose.card.DOKill();
            pose.card.localPosition = pose.position;
            pose.card.localRotation = pose.rotation;
            pose.card.localScale = pose.scale;
            var pro = pose.card.GetComponent<CCP.Card>();
            if (pro != null) { pro.destinationPosition=pose.card.position; pro.destinationRotation=pose.card.rotation; }
        }
        dirty = true;
        return true;
    }
    private void LateUpdate()
    {
        if (HoldDestructionLayout()) return;
        var readiness=CardReadinessSettings.Load();if(lastRearOffset!=readiness.rearOffset||lastPreparingScale!=readiness.preparingScale){lastRearOffset=readiness.rearOffset;lastPreparingScale=readiness.preparingScale;dirty=true;}
        bool baseline=FieldHighlightSettings.Load().useFourCardSizeFromStart;
        if(baseline!=lastFourCardBaseline){lastFourCardBaseline=baseline;dirty=true;}
        CollectCards();

        if (dirty || HasChanged())
        {
            Refresh();
        }
    }

    private void PrepareGroup()
    {
        if (group == null)
        {
            group = GetComponent<CCP.CardGroup>();
        }

        if (group == null)
            return;

        group.isPlayerHand = false;
        group.allowPickup = false;

        // フィールドではCCPの並び替え・クリック処理を使わない
        group.enabled = false;

        if (group.cards == null)
        {
            group.cards = new List<CCP.Card>();
        }
    }

    private void CollectCards()
    {
        fieldCards.Clear();

        for (int i = 0; i < transform.childCount; i++)
        {
            Transform child = transform.GetChild(i);

            if (!child.gameObject.activeInHierarchy)
                continue;

            CardController controller =
                child.GetComponent<CardController>();

            if (controller == null || controller.data == null || IsSpell(controller.data))
                continue;

            fieldCards.Add(controller);
        }
    }

    private bool IsSnapping(CardController controller)
    {
        CardDrag drag = controller.GetComponent<CardDrag>();

        return drag != null && drag.IsDropSnapPlaying;
    }

    private bool HasChanged()
    {
        if (fieldCards.Count != previousCards.Count)
            return true;

        for (int i = 0; i < fieldCards.Count; i++)
        {
            CardController controller = fieldCards[i];

            if (controller != previousCards[i])
                return true;

            if (controller.hasSummonSickness != previousSickness[i])return true;
            if (controller.isTapped != previousTapped[i])
                return true;

            if (IsSnapping(controller) != previousSnapping[i])
                return true;
        }

        return false;
    }

    private void RememberState()
    {
        previousCards.Clear();
        previousTapped.Clear();
        previousSickness.Clear();
        previousSnapping.Clear();

        foreach (CardController controller in fieldCards)
        {
            previousCards.Add(controller);
            previousTapped.Add(controller.isTapped);
            previousSickness.Add(controller.hasSummonSickness);
            previousSnapping.Add(IsSnapping(controller));
        }

        dirty = false;
    }

    public void Refresh()
    {
        if (HoldDestructionLayout()) return;
        PrepareGroup();
        CollectCards();

        if (group == null)
            return;

        group.cards.RemoveAll(card =>
            card == null ||
            card.transform.parent != transform ||
            !card.gameObject.activeInHierarchy
        );

        var orderedCards = new List<CCP.Card>();

        foreach (CardController controller in fieldCards)
        {
            CCP.Card card =
                controller.GetComponent<CCP.Card>();

            if (card == null)
            {
                card = controller.gameObject
                    .AddComponent<CCP.Card>();
            }

            card.isBeingMovedManually = IsSnapping(controller);
            // フィールドの移動のみCCPを使用する
            card.enabled = false;

            if (card.parentCardGroup != group)
            {
                Vector3 savedScale =
                    card.transform.localScale;

                if (card.parentCardGroup != null)
                {
                    card.parentCardGroup.RemoveCard(card);
                }

                controller.GetComponent<CardDrag>()?.ResetFieldVisualScale();
                group.AddBack(card);

                card.transform.localScale = savedScale;
            }

            card.isBeingMovedManually =
                IsSnapping(controller);

            orderedCards.Add(card);
        }

        group.cards.Clear();
        group.cards.AddRange(orderedCards);

        int count = fieldCards.Count;

        if (count == 0)
        {
            RememberState();
            return;
        }

        LayoutSetting setting = GetSetting(count);

        float width = Mathf.Max(1f, setting.cardWidth);

        // 中心間隔がゼロ以下にならないようにする
        float gap = Mathf.Max(
            -width + 1f,
            setting.gap
        );

        float totalWidth =
            width * count + gap * (count - 1);

        // 指定したフィールド幅に収める
        float fit = Mathf.Min(
            1f,
            fieldWidth / Mathf.Max(1f, totalWidth)
        );

        width *= fit;
        gap *= fit;

        float spacing = width + gap;
        float centerIndex = (count - 1) * 0.5f;

        for (int i = 0; i < count; i++)
        {
            CardController controller = fieldCards[i];
            CCP.Card card = orderedCards[i];

            RectTransform rect =
                controller.GetComponent<RectTransform>();

            if (rect == null)
                continue;

            ResetFieldTilt(card);

            // Frontの実際の幅から拡大率を計算
            float visualWidth =
                GetVisualWidth(card, rect);

            float targetScale =
                width / Mathf.Max(1f, visualWidth)
                * Mathf.Max(0.01f, cardSize);

            Vector3 localPosition = new Vector3(
                layoutCenter.x +
                    (i - centerIndex) * spacing,
                layoutCenter.y,
                0f
            );

            ApplyReadiness(controller,ref localPosition,ref targetScale);
            Vector3 worldPosition = transform.TransformPoint(localPosition);

            Quaternion localRotation = Quaternion.identity;

            Quaternion worldRotation =
                transform.rotation * localRotation;

            if (IsSnapping(controller))
            {
                controller.GetComponent<CardDrag>().PlayBattlePlacement(
                    worldPosition, worldRotation, targetScale, animationDuration);
                continue;
            }

            if(controller.TryGetComponent<JokerArrivalPresentation>(out var arrival)&&arrival.IsMoving)continue;

            var readinessVisual=controller.GetComponent<CardReadinessVisual>();
            bool preparing=controller.hasSummonSickness&&readinessVisual!=null&&readinessVisual.IsPreparationTransitioning;
            if(preparing)
            {
                float duration=Mathf.Max(.01f,readinessVisual.PreparationTimeRemaining);
                card.destinationPosition=worldPosition;card.destinationRotation=worldRotation;rect.DOKill();
                rect.DOMove(worldPosition,duration).SetEase(Ease.InOutSine).SetUpdate(true);
                rect.DORotateQuaternion(worldRotation,duration).SetEase(Ease.InOutSine).SetUpdate(true);
                rect.DOScale(Vector3.one*targetScale,duration).SetEase(Ease.InOutSine).SetUpdate(true);
            }
            else
            {
                // Layout is presentation: it must continue while gameplay time is paused.
                card.destinationPosition=worldPosition;card.destinationRotation=worldRotation;
                rect.DOKill();
                rect.DOMove(worldPosition,animationDuration).SetEase(animationEase).SetUpdate(true);
                rect.DORotateQuaternion(worldRotation,animationDuration).SetEase(animationEase).SetUpdate(true);
                rect.DOScale(Vector3.one*targetScale,animationDuration).SetEase(animationEase).SetUpdate(true);
            }
        }

        RememberState();
    }

    // Field roots are upright, but the hand's 3D tilt lives on nested visual transforms.
    // Clear only those hand-only rotations; leave the flipper and gameplay root untouched.
    public static void ResetFieldTilt(CCP.Card card)
    {
        if (card == null) return;
        ResetHandRotation(card.cardTilter);
        ResetHandRotation(card.cardDragRotator);
    }
    static void ResetHandRotation(GameObject visual)
    {
        if (visual == null) return;
        visual.transform.DOKill();
        visual.transform.localRotation = Quaternion.identity;
    }

    // Predict the final slot while the committed card is still outside the field.
    public void GetIncomingPlacement(CardController replaced,out Vector3 position,out Vector2 visualSize)
    {
        CollectCards();
        int replacementIndex = replaced != null ? fieldCards.IndexOf(replaced) : -1;
        int count = fieldCards.Count + (replacementIndex < 0 ? 1 : 0);
        Slot(count, replacementIndex < 0 ? count - 1 : replacementIndex, out Vector3 local, out float width);
        position=transform.TransformPoint(local);visualSize=new Vector2(width,width*1.5f)*Mathf.Max(.01f,cardSize);
    }
    // Start the existing cards toward their final slots before the incoming card lands.
    public bool PrepareIncomingSpace()
    {
        if(HoldDestructionLayout()||!CanAccept(transform))return false;
        Refresh();
        int count=fieldCards.Count+1;
        for(int i=0;i<fieldCards.Count;i++)
        {
            var controller=fieldCards[i];var rect=controller.GetComponent<RectTransform>();
            if(rect==null||IsSnapping(controller))continue;
            var card=controller.GetComponent<CCP.Card>();if(card==null)continue;
            Slot(count,i,out Vector3 position,out float width);
            float scale=width/Mathf.Max(1,GetVisualWidth(card,rect))*Mathf.Max(.01f,cardSize);
            ApplyReadiness(controller,ref position,ref scale);
            var destination=transform.TransformPoint(position);
            card.destinationPosition=destination;card.destinationRotation=transform.rotation;
            rect.DOKill();rect.DOMove(destination,animationDuration).SetEase(animationEase).SetUpdate(true);
            rect.DORotateQuaternion(transform.rotation,animationDuration).SetEase(animationEase).SetUpdate(true);
            rect.DOScale(Vector3.one*scale,animationDuration).SetEase(animationEase).SetUpdate(true);
        }
        return true;
    }
    internal float CurrentSlotSpacing()
    {
        CollectCards();
        int count = Mathf.Max(2, fieldCards.Count);
        Slot(count, 0, out Vector3 first, out _);
        Slot(count, 1, out Vector3 second, out _);
        return second.x - first.x;
    }

    void Slot(int count,int index,out Vector3 position,out float width)
    {
        var setting=GetSetting(count);width=Mathf.Max(1,setting.cardWidth);float gap=Mathf.Max(-width+1,setting.gap);
        float fit=Mathf.Min(1,fieldWidth/Mathf.Max(1,width*count+gap*(count-1)));width*=fit;gap*=fit;
        position=new Vector3(layoutCenter.x+(index-(count-1)*.5f)*(width+gap),layoutCenter.y,0);
    }
    public void PlaceImmediately(CardController controller,bool allowDuringDestruction=false)
    {
        if(!allowDuringDestruction&&HoldDestructionLayout())return;
        if(allowDuringDestruction&&controller!=null)destructionPoses.RemoveAll(p=>p.card==controller.transform);
        CollectCards();int index=fieldCards.IndexOf(controller);if(index<0)return;
        Slot(fieldCards.Count,index,out Vector3 position,out float width);
        var rt=controller.GetComponent<RectTransform>();if(rt==null)return;
        var card=controller.GetComponent<CCP.Card>();ResetFieldTilt(card);float scale=width/Mathf.Max(1,GetVisualWidth(card,rt))*Mathf.Max(.01f,cardSize);ApplyReadiness(controller,ref position,ref scale,true);rt.DOKill();rt.localPosition=position;rt.localRotation=Quaternion.identity;
        rt.localScale=Vector3.one*scale;
        controller.GetComponent<CardReadinessVisual>()?.NotifyFieldLanded();
    }

    private LayoutSetting GetSetting(int count)
    {
        if (layouts == null || layouts.Length == 0)
        {
            return new LayoutSetting(190f, 20f);
        }

        int index = Mathf.Clamp(
            count - 1,
            0,
            layouts.Length - 1
        );

        var setting=layouts[index] ?? new LayoutSetting(190f,20f);
        if(count<4&&FieldHighlightSettings.Load().useFourCardSizeFromStart)
        {
            var four=layouts[Mathf.Min(3,layouts.Length-1)];
            if(four!=null)return new LayoutSetting(four.cardWidth,setting.gap);
        }
        return setting;
    }

    private float GetVisualWidth(
        CCP.Card card,
        RectTransform root
    )
    {
        RectTransform frontRect = null;

        if (card != null && card.front != null)
        {
            frontRect =
                card.front.GetComponent<RectTransform>();
        }

        if (frontRect == null)
            return root.rect.width;

        // 現在のルートの拡大率を除いて計算する
        float rootUnitWidth =
            root.TransformVector(Vector3.right).magnitude;

        float frontWorldWidth =
            frontRect.TransformVector(
                Vector3.right * frontRect.rect.width
            ).magnitude;

        if (rootUnitWidth < 0.0001f)
            return root.rect.width;

        return frontWorldWidth / rootUnitWidth;
    }
}
