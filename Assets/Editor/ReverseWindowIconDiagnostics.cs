using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
[InitializeOnLoad]
public static class ReverseWindowIconDiagnostics
{
 const string Dir="C:/Users/misak/Documents/Codex/2026-10-23/new-chat/work/reverse-window-icon/";
 const BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
 static bool running,startedPlay; static int stage;static double start;static IEnumerator check;static GameObject host;static ReverseChoiceManager manager,previous;static CardData card;static Rect initialUv;static List<int> result;
 static ReverseWindowIconDiagnostics(){EditorApplication.update+=Tick;}
 static T Field<T>(string name)=>(T)typeof(ReverseChoiceManager).GetField(name,Flags).GetValue(manager);
 static void Assert(bool value,string message){if(!value)throw new Exception(message);}
 static void Tick()
 {
  if(EditorApplication.isCompiling||EditorApplication.isUpdating)return;
  try{
   if(File.Exists(Dir+"size-audit")){File.Delete(Dir+"size-audit");AuditSize(false);return;}
   if(File.Exists(Dir+"size-apply")){File.Delete(Dir+"size-apply");AuditSize(true);return;}
   if(!running){if(!File.Exists(Dir+"request"))return;if(!EditorApplication.isPlaying){SessionState.SetBool("ReverseIconStartedPlay",true);EditorApplication.isPlaying=true;return;} File.Delete(Dir+"request");EditorApplication.isPaused=false;running=true;File.WriteAllText(Dir+"result.txt","RUNNING");
    for(int i=0;i<10;i++){var t=Resources.Load<Texture2D>("TCardReverseInset/Loop"+i);Assert(t!=null&&t.width==1560&&t.height==1560,"Atlas missing or dimensions changed");}
    startedPlay=SessionState.GetBool("ReverseIconStartedPlay",false);stage=0;start=EditorApplication.timeSinceStartup;return;}
   if(!EditorApplication.isPlaying||EditorApplication.isPlayingOrWillChangePlaymode&&!EditorApplication.isPlaying)return;
   if(EditorApplication.timeSinceStartup-start>90)throw new Exception("Timed out");
   if(stage==0){ CoinTossDiagnostics.Validate(); Assert(!ShaderUtil.ShaderHasError(Resources.Load<Shader>("TCardReverseIcon/WindowGlow")),"Reverse glow shader error");
    previous=ReverseChoiceManager.I;host=new GameObject("Reverse Icon Verification",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler));var canvas=host.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=30000;var scaler=host.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(720,1280);scaler.matchWidthOrHeight=0;
    stage=3;start=EditorApplication.timeSinceStartup;return; }
   if(stage==3){if(EditorApplication.timeSinceStartup-start<.4)return;var canvas=host.GetComponent<Canvas>();
    manager=host.AddComponent<ReverseChoiceManager>();var template=AssetDatabase.LoadAssetAtPath<CardData>("Assets/CardData/Spade_2.asset");Assert(template!=null,"Fixture card missing");card=UnityEngine.Object.Instantiate(template);card.effectTypes=new[]{EffectType.ShieldTrigger};result=new List<int>();
    check=(IEnumerator)typeof(ReverseChoiceManager).GetMethod("Check",Flags).Invoke(manager,new object[]{new[]{card},canvas,result});Assert(check.MoveNext(),"Window did not open");
    var icon=Field<RawImage>("reverseWindowIcon");Assert(icon.gameObject.activeInHierarchy&&icon.texture!=null,"Reverse icon not visible");Assert(!icon.raycastTarget,"Icon blocks input");initialUv=icon.uvRect;start=EditorApplication.timeSinceStartup;stage=1;return;
   }
   if(stage==1){Assert(check.MoveNext(),"Check closed too soon");if(EditorApplication.timeSinceStartup-start<1.1)return;
    var icon=Field<RawImage>("reverseWindowIcon");Assert(icon.uvRect!=initialUv,"Icon animation did not advance");var panel=Field<RectTransform>("panel");Assert(panel.anchoredPosition==Vector2.zero,"Reverse window moved");Assert(panel.rect.width>=620,"Window not enlarged");var theme=ConfirmationTheme.Load();float units=Mathf.Min(theme.windowSize.x/366f,theme.windowSize.y/208f);var take=Field<Button>("take");Assert(Vector2.Distance(((RectTransform)take.transform).sizeDelta,theme.buttonSize*units)<.01f,"Choice size differs from common theme");Assert(icon.rectTransform.rect.width>200,"Icon not enlarged");Assert(icon.material==Graphic.defaultGraphicMaterial,"Extra glow changes the approved AE appearance");Vector3[] ic=new Vector3[4],pc=new Vector3[4];icon.rectTransform.GetWorldCorners(ic);panel.GetWorldCorners(pc);Assert(ic[0].y>=pc[1].y-1,"Icon overlaps window");Assert(ic[0].y>=0&&ic[2].y<=Screen.height+1,"Icon outside screen: "+ic[0]+" / "+ic[2]+" screen="+Screen.height+" parent="+((RectTransform)panel.parent.parent).rect+" panel="+panel.anchoredPosition+" size="+icon.rectTransform.sizeDelta);
    var sample=typeof(ReverseChoiceManager).GetMethod("SampleReverseIcon",Flags);sample.Invoke(manager,new object[]{0f});var uv=icon.uvRect;sample.Invoke(manager,new object[]{6f});Assert(icon.uvRect==uv,"Loop boundary changed frame");
    var gameView=EditorWindow.GetWindow(typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView"));gameView.Focus();gameView.Repaint();ScreenCapture.CaptureScreenshot(Dir+"reverse-window.png");stage=2;start=EditorApplication.timeSinceStartup;return;
   }
   if(stage==2){Assert(check.MoveNext(),"Window closed before screenshot");if(EditorApplication.timeSinceStartup-start<.8)return;
    var icon=Field<RawImage>("reverseWindowIcon");Assert(File.Exists(Dir+"reverse-window.png"),"Game-view screenshot missing");
    typeof(ReverseChoiceManager).GetMethod("Commit",Flags).Invoke(manager,new object[]{false});Assert(!check.MoveNext()&&result.Count==0,"Add to hand flow failed");
    card.effectTypes=Array.Empty<EffectType>();check=(IEnumerator)typeof(ReverseChoiceManager).GetMethod("Check",Flags).Invoke(manager,new object[]{new[]{card},host.GetComponent<Canvas>(),result});Assert(check.MoveNext(),"Non-reverse check did not open");Assert(!icon.gameObject.activeSelf,"Icon shown with no reverse card");typeof(ReverseChoiceManager).GetMethod("Commit",Flags).Invoke(manager,new object[]{false});check.MoveNext();
    Finish("PASS: v7 atlases loaded at native dimensions; icon above window and inside screen; 60fps frames advance; 6s wrap exact; no raycast interception; Add to Hand preserved; non-reverse check hides icon.");
   }
  }catch(Exception e){Finish("FAIL: "+e);}
 }
 static void AuditSize(bool apply){
  var report=new System.Text.StringBuilder();
  foreach(var m in Resources.FindObjectsOfTypeAll<ReverseChoiceManager>()){
   if(!m.gameObject.scene.IsValid())continue;
   var so=new SerializedObject(m);var scale=so.FindProperty("reverseIconDisplayScale");
   var image=(RawImage)typeof(ReverseChoiceManager).GetField("reverseWindowIcon",Flags).GetValue(m);
   report.AppendLine(m.gameObject.scene.path+" / "+m.name+" scale="+scale.floatValue+" image="+(image==null?"not open":image.rectTransform.sizeDelta.ToString()));
   if(apply){scale.floatValue=1.638f;so.FindProperty("windowSize").vector2Value=new Vector2(620,520);so.ApplyModifiedPropertiesWithoutUndo();
    if(image!=null&&image.gameObject.activeInHierarchy){
     var slots=(Array)typeof(ReverseChoiceManager).GetField("slots",Flags).GetValue(m);int count=0;
     foreach(var slot in slots){var button=(Button)slot.GetType().GetField("Button").GetValue(slot);if(button.gameObject.activeSelf)count++;}
     var fit=(float)typeof(ReverseChoiceManager).GetMethod("Fit",Flags).Invoke(m,new object[]{true});
     typeof(ReverseChoiceManager).GetMethod("Layout",Flags).Invoke(m,new object[]{fit,count,true});
    }
    report.AppendLine("APPLIED scale="+scale.floatValue+" image="+(image==null?"next open":image.rectTransform.sizeDelta.ToString()));
   }
  }
  File.WriteAllText(Dir+(apply?"size-applied.txt":"size-audit.txt"),report.ToString());
 } static void Finish(string message){if(check is IDisposable disposable)disposable.Dispose();if(host!=null)UnityEngine.Object.Destroy(host);if(card!=null)UnityEngine.Object.Destroy(card);if(manager!=null)ReverseChoiceManager.I=previous;SessionState.EraseBool("ReverseIconStartedPlay");File.WriteAllText(Dir+"result.txt",message);Debug.Log(message);running=false;if(startedPlay)EditorApplication.isPlaying=false;}
}











