using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

// One decoder, prepared before menu construction. A stable render target stays live across loops.
[DefaultExecutionOrder(800), DisallowMultipleComponent]
public sealed class MenuBackgroundPlayback:MonoBehaviour
{
    readonly Dictionary<MenuScreenNavigation.Page,RawImage> surfaces=new Dictionary<MenuScreenNavigation.Page,RawImage>();
    RawImage active;
    VideoPlayer player;
    GameObject decoderHost;
    RenderTexture output;
    int set=-1;
    bool visible,failed;
    float preparationStarted;
    public MenuScreenNavigation.Page CurrentPage{get;private set;}
    public VideoPlayer Player=>player;
    public RawImage MainSurface=>surfaces.TryGetValue(MenuScreenNavigation.Page.Main,out var view)?view:null;
    public bool HasFrame{get;private set;}
    public bool IsReady=>player!=null&&(player.clip==null||HasFrame||failed);
    public int LoopCount{get;private set;}

    public void PrepareInitial(Image mainImage,MenuScreenNavigation.Page page)
    {
        if(mainImage!=null&&!surfaces.ContainsKey(MenuScreenNavigation.Page.Main))
        {
            var go=new GameObject("Menu cosmetic background",typeof(RectTransform),typeof(CanvasRenderer),typeof(RawImage));
            go.layer=mainImage.gameObject.layer;go.transform.SetParent(mainImage.transform,false);
            var view=go.GetComponent<RawImage>();view.raycastTarget=false;Stretch(view.rectTransform);
            surfaces.Add(MenuScreenNavigation.Page.Main,view);
        }
        EnsurePlayer();Show(page,true);
    }
    public void Initialize(Image mainImage,Dictionary<MenuScreenNavigation.Page,RectTransform> pages)
    {
        if(player==null)PrepareInitial(mainImage,MenuScreenNavigation.Page.Main);
        foreach(var page in pages)surfaces[page.Key]=page.Value.Find("Page background").GetComponent<RawImage>();
        RefreshSurfaces();
    }
    void EnsurePlayer()
    {
        if(player!=null)return;
        decoderHost=new GameObject("Active menu video decoder");decoderHost.layer=gameObject.layer;decoderHost.transform.SetParent(transform,false);
        player=decoderHost.AddComponent<VideoPlayer>();player.playOnAwake=false;player.isLooping=true;
        player.audioOutputMode=VideoAudioOutputMode.None;player.timeUpdateMode=VideoTimeUpdateMode.DSPTime;
        player.renderMode=VideoRenderMode.RenderTexture;player.waitForFirstFrame=false;player.skipOnDrop=false;player.playbackSpeed=1;
        player.prepareCompleted+=Prepared;player.frameReady+=Frame;player.errorReceived+=Failed;player.loopPointReached+=Looped;
    }
    public void Show(MenuScreenNavigation.Page page,bool show)
    {
        int next=MenuBackgroundSets.Selected;
        if(set==next&&CurrentPage==page&&visible==show)return;
        EnsurePlayer();
        var clip=show?MenuBackgroundSets.Video(next,page):null;
        bool same=player.clip==clip&&clip!=null&&(player.isPrepared||player.isPlaying);
        set=next;CurrentPage=page;visible=show;
        if(!same)
        {
            // Reusing a stopped native decoder for a different clip can leave its clock at zero.
            // Retire it before preparing the next clip; only the current host remains active.
            if(player.clip!=null){ReleasePlayer();EnsurePlayer();}
            HasFrame=false;failed=false;LoopCount=0;player.clip=clip;
            if(clip!=null)
            {
                EnsureOutput((int)clip.width,(int)clip.height);player.targetTexture=output;
                player.sendFrameReadyEvents=true;preparationStarted=Time.unscaledTime;StartCoroutine(PrepareAfterRetirement(player));
            }
            else{player.targetTexture=null;ReleaseOutput();}
        }
        RefreshSurfaces();
        if(same&&player.isPrepared&&!player.isPlaying)player.Play();
    }
    IEnumerator PrepareAfterRetirement(VideoPlayer requested)
    {
        // Destroy() releases the previous native playback backend at the end of this frame.
        yield return null;
        if(requested!=null&&requested==player&&visible)requested.Prepare();
    }
    void EnsureOutput(int width,int height)
    {
        if(output!=null&&output.width==width&&output.height==height)return;
        ReleaseOutput();output=new RenderTexture(Mathf.Max(16,width),Mathf.Max(16,height),0,RenderTextureFormat.ARGB32){name="Live menu background",hideFlags=HideFlags.DontSave};output.Create();
    }
    void RefreshSurfaces()
    {
        foreach(var item in surfaces)
        {
            bool current=item.Key==CurrentPage;
            item.Value.enabled=item.Key!=MenuScreenNavigation.Page.Main||set!=0;
            // Animated pages never expose a placeholder photograph while preparing.
            item.Value.texture=set==0||failed?MenuBackgroundSets.Poster(set,item.Key):
                current&&HasFrame&&output!=null?(Texture)output:Texture2D.blackTexture;
            item.Value.color=Color.white;Fit(item.Value);
        }
        active=surfaces.TryGetValue(CurrentPage,out var target)?target:null;
    }
    void Prepared(VideoPlayer source){if(visible&&isActiveAndEnabled)source.Play();}
    void Frame(VideoPlayer source,long frame)
    {
        if(!visible||frame<0)return;
        // Frame zero can arrive before the decoder clock actually starts moving.
        // Keep frame notifications alive and reveal only after consecutive frames begin.
        HasFrame=HasFrame||(frame>=2&&source.frame>=2&&source.time>0);
        if(active!=null&&active.texture!=output){active.texture=output;Fit(active);}
    }
    void Looped(VideoPlayer source){LoopCount++;}
    void Failed(VideoPlayer source,string error)
    {
        HasFrame=false;failed=true;RefreshSurfaces();
        Debug.LogWarning("Menu background: using still poster. "+error+" page="+CurrentPage+" frame="+source.frame+" time="+source.time+" clock="+source.clockTime+" prepared="+source.isPrepared+" playing="+source.isPlaying+" speed="+source.playbackSpeed+" enabled="+source.isActiveAndEnabled+" scale="+Time.timeScale+" host="+transform.name,this);
    }
    static void Stretch(RectTransform rect){rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;}
    static void Fit(RawImage view)
    {
        Stretch(view.rectTransform);if(view.texture==null)return;
        Vector2 size=view.rectTransform.rect.size;if(size.x<=0||size.y<=0)return;
        float image=(float)view.texture.width/view.texture.height,screen=size.x/size.y;
        view.uvRect=image>screen?new Rect((1-screen/image)*.5f,0,screen/image,1):new Rect(0,(1-image/screen)*.5f,1,image/screen);
    }
    void LateUpdate()
    {
        if(active!=null)Fit(active);
        if(visible&&player!=null&&player.clip!=null&&!HasFrame&&!failed&&Time.unscaledTime-preparationStarted>10f)
            Failed(player,"Timed out waiting for moving video frames.");
    }
    void OnApplicationFocus(bool focused){if(focused&&visible&&player!=null&&player.isPrepared&&!player.isPlaying)player.Play();}
    void OnDisable(){if(player!=null)player.Stop();visible=false;set=-1;HasFrame=false;}
    void ReleaseOutput(){if(output!=null){output.Release();Destroy(output);output=null;}}
    void ReleasePlayer()
    {
        if(player!=null){player.prepareCompleted-=Prepared;player.frameReady-=Frame;player.errorReceived-=Failed;player.loopPointReached-=Looped;player.Stop();player.targetTexture=null;}
        if(decoderHost!=null){decoderHost.SetActive(false);Destroy(decoderHost);}
        decoderHost=null;player=null;
    }
    void OnDestroy(){ReleasePlayer();ReleaseOutput();if(MainSurface!=null)Destroy(MainSurface.gameObject);}
}
