using UnityEngine;
using UnityEngine.UI;
public partial class TurnManager
{
    ConfirmationWindow modernJokerWindow;
    Button modernJokerCancel;
    System.Action<bool> pendingJokerHandCommit;
    System.Action pendingJokerHandCancel;
    CardController committedJokerChoice;
    bool committedJokerClear;
    Graphic modernJokerCardMark, modernJokerActMark;
    bool jokerChoiceHiddenForConfirmation;
    bool IsJokerEffectConfirmation=>pendingPlayerDecisionKey=="joker-clear"||pendingPlayerDecisionKey=="joker-extra";
    bool RequestJokerEffectConfirmation(string key,string message,System.Action accept)
    {
        return RequestPlayerDecision(key,message,accept,RestoreJokerChoiceAfterConfirmation,()=>{
            jokerChoiceHiddenForConfirmation=jokerEffectPanel!=null&&jokerEffectPanel.activeSelf;
            if(jokerChoiceHiddenForConfirmation)jokerEffectPanel.SetActive(false);
        });
    }
    void RestoreJokerChoiceAfterConfirmation()
    {
        if(jokerChoiceHiddenForConfirmation&&jokerEffectPanel!=null&&pendingJokerEffectCard!=null&&!IsBattleEnded)
            jokerEffectPanel.SetActive(true);
        jokerChoiceHiddenForConfirmation=false;
    }
    void ShowModernJokerChoice(CardController joker)
    {
        jokerChoiceHiddenForConfirmation=false;
        if(jokerEffectPanel!=null&&modernJokerWindow==null)jokerEffectPanel.SetActive(false);
        if(modernJokerWindow==null)
        {
            var canvas=playerBattleArea.GetComponentInParent<Canvas>().rootCanvas;
            var root=new GameObject("Joker Act Choice",typeof(RectTransform),typeof(Canvas),typeof(GraphicRaycaster),typeof(CanvasRenderer),typeof(Image));
            root.layer=canvas.gameObject.layer;root.transform.SetParent(canvas.transform,false);
            var rt=(RectTransform)root.transform;rt.anchorMin=Vector2.zero;rt.anchorMax=Vector2.one;rt.offsetMin=rt.offsetMax=Vector2.zero;
            var layer=root.GetComponent<Canvas>();layer.overrideSorting=true;layer.sortingLayerID=canvas.sortingLayerID;layer.sortingOrder=canvas.sortingOrder+200;
            root.GetComponent<Image>().color=new Color(0,0,0,.48f);
            var backdrop=root.AddComponent<Button>();backdrop.transition=Selectable.Transition.None;backdrop.onClick.AddListener(CancelJokerChoice);
            modernJokerWindow=new ConfirmationWindow(rt,"Joker effect","JOKER","Extra","Extra Turn",OnSelectJokerExtraTurn,"Clear","Clear Field",OnSelectJokerClear);
            modernJokerWindow.Message.text="Choose one effect";
            // Consume clicks on the window body so only the outside cancels.
            modernJokerWindow.Rect.gameObject.AddComponent<UnityEngine.EventSystems.EventTrigger>();
            modernJokerCancel=ConfirmationWindow.CreateChoice(modernJokerWindow.Rect,"Cancel Joker","Cancel",false,CancelJokerChoice);
            var wr=modernJokerWindow.Rect;wr.anchorMin=wr.anchorMax=wr.pivot=Vector2.one*.5f;
            var cardMark=new GameObject("Card mark",typeof(RectTransform),typeof(CanvasRenderer),typeof(JokerCardGlyph));cardMark.layer=root.layer;cardMark.transform.SetParent(modernJokerWindow.Accept.transform,false);
            var glyph=cardMark.GetComponent<JokerCardGlyph>();glyph.color=ConfirmationTheme.Load().buttonTextColor;glyph.raycastTarget=false;modernJokerCardMark=glyph;
            var badge=new GameObject("Act emblem",typeof(RectTransform),typeof(CanvasRenderer),typeof(RawImage));badge.layer=root.layer;badge.transform.SetParent(modernJokerWindow.Back.transform,false);
            var image=badge.GetComponent<RawImage>();image.texture=Resources.Load<Texture2D>("TCardAct/ActBadge-Rose");image.raycastTarget=false;modernJokerActMark=image;
            jokerEffectPanel=root;jokerClearButton=modernJokerWindow.Accept;jokerExtraTurnButton=modernJokerWindow.Back;
        }
        var parent=(RectTransform)modernJokerWindow.Rect.parent;
        var owner=parent.GetComponentInParent<Canvas>().rootCanvas;
        var size=Vector2.Min((ConfirmationTheme.Load().WindowSize*1.4f+new Vector2(0,100))*(Screen.width/720f),Screen.safeArea.size*.94f);
        modernJokerWindow.Rect.sizeDelta=size/Mathf.Max(.01f,owner.scaleFactor);
        modernJokerWindow.LayoutVerticalChoices(modernJokerActMark,modernJokerCardMark,1.2f,modernJokerCancel);
        var group=joker.GetComponent<CanvasGroup>();if(group==null)group=joker.gameObject.AddComponent<CanvasGroup>();group.alpha=0;
    }
    internal bool RequestJokerHandChoice(CardController card, System.Action<bool> commit, System.Action cancel, System.Action opened)
    {
        if(!GameSettings.IsAdvancedRule || card==null || card.data==null || card.data.suit!=Suit.Joker ||
            card.data.effectTypes==null || System.Array.IndexOf(card.data.effectTypes,EffectType.JokerExtraTurn)<0)return false;
        pendingJokerHandCommit=commit;pendingJokerHandCancel=cancel;
        opened?.Invoke();ShowJokerEffectSelectPanel(card);return true;
    }
    internal void SetCommittedJokerChoice(CardController card,bool clear)
    {committedJokerChoice=card;committedJokerClear=clear;}
    bool ResolveCommittedJokerChoice(CardController card)
    {
        if(committedJokerChoice!=card)return false;
        committedJokerChoice=null;
        if(committedJokerClear)JokerClearBattleArea(card);else ResolveJokerExtraTurn(card,false);
        return true;
    }
    bool CommitPendingJokerHandChoice(bool clear)
    {
        if(pendingJokerHandCommit==null)return false;
        var commit=pendingJokerHandCommit;pendingJokerHandCommit=null;pendingJokerHandCancel=null;
        pendingJokerEffectCard=null;jokerEffectPanel.SetActive(false);decisionCountdown.Reset();
        commit(clear);return true;
    }
    internal void CancelJokerChoice()
    {
        if(IsPlayerDecisionOpen || pendingJokerEffectCard==null || pendingJokerHandCancel==null)return;
        var cancel=pendingJokerHandCancel;pendingJokerHandCommit=null;pendingJokerHandCancel=null;
        var card=pendingJokerEffectCard;pendingJokerEffectCard=null;
        jokerEffectPanel.SetActive(false);decisionCountdown.Reset();
        var group=card.GetComponent<CanvasGroup>();if(group!=null)group.alpha=1;
        cancel();
    }
    public void ResolveJokerExtraTurn(CardController joker,bool enemy)
    {
        if(joker==null||IsBattleEnded)return;
        if(enemy)RequestEnemyExtraTurn();else RequestPlayerExtraTurn();
        SendCardToOwnGraveyard(joker);
    }
}
