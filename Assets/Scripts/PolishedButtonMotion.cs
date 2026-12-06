using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
public sealed class PolishedButtonMotion:MonoBehaviour,IPointerDownHandler,IPointerUpHandler,IPointerEnterHandler,IPointerExitHandler
{
 bool pressed,hover;Vector3 normal;Button button;
 void Awake(){normal=transform.localScale;button=GetComponent<Button>();}
 void OnEnable(){pressed=hover=false;}
 void Update(){float scale=button!=null&&!button.interactable?1:pressed?.965f:hover?1.014f:1;transform.localScale=Vector3.Lerp(transform.localScale,normal*scale,1-Mathf.Exp(-22*Time.unscaledDeltaTime));}
 public void OnPointerDown(PointerEventData e){pressed=true;}public void OnPointerUp(PointerEventData e){pressed=false;}public void OnPointerEnter(PointerEventData e){hover=true;}public void OnPointerExit(PointerEventData e){pressed=hover=false;}
 void OnDisable(){transform.localScale=normal;}
}
