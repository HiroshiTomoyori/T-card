using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// Read-only inspection uses screen-space bounds: the liquid UI and discard
// cards intentionally do not receive raycasts during normal gameplay.
[DisallowMultipleComponent]
public sealed class ZoneInspection : MonoBehaviour
{
    public enum ZoneKind { Discard, Resource, Deck }
    [Min(.1f)] public float holdDuration = .5f;
    [Min(4)] public float movementTolerance = 18f;
    static ZoneInspection modalOwner;
    public static bool IsOpen => modalOwner != null && modalOwner.window != null;
    HandDealer dealer;
    TurnManager turn;
    ResourceManager resources;
    EnemyResourceManager enemyResources;
    Canvas canvas;
    RectTransform overlay,window,viewport,content,tooltip;
    Text heading,emptyLabel,tooltipLabel;
    Button closeButton;
    ScrollRect scroll;
    GridLayoutGroup grid;
    readonly List<RaycastResult> hits = new List<RaycastResult>();
    Vector2 pressPosition,lastWindowSize;
    float pressedAt,previousTimeScale;
    int pointerToken;
    bool pressing,pressedEnemy,tooltipEnemy,paused;
    ZoneKind pressedKind;
    RectTransform pressedRect;
    GameObject previousSelection;

    public static ZoneInspection Ensure(HandDealer owner)
    {
        var inspection=owner.GetComponent<ZoneInspection>();
        if(inspection==null)inspection=owner.gameObject.AddComponent<ZoneInspection>();
        inspection.dealer=owner;return inspection;
    }
    void Bind()
    {
        if(dealer==null)dealer=GetComponent<HandDealer>();
        if(turn==null&&dealer!=null)turn=dealer.turnManager;
        if(resources==null)resources=FindFirstObjectByType<ResourceManager>();
        if(enemyResources==null)enemyResources=turn!=null&&turn.enemyResourceManager!=null?turn.enemyResourceManager:FindFirstObjectByType<EnemyResourceManager>();
        if(canvas==null&&dealer!=null&&dealer.handArea!=null)canvas=dealer.handArea.GetComponentInParent<Canvas>()?.rootCanvas;
    }
    bool CanInspect()
    {
        return dealer!=null&&turn!=null&&canvas!=null&&canvas.isActiveAndEnabled&&!turn.IsBattleEnded&&
            !HandDealer.IsRedrawSelecting&&!PresentationSequenceLock.IsLocked&&
            (InputLockManager.I==null||!InputLockManager.I.IsLocked)&&!turn.IsPlayerDecisionOpen&&
            !turn.IsChoosingEnemyHand&&!dealer.IsHandLimitSelecting&&!dealer.IsTurnDrawAnimating&&
            !dealer.IsWallPlacementRunning&&!dealer.IsResolvingWallAttack&&!dealer.IsResolvingEnemyWallAttack&&
            !CardPlayPresentation.IsPlaying&&!AttackMotionPresentation.IsPlaying&&
            (turn.resourcePhaseManager==null||!turn.resourcePhaseManager.IsResolvingCharge)&&
            (ReverseChoiceManager.I==null||!ReverseChoiceManager.I.IsChoosing)&&
            (CardEffectManager.I==null||(!CardEffectManager.I.IsResolvingNine&&!CardEffectManager.I.IsResolvingSummon));
    }
    void Update()
    {
        Bind();
        if(overlay!=null&&(dealer==null||!dealer.isActiveAndEnabled||turn==null||turn.IsBattleEnded)){Close();return;}
        if(window!=null)
        {
            if(EscapePressed())Close();else LayoutCards();
            return;
        }
        if(!ReadPointer(out var point,out bool down,out bool held,out bool up,out bool cancelled,out int token))
        {pressing=false;if(tooltip!=null)Close();return;}
        AdvancePointer(point,down,held,up,cancelled,token,Time.unscaledTime);
    }
    void AdvancePointer(Vector2 point,bool down,bool held,bool up,bool cancelled,int token,float now)
    {
        if(tooltip!=null)
        {
            if(up||cancelled||!held||token!=pointerToken||Vector2.Distance(point,pressPosition)>movementTolerance)Close();
            else UpdateTooltip(point);
            return;
        }
        if(down)
        {
            pressing=false;
            if(!CanInspect()||IsOpen)return;
            if(TryHit(point,out pressedKind,out pressedEnemy,out pressedRect)&&!BlockedByForeground(point,pressedRect))
            {pressing=true;pressPosition=point;pressedAt=now;pointerToken=token;}
        }
        if(!pressing)return;
        if(up||cancelled||!held||token!=pointerToken||Vector2.Distance(point,pressPosition)>movementTolerance)
        {pressing=false;return;}
        if(now-pressedAt<holdDuration)return;
        pressing=false;
        if(!CanInspect()||!Contains(pressedRect,point)||BlockedByForeground(point,pressedRect))return;
        if(pressedKind==ZoneKind.Deck)ShowDeckCount(pressedEnemy,point);
        else OpenCards(pressedEnemy,pressedKind==ZoneKind.Resource);
    }
    bool TryHit(Vector2 point,out ZoneKind kind,out bool enemy,out RectTransform rect)
    {
        foreach(ZoneKind candidate in new[]{ZoneKind.Discard,ZoneKind.Resource,ZoneKind.Deck})
            for(int side=0;side<2;side++)
            {
                var target=ZoneRect(candidate,side==1);
                if(!Contains(target,point))continue;
                kind=candidate;enemy=side==1;rect=target;return true;
            }
        kind=default;enemy=false;rect=null;return false;
    }
    RectTransform ZoneRect(ZoneKind kind,bool enemy)
    {
        if(kind==ZoneKind.Discard)
        {
            var area=enemy?turn.enemyGraveyard:turn.playerGraveyard;
            return area!=null?(area.Find("GraveBackground") as RectTransform??area as RectTransform):null;
        }
        if(kind==ZoneKind.Resource)
        {
            var liquid=enemy?enemyResources?.EnsureLiquidView():resources?.EnsureLiquidView();
            if(liquid!=null)return liquid.transform as RectTransform;
            return enemy?enemyResources?.enemyResourceText?.rectTransform:resources?.resourceText?.rectTransform;
        }
        var deck=enemy?dealer.enemyDeckPosition:dealer.deckPosition;
        var stack=OpeningShuffleView.ForDeck(deck);
        return stack!=null?stack.TopCardRect:deck;
    }
    Camera UICamera=>canvas!=null&&canvas.renderMode!=RenderMode.ScreenSpaceOverlay?canvas.worldCamera:null;
    bool Contains(RectTransform rect,Vector2 point)
    {
        if(rect==null||!rect.gameObject.activeInHierarchy)return false;
        foreach(var group in rect.GetComponentsInParent<CanvasGroup>())if(group.alpha<.02f)return false;
        return RectTransformUtility.RectangleContainsScreenPoint(rect,point,UICamera);
    }
    bool BlockedByForeground(Vector2 point,RectTransform target)
    {
        if(EventSystem.current==null)return false;
        var data=new PointerEventData(EventSystem.current){position=point};hits.Clear();EventSystem.current.RaycastAll(data,hits);
        if(hits.Count==0)return false;
        var hit=hits[0].gameObject;
        var card=hit.GetComponentInParent<CardController>();
        if(card!=null)
        {
            bool ownDiscard=turn.playerGraveyard!=null&&card.transform.IsChildOf(turn.playerGraveyard);
            bool opposingDiscard=turn.enemyGraveyard!=null&&card.transform.IsChildOf(turn.enemyGraveyard);
            if(!ownDiscard&&!opposingDiscard)return true;
        }
        var button=hit.GetComponentInParent<Button>();
        return button!=null&&!button.transform.IsChildOf(target)&&!target.IsChildOf(button.transform);
    }
    public List<CardData> SnapshotCards(bool enemy,bool resource)
    {
        Bind();var result=new List<CardData>();
        if(resource)
        {
            var source=enemy?enemyResources?.ChargedCards:resources?.ChargedCards;
            if(source!=null)foreach(var card in source)if(card!=null)result.Add(card);
        }
        else
        {
            var area=turn!=null?(enemy?turn.enemyGraveyard:turn.playerGraveyard):null;
            if(area!=null)foreach(Transform child in area){var card=child.GetComponent<CardController>();if(card!=null&&card.data!=null)result.Add(card.data);}
        }
        result.Sort(HandDealer.CompareHandCards);
        return result;
    }
    public void OpenCards(bool enemy,bool resource)
    {
        Bind();if(canvas==null)return;
        if(modalOwner!=null&&modalOwner!=this)modalOwner.Close();
        Close();CreateOverlay();
        var shade=Rect(overlay,"Outside tap to close");Stretch(shade,Vector2.zero,Vector2.zero);
        var dim=shade.gameObject.AddComponent<Image>();dim.color=new Color(0,0,0,.5f);
        shade.gameObject.AddComponent<Button>().onClick.AddListener(Close);
        window=Rect(overlay,"Zone card window");window.gameObject.AddComponent<ConfirmationGlass>().raycastTarget=true;
        heading=Label(window,"Zone heading","");
        viewport=Rect(window,"Scrollable card viewport");
        var viewportImage=viewport.gameObject.AddComponent<Image>();viewportImage.color=Color.clear;
        viewport.gameObject.AddComponent<RectMask2D>();
        scroll=viewport.gameObject.AddComponent<ScrollRect>();scroll.horizontal=false;scroll.vertical=true;scroll.movementType=ScrollRect.MovementType.Clamped;scroll.scrollSensitivity=32;
        content=Rect(viewport,"Card collection");content.anchorMin=new Vector2(0,1);content.anchorMax=new Vector2(1,1);content.pivot=new Vector2(.5f,1);content.sizeDelta=Vector2.zero;content.anchoredPosition=Vector2.zero;
        grid=content.gameObject.AddComponent<GridLayoutGroup>();grid.constraint=GridLayoutGroup.Constraint.FixedColumnCount;grid.childAlignment=TextAnchor.UpperCenter;
        content.gameObject.AddComponent<ContentSizeFitter>().verticalFit=ContentSizeFitter.FitMode.PreferredSize;
        scroll.viewport=viewport;scroll.content=content;
        var cards=SnapshotCards(enemy,resource);
        foreach(var card in cards)
        {
            var image=Rect(content,"Card - "+card.cardName).gameObject.AddComponent<Image>();image.sprite=card.artwork;image.preserveAspect=true;image.raycastTarget=false;
        }
        heading.text=(enemy?"OPPONENT ":"YOUR ")+(resource?"RESOURCE":"DISCARD")+"  ("+cards.Count+")";
        if(cards.Count==0)emptyLabel=Label(viewport,"Empty collection","No cards.");
        closeButton=ConfirmationWindow.CreateChoice(window,"Close zone inspection","CLOSE",false,Close);
        lastWindowSize=Vector2.zero;LayoutCards();Canvas.ForceUpdateCanvases();LayoutRebuilder.ForceRebuildLayoutImmediate(viewport);scroll.StopMovement();scroll.verticalNormalizedPosition=1;
        previousSelection=EventSystem.current!=null?EventSystem.current.currentSelectedGameObject:null;
        EventSystem.current?.SetSelectedGameObject(closeButton.gameObject);
        modalOwner=this;
        if(Application.isPlaying){previousTimeScale=Time.timeScale;Time.timeScale=0;paused=true;}
    }
    void CreateOverlay()
    {
        overlay=Rect(canvas.transform,"Zone inspection overlay");Stretch(overlay,Vector2.zero,Vector2.zero);
        var layer=overlay.gameObject.AddComponent<Canvas>();layer.overrideSorting=true;layer.sortingLayerID=canvas.sortingLayerID;
        int order=canvas.sortingOrder;foreach(var c in canvas.GetComponentsInChildren<Canvas>(true))if(c!=layer&&c.sortingLayerID==layer.sortingLayerID)order=Mathf.Max(order,c.sortingOrder);
        layer.sortingOrder=Mathf.Min(32760,order+100);overlay.gameObject.AddComponent<GraphicRaycaster>();
    }
    Rect SafeRect()
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle(overlay,Screen.safeArea.min,UICamera,out var min);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(overlay,Screen.safeArea.max,UICamera,out var max);
        return UnityEngine.Rect.MinMaxRect(min.x,min.y,max.x,max.y);
    }
    void LayoutCards()
    {
        if(window==null)return;
        var safe=SafeRect();var size=new Vector2(Mathf.Min(safe.width*.92f,760),Mathf.Min(safe.height*.82f,1050));
        window.anchoredPosition=safe.center;
        if(Vector2.Distance(size,lastWindowSize)<.5f)return;
        lastWindowSize=size;window.sizeDelta=size;float unit=size.x/650f;
        Place(heading.rectTransform,new Vector2(0,size.y*.5f-34*unit),new Vector2(size.x-32*unit,42*unit));heading.fontSize=Mathf.RoundToInt(26*unit);
        Stretch(viewport,new Vector2(30*unit,108*unit),new Vector2(-30*unit,-108*unit));
        float gap=26*unit;
        int columns=4;
        float width=(size.x-60*unit-16*unit-gap*(columns-1))/columns;
        grid.constraintCount=columns;grid.cellSize=new Vector2(width,width*1052/685);grid.spacing=new Vector2(gap,30*unit);grid.padding=new RectOffset(Mathf.RoundToInt(8*unit),Mathf.RoundToInt(8*unit),Mathf.RoundToInt(8*unit),Mathf.RoundToInt(8*unit));
        Place((RectTransform)closeButton.transform,new Vector2(0,-size.y*.5f+39*unit),new Vector2(164*unit,48*unit));
        if(emptyLabel!=null){Stretch(emptyLabel.rectTransform,Vector2.zero,Vector2.zero);emptyLabel.fontSize=Mathf.RoundToInt(23*unit);}
        LayoutRebuilder.ForceRebuildLayoutImmediate(content);
    }
    public void ShowDeckCount(bool enemy,Vector2 point)
    {
        Bind();if(canvas==null)return;Close();CreateOverlay();tooltipEnemy=enemy;
        tooltip=Rect(overlay,"Remaining deck cards");tooltip.sizeDelta=new Vector2(210,62);tooltip.gameObject.AddComponent<ConfirmationGlass>().raycastTarget=false;
        tooltipLabel=Label(tooltip,"Deck count","");Stretch(tooltipLabel.rectTransform,new Vector2(8,4),new Vector2(-8,-4));tooltipLabel.fontSize=23;
        pressPosition=point;UpdateTooltip(point);
    }
    void UpdateTooltip(Vector2 point)
    {
        tooltipLabel.text="DECK  "+dealer.RemainingDeckCount(tooltipEnemy);
        var safe=SafeRect();var half=tooltip.sizeDelta*.5f;
        float pixelsHigh=Vector2.Distance(RectTransformUtility.WorldToScreenPoint(UICamera,tooltip.TransformPoint(Vector3.zero)),RectTransformUtility.WorldToScreenPoint(UICamera,tooltip.TransformPoint(Vector3.up*half.y)));
        RectTransformUtility.ScreenPointToLocalPointInRectangle(overlay,point+Vector2.up*(pixelsHigh+28),UICamera,out var local);
        local.x=Mathf.Clamp(local.x,safe.xMin+half.x+5,safe.xMax-half.x-5);local.y=Mathf.Clamp(local.y,safe.yMin+half.y+5,safe.yMax-half.y-5);tooltip.anchoredPosition=local;
    }
    public void Close()
    {
        pressing=false;
        if(modalOwner==this)modalOwner=null;
        if(paused){if(Application.isPlaying&&Mathf.Approximately(Time.timeScale,0)&&(turn==null||!turn.IsBattleEnded))Time.timeScale=previousTimeScale;paused=false;}
        if(window!=null&&EventSystem.current!=null)EventSystem.current.SetSelectedGameObject(previousSelection!=null&&previousSelection.activeInHierarchy?previousSelection:null);
        if(overlay!=null){overlay.gameObject.SetActive(false);if(Application.isPlaying)Destroy(overlay.gameObject);else DestroyImmediate(overlay.gameObject);}
        overlay=window=viewport=content=tooltip=null;heading=emptyLabel=tooltipLabel=null;closeButton=null;scroll=null;grid=null;previousSelection=null;
    }
    void OnDisable()=>Close();
    void OnDestroy()=>Close();
    static RectTransform Rect(Transform parent,string name){var go=new GameObject(name,typeof(RectTransform));go.layer=parent.gameObject.layer;go.transform.SetParent(parent,false);return (RectTransform)go.transform;}
    static void Stretch(RectTransform rect,Vector2 min,Vector2 max){rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=min;rect.offsetMax=max;}
    static void Place(RectTransform rect,Vector2 position,Vector2 size){rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(.5f,.5f);rect.anchoredPosition=position;rect.sizeDelta=size;}
    static Text Label(Transform parent,string name,string value){var text=Rect(parent,name).gameObject.AddComponent<Text>();text.font=ConfirmationWindow.WindowFont;text.text=value;text.alignment=TextAnchor.MiddleCenter;text.color=ConfirmationTheme.Load().textColor;text.raycastTarget=false;UILocalization.Bind(text);return text;}
    static bool EscapePressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current!=null&&Keyboard.current.escapeKey.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetKeyDown(KeyCode.Escape);
#else
        return false;
#endif
    }
    static bool ReadPointer(out Vector2 position,out bool down,out bool held,out bool up,out bool cancelled,out int token)
    {
        position=default;down=held=up=cancelled=false;token=-1;
#if ENABLE_INPUT_SYSTEM
        var screen=Touchscreen.current;
        if(screen!=null&&(screen.primaryTouch.press.isPressed||screen.primaryTouch.press.wasReleasedThisFrame))
        {
            var touch=screen.primaryTouch;position=touch.position.ReadValue();down=touch.press.wasPressedThisFrame;held=touch.press.isPressed;up=touch.press.wasReleasedThisFrame;token=touch.touchId.ReadValue();
            int fingers=0;foreach(var t in screen.touches)if(t.press.isPressed)fingers++;cancelled=fingers>1||touch.phase.ReadValue()==UnityEngine.InputSystem.TouchPhase.Canceled;return true;
        }
        var mouse=Mouse.current;if(mouse==null)return false;position=mouse.position.ReadValue();down=mouse.leftButton.wasPressedThisFrame;held=mouse.leftButton.isPressed;up=mouse.leftButton.wasReleasedThisFrame;return true;
#elif ENABLE_LEGACY_INPUT_MANAGER
        if(Input.touchCount>0){var t=Input.GetTouch(0);position=t.position;token=t.fingerId;down=t.phase==TouchPhase.Began;up=t.phase==TouchPhase.Ended;cancelled=t.phase==TouchPhase.Canceled||Input.touchCount>1;held=!up&&!cancelled;return true;}
        position=Input.mousePosition;down=Input.GetMouseButtonDown(0);held=Input.GetMouseButton(0);up=Input.GetMouseButtonUp(0);return true;
#else
        return false;
#endif
    }
}
