using System;
using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

public class WallAreaLayout : MonoBehaviour
{
    public const int MaximumWalls = 6;
    [SerializeField] float maxWidth = 500f;
    [SerializeField] float overlapLimit = 60f;
    [Header("Wall slots / CCP")]
    [SerializeField, Range(1, MaximumWalls)] int slotCount = MaximumWalls;
    [Tooltip("Card width (X) and height (Y) in UI units. Each side can be configured independently.")]
    [SerializeField] Vector2 cardSize = new Vector2(70f, 105f);
    [SerializeField] Vector2 layoutCenter;
    [Header("Wall gaps by count")]
    [Tooltip("Element 0 = 1 wall, Element 5 = 6 walls. Gap is the space between card edges; negative values overlap.")]
    [SerializeField] float[] gapsByCount = { -10f, -10f, -10f, -10f, -10f, -10f, -10f, -10f, -10f };
    [SerializeField, Min(0f)] float placementInterval = 0.06f;
    [Header("Opening dealer spread")]
    [SerializeField, Min(0.05f)] float openingSpreadDuration = 0.12f;
    [SerializeField] Vector2 openingStackOffset = new Vector2(-220f, 90f);
    [SerializeField, Min(0f)] float openingArcHeight = 0f;
    [SerializeField] float openingStackAngle = -25f;
    [Header("CCP placement animations")]
    [SerializeField] WallCardPlaceAnimation normalPlacement = new WallCardPlaceAnimation();
    [SerializeField] WallCardPlaceAnimation kingPlacement = new WallCardPlaceAnimation
    {
        enterFromRight = true, duration = 0.5f, travel = 240f,
        lift = 65f, startAngle = -18f, startScale = 0.65f, ease = Ease.OutBack
    };

    CCP.CardGroup group;
    CCP.Card[] slots;


    readonly Queue<Placement> pending = new Queue<Placement>();
    Coroutine placementRoutine;

    RectTransform openingDeck;
    OpeningShuffleSettings openingSettings;
    public void ConfigureOpeningDeal(RectTransform deck,OpeningShuffleSettings settings){openingDeck=deck;openingSettings=settings;}
    RectTransform kingDeck;
    OpeningShuffleSettings kingDealSettings;
    public void ConfigureKingDeal(RectTransform deck, OpeningShuffleSettings settings) { kingDeck = deck; kingDealSettings = settings; }
    bool collectingOpening;
    public void BeginOpeningPlacement() { collectingOpening = true; }
    public void EndOpeningPlacement() { collectingOpening = false; }
    struct Placement { public CCP.Card card; public int slot; public bool king; public bool opening; }
    public bool IsAnimating => placementRoutine != null;
    public Vector2 CardSize => new Vector2(Mathf.Max(1f, cardSize.x), Mathf.Max(1f, cardSize.y));
    public Vector3 PresentationBottomCenter => transform.TransformPoint(layoutCenter - Vector2.up * CardSize.y * .5f);
    public float PresentationSpan(int count)
    {
        count=Mathf.Clamp(count,1,Capacity);
        float gap=gapsByCount!=null&&count<=gapsByCount.Length?gapsByCount[count-1]:overlapLimit-cardSize.x;
        float spacing=Mathf.Max(1,CardSize.x+gap);
        if(count>1)spacing=Mathf.Min(spacing,Mathf.Max(1,maxWidth-CardSize.x)/(count-1));
        return CardSize.x+(count-1)*spacing;
    }
    public int Capacity => Mathf.Clamp(slotCount, 1, MaximumWalls);

    void Awake() { Prepare(); }
    void Prepare()
    {
        if (slots != null) return;
        slots = new CCP.Card[Capacity];
        group = GetComponent<CCP.CardGroup>();
        if (group == null) group = gameObject.AddComponent<CCP.CardGroup>();
        // Keep fixed slots: CCP's automatic fan layout/order must not compact them.
        group.enabled = false;
        group.CancelInvoke();
        group.allowPickup = false;
        group.isPlayerHand = false;
        group.cards = new List<CCP.Card>();
        foreach (LayoutGroup legacy in GetComponents<LayoutGroup>()) legacy.enabled = false;
        // A script reload discards this runtime slot array while scene cards remain.
        // Recover their registrations before reserving a slot for the next King.
        foreach (Transform child in transform)
        {
            if (child.GetComponent<CardController>() == null || !child.gameObject.activeSelf) continue;
            CanvasGroup canvasGroup = child.GetComponent<CanvasGroup>();
            if (canvasGroup != null && canvasGroup.alpha <= 0.01f) continue;
            int index = FindFreeSlot(false);
            if (index < 0) break;
            CCP.Card card = child.GetComponent<CCP.Card>();
            if (card == null) card = child.gameObject.AddComponent<CCP.Card>();
            card.enabled = false;
            card.transform.DOKill();
            card.SetCardGroup(group);
            card.isBeingMovedManually = false;
            slots[index] = card;
            group.cards.Add(card);
            LayoutElement element = child.GetComponent<LayoutElement>();
            if (element != null) element.ignoreLayout = true;
        }
    }
    public bool HasSpace
    {
        get { Prepare(); ReleaseBrokenWalls(); return FindFreeSlot(false) >= 0; }
    }
    int FindFreeSlot(bool fromRight)
    {
        for (int i = 0; i < slots.Length; i++)
        {
            int index = fromRight ? slots.Length - 1 - i : i;
            if (slots[index] == null) return index;
        }
        return -1;
    }
    Vector3 SlotPosition(int index)
    {
        int count = 0;
        int order = 0;
        for(int i = 0; i < slots.Length; i++)
        {
            if(slots[i] == null) continue;
            if(i < index) order++;
            count++;
        }
        float gap = gapsByCount != null && count > 0 && count <= gapsByCount.Length
            ? gapsByCount[count - 1] : overlapLimit - cardSize.x;
        float spacing = Mathf.Max(1f, cardSize.x + gap);
        if(count > 1)
            spacing = Mathf.Min(spacing, Mathf.Max(1f, maxWidth - cardSize.x) / (count - 1));
        return new Vector3(layoutCenter.x + (order - (count - 1) * 0.5f) * spacing, layoutCenter.y, 0f);
    }
    public bool AddWall(GameObject wall, bool fromKing, bool kingAtLeft=false)
    {
        Prepare();
        ReleaseBrokenWalls();
        int index = FindFreeSlot(false);
        if (wall == null || index < 0) return false;
        if(fromKing)
        {
            var existing=new List<CCP.Card>();foreach(var old in slots)if(old!=null)existing.Add(old);
            Array.Clear(slots,0,slots.Length);
            for(int n=0;n<existing.Count;n++)slots[n+(kingAtLeft?1:0)]=existing[n];
            index=kingAtLeft?0:existing.Count;
            var queued=pending.ToArray();pending.Clear();foreach(var placement in queued){var p=placement;p.slot=Array.IndexOf(slots,p.card);pending.Enqueue(p);}
        }


        wall.transform.SetParent(transform, false);
        ApplyCardSize(wall);
        CCP.Card card = wall.GetComponent<CCP.Card>();
        if (card == null) card = wall.AddComponent<CCP.Card>();
        card.enabled = false; // Target selection remains with EnemyWallClick.
        card.transform.DOKill();
        if (card.parentCardGroup != null) card.parentCardGroup.cards.Remove(card);
        card.SetCardGroup(group);
        group.cards.Add(card);
        card.isBeingMovedManually = true;
        slots[index] = card; // Reserve immediately, including cards queued for later.
        LayoutElement element = wall.GetComponent<LayoutElement>();
        if (element != null) element.ignoreLayout = true;
        card.transform.localPosition = SlotPosition(index);
        card.transform.localRotation = Quaternion.identity;
        card.transform.localScale = Vector3.zero;
        pending.Enqueue(new Placement { card = card, slot = index, king = fromKing, opening = collectingOpening });
        if (placementRoutine == null) placementRoutine = StartCoroutine(PlayPlacements());
        return true;
    }
    IEnumerator PlayPlacements()
    {
        yield return null; // Assign coroutine handle before completion is possible.
        while (pending.Count > 0)
        {
            if (pending.Peek().opening)
            {
                var batch = new List<Placement>();
                while (pending.Count > 0 && pending.Peek().opening) batch.Add(pending.Dequeue());
                yield return PlayOpeningSpread(batch);
                continue;
            }
            Placement item = pending.Dequeue();
            if (item.card == null || Array.IndexOf(slots,item.card)<0) continue;
            Vector3 target = transform.TransformPoint(SlotPosition(Array.IndexOf(slots,item.card)));
            item.card.destinationPosition = target;
            item.card.destinationRotation = transform.rotation;
            bool finished = false;
            CCP.IPlaceAnimation animation = item.king ? kingPlacement : normalPlacement;

            if (item.king)
            {
                yield return PlayKingPlacement(item.card, target);
                finished = true;
            }
            else animation.Place(item.card, target, () => finished = true);
            while (!finished && item.card != null && Array.IndexOf(slots,item.card)>=0) yield return null;
            if(item.card != null && Array.IndexOf(slots,item.card)>=0)
            {
                item.card.isBeingMovedManually = false;
                item.card.transform.localPosition = SlotPosition(Array.IndexOf(slots,item.card));
            }
            LayoutWalls();
            float elapsed = 0f;
            while (elapsed < placementInterval)
            {
                elapsed += item.king || CCP.CardControllerSettings.Instance.useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
                yield return null;
            }
        }
        placementRoutine = null;
    }
    IEnumerator PlayKingPlacement(CCP.Card card, Vector3 target)
    {
        var settings = KingWallAdditionSettings.Load();
        var rt = card != null ? card.transform as RectTransform : null;
        if (rt == null) yield break;
        var deck = kingDeck != null ? kingDeck : openingDeck;
        var source = deck != null ? OpeningShuffleView.DealPosition(deck) : target;
        var layer = OpeningDealLayer.Begin(card.gameObject, deck, kingDealSettings);
        var handLayer = KingWallHandLayer.Begin(rt, settings);
        try
        {
            rt.position = source;
            rt.localRotation = Quaternion.identity;
            rt.localScale = Vector3.one;
            float age = 0f;
            while (rt != null && age < settings.approachDuration)
            {
                float t = Mathf.Clamp01(age / Mathf.Max(.01f, settings.approachDuration));
                float p = 1f - Mathf.Pow(1f - t, 3f);
                rt.position = Vector3.Lerp(source, target, p);
                rt.localScale = Vector3.one * Mathf.Lerp(1f, settings.hoverScale, Mathf.SmoothStep(0f, 1f, t));
                yield return null;
                age += Time.unscaledDeltaTime * Mathf.Max(.05f, settings.speed);
            }
            if (rt == null) yield break;
            rt.position = target;
            rt.localScale = Vector3.one * settings.hoverScale;
            yield return new WaitForSecondsRealtime(settings.hoverHold / Mathf.Max(.05f, settings.speed));
            age = 0f;
            while (rt != null && age < settings.landingDuration)
            {
                float p = Mathf.SmoothStep(0f, 1f, age / Mathf.Max(.01f, settings.landingDuration));
                rt.position = target;
                rt.localScale = Vector3.one * Mathf.Lerp(settings.hoverScale, 1f, p);
                yield return null;
                age += Time.unscaledDeltaTime * Mathf.Max(.05f, settings.speed);
            }
            if (rt == null) yield break;
            rt.position = target;
            rt.localScale = Vector3.one;
            yield return KingWallAdditionPresentation.PlayLanding(rt, settings);
            if (card != null) card.onPlaced?.Invoke();
        }
        finally
        {
            handLayer?.Dispose();
            layer?.Dispose();
            if (rt != null) { rt.localScale = Vector3.one; rt.position = target; }
        }
    }

    IEnumerator PlayOpeningSpread(List<Placement> batch)
    {
        Vector3 stack=openingDeck!=null?transform.InverseTransformPoint(OpeningShuffleView.DealPosition(openingDeck)):new Vector3(layoutCenter.x+openingStackOffset.x,layoutCenter.y+openingStackOffset.y,0);
        var layers=new List<OpeningDealLayer>();
        try
        {
        var targets=new Vector3[batch.Count];
        for(int i=0;i<batch.Count;i++)
        {
            var item=batch[i];targets[i]=SlotPosition(Array.IndexOf(slots,item.card));
            if(item.card==null || Array.IndexOf(slots,item.card)<0)continue;
            layers.Add(OpeningDealLayer.Begin(item.card.gameObject,openingDeck,openingSettings));
            item.card.destinationPosition=transform.TransformPoint(targets[i]);item.card.destinationRotation=transform.rotation;
            item.card.transform.localPosition=stack;item.card.transform.localScale=Vector3.zero;
        }
        float duration=openingSettings!=null?openingSettings.Seconds(openingSettings.wallTravelDuration):Mathf.Max(.05f,openingSpreadDuration);
        float interval=openingSettings!=null?openingSettings.Seconds(openingSettings.wallDealInterval):placementInterval;
        float arc=openingSettings!=null?openingSettings.wallArcHeight:openingArcHeight;
        float elapsed=0,total=Mathf.Max(.02f,duration)+Mathf.Max(0,batch.Count-1)*interval;
        while(elapsed<total)
        {
            for(int i=0;i<batch.Count;i++)
            {
                var item=batch[i];if(item.card==null || Array.IndexOf(slots,item.card)<0)continue;
                float t=Mathf.Clamp01((elapsed-i*interval)/Mathf.Max(.02f,duration)),p=Mathf.SmoothStep(0,1,t);
                item.card.transform.localPosition=Vector3.Lerp(stack,targets[i],p)+Vector3.up*(Mathf.Sin(t*Mathf.PI)*arc);
                item.card.transform.localRotation=Quaternion.Euler(0,0,openingStackAngle*(1-p));
                item.card.transform.localScale=elapsed>=i*interval?Vector3.one*Mathf.Lerp(.92f,1,p):Vector3.zero;
            }
            yield return null;
            elapsed+=openingSettings!=null && openingSettings.useUnscaledTime?Time.unscaledDeltaTime:Time.deltaTime;
        }
        foreach (Placement item in batch)
        {
            if (item.card == null || Array.IndexOf(slots,item.card)<0) continue;
            item.card.transform.localPosition = SlotPosition(Array.IndexOf(slots,item.card));
            item.card.transform.localRotation = Quaternion.identity;
            item.card.transform.localScale=Vector3.one;
            item.card.isBeingMovedManually = false;
            item.card.onPlaced?.Invoke();
        }
        LayoutWalls();
        }
        finally{foreach(var layer in layers)layer?.Dispose();}
    }
    int presentationHolds;
    readonly List<WallPose> heldPoses=new List<WallPose>();
    struct WallPose {public Transform transform;public Vector3 position,scale;public Quaternion rotation;}
    public bool IsPresentationHeld=>presentationHolds>0;
    public IDisposable HoldPresentationLayout()
    {
        Prepare();
        if(presentationHolds++==0)
        {
            heldPoses.Clear();
            foreach(Transform child in transform)if(child.GetComponent<CardController>()!=null)
                heldPoses.Add(new WallPose{transform=child,position=child.localPosition,scale=child.localScale,rotation=child.localRotation});
        }
        return new PresentationHold(this);
    }
    sealed class PresentationHold:IDisposable
    {
        WallAreaLayout owner;
        public PresentationHold(WallAreaLayout value){owner=value;}
        public void Dispose(){if(owner==null)return;if(--owner.presentationHolds==0)owner.heldPoses.Clear();owner=null;}
    }
    void LateUpdate()
    {
        if(IsPresentationHeld)
        {
            foreach(var pose in heldPoses)if(pose.transform!=null&&pose.transform.parent==transform)
            {pose.transform.localPosition=pose.position;pose.transform.localScale=pose.scale;pose.transform.localRotation=pose.rotation;}
            return;
        }
        LayoutWalls();
    }
    public void LayoutWalls()
    {
        if(IsPresentationHeld)return;
        Prepare();
        ReleaseBrokenWalls();
        for(int i = 0; i < slots.Length; i++)
        {
            CCP.Card card = slots[i];
            if(card == null) continue;
            ApplyCardSize(card.gameObject);
            if(card.isBeingMovedManually) continue;
            card.transform.localPosition = SlotPosition(i);
            card.transform.localRotation = Quaternion.identity;
            card.transform.localScale = Vector3.one;
        }
    }

    void ApplyCardSize(GameObject wall)
    {
        Vector2 size = CardSize;
        RectTransform rect = wall.GetComponent<RectTransform>();
        if (rect != null)
        {
            if (!Mathf.Approximately(rect.rect.width, size.x))
                rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, size.x);
            if (!Mathf.Approximately(rect.rect.height, size.y))
                rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, size.y);
        }
        LayoutElement element = wall.GetComponent<LayoutElement>();
        if (element == null) element = wall.AddComponent<LayoutElement>();
        element.ignoreLayout = true;
        element.preferredWidth = element.minWidth = size.x;
        element.preferredHeight = element.minHeight = size.y;
    }

    void OnValidate()
    {
        cardSize = CardSize;
        maxWidth = Mathf.Max(1f, maxWidth);
        slotCount = Mathf.Clamp(slotCount, 1, MaximumWalls);
        if(gapsByCount == null) gapsByCount = new float[9];
        if(gapsByCount.Length != 9) Array.Resize(ref gapsByCount, 9);
    }
    void ReleaseBrokenWalls()
    {
        if(IsPresentationHeld)return;
        for (int i = 0; i < slots.Length; i++)
        {
            CCP.Card card = slots[i];
            if (card == null) { slots[i] = null; continue; }
            CanvasGroup cg = card.GetComponent<CanvasGroup>();
            if (card.transform.parent == transform && card.gameObject.activeSelf && (cg == null || cg.alpha > 0.01f)) continue;
            card.transform.DOKill();
            group.cards.Remove(card);
            if (card.parentCardGroup == group) card.SetCardGroup(null);
            card.isBeingMovedManually = false;
            slots[i] = null;
        }
        group.cards.RemoveAll(card => card == null);
    }
    public void ClearWalls(bool keepFrames = true)
    {
        Prepare();
        StopAllCoroutines();
        placementRoutine = null;
        pending.Clear();
        collectingOpening = false;
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            GameObject child = transform.GetChild(i).gameObject;
            if (child.GetComponent<CardController>() == null) continue;
            child.transform.DOKill();
            CCP.Card card = child.GetComponent<CCP.Card>();
            if (card != null) { card.SetCardGroup(null); card.isBeingMovedManually = false; }
            child.SetActive(false);
            child.transform.SetParent(null, false);
            Destroy(child);
        }
        Array.Clear(slots, 0, slots.Length);
        group.cards.Clear();


    }
    void OnDisable()
    {
        collectingOpening = false;
        StopAllCoroutines();
        placementRoutine = null;
        pending.Clear();
        if (slots != null)
            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i] == null) continue;
                slots[i].transform.DOKill();
                slots[i].isBeingMovedManually = false;
                slots[i].transform.localPosition = SlotPosition(i);
                slots[i].transform.localRotation = Quaternion.identity;
                slots[i].transform.localScale = Vector3.one;
            }

    }

}

[Serializable]
public class WallCardPlaceAnimation : CCP.IPlaceAnimation
{
    public bool enterFromRight;
    [Min(0.01f)] public float duration = 0.25f;
    [Min(0f)] public float travel = 180f;
    public float lift = 12f;
    public float startAngle = 8f;
    [Min(0.01f)] public float startScale = 0.85f;
    public Ease ease = Ease.OutCubic;
    public void Place(CCP.Card card, Vector3 target, Action onComplete)
    {
        if (card == null) { onComplete?.Invoke(); return; }
        Transform parent = card.transform.parent;
        card.transform.DOKill();
        Vector3 offset = new Vector3(enterFromRight ? travel : -travel, lift, 0f);
        card.transform.position = target + (parent != null ? parent.TransformVector(offset) : offset);
        card.transform.rotation = card.destinationRotation * Quaternion.Euler(0f, 0f, startAngle);
        card.transform.localScale = Vector3.one * startScale;
        bool called = false;
        Action complete = () => { if (called) return; called = true; onComplete?.Invoke(); };
        Sequence sequence = DOTween.Sequence().SetTarget(card.transform)
            .SetUpdate(CCP.CardControllerSettings.Instance.useUnscaledTime);
        float time = Mathf.Max(0.01f, duration);
        sequence.Join(card.transform.DOMove(target, time).SetEase(ease));
        sequence.Join(card.transform.DORotateQuaternion(card.destinationRotation, time).SetEase(Ease.OutCubic));
        sequence.Join(card.transform.DOScale(Vector3.one, time).SetEase(ease));
        sequence.OnComplete(() => { card.onPlaced?.Invoke(); complete(); });
        sequence.OnKill(() => complete());
    }
}
