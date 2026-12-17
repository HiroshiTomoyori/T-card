using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object=UnityEngine.Object;

// On-demand GPU regression checks; uses an isolated preview scene, never the match.
[InitializeOnLoad] public static class HighlightContourChecks
{
 const string Root="C:/Users/misak/Documents/Codex/2026-10-23/new-chat/work/highlight-contours/";
 static HighlightContourChecks(){EditorApplication.update+=Tick;}
 static void Tick(){if(EditorApplication.isCompiling||EditorApplication.isUpdating||!File.Exists(Root+"request"))return;File.Delete(Root+"request");try{Run();}catch(Exception e){File.WriteAllText(Root+"result.txt","FAIL: "+e);Debug.LogException(e);}}
 static void Check(bool okay,string message){if(!okay)throw new Exception(message);}
 static Texture2D Read(RenderTexture rt){var old=RenderTexture.active;RenderTexture.active=rt;var image=new Texture2D(rt.width,rt.height,TextureFormat.RGBA32,false);image.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);image.Apply();RenderTexture.active=old;return image;}
 static void Save(Texture2D image,string name){File.WriteAllBytes(Root+name+".png",image.EncodeToPNG());}
 static RectTransform Rect(string name,Transform parent,Vector2 size){var go=new GameObject(name,typeof(RectTransform));go.transform.SetParent(parent,false);var r=(RectTransform)go.transform;r.sizeDelta=size;return r;}
 static void Run()
 {
  string[] shaders={"TCardCards/CardSurfaceLight","TCardCards/CardBoundaryShadow","TCardField/AttackSelection","TCardField/AttackMotionFocus","TCardField/FieldDropGlow","TCardField/CardActionGlow"};
  foreach(var name in shaders){var shader=Resources.Load<Shader>(name);Check(shader!=null&&!ShaderUtil.ShaderHasError(shader),"Shader compile: "+name);}
  var scene=EditorSceneManager.NewPreviewScene();var rt=new RenderTexture(1024,1024,24,RenderTextureFormat.ARGB32);rt.Create();
  try{
   var cameraGo=new GameObject("Contour QA camera",typeof(Camera));UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(cameraGo,scene);var camera=cameraGo.GetComponent<Camera>();camera.scene=scene;camera.orthographic=true;camera.orthographicSize=512;camera.transform.position=new Vector3(0,0,-1000);camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.clear;camera.targetTexture=rt;
   var root=new GameObject("Contour QA canvas",typeof(RectTransform),typeof(Canvas));UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root,scene);var canvas=root.GetComponent<Canvas>();canvas.renderMode=RenderMode.WorldSpace;canvas.worldCamera=camera;((RectTransform)root.transform).sizeDelta=new Vector2(1024,1024);
   var face=Rect("Card face",root.transform,new Vector2(360,550)).gameObject.AddComponent<Image>();face.sprite=AssetDatabase.LoadAssetAtPath<CardData>("Assets/CardData/Heart_3.asset").artwork;CardFaceFit.Ensure(face);face.enabled=false;
   var glow=Rect("Surface",root.transform,new Vector2(360,550)).gameObject.AddComponent<TurnDrawHighlightGraphic>();glow.surface=true;glow.Configure(1,30,.5f,Color.white);
   Canvas.ForceUpdateCanvases();camera.Render();var clipped=Read(rt);
   // The diagonal sweep crosses the upper-left and lower-right corners at this phase.
   Check(clipped.GetPixel(334,785).a<.01f&&clipped.GetPixel(689,239).a<.01f,"Surface light escapes rounded corners");
   Check(clipped.GetPixel(355,766).a>.02f,"Surface sweep lost interior light");Object.DestroyImmediate(clipped);
   var rounded=glow.material;glow.material=Graphic.defaultGraphicMaterial;face.enabled=true;camera.backgroundColor=new Color(.79f,.68f,.59f);Canvas.ForceUpdateCanvases();camera.Render();var before=Read(rt);Save(before,"card-before");Object.DestroyImmediate(before);
   glow.material=rounded;Canvas.ForceUpdateCanvases();camera.Render();var after=Read(rt);Save(after,"card-after");Object.DestroyImmediate(after);
   camera.backgroundColor=new Color(.018f,.018f,.025f);camera.Render();after=Read(rt);Save(after,"card-dark");Object.DestroyImmediate(after);
   camera.backgroundColor=new Color(.79f,.68f,.59f);face.gameObject.AddComponent<CardBoundaryShadow>().RefreshShadow();Canvas.ForceUpdateCanvases();camera.Render();after=Read(rt);Save(after,"card-with-shadow");Object.DestroyImmediate(after);Object.DestroyImmediate(root);Object.DestroyImmediate(cameraGo);
   var material=new Material(Resources.Load<Shader>("TCardField/AttackSelection"));
   try{
    var boxes=new Vector4[32];var colors=new Vector4[32];var flags=new Vector4[32];boxes[0]=new Vector4(512,512,600,300);flags[0]=new Vector4(1,0,-1,0);
    material.SetVectorArray("_Entries",boxes);material.SetVectorArray("_Colors",colors);material.SetVectorArray("_Flags",flags);material.SetInt("_Count",1);material.SetFloat("_Opacity",1);material.SetColor("_DimColor",new Color(0,0,0,.5f));material.SetVector("_ViewSize",new Vector4(1024,1024,1,0));material.SetVector("_WallTune",new Vector4(64,48,0,0));material.SetVector("_Tune",new Vector4(15,2.8f,1,0));
    RenderTexture.active=rt;GL.Clear(true,true,Color.clear);RenderTexture.active=null;Graphics.Blit(Texture2D.whiteTexture,rt,material);var image=Read(rt);Save(image,"wall-debug");File.WriteAllText(Root+"pixel.txt",image.GetPixel(797,647)+" center="+image.GetPixel(512,512));Check(image.GetPixel(797,647).a>.2f,"Wall cutout leaves a square bright corner");Check(image.GetPixel(512,512).a<.01f,"Wall interior unexpectedly darkened");Save(image,"wall-cutout-after");Object.DestroyImmediate(image);
    flags[0].z=0;material.SetVectorArray("_Flags",flags);RenderTexture.active=rt;GL.Clear(true,true,Color.clear);RenderTexture.active=null;Graphics.Blit(Texture2D.whiteTexture,rt,material);image=Read(rt);Check(image.GetPixel(797,647).a<.01f,"Regression point does not reproduce old corner leak");Save(image,"wall-cutout-before");Object.DestroyImmediate(image);
   }finally{Object.DestroyImmediate(material);}
   File.WriteAllText(Root+"result.txt","PASS: six shaders compile; draw sweep is clipped at both exposed rounded corners and retained inside; wall lowlight cutout matches zone radius (old leak reproduced, corrected pixel dark); previews on light/dark backgrounds.");
  }finally{if(RenderTexture.active==rt)RenderTexture.active=null;rt.Release();Object.DestroyImmediate(rt);EditorSceneManager.ClosePreviewScene(scene);}
 }
}
