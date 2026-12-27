using UnityEngine;
using UnityEngine.UI;

// Five still images crossfade on an unscaled clock; no buttons or video decoder.
public sealed class MenuBackgroundPreview:MonoBehaviour
{
    public const float Interval=3f,FadeDuration=.65f;
    Image current,next;
    readonly Sprite[] posters=new Sprite[5];
    int selected=-1;
    float started;
    public MenuScreenNavigation.Page CurrentPage{get;private set;}
    public float FadeProgress{get;private set;}
    public static MenuBackgroundPreview Create(Transform parent,Font font)
    {
        var go=new GameObject("Menu set preview",typeof(RectTransform));go.layer=parent.gameObject.layer;go.transform.SetParent(parent,false);
        var root=(RectTransform)go.transform;root.anchorMin=Vector2.zero;root.anchorMax=Vector2.one;root.offsetMin=root.offsetMax=Vector2.zero;
        var view=go.AddComponent<MenuBackgroundPreview>();
        view.current=Image(root,"Current menu still");view.next=Image(root,"Next menu still");
        go.SetActive(false);return view;
    }
    static Image Image(Transform parent,string name)
    {
        var go=new GameObject(name,typeof(RectTransform),typeof(CanvasRenderer),typeof(Image));go.layer=parent.gameObject.layer;go.transform.SetParent(parent,false);
        var image=go.GetComponent<Image>();image.preserveAspect=true;image.raycastTarget=false;
        var rect=image.rectTransform;rect.anchorMin=rect.anchorMax=rect.pivot=Vector2.one*.5f;rect.anchoredPosition=Vector2.zero;rect.sizeDelta=new Vector2(388,644);
        return image;
    }
    void OnEnable(){started=Time.unscaledTime;}
    public void Show(int set)
    {
        if(selected==set)return;
        selected=set;for(int i=0;i<5;i++)posters[i]=MenuBackgroundSets.PosterSprite(set,(MenuScreenNavigation.Page)i);
        started=Time.unscaledTime;Sample(0);
    }
    public void Sample(float elapsed)
    {
        if(current==null||next==null||selected<0)return;
        elapsed=Mathf.Max(0,elapsed);int page=Mathf.FloorToInt(elapsed/Interval)%5;
        CurrentPage=(MenuScreenNavigation.Page)page;
        FadeProgress=Mathf.SmoothStep(0,1,(Mathf.Repeat(elapsed,Interval)-(Interval-FadeDuration))/FadeDuration);
        current.sprite=posters[page];next.sprite=posters[(page+1)%5];
        current.color=Color.white;next.color=new Color(1,1,1,FadeProgress);
    }
    void Update()=>Sample(Time.unscaledTime-started);
}
