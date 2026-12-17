using UnityEngine;

[CreateAssetMenu(menuName="T-card/Reverse Play Settings")]
public sealed class ReversePlaySettings:ScriptableObject
{
    [Min(.05f)] public float speed=1;
    [Min(.01f)] public float revealDuration=.72f;
    [Min(0)] public float holdDuration=.72f;
    [Min(.01f)] public float travelDuration=.28f;
    [Min(.1f)] public float effectScale=1;
    public Vector2 effectOffset;
    public Color tint=Color.white;
    [Range(0,2)] public float opacity=1;
    public Sprite galleryArtwork;
    public float Duration=>revealDuration+holdDuration+travelDuration;
    static ReversePlaySettings fallback;
    public static ReversePlaySettings Load()
    {
        var asset=Resources.Load<ReversePlaySettings>("TCardReversePlay/Settings");if(asset!=null)return asset;
        if(fallback==null){fallback=CreateInstance<ReversePlaySettings>();fallback.hideFlags=HideFlags.HideAndDontSave;}return fallback;
    }
    public CardPlaySettings MakePlaySettings(CardPlaySettings original)
    {
        var s=Instantiate(original);s.hideFlags=HideFlags.HideAndDontSave;
        s.revealHoldDuration+=.30f;s.highlightColor=s.enemyHighlightColor=new Color(1,.89f,.67f,1);
        s.highlightStrength=1.25f;s.outerGlowStrength=1.4f;s.glowSpread=52;s.auraStrength=.95f;
        s.particleStrength=.85f;s.particleCount=44;s.rippleStrength=.72f;s.rippleExpansion=70;s.backdropOpacity=.60f;
        return s;
    }
    public float NativeTime(float time,CardPlaySettings s)
    {
        if(time<revealDuration)return s.RotateTime*Mathf.SmoothStep(0,1,time/revealDuration);
        if(time<revealDuration+holdDuration)return s.RotateTime+Mathf.InverseLerp(revealDuration,revealDuration+holdDuration,time)*s.HoldTime;
        return s.RotateTime+s.HoldTime+Mathf.SmoothStep(0,1,Mathf.InverseLerp(revealDuration+holdDuration,Duration,time))*s.TravelTime;
    }
    public float ClipTime(float time)
    {
        if(time<revealDuration)return time/revealDuration*.72f;
        if(time<revealDuration+holdDuration)return .72f+Mathf.InverseLerp(revealDuration,revealDuration+holdDuration,time)*.72f;
        return 1.44f+Mathf.InverseLerp(revealDuration+holdDuration,Duration,time)*.28f;
    }
}
