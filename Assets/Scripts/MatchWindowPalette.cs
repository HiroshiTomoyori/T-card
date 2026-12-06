using UnityEngine;
using UnityEngine.Sprites;
using UnityEngine.UI;

// One GPU-only palette per match, prepared before any confirmation UI opens.
// The reduction texture is shared by every window, without CPU readback.
[DefaultExecutionOrder(-90), DisallowMultipleComponent]
public sealed class MatchWindowPalette : MonoBehaviour
{
    static MatchWindowPalette instance;
    static readonly int Accent=Shader.PropertyToID("_TCardMatchWindowAccent");
    LoopingGameBackground source;
    Image still;
    Material reduction;
    readonly RenderTexture[] levels=new RenderTexture[4];
    float nextSample;
    bool ready;
    Texture sampledTexture;
    Vector4 sampledUV;
    Color sampledTint;
    public bool IsReady => ready;
    public int SampleCount { get; private set; }
    public RenderTexture AccentTexture => levels[3];
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset(){instance=null;Shader.SetGlobalTexture(Accent,Texture2D.whiteTexture);}
    public static void Bind(LoopingGameBackground background)
    {
        if(background==null)return;
        if(instance==null)
        {
            var host=new GameObject("Shared match window palette");
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(host,background.gameObject.scene);
            instance=host.AddComponent<MatchWindowPalette>();
        }
        if(instance.source!=background){instance.source=background;instance.still=background.GetComponent<Image>();instance.ready=false;}
        instance.Refresh(!instance.ready);
    }
    public static void EnsureReady()
    {
        if(instance==null)
        {
            // This component exists only on the match backdrop, never on the menu.
            var background=Object.FindFirstObjectByType<LoopingGameBackground>(FindObjectsInactive.Include);
            if(background!=null)Bind(background);
        }
        if(instance!=null)instance.Refresh(!instance.ready);
    }
    void Update(){Refresh(!ready);}
    void Refresh(bool force)
    {
        if(source==null)return;
        Texture texture=null;Vector4 uv=new Vector4(0,0,1,1);
        Color tint=source.tint*(still!=null?still.color:Color.white);
        if(source.HasVideoFrame&&source.Player!=null&&source.Player.texture!=null)
        {
            texture=source.Player.texture;Rect r=source.visibleUV;uv=new Vector4(r.xMin,r.yMin,r.xMax,r.yMax);
        }
        else if(still!=null&&still.sprite!=null){texture=still.sprite.texture;uv=DataUtility.GetOuterUV(still.sprite);}
        if(texture==null)return;
        bool changed=texture!=sampledTexture||uv!=sampledUV||tint!=sampledTint;
        bool moving=source.HasVideoFrame&&source.isActiveAndEnabled;
        if(!force&&!changed&&(!moving||Time.unscaledTime<nextSample))return;
        if(reduction==null)
        {
            var shader=Resources.Load<Shader>("UI/MatchWindowPalette");if(shader==null)return;
            reduction=new Material(shader){hideFlags=HideFlags.HideAndDontSave};
            for(int i=0,size=64;i<levels.Length;i++,size/=4)
            {
                levels[i]=new RenderTexture(size,size,0,RenderTextureFormat.ARGBHalf,RenderTextureReadWrite.Linear);
                levels[i].name="Match palette "+size;levels[i].filterMode=FilterMode.Point;levels[i].wrapMode=TextureWrapMode.Clamp;levels[i].Create();
            }
        }
        reduction.SetVector("_SourceUV",uv);reduction.SetColor("_Tint",tint);
        Graphics.Blit(texture,levels[0],reduction,0);
        for(int i=1;i<levels.Length;i++)Graphics.Blit(levels[i-1],levels[i],reduction,1);
        sampledTexture=texture;sampledUV=uv;sampledTint=tint;
        Shader.SetGlobalTexture(Accent,levels[3]);ready=true;SampleCount++;nextSample=Time.unscaledTime+.5f;
    }
    void OnDestroy()
    {
        if(instance==this){instance=null;Shader.SetGlobalTexture(Accent,Texture2D.whiteTexture);}
        foreach(var level in levels)if(level!=null){level.Release();Destroy(level);}
        if(reduction!=null)Destroy(reduction);
    }
}
