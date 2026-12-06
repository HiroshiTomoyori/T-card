using UnityEngine;

[CreateAssetMenu(menuName="T-card/Hourglass Timer Settings")]
public sealed class HourglassTimerSettings : ScriptableObject
{
    public Vector2 topLeft = new Vector2(.025f,.018f);
    [Range(.02f,.25f)] public float widthFraction=.0945f;
    [Min(.01f)] public float fadeSeconds=.22f;
    [Range(.01f,1f)] public float revealFraction=.5f;
    [Range(0,1)] public float whiteOpacity=1f;
    public Color charcoal=new Color(.20f,.20f,.195f,1);
    [Range(0,1)] public float warningThreshold=.3f;
    public Color warningRed=new Color(.74f,0,0,1);
    [Min(.1f)] public float warningPeriod=.8f;
    [Range(.1f,3f)] public float lightSize=1f;
    [Range(0,3f)] public float lightBrightness=1f;
    [Header("Hourglass glow")]
    [Range(0,2)] public float glowStrength=.85f;
    [Range(1,40)] public float glowRadius=18f;
    public Color glowColor=new Color(1f,.96f,.85f,1f);
    static HourglassTimerSettings cached;
    public static void Reload(){cached=null;}
    public static HourglassTimerSettings Load(){
        if(cached==null)cached=Resources.Load<HourglassTimerSettings>("TCardTimer/TimerSettings");
        if(cached==null){cached=CreateInstance<HourglassTimerSettings>();cached.hideFlags=HideFlags.HideAndDontSave;}
        return cached;
    }
}
