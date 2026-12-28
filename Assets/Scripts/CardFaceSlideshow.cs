using UnityEngine;
using UnityEngine.UI;

public sealed class CardFaceSlideshow:MonoBehaviour
{
    public const float Interval=3f,FadeDuration=.65f;
    readonly Sprite[] faces=new Sprite[5];
    Image current,next;
    float started;
    int selected=-1;
    public int CurrentIndex{get;private set;}
    public static CardFaceSlideshow Create(Transform parent)
    {
        var go=new GameObject("Deck face slideshow",typeof(RectTransform));go.layer=parent.gameObject.layer;go.transform.SetParent(parent,false);
        var rt=(RectTransform)go.transform;rt.anchorMin=rt.anchorMax=rt.pivot=Vector2.one*.5f;rt.sizeDelta=new Vector2(300,460);
        var view=go.AddComponent<CardFaceSlideshow>();
        var halo=new GameObject("Fine white card edge",typeof(RectTransform),typeof(CanvasRenderer));halo.layer=go.layer;halo.transform.SetParent(rt,false);var glow=halo.AddComponent<CardCueGlowGraphic>();glow.rectTransform.sizeDelta=new Vector2(380,540);glow.Configure(rt.sizeDelta,Color.white,.06f,1.2f,.12f);
        view.current=Face(rt,"Current face");view.next=Face(rt,"Next face");go.SetActive(false);return view;
    }
    static Image Face(Transform parent,string name){var go=new GameObject(name,typeof(RectTransform),typeof(Image));go.layer=parent.gameObject.layer;go.transform.SetParent(parent,false);var im=go.GetComponent<Image>();im.rectTransform.sizeDelta=new Vector2(300,460);im.raycastTarget=false;return im;}
    void OnEnable(){started=Time.unscaledTime;}
    public void Show(int index)
    {
        if(selected==index)return;selected=index;string[] ranks={"Joker","A","2","9","K"};var set=CardFaceCosmetics.Collection(index);
        for(int i=0;i<5;i++)foreach(var e in set.entries)if(e.card!=null&&CardGuideData.Rank(e.card)==ranks[i]&&(e.card.suit==Suit.Spade||e.card.suit==Suit.Joker)){faces[i]=e.artwork;break;}
        started=Time.unscaledTime;Sample(0);
    }
    public void Sample(float elapsed){int i=Mathf.FloorToInt(Mathf.Max(0,elapsed)/Interval)%5;CurrentIndex=i;CardFaceFit.SetDrawSprite(current,faces[i]);CardFaceFit.SetDrawSprite(next,faces[(i+1)%5]);float fade=Mathf.SmoothStep(0,1,(Mathf.Repeat(elapsed,Interval)-(Interval-FadeDuration))/FadeDuration);next.color=new Color(1,1,1,fade);}
    void Update()=>Sample(Time.unscaledTime-started);
}
