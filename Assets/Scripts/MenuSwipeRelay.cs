using UnityEngine;
using UnityEngine.EventSystems;

// UI drag handling cancels Button clicks after a swipe; touch and mouse share
// the EventSystem path, with no global Input polling or OS-edge gesture hooks.
public sealed class MenuSwipeRelay : MonoBehaviour,IInitializePotentialDragHandler,IBeginDragHandler,IDragHandler,IEndDragHandler
{
    public MenuScreenNavigation owner;
    Vector2 start;float started;int pointer;bool tracking;
    public void OnInitializePotentialDrag(PointerEventData data)
    {
        if(tracking&&pointer!=data.pointerId){tracking=false;return;}
        start=data.position;started=Time.unscaledTime;pointer=data.pointerId;
        tracking=owner!=null&&owner.SwipeArea.Contains(start);data.useDragThreshold=true;
    }
    public void OnBeginDrag(PointerEventData data){}
    public void OnDrag(PointerEventData data){}
    public void OnEndDrag(PointerEventData data)
    {
        if(!tracking||pointer!=data.pointerId)return;
        tracking=false;owner.TrySwipe(start,data.position,Time.unscaledTime-started);
    }
    void OnDisable(){tracking=false;}
}
