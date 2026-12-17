using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

[InitializeOnLoad]
public static class MenuTransitionChecks
{
    public const string Root="C:/Users/misak/Documents/Codex/2026-10-23/new-chat/work/menu-black-transitions/";
    static bool running;
    static MenuTransitionChecks(){EditorApplication.update+=Tick;EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredEditMode)running=false;};}
    static void Tick()
    {
        if(running||EditorApplication.isCompiling||EditorApplication.isUpdating||!File.Exists(Root+"request"))return;
        if(!EditorApplication.isPlaying){EditorApplication.isPaused=false;EditorApplication.isPlaying=true;return;}
        var nav=Object.FindFirstObjectByType<MenuScreenNavigation>();var title=Object.FindFirstObjectByType<TitleManager>();
        if(nav==null||title==null||!title.difficultyScreen.activeInHierarchy||(title.gameScreen!=null&&title.gameScreen.activeSelf))return;
        running=true;EditorApplication.isPaused=false;File.Delete(Root+"request");File.WriteAllText(Root+"result.txt","RUNNING");
        new GameObject("Menu transition checks").AddComponent<MenuTransitionCheckHost>();
    }
    static void Check(bool value,string message){if(!value)throw new Exception(message);}
    public static IEnumerator Run()
    {
        float previousScale=Time.timeScale;
        var nav=Object.FindFirstObjectByType<MenuScreenNavigation>();
        var title=Object.FindFirstObjectByType<TitleManager>();
        var flags=BindingFlags.NonPublic|BindingFlags.Instance;
        var pageMethod=typeof(MenuScreenNavigation).GetMethod("PageRect",flags);
        try
        {
            var pacing=typeof(MenuScreenNavigation).Assembly.GetType("TCardFramePacing").GetMethod("MobileTarget",BindingFlags.Public|BindingFlags.Static);
            foreach(int hz in new[]{60,90,120})Check((int)pacing.Invoke(null,new object[]{(double)hz,true})==hz,"Menu FPS does not match "+hz+" Hz display");
            Check((int)pacing.Invoke(null,new object[]{90d,false})==45,"Match frame pacing changed");
            Check((int)pacing.Invoke(null,new object[]{0d,true})==60,"Missing refresh-rate fallback failed");
            yield return null;yield return null;
            var backing=title.difficultyScreen.GetComponent<UnityEngine.UI.Image>();
            Check(backing==null||backing==title.difficultyBackgroundImage||(backing.color==Color.black&&backing.overrideSprite==null),"Menu still has a white backing behind its moving background");
            if(nav.CurrentPage!=MenuScreenNavigation.Page.Main){nav.Back();while(nav.IsTransitioning)yield return null;}
            Time.timeScale=0;
            var destinations=new[]{MenuScreenNavigation.Page.ModeSelect,MenuScreenNavigation.Page.Customize,MenuScreenNavigation.Page.Options,MenuScreenNavigation.Page.Shop};
            var directions=new[]{Vector2.left,Vector2.right,Vector2.down,Vector2.up};
            for(int i=0;i<destinations.Length;i++)
            {
                var destination=destinations[i];var direction=directions[i];
                Check(MenuScreenNavigation.TransitionDirection(MenuScreenNavigation.Page.Main,destination)==direction,"Wrong outward direction: "+destination);
                Check(MenuScreenNavigation.TransitionDirection(destination,MenuScreenNavigation.Page.Main)==-direction,"Wrong return direction: "+destination);
                var outgoing=(RectTransform)title.difficultyScreen.transform;var outHome=outgoing.anchoredPosition;
                yield return new WaitForEndOfFrame();
                var items=title.difficultyScreen.GetComponentsInChildren<MenuParchmentItem>();
                Check(items.Length==4,"Expected four menu items");
                var camera=MenuReferenceCamera(outgoing);
                var itemHomes=new Vector2[items.Length];
                for(int j=0;j<items.Length;j++)itemHomes[j]=RectTransformUtility.WorldToScreenPoint(camera,items[j].transform.position);
                var pageScreenHome=RectTransformUtility.WorldToScreenPoint(camera,outgoing.position);
                var incoming=(RectTransform)pageMethod.Invoke(nav,new object[]{destination});var inHome=incoming.anchoredPosition;
                Vector2 start=nav.SwipeArea.center,end=start+direction*Mathf.Min(Screen.width,Screen.height)*.3f;
                Check(nav.TrySwipe(start,end,.18f),"Swipe rejected: "+destination);
                Check(nav.IsTransitioning,"Transition not locked");nav.GoTo(MenuScreenNavigation.Page.Shop);
                yield return new WaitForSecondsRealtime(.07f);
                yield return new WaitForEndOfFrame();
                var pageTravel=RectTransformUtility.WorldToScreenPoint(camera,outgoing.position)-pageScreenHome;
                for(int j=0;j<items.Length;j++)
                {
                    var itemTravel=RectTransformUtility.WorldToScreenPoint(camera,items[j].transform.position)-itemHomes[j];
                    Check(Vector2.Distance(itemTravel,pageTravel)<1.5f,"Menu item did not follow page slide: "+items[j].name+" "+itemTravel+" vs "+pageTravel);
                }
                Check(Vector2.Dot(outgoing.anchoredPosition-outHome,direction)>0,"Outgoing page moved opposite swipe: "+destination);
                if(i==0){yield return new WaitForEndOfFrame();var edge=ScreenCapture.CaptureScreenshotAsTexture();if(edge!=null){File.WriteAllBytes(Root+"outgoing-black-edges.png",edge.EncodeToPNG());Object.Destroy(edge);}}
                while(nav.CurrentPage!=destination)yield return null;
                Check(nav.TransitionDarkness>.999f,"Page replaced without full black: "+destination);
                Check(Vector2.Dot(incoming.anchoredPosition-inHome,direction)<0,"Incoming page started from wrong edge: "+destination);
                yield return new WaitForEndOfFrame();var shot=ScreenCapture.CaptureScreenshotAsTexture();
                if(shot!=null){var center=shot.GetPixel(shot.width/2,shot.height/2);Check(center.r<.02f&&center.g<.02f&&center.b<.02f,"Blackout did not cover the actual screen: "+center);if(i==0)File.WriteAllBytes(Root+"blackout.png",shot.EncodeToPNG());Object.Destroy(shot);}
                while(nav.IsTransitioning&&nav.TransitionDarkness>.35f)yield return null;
                yield return new WaitForEndOfFrame();var reveal=ScreenCapture.CaptureScreenshotAsTexture();
                if(reveal!=null){int lit=0;for(int y=1;y<20;y++)for(int x=1;x<12;x++){var pixel=reveal.GetPixel(reveal.width*x/12,reveal.height*y/20);if(pixel.r+pixel.g+pixel.b>.04f)lit++;}Check(lit>5,"Black margin layer covered the incoming fade: "+destination);if(i==0)File.WriteAllBytes(Root+"reveal.png",reveal.EncodeToPNG());Object.Destroy(reveal);}
                while(nav.IsTransitioning)yield return null;
                Check(nav.CurrentPage==destination&&Vector2.Distance(outgoing.anchoredPosition,outHome)<.01f&&Vector2.Distance(incoming.anchoredPosition,inHome)<.01f,"Page positions not restored: "+destination);
                if(i==0){yield return new WaitForEndOfFrame();var capture=ScreenCapture.CaptureScreenshotAsTexture();if(capture!=null){File.WriteAllBytes(Root+"mode-select.png",capture.EncodeToPNG());Object.Destroy(capture);}}
                if(i==0)Check(nav.TrySwipe(nav.SwipeArea.center,nav.SwipeArea.center+Vector2.right*Mathf.Min(Screen.width,Screen.height)*.3f,.18f),"Mode Select return swipe rejected");
                else nav.Back();
                while(nav.IsTransitioning)yield return null;
                Check(nav.CurrentPage==MenuScreenNavigation.Page.Main,"Back did not reach Main");
            }
            nav.GoTo(MenuScreenNavigation.Page.Shop);yield return new WaitForSecondsRealtime(.05f);nav.enabled=false;
            Check(!nav.IsTransitioning&&nav.TransitionDarkness==0,"Cancelled transition left an input/black overlay");
            nav.enabled=true;nav.GoTo(MenuScreenNavigation.Page.Options);while(nav.IsTransitioning)yield return null;nav.Back();while(nav.IsTransitioning)yield return null;
            File.WriteAllText(Root+"result.txt","PASS: all four swipe directions and reverse Back directions; full-screen black pixels before destination reveal; duplicate input blocked; page transforms restored; runs with timeScale zero; cancellation removes overlay and allows next navigation.");
        }
        finally{Time.timeScale=previousScale;if(nav!=null)nav.enabled=true;}
    }
    static Camera MenuReferenceCamera(RectTransform rect)
    {
        var canvas=rect.GetComponentInParent<Canvas>().rootCanvas;
        return canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera;
    }
}
public sealed class MenuTransitionCheckHost:MonoBehaviour
{
    IEnumerator Start(){var job=MenuTransitionChecks.Run();while(true){bool next;try{next=job.MoveNext();}catch(Exception e){File.WriteAllText(MenuTransitionChecks.Root+"result.txt","FAIL: "+e);break;}if(!next)break;yield return job.Current;}(job as IDisposable)?.Dispose();Destroy(gameObject);}
}
