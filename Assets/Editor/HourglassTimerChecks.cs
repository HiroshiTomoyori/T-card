using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public static class HourglassTimerChecks
{
    const string Output="C:/Users/misak/Documents/Codex/2026-10-23/new-chat/outputs/timer-light-diffraction-v4";
    static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
    [MenuItem("Tools/T-card/Validate Hourglass Timer %#F11")]
    public static void Run()
    {
        try {
            AssetDatabase.Refresh();
            foreach(var name in new[]{"Timer verification camera","Timer verification canvas"}) {var stale=GameObject.Find(name);if(stale!=null)UnityEngine.Object.DestroyImmediate(stale);}
            foreach(float duration in new[]{10f,25f,30f}) {
                Check(!HourglassTimerView.ShouldShow(duration*.5f+.001f,duration),"Appeared before halfway");
                Check(HourglassTimerView.ShouldShow(duration*.5f,duration),"Halfway hidden");
                var clock=new DecisionCountdown();clock.Advance("test",duration,0,false,false);
                Check(!clock.Advance("test",duration,duration*.5f,false,false),"Early timeout");
                Check(Mathf.Abs(clock.Remaining-duration*.5f)<.001f,"Duration changed");
                Check(clock.Advance("test",duration,duration*.5f,false,false),"Timeout changed");
            }
            Check(Resources.Load<Texture2D>("TCardTimer/HourglassFrame")!=null,"AE frame missing");
            Check(Resources.Load<Texture2D>("TCardTimer/Light/Light_119")!=null,"AE loop incomplete");
            var frameShader=Resources.Load<Shader>("TCardTimer/HourglassTint");
            var lightShader=Resources.Load<Shader>("TCardTimer/OpticalLight");
            Check(frameShader!=null&&lightShader!=null&&frameShader.isSupported&&lightShader.isSupported,"Timer shader unsupported");
            var cameraObject=new GameObject("Timer verification camera",typeof(Camera));var camera=cameraObject.GetComponent<Camera>();
            camera.cullingMask=1<<31;
            camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.8f,.72f,.55f,1);
            camera.transform.position=new Vector3(0,0,-100);camera.orthographic=true;camera.orthographicSize=800;
            var rt=new RenderTexture(720,1600,24);camera.targetTexture=rt;
            var canvasObject=new GameObject("Timer verification canvas",typeof(RectTransform),typeof(Canvas));
            canvasObject.layer=31;var canvas=canvasObject.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=10;
            var go=new GameObject("Timer",typeof(RectTransform),typeof(CanvasGroup));go.layer=31;go.transform.SetParent(canvas.transform,false);
            var view=go.AddComponent<HourglassTimerView>();view.Initialize();
            view.RenderState(.3f,0);Check(view.WarningPulse==0,"Warning at exactly 30 percent");
            view.RenderState(.299f,0);Check(view.WarningPulse>.99f,"No saturated red warning below 30 percent");
            view.RenderState(.5f,0,0);Check(view.FadeAlpha==0,"Fade must start transparent");
            view.RenderState(.5f,.25f,1);Check(view.FadeAlpha==1,"Fade never completes");
            Check(view.BarFraction==1,"Bar not full at reveal");
            Check(view.SandFraction==1,"Sand not full at reveal");
            view.RenderState(.4999f,.25f,1);Check(Mathf.Abs(view.SandFraction-.9998f)<.00001f,"Sand progress is quantized");
            view.RenderState(.25f,.25f,1);Check(Mathf.Abs(view.BarFraction-.5f)<.001f,"Bar not remapped to visible countdown");
            Check(Mathf.Abs(view.SandFraction-view.BarFraction)<.00001f,"Sand and bar diverge");
            Check(Mathf.Abs(view.Settings.widthFraction-.135f*.7f)<.0001f,"Size not 70 percent");
            Check(view.Settings.whiteOpacity==1f,"White chambers are transparent");
            Capture(camera,rt,view,.5f,.25f,"Unity-Timer-Half.png");
            Capture(camera,rt,view,.2f,0,"Unity-Timer-Warning.png");
            var rect=(RectTransform)go.transform;Check(rect.anchoredPosition.x>0&&rect.anchoredPosition.y<0,"Not top left");
            Check(go.GetComponent<Image>()==null,"Legacy background remains");
            foreach(var graphic in go.GetComponentsInChildren<Graphic>())Check(!graphic.raycastTarget,"Timer blocks gameplay input");
            File.WriteAllText(Output+"/unity-timer-checks.txt","PASS: full sand/bar at reveal, continuous sub-frame sand progress, shared visible countdown; native AE assets and shaders loaded; 10/25/30 second clocks unchanged; halfway visibility boundary; strict 30 percent warning; fade alpha; top-left placement; no background; no input interception.\n");
            UnityEngine.Object.DestroyImmediate(canvasObject);UnityEngine.Object.DestroyImmediate(cameraObject);rt.Release();
            if(Application.isBatchMode)EditorApplication.Exit(0);
        } catch(Exception e){File.WriteAllText(Output+"/unity-timer-checks.txt","FAIL: "+e);Debug.LogException(e);if(Application.isBatchMode)EditorApplication.Exit(1);}
    }
    static void Capture(Camera cam,RenderTexture rt,HourglassTimerView view,float fraction,float time,string name){
        view.RenderState(fraction,time,1);Canvas.ForceUpdateCanvases();cam.Render();
        string details="";foreach(var g in view.GetComponentsInChildren<Graphic>()){var vh=new VertexHelper();var method=g.GetType().GetMethod("OnPopulateMesh",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance,null,new[]{typeof(VertexHelper)},null);if(method!=null)method.Invoke(g,new object[]{vh});details+=g.name+" type="+g.GetType()+" verts="+vh.currentVertCount+" color="+g.color+" cull="+g.canvasRenderer.cull+" material="+g.material.name+" rect="+g.rectTransform.rect+"\n";vh.Dispose();}File.WriteAllText(Output+"/mesh-diagnostics.txt",details);
        var previous=RenderTexture.active;RenderTexture.active=rt;var t=new Texture2D(720,1600,TextureFormat.RGBA32,false);
        t.ReadPixels(new Rect(0,0,720,1600),0,0);t.Apply();File.WriteAllBytes(Output+"/"+name,t.EncodeToPNG());RenderTexture.active=previous;UnityEngine.Object.DestroyImmediate(t);
    }
}
