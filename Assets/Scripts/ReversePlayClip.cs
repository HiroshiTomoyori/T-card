using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// Two transparent AE passes leave the artwork live and preserve correct occlusion.
public sealed class ReversePlayClip:MonoBehaviour
{
    public const int Frames=96,Columns=3,Rows=2,Cells=6,TileWidth=600,TileHeight=800,PitchX=604,PitchY=804,Pages=16;
    static readonly Texture2D[,] pages=new Texture2D[2,Pages];
    static bool warming;
    RawImage back,front;ReversePlaySettings settings;
    public RawImage Back=>back;public RawImage Front=>front;
    static string Path(int layer,int page)=>"TCardReversePlay/"+(layer==0?"Back":"Front")+page.ToString("00");
    public static IEnumerator Warmup()
    {
        if(warming)yield break;warming=true;
        try{for(int p=0;p<Pages;p++)for(int l=0;l<2;l++){
            if(pages[l,p]!=null)continue;var request=Resources.LoadAsync<Texture2D>(Path(l,p));yield return request;pages[l,p]=request.asset as Texture2D;
        }}finally{warming=false;}
    }
    static Texture2D Page(int layer,int page)
    {if(pages[layer,page]==null)pages[layer,page]=Resources.Load<Texture2D>(Path(layer,page));return pages[layer,page];}
    public static bool Available=>Page(0,0)!=null&&Page(1,0)!=null;
    static RawImage Image(Transform parent,string name,Vector2 size,Vector2 center)
    {
        var go=new GameObject(name,typeof(RectTransform),typeof(CanvasRenderer),typeof(RawImage));go.layer=parent.gameObject.layer;go.transform.SetParent(parent,false);
        var raw=go.GetComponent<RawImage>();raw.raycastTarget=false;raw.maskable=false;var r=raw.rectTransform;r.anchorMin=r.anchorMax=r.pivot=Vector2.one*.5f;r.sizeDelta=size;r.anchoredPosition=center;return raw;
    }
    public static ReversePlayClip Create(RectTransform parent,Transform card,Vector2 reveal,Vector2 center,ReversePlaySettings settings)
    {
        var clip=parent.gameObject.AddComponent<ReversePlayClip>();clip.settings=settings;
        float scale=reveal.x/345f*settings.effectScale;var size=new Vector2(900,1200)*scale;center+=settings.effectOffset*scale;
        clip.back=Image(parent,"Reverse AE / gears behind artwork",size,center);clip.back.transform.SetSiblingIndex(card.GetSiblingIndex());
        clip.front=Image(parent,"Reverse AE / icon and plain butterflies",size,center+settings.foregroundOffset*scale);clip.front.transform.SetAsLastSibling();clip.Sample(0);return clip;
    }
    public void Sample(float displayTime)
    {
        float age=settings.ClipTime(displayTime);bool visible=displayTime>=0&&age<Frames/60f;
        back.enabled=front.enabled=visible;if(!visible)return;
        for(int layer=0;layer<2;layer++){
            float layerAge=layer==0?age:settings.ForegroundClipTime(displayTime);
            int frame=Mathf.Clamp(Mathf.FloorToInt(layerAge*60),0,Frames-1),cell=frame%Cells,page=frame/Cells;
            var raw=layer==0?back:front;var texture=Page(layer,page);raw.texture=texture;raw.enabled=texture!=null;if(texture==null)continue;
            raw.uvRect=new Rect((cell%Columns*PitchX+2f)/texture.width,((Rows-1-cell/Columns)*PitchY+2f)/texture.height,(float)TileWidth/texture.width,(float)TileHeight/texture.height);
            var tint=settings.tint;tint.a*=settings.opacity;raw.color=tint;
        }
    }
}
