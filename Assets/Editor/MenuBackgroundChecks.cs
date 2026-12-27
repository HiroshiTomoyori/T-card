using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object=UnityEngine.Object;

[InitializeOnLoad] public static class MenuBackgroundChecks
{
    const string Root="C:/Users/misak/Documents/Codex/2026-10-23/new-chat/work/menu-backgrounds/";
    static bool Pending{get=>SessionState.GetBool("MenuBG.Pending",false);set=>SessionState.SetBool("MenuBG.Pending",value);}
    static MenuBackgroundChecks(){EditorApplication.update+=Tick;}
    static void Tick()
    {
        if(EditorApplication.isCompiling||EditorApplication.isUpdating)return;
        if(File.Exists(Root+"request"))
        {
            File.Delete(Root+"request");foreach(var window in Resources.FindObjectsOfTypeAll<EffectGalleryWindow>())window.Close();Pending=true;EditorApplication.isPaused=false;
            if(!EditorApplication.isPlaying){SessionState.SetBool("MenuBG.OwnPlay",true);EditorApplication.isPlaying=true;return;}
        }
        if(!Pending||!EditorApplication.isPlaying||Time.frameCount<4)return;
        Pending=false;new GameObject("Menu background verification").AddComponent<MenuBackgroundCheckRunner>().StartCoroutine(Drive());
    }
    static void Check(bool condition,string message){if(!condition)throw new Exception(message);}
    static void Capture(string name){var tex=ScreenCapture.CaptureScreenshotAsTexture();File.WriteAllBytes(Root+name+".png",tex.EncodeToPNG());Object.Destroy(tex);}
    static uint Signature(RenderTexture source)
    {
        var previous=RenderTexture.active;var small=RenderTexture.GetTemporary(64,128,0);Graphics.Blit(source,small);RenderTexture.active=small;
        var read=new Texture2D(64,128,TextureFormat.RGB24,false);read.ReadPixels(new Rect(0,0,64,128),0,0);read.Apply();uint hash=2166136261;
        foreach(var pixel in read.GetRawTextureData<byte>())hash=unchecked((hash^pixel)*16777619);
        RenderTexture.active=previous;RenderTexture.ReleaseTemporary(small);Object.Destroy(read);return hash;
    }
    static IEnumerator Drive()
    {
        File.WriteAllText(Root+"result.txt","RUNNING");var run=Run();string error=null;
        while(true){bool more=false;try{more=run.MoveNext();}catch(Exception e){error=e.ToString();}if(!more||error!=null)break;yield return run.Current;}
        (run as IDisposable)?.Dispose();MenuBackgroundSets.Save(1);
        File.WriteAllText(Root+"result.txt",error==null?"PASS: two selectable menu sets, all five videos/first frames, page mapping, static previews, apply/persistence, live video pixels/loop boundary, three-second crossfade slideshow, gradient veil and match-catalog migration.":"FAIL: "+error);
        if(SessionState.GetBool("MenuBG.OwnPlay",false)){SessionState.EraseBool("MenuBG.OwnPlay");EditorApplication.isPlaying=false;}
    }
    static IEnumerator Run()
    {
        MenuScreenNavigation nav=null;float deadline=Time.realtimeSinceStartup+15;
        while(Time.realtimeSinceStartup<deadline){nav=Object.FindFirstObjectByType<MenuScreenNavigation>();if(nav!=null&&nav.BackgroundPlayback!=null&&Object.FindFirstObjectByType<CustomizeScreen>(FindObjectsInactive.Include)!=null&&!nav.IsTransitioning)break;yield return null;}
        Check(nav!=null&&nav.BackgroundPlayback!=null,"Navigation background not initialized");
        Check(MatchCosmetics.BackgroundCount==4,"Pastel Rain is still in match catalog");
        int oldBackground=PlayerPrefs.GetInt(MatchCosmetics.BackgroundKey,0);PlayerPrefs.SetInt(MatchCosmetics.BackgroundKey,4);
        Check(MatchCosmetics.Background==0,"Removed selection did not migrate safely");PlayerPrefs.SetInt(MatchCosmetics.BackgroundKey,oldBackground);
        for(int set=0;set<2;set++)foreach(MenuScreenNavigation.Page page in Enum.GetValues(typeof(MenuScreenNavigation.Page)))Check(MenuBackgroundSets.PosterSprite(set,page)!=null,"Missing still preview: "+set+" / "+page);
        string[] movies={"PastelRain","Cyan_Tide","Sky_Veil","Violet_Reverie","Midnight_Echo"};
        MenuBackgroundSets.Save(1);
        foreach(MenuScreenNavigation.Page page in Enum.GetValues(typeof(MenuScreenNavigation.Page)))
        {
            Check(MenuBackgroundSets.Video(1,page)?.name==movies[(int)page],"Wrong page mapping: "+page);
            nav.GoTo(page);while(nav.IsTransitioning)yield return null;
            deadline=Time.realtimeSinceStartup+12;
            while(!nav.BackgroundPlayback.HasFrame&&Time.realtimeSinceStartup<deadline)yield return null;
            Check(nav.BackgroundPlayback.HasFrame&&nav.BackgroundPlayback.Player.isPlaying,"No movie frame: "+page);
            Check(nav.BackgroundPlayback.Player.audioOutputMode==UnityEngine.Video.VideoAudioOutputMode.None,"Movie audio enabled");
            Check(nav.GetComponentsInChildren<UnityEngine.Video.VideoPlayer>().Length==1,"Multiple menu decoders");
            Check(nav.BackgroundPlayback.Player.targetTexture!=null,"Background is not bound to a live render target");
            yield return new WaitForEndOfFrame();uint before=Signature(nav.BackgroundPlayback.Player.targetTexture);long firstFrame=nav.BackgroundPlayback.Player.frame;
            yield return new WaitForSecondsRealtime(.55f);yield return new WaitForEndOfFrame();
            uint after=Signature(nav.BackgroundPlayback.Player.targetTexture);Check(nav.BackgroundPlayback.Player.frame>firstFrame&&after!=before,"Background picture did not animate: "+page+" frames "+firstFrame+" -> "+nav.BackgroundPlayback.Player.frame+" hash "+before+" -> "+after+" time "+nav.BackgroundPlayback.Player.time+" playing "+nav.BackgroundPlayback.Player.isPlaying);
            Check(nav.BackgroundPlayback.Player.isLooping,"Movie does not loop: "+page);Capture(page.ToString());
        }
        int loops=nav.BackgroundPlayback.LoopCount;nav.BackgroundPlayback.Player.time=nav.BackgroundPlayback.Player.clip.length-.35;
        deadline=Time.realtimeSinceStartup+6;while(nav.BackgroundPlayback.LoopCount==loops&&Time.realtimeSinceStartup<deadline)yield return null;
        Check(nav.BackgroundPlayback.LoopCount>loops&&nav.BackgroundPlayback.Player.isPlaying,"Movie failed to continue across loop boundary");
        nav.GoTo(MenuScreenNavigation.Page.Customize);while(nav.IsTransitioning)yield return null;
        var ui=Object.FindFirstObjectByType<CustomizeScreen>();ui.SelectCategory(2);yield return null;yield return new WaitForEndOfFrame();
        var slideshow=ui.GetComponentInChildren<MenuBackgroundPreview>();Check(slideshow!=null,"Menu preview unavailable");
        Check(slideshow.GetComponentsInChildren<Button>(true).Length==0,"Preview choice buttons remain");
        slideshow.Sample(0);Check(slideshow.CurrentPage==MenuScreenNavigation.Page.Main,"Slideshow did not start at Main");
        slideshow.Sample(2.7f);Check(slideshow.FadeProgress>0&&slideshow.FadeProgress<1,"Slideshow crossfade missing");
        slideshow.Sample(3.01f);Check(slideshow.CurrentPage==MenuScreenNavigation.Page.ModeSelect,"Slideshow interval is not three seconds");
        slideshow.Sample(15.01f);Check(slideshow.CurrentPage==MenuScreenNavigation.Page.Main,"Slideshow did not cycle all five screens");
        slideshow.Sample(0);yield return new WaitForSecondsRealtime(3.15f);Check(slideshow.CurrentPage==MenuScreenNavigation.Page.ModeSelect,"Live slideshow clock did not advance");
        yield return new WaitForEndOfFrame();Capture("collection");
        var veil=ui.GetComponentInChildren<CustomizeVeilGraphic>();Check(veil!=null,"Customize gradient veil missing");var mesh=veil.canvasRenderer.GetMesh();var colors=mesh.colors32;
        Check(colors.Length>10&&colors[0].a==0&&colors[colors.Length-1].a==0&&colors[colors.Length/2].a>150,"Veil does not fade at top and bottom");
        var oldSet=ui.GetComponentsInChildren<Button>().First(b=>b.GetComponentsInChildren<Text>().Any(t=>t.text==UILocalization.Text("Antique Library")));
        oldSet.onClick.Invoke();yield return null;ui.GetComponentsInChildren<Button>().First(b=>b.name=="Apply").onClick.Invoke();yield return null;
        Check(MenuBackgroundSets.Selected==0&&nav.BackgroundPlayback.Player.clip==null,"Classic set did not apply");yield return new WaitForEndOfFrame();Capture("classic");
        var newSet=ui.GetComponentsInChildren<Button>().First(b=>b.GetComponentsInChildren<Text>().Any(t=>t.text==UILocalization.Text("Celestial Reverie")));
        newSet.onClick.Invoke();yield return null;ui.GetComponentsInChildren<Button>().First(b=>b.name=="Apply").onClick.Invoke();yield return null;
        Check(PlayerPrefs.GetInt(MenuBackgroundSets.Key)==1,"Menu set not persisted");
        ui.SelectCategory(1);yield return null;Check(!ui.GetComponentsInChildren<Text>().Any(t=>t.text=="Pastel Rain"||t.text=="パステルレイン"),"Removed match item still shown");
        ui.SelectCategory(2);yield return new WaitForEndOfFrame();Capture("collection-applied");
        nav.StartMatch(CpuDifficulty.King,true); // Must be ignored away from Mode Select.
        Check(nav.BackgroundPlayback.Player.clip!=null,"Unrelated match request changed menu playback");
        nav.GoTo(MenuScreenNavigation.Page.ModeSelect);while(nav.IsTransitioning)yield return null;
        nav.StartMatch(CpuDifficulty.King,true);Check(nav.BackgroundPlayback.Player.clip==null&&!nav.BackgroundPlayback.Player.isPlaying,"Menu decoder remained active during match startup");
    }
}
public sealed class MenuBackgroundCheckRunner:MonoBehaviour{}
