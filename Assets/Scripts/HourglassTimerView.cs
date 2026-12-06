using UnityEngine;
using UnityEngine.UI;

// AE frame and light are separate so the real countdown controls sand and bar continuously.
[DisallowMultipleComponent]
public sealed class HourglassTimerView : MonoBehaviour
{
    public HourglassTimerSettings Settings => HourglassTimerSettings.Load();
    RectTransform root, content;
    CanvasGroup group;
    RawImage frame, light, glow;
    HourglassSandGraphic sand;
    TimerBarGraphic bar;
    Material frameMaterial, lightMaterial, glowMaterial;
    static Texture2D[] lightFrames;
    string context;
    float shownAt;
    int lastFrame = -2;
    public float SandFraction => sand == null ? 1f : sand.Fraction;
    public float BarFraction { get; private set; }
    public float Fraction { get; private set; }
    public float WarningPulse { get; private set; }
    public float FadeAlpha => group == null ? 0f : group.alpha;

    public void Initialize()
    {
        if (content != null) return;
        root = (RectTransform)transform;
        group = GetComponent<CanvasGroup>();
        if (group == null) group = gameObject.AddComponent<CanvasGroup>();
        group.interactable = group.blocksRaycasts = false;
        content = Rect("Transparent timer artwork", root, new Vector2(396,520), Vector2.zero);
        content.anchorMin = content.anchorMax = content.pivot = new Vector2(0,1);
        glow = Rect("Hourglass silhouette glow",content,new Vector2(472,552),new Vector2(192,320)).gameObject.AddComponent<RawImage>();
        glow.texture=Resources.Load<Texture2D>("TCardTimer/HourglassFrame");glow.raycastTarget=false;
        var glowShader=Resources.Load<Shader>("TCardTimer/HourglassGlow");
        if(glowShader!=null){glowMaterial=new Material(glowShader);glow.material=glowMaterial;}
        else glow.enabled=false;
        frame = Rect("AE hourglass - opaque white chambers", content, new Vector2(400,480), new Vector2(192,320)).gameObject.AddComponent<RawImage>();
        frame.texture = Resources.Load<Texture2D>("TCardTimer/HourglassFrame");
        var shader = Resources.Load<Shader>("TCardTimer/HourglassTint");
        if (shader != null) { frameMaterial = new Material(shader); frame.material = frameMaterial; }
        frame.raycastTarget = false;
        sand = Rect("Black sand - actual remaining time", content, new Vector2(400,480), new Vector2(192,320)).gameObject.AddComponent<HourglassSandGraphic>();
        sand.raycastTarget = false;
        // Sand covers the chamber fill; no white wash is applied to black sand.
        bar = Rect("Bar - black remaining time",content,new Vector2(396,20),new Vector2(198,60)).gameObject.AddComponent<TimerBarGraphic>();
        bar.raycastTarget = false;
        light = Rect("AE animated optical light - never red",content,Vector2.one*147.2f,new Vector2(198,60)).gameObject.AddComponent<RawImage>();
        light.raycastTarget = false;
        var additive = Resources.Load<Shader>("TCardTimer/OpticalLight");
        if (additive != null) { lightMaterial = new Material(additive); light.material = lightMaterial; }
        if (lightFrames == null) {
            lightFrames = new Texture2D[120];
            for(int i=0;i<lightFrames.Length;i++) lightFrames[i]=Resources.Load<Texture2D>("TCardTimer/Light/Light_"+i.ToString("000"));
        }
    }

    public static bool ShouldShow(float remaining, float duration) => duration > 0f && remaining <= duration * HourglassTimerSettings.Load().revealFraction;

    public void Present(float remaining, float duration, string identity)
    {
        Initialize();
        if (context != identity || Time.frameCount > lastFrame + 1) { shownAt = Time.unscaledTime; context = identity; }
        lastFrame = Time.frameCount;
        RenderState(Mathf.Clamp01(remaining / Mathf.Max(.01f,duration)), Time.unscaledTime-shownAt,
            Mathf.SmoothStep(0,1,(Time.unscaledTime-shownAt)/Mathf.Max(.01f,Settings.fadeSeconds)));
    }

    // Also used by the editor's native render verification; no gameplay clock is advanced.
    public void RenderState(float fraction, float animationTime, float alpha = 1f)
    {
        Initialize(); Fraction = Mathf.Clamp01(fraction);
        var parent = root.parent as RectTransform;
        if (parent == null) return;
        var settings=Settings;
        float w=parent.rect.width*settings.widthFraction;
        root.anchorMin=root.anchorMax=root.pivot=new Vector2(0,1);
        root.sizeDelta=new Vector2(w,w*520/396);
        root.anchoredPosition=new Vector2(parent.rect.width*settings.topLeft.x,-parent.rect.height*settings.topLeft.y);
        content.localScale=Vector3.one*(w/396);
        group.alpha=Mathf.Clamp01(alpha);
        WarningPulse=Fraction<settings.warningThreshold ? Mathf.Pow((1+Mathf.Cos(animationTime*Mathf.PI*2/Mathf.Max(.1f,settings.warningPeriod)))*.5f,1.3f):0;
        if(frameMaterial!=null) { frameMaterial.SetFloat("_Pulse",WarningPulse); frameMaterial.SetColor("_Warning",settings.warningRed); frameMaterial.SetColor("_Charcoal",settings.charcoal); frameMaterial.SetFloat("_WhiteOpacity",settings.whiteOpacity); }
        if(glowMaterial!=null){
            float pad=settings.glowRadius*2;
            glow.rectTransform.sizeDelta=new Vector2(400+pad*2,480+pad*2);
            glowMaterial.SetVector("_Shape",new Vector4(400,480,pad,settings.glowRadius));
            glowMaterial.SetColor("_Tint",Color.Lerp(settings.glowColor,settings.warningRed,WarningPulse));
            glowMaterial.SetFloat("_Strength",settings.glowStrength);
        }
        float barFraction=Mathf.Clamp01(Fraction/Mathf.Max(.01f,settings.revealFraction));
        sand.SetState(barFraction,Color.Lerp(settings.charcoal,settings.warningRed,WarningPulse));
        BarFraction=barFraction;
        bar.SetFraction(barFraction);
        light.rectTransform.anchoredPosition=new Vector2(366-336*barFraction,60);
        int index=Mathf.FloorToInt(Mathf.Repeat(animationTime,6)*20)%120;
        light.texture=lightFrames[index]; light.color=Color.white;
        if(lightMaterial!=null)lightMaterial.SetFloat("_Strength",settings.lightBrightness);
        light.rectTransform.sizeDelta=Vector2.one*(147.2f*settings.lightSize);
    }
    static RectTransform Rect(string name,Transform parent,Vector2 size,Vector2 position) {
        var go=new GameObject(name,typeof(RectTransform));go.layer=parent.gameObject.layer;
        var r=(RectTransform)go.transform;r.SetParent(parent,false);r.anchorMin=r.anchorMax=Vector2.zero;
        r.sizeDelta=size;r.anchoredPosition=position;return r;
    }
    void OnDestroy(){if(frameMaterial!=null)Destroy(frameMaterial);if(lightMaterial!=null)Destroy(lightMaterial);if(glowMaterial!=null)Destroy(glowMaterial);}
}

[RequireComponent(typeof(CanvasRenderer))]
public sealed class HourglassSandGraphic : MaskableGraphic
{
    float fraction=1;
    public float Fraction => fraction;
    public void SetState(float value,Color tint){fraction=Mathf.Clamp01(value);color=tint;SetVerticesDirty();}
    protected override void OnPopulateMesh(VertexHelper vh){
        vh.Clear();float h=170*Mathf.Sqrt(fraction),w=123*h/170;
        Polygon(vh,new[]{new Vector2(200-w,240-h),new Vector2(200+w,240-h),new Vector2(200,240)});
        Polygon(vh,new[]{new Vector2(200-w,240+h),new Vector2(200+w,240+h),new Vector2(323,410),new Vector2(77,410)});
    }
    void Polygon(VertexHelper vh,Vector2[] points){
        var rect=rectTransform.rect;
        var vertices=new Vector2[points.Length];Vector2 center=Vector2.zero;float area=0;
        for(int i=0;i<points.Length;i++){
            vertices[i]=new Vector2(rect.xMin+points[i].x/400*rect.width,rect.yMax-points[i].y/480*rect.height);
            center+=vertices[i];
        }
        for(int i=0;i<vertices.Length;i++){var a=vertices[i];var b=vertices[(i+1)%vertices.Length];area+=a.x*b.y-b.x*a.y;}
        if(Mathf.Abs(area)<.001f)return;
        center/=vertices.Length;
        var root=canvas!=null?canvas.rootCanvas:null;
        var camera=root!=null&&root.renderMode!=RenderMode.ScreenSpaceOverlay?root.worldCamera:null;
        var screenA=RectTransformUtility.WorldToScreenPoint(camera,rectTransform.TransformPoint(Vector3.zero));
        var screenB=RectTransformUtility.WorldToScreenPoint(camera,rectTransform.TransformPoint(Vector3.right));
        float feather=.7f/Mathf.Max(.001f,Vector2.Distance(screenA,screenB));
        int start=vh.currentVertCount;
        for(int i=0;i<vertices.Length;i++)vh.AddVert(vertices[i],color,Vector2.zero);
        for(int i=1;i<vertices.Length-1;i++)vh.AddTriangle(start,start+i,start+i+1);
        Color transparent=color;transparent.a=0;
        for(int i=0;i<vertices.Length;i++){
            Vector2 previous=vertices[(i+vertices.Length-1)%vertices.Length],current=vertices[i],next=vertices[(i+1)%vertices.Length];
            Vector2 edgeA=(current-previous).normalized,edgeB=(next-current).normalized;
            Vector2 normalA=new Vector2(-edgeA.y,edgeA.x),normalB=new Vector2(-edgeB.y,edgeB.x);
            if(Vector2.Dot(normalA,(current+previous)*.5f-center)<0)normalA=-normalA;
            if(Vector2.Dot(normalB,(current+next)*.5f-center)<0)normalB=-normalB;
            Vector2 normal=(normalA+normalB).normalized;
            float miter=Mathf.Min(2f,1/Mathf.Max(.5f,Vector2.Dot(normal,normalA)));
            vh.AddVert(current+normal*(feather*miter),transparent,Vector2.zero);
        }
        for(int i=0;i<vertices.Length;i++){
            int j=(i+1)%vertices.Length;
            vh.AddTriangle(start+i,start+j,start+vertices.Length+j);
            vh.AddTriangle(start+i,start+vertices.Length+j,start+vertices.Length+i);
        }
    }

}

[RequireComponent(typeof(CanvasRenderer))]
public sealed class TimerBarGraphic : MaskableGraphic
{
    float fraction=1;
    public void SetFraction(float value){fraction=value;SetVerticesDirty();}
    protected override void OnPopulateMesh(VertexHelper vh){vh.Clear();Capsule(vh,-174,174,4.5f,new Color(.86f,.85f,.81f,1));
        if(fraction>0)Capsule(vh,168-336*fraction,174,4.5f,new Color(.025f,.025f,.025f,1));}
    void Capsule(VertexHelper vh,float left,float right,float radius,Color tint){
        int start=vh.currentVertCount;float middle=(left+right)*.5f;vh.AddVert(new Vector3(middle,0),tint,Vector2.zero);
        for(int i=0;i<=32;i++){float a=i*Mathf.PI*2/32;float x=Mathf.Cos(a);vh.AddVert(new Vector3((x<0?left+radius:right-radius)+x*radius,Mathf.Sin(a)*radius),tint,Vector2.zero);}
        for(int i=0;i<32;i++)vh.AddTriangle(start,start+i+1,start+i+2);
    }
}
