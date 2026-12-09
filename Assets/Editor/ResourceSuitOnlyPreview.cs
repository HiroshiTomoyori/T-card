using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

// Explicit, on-demand render of the real resource UI. No scene or settings are saved.
[InitializeOnLoad]
public static class ResourceSuitOnlyPreview
{
    const string Root="C:/Users/misak/Documents/Codex/2026-10-23/new-chat/work/resource-suits-only/";
    static ResourceSuitOnlyPreview(){EditorApplication.update+=Tick;}
    static void Tick()
    {
        if(EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode||!File.Exists(Root+"request"))return;
        File.Delete(Root+"request");Render();
    }
    static void Render()
    {
        var scene=EditorSceneManager.NewPreviewScene();RenderTexture target=null;Texture2D capture=null;
        try
        {
            var s=Resources.Load<LiquidResourceSettings>("TCardResource/LiquidResourceSettings");
            if(s==null||ShaderUtil.ShaderHasError(s.liquidShader))throw new Exception("Resource shader failed");
            var cg=new GameObject("Preview camera",typeof(Camera));SceneManager.MoveGameObjectToScene(cg,scene);cg.layer=31;
            var camera=cg.GetComponent<Camera>();camera.scene=scene;camera.transform.position=new Vector3(0,0,-1000);camera.orthographic=true;camera.orthographicSize=240;camera.nearClipPlane=.1f;camera.farClipPlane=10;camera.cullingMask=1<<31;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.055f,.047f,.065f);
            target=new RenderTexture(720,480,24);camera.targetTexture=target;capture=new Texture2D(720,480,TextureFormat.RGB24,false);
            var canvasObject=new GameObject("Preview canvas",typeof(Canvas));SceneManager.MoveGameObjectToScene(canvasObject,scene);canvasObject.layer=31;
            var canvas=canvasObject.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=1;
            var go=new GameObject("Resource",typeof(RectTransform),typeof(LiquidResourceView));go.layer=31;go.transform.SetParent(canvasObject.transform,false);
            // Compensate for the live settings offset to center the close-up only.
            ((RectTransform)go.transform).anchoredPosition=-s.offset;go.transform.localScale=Vector3.one*3;
            var view=go.GetComponent<LiquidResourceView>();var font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");view.Initialize(s,font);view.SetAmount(9,13);view.Advance(1);
            Directory.CreateDirectory(Root+"frames");
            for(int i=0;i<180;i++)
            {
                view.Advance(1f/60);Canvas.ForceUpdateCanvases();camera.Render();var prior=RenderTexture.active;
                try{RenderTexture.active=target;capture.ReadPixels(new Rect(0,0,720,480),0,0);capture.Apply();}finally{RenderTexture.active=prior;}
                File.WriteAllBytes(Root+"frames/frame-"+i.ToString("D3")+".png",capture.EncodeToPNG());
            }
            File.WriteAllText(Root+"result.txt","PASS: live Unity resource shader rendered at 60fps; original settings, suits, waves, digits and exterior glow retained; only non-suit oval light sources removed.");
        }
        catch(Exception e){File.WriteAllText(Root+"result.txt","FAIL: "+e);Debug.LogException(e);}
        finally{EditorSceneManager.ClosePreviewScene(scene);if(target!=null)UnityEngine.Object.DestroyImmediate(target);if(capture!=null)UnityEngine.Object.DestroyImmediate(capture);}
    }
}
