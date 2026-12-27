using UnityEngine;

[CreateAssetMenu(menuName="T-card/Nine Siren Settings")]
public sealed class NineSirenSettings:ScriptableObject
{
    [Min(.1f)] public float speed=1.28f;
    [Min(.1f)] public float widthMultiplier=1.18f;
    public Vector2 offset=Vector2.zero;
    [Range(0,3)] public float brightness=1.65f;
    [Range(0,1)] public float shadowStrength=.62f;
    [Range(0,1)] public float lowlight=.28f;
    [Range(0,1)] public float vignetteStrength=.40f;
    public Color lowlightColor=new Color(.12f,.008f,.055f,1);
    public Color tint=Color.white;
    public const int FrameCount=192,FramesPerPage=16;
    public const float FrameRate=60f;
    public float Duration=>FrameCount/FrameRate/Mathf.Max(.1f,speed);
    static NineSirenSettings cached;
    public static NineSirenSettings Load(){if(cached==null)cached=Resources.Load<NineSirenSettings>("TCardNineSiren/Settings");if(cached==null){cached=CreateInstance<NineSirenSettings>();cached.hideFlags=HideFlags.HideAndDontSave;}return cached;}
}
