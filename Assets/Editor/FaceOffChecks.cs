using System;
using System.Collections;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object=UnityEngine.Object;

[InitializeOnLoad]
public static class FaceOffChecks
{
    public const string Root="C:/Users/misak/Documents/Codex/2026-10-23/new-chat/work/face-off-fast/";
    static bool running;
    static FaceOffChecks(){EditorApplication.update+=Tick;EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredEditMode)running=false;};}
    static void Tick()
    {
        if(running||EditorApplication.isCompiling||EditorApplication.isUpdating||!File.Exists(Root+"request"))return;
        if(!EditorApplication.isPlaying){EditorApplication.isPaused=false;EditorApplication.isPlaying=true;return;}
        var title=Object.FindFirstObjectByType<TitleManager>();if(title==null||!title.difficultyScreen.activeInHierarchy)return;
        var nav=Object.FindFirstObjectByType<MenuScreenNavigation>();if(nav==null)return;
        running=true;File.Delete(Root+"request");File.WriteAllText(Root+"result.txt","RUNNING");
        new GameObject("FACE OFF render checks").AddComponent<FaceOffCheckHost>();
    }
    static void Check(bool value,string message){if(!value)throw new Exception(message);}
    static void Capture(string path)
    {
        var full=ScreenCapture.CaptureScreenshotAsTexture();
        var rt=RenderTexture.GetTemporary(600,Mathf.RoundToInt(600f*Screen.height/Screen.width),0,RenderTextureFormat.ARGB32);
        Graphics.Blit(full,rt);var previous=RenderTexture.active;RenderTexture.active=rt;
        var png=new Texture2D(rt.width,rt.height,TextureFormat.RGBA32,false);png.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);png.Apply();
        RenderTexture.active=previous;File.WriteAllBytes(path,png.EncodeToPNG());RenderTexture.ReleaseTemporary(rt);Object.Destroy(full);Object.Destroy(png);
    }
    public static IEnumerator Run()
    {
        yield return null;yield return null;
        var title=Object.FindFirstObjectByType<TitleManager>();var parent=title.difficultyScreen.GetComponentInParent<Canvas>().rootCanvas;
        var original=Object.FindFirstObjectByType<GameStartLogoAnimator>(FindObjectsInactive.Include);
        Check(original!=null,"Match is missing its start animator");
        var go=new GameObject("FACE OFF preview backdrop",typeof(RectTransform),typeof(Canvas),typeof(CanvasRenderer),typeof(Image));
        go.transform.SetParent(parent.transform,false);var rect=(RectTransform)go.transform;rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;
        var layer=go.GetComponent<Canvas>();layer.overrideSorting=true;layer.sortingOrder=25000;
        var bg=go.GetComponent<Image>();bg.sprite=Resources.Load<Sprite>("TCardCustomize/CrimsonCity");bg.raycastTarget=false;
        var logo=new GameObject("Start logo test",typeof(RectTransform),typeof(CanvasRenderer),typeof(Image));logo.transform.SetParent(go.transform,false);
        var animator=logo.AddComponent<GameStartLogoAnimator>();animator.showTime=original.showTime;animator.fadeTime=original.fadeTime;
        float scale=Time.timeScale;
        try
        {
            Time.timeScale=0;animator.Play();
            Check(animator.IsPlaying&&PresentationSequenceLock.IsLocked,"Opening did not lock input");
            Check(!logo.GetComponent<Image>().enabled,"Legacy GAME START image still visible");
            yield return new WaitForSecondsRealtime(.65f);
            var fx=Object.FindFirstObjectByType<FaceOffPresentation>();Check(fx!=null,"No FACE OFF presentation");
            var words=fx.GetComponentsInChildren<TextMeshProUGUI>();Check(words.Length==2&&words[0].text=="FACE"&&words[1].text=="OFF","Incorrect opening text");
            Check(words[0].color.a>.9f&&words[1].color.a>.9f,"Opening lettering unreadable");
            yield return new WaitForEndOfFrame();Capture(Root+"face-off-dark.png");
            while(animator.IsPlaying)yield return null;
            Check(!PresentationSequenceLock.IsLocked&&!fx.gameObject.activeSelf,"Opening did not release its input/visuals");
            animator.Play();yield return new WaitForSecondsRealtime(.15f);animator.gameObject.SetActive(false);
            Check(!animator.IsPlaying&&!PresentationSequenceLock.IsLocked&&!fx.gameObject.activeSelf,"Interrupted opening leaked input/visuals");
            animator.Play();animator.StopAllCoroutines();
            Directory.CreateDirectory(Root+"frames");
            int frames=Mathf.CeilToInt(animator.Duration*60);
            for(int i=0;i<frames;i++)
            {
                fx.Show(i/60f,animator.Duration);yield return new WaitForEndOfFrame();Capture(Root+"frames/frame_"+i.ToString("D4")+".png");
            }
            fx.Show(animator.Duration-.02f,animator.Duration);Check(words[0].color.a<.03f,"Fast exit did not finish fading");
            bg.sprite=Resources.Load<Sprite>("TCardCustomize/FieldOriginal");fx.Show(.9f,animator.Duration);
            yield return new WaitForEndOfFrame();Capture(Root+"face-off-light.png");
            animator.gameObject.SetActive(false);
            File.WriteAllText(Root+"result.txt","PASS: FACE OFF lettering; unscaled playback; input lock released on completion and cancellation; replay; fast exit fades completely; "+frames+" rendered preview frames. Duration: "+animator.Duration+"s; exit: "+animator.exitDuration+"s.");
        }
        finally{Time.timeScale=scale;Object.Destroy(logo);Object.Destroy(go);}
    }
}
public sealed class FaceOffCheckHost:MonoBehaviour
{
    IEnumerator Start(){var job=FaceOffChecks.Run();while(true){bool next;try{next=job.MoveNext();}catch(Exception e){File.WriteAllText(FaceOffChecks.Root+"result.txt","FAIL: "+e);break;}if(!next)break;yield return job.Current;}(job as IDisposable)?.Dispose();Destroy(gameObject);}
}
