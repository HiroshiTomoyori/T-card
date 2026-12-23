using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
// Keep the hit area still while the complete tile, including its emblem, lifts as one.
public sealed class OpponentTileMotion:MonoBehaviour,IPointerEnterHandler,IPointerExitHandler,IPointerDownHandler,IPointerUpHandler
{
    RectTransform visual,shadow;RawImage icon;bool hover,pressed;float amount;
    public void Initialize(RectTransform content,RectTransform shade,RawImage emblem){visual=content;shadow=shade;icon=emblem;}
    void Update(){if(visual==null)return;amount=Mathf.Lerp(amount,hover?1:0,1-Mathf.Exp(-15*Time.unscaledDeltaTime));visual.anchoredPosition=Vector2.up*14*amount;visual.localScale=Vector3.one*((1+.012f*amount)*(pressed?.986f:1));if(shadow!=null)shadow.anchoredPosition=new Vector2(0,-8-amount*8);}
    public void OnPointerEnter(PointerEventData e){hover=true;}public void OnPointerExit(PointerEventData e){hover=pressed=false;}
    public void OnPointerDown(PointerEventData e){pressed=true;}public void OnPointerUp(PointerEventData e){pressed=false;}
    void OnDisable(){hover=pressed=false;amount=0;if(visual!=null){visual.anchoredPosition=Vector2.zero;visual.localScale=Vector3.one;}}
}
