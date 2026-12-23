using UnityEngine;
using UnityEngine.UI;

// Ripple-only AE pass. Callers keep their existing clocks, bounds and sorting.
public sealed class SharedIvoryRipple : MaskableGraphic
{
    public const int FrameCount=51;
    public const float FrameRate=60,Duration=FrameCount/FrameRate;
    static Texture2D atlas;static Material shared;
    float phase;float started;Vector2 animatedDiameter;float animatedOpacity;Color animatedTint;bool playing;
    public static Texture2D Atlas {get {if(atlas==null){atlas=Resources.Load<Texture2D>("TCardSharedRipple/IvoryVioletAtlas");Shader.SetGlobalTexture("_IvoryVioletRippleAtlas",atlas);}return atlas;}}
    public static Material RippleMaterial {get {if(shared==null)shared=new Material(Resources.Load<Shader>("TCardSharedRipple/IvoryViolet")){hideFlags=HideFlags.HideAndDontSave};return shared;}}
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]static void Warm(){var texture=Atlas;}
    public static SharedIvoryRipple Create(Transform parent)
    {var go=new GameObject("AE / Ivory Violet ripple only",typeof(RectTransform),typeof(CanvasRenderer),typeof(SharedIvoryRipple));go.layer=parent.gameObject.layer;go.transform.SetParent(parent,false);var wave=go.GetComponent<SharedIvoryRipple>();wave.raycastTarget=false;wave.maskable=false;wave.material=RippleMaterial;return wave;}
    public void Sample(float progress,Vector2 diameter,float opacity=1,Color? tint=null)
    {phase=progress;rectTransform.sizeDelta=diameter*(1024f/690f);color=tint??Color.white;color=new Color(color.r,color.g,color.b,color.a*opacity);enabled=progress>=0&&progress<1&&opacity>0;SetVerticesDirty();}
    // Skip the source's dark lead-in, then retain its original 60fps speed.
    public static float ImmediateProgress(float seconds)=>seconds<0?-1:(seconds+.20f)/Duration;
    public static Rect FrameUV(float progress){int n=Mathf.Clamp(Mathf.FloorToInt(progress*FrameCount),0,FrameCount-1);return new Rect(n%8/8f,(7-n/8)/8f,.125f,.125f);}
    public static void SampleRaw(RawImage image,float progress,float opacity=1,Color? tint=null)
    {image.texture=Atlas;image.material=RippleMaterial;image.uvRect=FrameUV(progress);var c=tint??Color.white;image.color=new Color(c.r,c.g,c.b,c.a*opacity);image.enabled=progress>=0&&progress<1&&opacity>0;}
    public static void PlayOnce(Transform anchor,Vector2 diameter,float opacity,Color tint)
    {var owner=anchor.GetComponentInParent<Canvas>();if(owner==null)return;var wave=Create(owner.rootCanvas.transform);wave.transform.position=anchor.position;var layer=wave.gameObject.AddComponent<Canvas>();layer.overrideSorting=true;layer.sortingLayerID=owner.sortingLayerID;layer.sortingOrder=owner.sortingOrder;wave.animatedDiameter=diameter;wave.animatedOpacity=opacity;wave.animatedTint=tint;wave.started=Time.unscaledTime;wave.playing=true;wave.Sample(ImmediateProgress(0),diameter,opacity,tint);}
    void Update(){if(!playing)return;float age=Time.unscaledTime-started;if(age>=Duration-.20f){Destroy(gameObject);return;}Sample(ImmediateProgress(age),animatedDiameter,animatedOpacity,animatedTint);if(age>=Duration)Destroy(gameObject);}
    public override Texture mainTexture=>Atlas;
    protected override void OnPopulateMesh(VertexHelper vh)
    {vh.Clear();var r=rectTransform.rect;var uv=FrameUV(phase);vh.AddVert(new Vector3(r.xMin,r.yMin),color,new Vector2(uv.xMin,uv.yMin));vh.AddVert(new Vector3(r.xMin,r.yMax),color,new Vector2(uv.xMin,uv.yMax));vh.AddVert(new Vector3(r.xMax,r.yMax),color,new Vector2(uv.xMax,uv.yMax));vh.AddVert(new Vector3(r.xMax,r.yMin),color,new Vector2(uv.xMax,uv.yMin));vh.AddTriangle(0,1,2);vh.AddTriangle(0,2,3);}
}
