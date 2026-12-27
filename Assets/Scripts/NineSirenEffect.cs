using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// AE-rendered notes retain their native 60fps motion; only field placement is dynamic.
public sealed class NineSirenEffect:MonoBehaviour
{
    static readonly Texture2D[] pages=new Texture2D[12];
    static readonly Vector3[] corners=new Vector3[4];
    NineSirenSettings settings;RawImage notes;Image dim;Material material,shadeMaterial;float age;RectTransform target;
    bool fromEnemy,external;
    public RectTransform NotesRect=>notes.rectTransform;
    public float Duration=>settings.Duration;
    public static IEnumerator Warmup(){for(int i=0;i<pages.Length;i++){if(pages[i]!=null)continue;var request=Resources.LoadAsync<Texture2D>("TCardNineSiren/Page"+i.ToString("00"));yield return request;pages[i]=request.asset as Texture2D;}}
    public static NineSirenEffect Create(Transform parent,RectTransform field,bool enemy,bool preview=false,AudioClip sound=null,float volume=0)
    {
        var go=new GameObject("Nine / Siren Mist",typeof(RectTransform));go.layer=parent.gameObject.layer;go.transform.SetParent(parent,false);
        var rt=(RectTransform)go.transform;rt.anchorMin=Vector2.zero;rt.anchorMax=Vector2.one;rt.offsetMin=rt.offsetMax=Vector2.zero;
        var fx=go.AddComponent<NineSirenEffect>();fx.settings=NineSirenSettings.Load();fx.target=field;fx.fromEnemy=enemy;fx.external=preview;
        var parentCanvas=parent.GetComponentInParent<Canvas>();if(!preview){var canvas=go.AddComponent<Canvas>();canvas.overrideSorting=true;canvas.sortingLayerID=parentCanvas.sortingLayerID;canvas.sortingOrder=parentCanvas.sortingOrder+110;go.AddComponent<GraphicRaycaster>();}
        var backdrop=new GameObject("Siren / surrounding shade",typeof(RectTransform),typeof(CanvasRenderer),typeof(Image));backdrop.layer=go.layer;backdrop.transform.SetParent(rt,false);fx.dim=backdrop.GetComponent<Image>();var dr=fx.dim.rectTransform;dr.anchorMin=Vector2.zero;dr.anchorMax=Vector2.one;dr.offsetMin=dr.offsetMax=Vector2.zero;fx.dim.raycastTarget=!preview;
        fx.shadeMaterial=new Material(Resources.Load<Shader>("TCardNineSiren/ScreenShade")){hideFlags=HideFlags.HideAndDontSave};fx.dim.material=fx.shadeMaterial;
        var visual=new GameObject("AE / notes crossing opposing field",typeof(RectTransform),typeof(CanvasRenderer),typeof(RawImage));visual.layer=go.layer;visual.transform.SetParent(rt,false);fx.notes=visual.GetComponent<RawImage>();fx.notes.raycastTarget=false;fx.notes.maskable=false;
        fx.material=new Material(Resources.Load<Shader>("TCardNineSiren/SirenMist")){hideFlags=HideFlags.HideAndDontSave};fx.notes.material=fx.material;
        if(sound!=null){var audio=go.AddComponent<AudioSource>();GameAudioSettings.AssignEffect(audio);audio.playOnAwake=false;audio.spatialBlend=0;audio.PlayOneShot(sound,volume);}
        fx.Place();fx.Sample(0);return fx;
    }
    void Place()
    {
        var root=(RectTransform)transform;float width=root.rect.width*.98f;Vector2 position=new Vector2(0,fromEnemy?-140:140);
        if(target!=null){target.GetWorldCorners(corners);var lo=Vector2.positiveInfinity;var hi=Vector2.negativeInfinity;foreach(var c in corners){var p=(Vector2)root.InverseTransformPoint(c);lo=Vector2.Min(lo,p);hi=Vector2.Max(hi,p);}position=(lo+hi)*.5f;width=Mathf.Min(root.rect.width*1.16f,Mathf.Max(root.rect.width*.88f,hi.x-lo.x)*settings.widthMultiplier);}
        notes.rectTransform.anchorMin=notes.rectTransform.anchorMax=notes.rectTransform.pivot=Vector2.one*.5f;notes.rectTransform.anchoredPosition=position+settings.offset;notes.rectTransform.sizeDelta=new Vector2(width,width*.75f);
    }
    void Update(){if(!external){age+=Time.unscaledDeltaTime;Sample(age);}}
    public void Sample(float time)
    {
        age=Mathf.Max(0,time);Place();float native=age*Mathf.Max(.1f,settings.speed);int step=Mathf.FloorToInt(native*NineSirenSettings.FrameRate);int frame=Mathf.Clamp(fromEnemy?NineSirenSettings.FrameCount-1-step:step,0,NineSirenSettings.FrameCount-1),page=frame/16,cell=frame%16;
        if(pages[page]==null)pages[page]=Resources.Load<Texture2D>("TCardNineSiren/Page"+page.ToString("00"));notes.texture=pages[page];
        const float tw=772,th=580,aw=3088,ah=2320;notes.uvRect=new Rect((cell%4*tw+2)/aw,((3-cell/4)*th+2)/ah,768/aw,576/ah);
        float fade=Mathf.SmoothStep(0,1,native/.10f)*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(2.94f,3.2f,native)));
        notes.enabled=age<settings.Duration;notes.color=new Color(settings.tint.r,settings.tint.g,settings.tint.b,fade*settings.tint.a);material.SetFloat("_Brightness",settings.brightness);material.SetFloat("_ShadowStrength",settings.shadowStrength);material.SetVector("_FrameUV",new Vector4(notes.uvRect.xMin,notes.uvRect.yMin,notes.uvRect.xMax,notes.uvRect.yMax));
        float shadeFade=Mathf.SmoothStep(0,1,age/.20f)*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(settings.Duration-.32f,settings.Duration,age)));
        shadeMaterial.SetColor("_ShadeColor",settings.lowlightColor);shadeMaterial.SetFloat("_Lowlight",settings.lowlight);shadeMaterial.SetFloat("_Vignette",settings.vignetteStrength);dim.color=new Color(1,1,1,shadeFade);
    }
    void OnDestroy(){if(material!=null)Destroy(material);if(shadeMaterial!=null)Destroy(shadeMaterial);}
}
