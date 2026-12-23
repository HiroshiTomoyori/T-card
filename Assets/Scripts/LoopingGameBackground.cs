using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;

// UI visibility never owns playback: the decoder lives at the scene root.
[DefaultExecutionOrder(-100), DisallowMultipleComponent, RequireComponent(typeof(Image))]
public sealed class LoopingGameBackground : MonoBehaviour
{
    public VideoClip videoClip;
    [Range(.1f, 3f)] public float playbackSpeed = 1f;
    public Color tint = Color.white;
    [Tooltip("Visible area of the game-ready background video.")]
    public Rect visibleUV = new Rect(0f, 0f, 1f, 1f);

    Image fallback;
    RawImage surface;
    VideoPlayer player;
    GameObject playbackHost;
    Vector2 lastSize = new Vector2(-1, -1);
    bool frameVisible;
    bool useCosmeticStill;
    public void SetCosmetic(Sprite sprite,bool animated,VideoClip clip=null)
    {
        if(fallback==null)fallback=GetComponent<Image>();
        var next=animated?(clip!=null?clip:Resources.Load<VideoClip>("TCardBackground/GothicCrimsonCityLoopHD60")):null;
        if(useCosmeticStill==!animated&&fallback.sprite==sprite&&(!animated||(videoClip==next&&player!=null)))return;
        if(!animated){ReleaseVideo();useCosmeticStill=true;if(sprite!=null)fallback.sprite=sprite;fallback.color=Color.white;fallback.enabled=true;}
        else {useCosmeticStill=false;videoClip=next;visibleUV=new Rect(0,0,1,1);if(sprite!=null)fallback.sprite=sprite;fallback.enabled=true;PrepareVideo();}
        MatchWindowPalette.Bind(this);
    }
    bool fallbackWasEnabled;
    public bool HasVideoFrame => frameVisible;
    public bool IsDisplayingVideo => frameVisible && surface != null && surface.isActiveAndEnabled;
    public VideoPlayer Player => player;

    public static void Prewarm(GameObject matchRoot)
    {
        if(matchRoot == null) return;
        foreach(var view in matchRoot.GetComponentsInChildren<LoopingGameBackground>(true)) view.PrepareVideo();
    }
    void OnEnable()
    {
        if(!Application.isPlaying) return;
        PrepareVideo();
        if(player != null && player.isPrepared && !player.isPlaying) player.Play();
    }
    // Called before the match root becomes active; idempotent across every UI transition.
    public void PrepareVideo()
    {
        MatchWindowPalette.Bind(this);
        if(useCosmeticStill)return;
        if(videoClip == null || videoClip.name == "GothicCrimsonCityLoopV3" || videoClip.name == "GothicCrimsonCityLoopV3Game" || videoClip.name == "GothicCrimsonCityLoop60" || videoClip.name == "GothicCrimsonCityLoopSmooth60" || videoClip.name == "GothicCrimsonCityLoopSmooth60VP8")
            videoClip = Resources.Load<VideoClip>("TCardBackground/GothicCrimsonCityLoopHD60");
        if(videoClip == null) return;
        if(videoClip.name == "GothicCrimsonCityLoopSmooth60VP8" && Mathf.Abs(visibleUV.y - 1f / 1870f) < .00001f)
            visibleUV = new Rect(0, 0, 1, 1);
        if(player != null && player.clip == videoClip) return;
        if(playbackHost != null) ReleaseVideo();
        fallback = GetComponent<Image>();
        fallbackWasEnabled = fallback.enabled;
        if(surface == null)
        {
            var go = new GameObject("Looping background video", typeof(RectTransform), typeof(Canvas), typeof(CanvasRenderer), typeof(RawImage));
            go.hideFlags = HideFlags.DontSave;
            go.layer = gameObject.layer;
            go.transform.SetParent(transform, false);
            surface = go.GetComponent<RawImage>();
            surface.raycastTarget = false;
            surface.maskable = fallback.maskable;
            var rect = surface.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
        }
        playbackHost = new GameObject("Continuous match background playback", typeof(VideoPlayer));
        playbackHost.hideFlags = HideFlags.DontSave;
        SceneManager.MoveGameObjectToScene(playbackHost, gameObject.scene);
        player = playbackHost.GetComponent<VideoPlayer>();
        player.playOnAwake = false;
        player.isLooping = true;
        player.waitForFirstFrame = true;
        // Preserve consecutive movie frames instead of jumping ahead after a busy UI frame.
        player.skipOnDrop = false;
        // Unity owns the playback clock and loop; gameplay pauses do not affect it.
        player.timeUpdateMode = VideoTimeUpdateMode.UnscaledGameTime;
        player.audioOutputMode = VideoAudioOutputMode.None;
        player.renderMode = VideoRenderMode.APIOnly;
        player.prepareCompleted += Prepared;
        player.frameReady += FirstFrame;
        player.errorReceived += Failed;
        surface.enabled = false;
        frameVisible = false;
        player.clip = videoClip;
        player.playbackSpeed = Mathf.Clamp(playbackSpeed, .1f, 3f);
        player.sendFrameReadyEvents = true;
        lastSize = new Vector2(-1, -1);
        ApplyAppearance();
        player.Prepare();
    }
    [ContextMenu("Preview / restart background video")]
    public void RestartVideo()
    {
        ReleaseVideo();
        PrepareVideo();
    }
    void Prepared(VideoPlayer source)
    {
        // Prewarm in the menu, then start once when the match is visible.
        if(isActiveAndEnabled) source.Play();
    }
    void FirstFrame(VideoPlayer source, long frame)
    {
        if(surface == null || frame < 0 || frameVisible) return;
        frameVisible = true;
        surface.texture = source.texture;
        surface.enabled = true;
        fallback.enabled = false;
        source.sendFrameReadyEvents = false;
    }
    void Failed(VideoPlayer source, string message)
    {
        frameVisible = false;
        if(surface != null) surface.enabled = false;
        if(fallback != null) fallback.enabled = fallbackWasEnabled;
        Debug.LogWarning("Background video: using the original still image. " + message, this);
    }
    void LateUpdate()
    {
        if(surface == null || player == null) return;
        ApplyAppearance();
        float speed = Mathf.Clamp(playbackSpeed, .1f, 3f);
        if(!Mathf.Approximately(player.playbackSpeed, speed)) player.playbackSpeed = speed;
    }
    void ApplyAppearance()
    {
        surface.color = fallback.color * tint;
        surface.uvRect = visibleUV;
        Vector2 size = fallback.rectTransform.rect.size;
        if(size == lastSize) return;
        lastSize = size;
        if(fallback.preserveAspect)
        {
            float aspect = fallback.sprite != null ? fallback.sprite.rect.width / fallback.sprite.rect.height :
                videoClip.width * visibleUV.width / (videoClip.height * visibleUV.height);
            if(size.x > size.y * aspect) size.x = size.y * aspect;
            else size.y = size.x / aspect;
        }
        surface.rectTransform.sizeDelta = size;
    }
    // Deliberately no OnDisable/Pause handling: modal windows and hidden screens
    // must not stop or restart the 12-second background timeline.
    void OnDestroy() => ReleaseVideo();
    void ReleaseVideo()
    {
        frameVisible = false;
        if(surface != null) { surface.enabled = false; surface.texture = null; }
        if(fallback != null) fallback.enabled = fallbackWasEnabled;
        if(player != null)
        {
            player.prepareCompleted -= Prepared; player.frameReady -= FirstFrame; player.errorReceived -= Failed;
            player.Stop();
        }
        if(playbackHost != null) { DestroyOwned(playbackHost); playbackHost = null; }
        player = null;
    }
    static void DestroyOwned(Object value)
    {
        if(Application.isPlaying) Destroy(value); else DestroyImmediate(value);
    }
}



