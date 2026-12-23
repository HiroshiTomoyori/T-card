using UnityEngine;
using UnityEngine.UI;

public sealed class ReversePlayGalleryView:MonoBehaviour
{
    CardPlaySettings play;ReversePlaySettings settings;ReversePlayClip clip;
    RectTransform holder;Image artwork;Sprite back,face;TurnDrawHighlightGraphic halo,surface;CardPlayAtmosphereGraphic atmosphere;
    static T Graphic<T>(Transform owner,string name,Vector2 size)where T:Graphic
    {
        var go=new GameObject(name,typeof(RectTransform),typeof(CanvasRenderer));go.layer=owner.gameObject.layer;go.transform.SetParent(owner,false);
        var r=(RectTransform)go.transform;r.anchorMin=r.anchorMax=r.pivot=Vector2.one*.5f;r.sizeDelta=size;
        var g=go.AddComponent<T>();g.raycastTarget=false;return g;
    }
    public void Initialize(Sprite cardBack)
    {
        settings=ReversePlaySettings.Load();play=settings.MakePlaySettings(CardPlaySettings.Load());back=cardBack;face=settings.galleryArtwork!=null?settings.galleryArtwork:back;
        atmosphere=Graphic<CardPlayAtmosphereGraphic>(transform,"Normal play atmosphere",Vector2.zero);atmosphere.UseLegacyRipple=false;
        var h=new GameObject("Live card pose",typeof(RectTransform));h.layer=gameObject.layer;h.transform.SetParent(transform,false);holder=(RectTransform)h.transform;holder.anchorMin=holder.anchorMax=holder.pivot=Vector2.one*.5f;
        halo=Graphic<TurnDrawHighlightGraphic>(holder,"Champagne card edge",Vector2.zero);halo.surface=false;
        artwork=Graphic<Image>(holder,"Live card artwork",Vector2.zero);
        surface=Graphic<TurnDrawHighlightGraphic>(holder,"Normal surface sheen",Vector2.zero);surface.surface=true;
        foreach(var g in new Graphic[]{halo,artwork,surface}){var r=g.rectTransform;r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;}
        clip=ReversePlayClip.Create((RectTransform)transform,holder,new Vector2(230,345),Vector2.zero,settings);Sample(0);
    }
    public void Sample(float time)
    {
        if(play==null)return;float t=settings.NativeTime(time,play),u=Mathf.Clamp01(t/play.RotateTime),e=1-Mathf.Pow(1-u,3);
        float zoom=Mathf.Lerp(play.initialSizeRatio,1,e)+play.zoomOvershoot*Mathf.Sin(Mathf.PI*u),yaw=Mathf.PI*(1-Mathf.SmoothStep(0,1,u));
        float travel=Mathf.SmoothStep(0,1,Mathf.InverseLerp(play.RotateTime+play.HoldTime,play.TotalTime,t)),fade=1-travel;
        holder.anchoredPosition=Vector2.Lerp(settings.RevealOffset(time)*(230f/276),new Vector2(170,-300),travel);holder.sizeDelta=Vector2.Lerp(new Vector2(230,345)*zoom,new Vector2(98,147),travel);
        holder.localScale=new Vector3(t<play.RotateTime?Mathf.Max(.018f,Mathf.Abs(Mathf.Cos(yaw))):1,1,1);holder.localRotation=Quaternion.Euler(0,0,t<play.RotateTime?play.initialTilt*(1-e):0);
        artwork.sprite=t<play.RotateTime&&Mathf.Cos(yaw)<0?back:face;
        float light=play.highlightStrength*Mathf.SmoothStep(0,1,Mathf.InverseLerp(play.RotateTime*.08f,play.RotateTime*.84f,t))*fade,sweep=Mathf.InverseLerp(play.RotateTime*.64f,play.RotateTime*1.34f,t);
        halo.Configure(light*play.outerGlowStrength,play.glowSpread*(230f/276),sweep,play.highlightColor);surface.Configure(light,0,sweep,play.highlightColor);
        atmosphere.RippleElapsed=time-settings.RippleStartTime;
        atmosphere.Configure(play,new Vector2(230,345),t,230f/276);clip.Sample(time);
    }
    void OnDestroy(){if(play!=null)Destroy(play);}
}
