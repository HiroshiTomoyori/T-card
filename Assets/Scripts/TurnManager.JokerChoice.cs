using UnityEngine;
using UnityEngine.UI;
public partial class TurnManager
{
    ConfirmationWindow modernJokerWindow;
    void ShowModernJokerChoice(CardController joker)
    {
        if(jokerEffectPanel!=null&&modernJokerWindow==null)jokerEffectPanel.SetActive(false);
        if(modernJokerWindow==null)
        {
            var canvas=playerBattleArea.GetComponentInParent<Canvas>().rootCanvas;
            var root=new GameObject("Joker Act Choice",typeof(RectTransform),typeof(Canvas),typeof(GraphicRaycaster),typeof(CanvasRenderer),typeof(Image));
            root.layer=canvas.gameObject.layer;root.transform.SetParent(canvas.transform,false);
            var rt=(RectTransform)root.transform;rt.anchorMin=Vector2.zero;rt.anchorMax=Vector2.one;rt.offsetMin=rt.offsetMax=Vector2.zero;
            var layer=root.GetComponent<Canvas>();layer.overrideSorting=true;layer.sortingLayerID=canvas.sortingLayerID;layer.sortingOrder=canvas.sortingOrder+200;
            root.GetComponent<Image>().color=new Color(0,0,0,.48f);
            modernJokerWindow=new ConfirmationWindow(rt,"Joker effect","JOKER · ACT","Extra","Extra Turn",OnSelectJokerExtraTurn,"Clear","Clear Field",OnSelectJokerClear);
            modernJokerWindow.Message.text="Choose one effect";
            var wr=modernJokerWindow.Rect;wr.anchorMin=wr.anchorMax=wr.pivot=Vector2.one*.5f;
            var badge=new GameObject("Act emblem",typeof(RectTransform),typeof(CanvasRenderer),typeof(RawImage));badge.transform.SetParent(wr,false);
            var image=badge.GetComponent<RawImage>();image.texture=Resources.Load<Texture2D>("TCardAct/ActBadge-Rose");image.raycastTarget=false;
            var br=image.rectTransform;br.anchorMin=br.anchorMax=new Vector2(.5f,1);br.pivot=new Vector2(.5f,0);br.sizeDelta=new Vector2(72,72);br.anchoredPosition=new Vector2(0,14);
            jokerEffectPanel=root;jokerClearButton=modernJokerWindow.Accept;jokerExtraTurnButton=modernJokerWindow.Back;
        }
        var parent=(RectTransform)modernJokerWindow.Rect.parent;
        modernJokerWindow.Rect.sizeDelta=new Vector2(Mathf.Min(parent.rect.width*.9f,650),260);modernJokerWindow.Layout();
        var group=joker.GetComponent<CanvasGroup>();if(group==null)group=joker.gameObject.AddComponent<CanvasGroup>();group.alpha=0;
    }
}
