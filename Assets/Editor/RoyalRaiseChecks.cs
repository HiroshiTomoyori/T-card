using System;
using System.Collections;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object=UnityEngine.Object;
[InitializeOnLoad] public static class RoyalRaiseChecks{
 const string Root="C:/Users/misak/Documents/Codex/2026-10-23/new-chat/work/";
 static void SavePreview(string path){
  var screenshot=ScreenCapture.CaptureScreenshotAsTexture();var rt=RenderTexture.GetTemporary(540,1170,0,RenderTextureFormat.ARGB32);Graphics.Blit(screenshot,rt);var previous=RenderTexture.active;RenderTexture.active=rt;var image=new Texture2D(540,1170,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,540,1170),0,0);image.Apply();RenderTexture.active=previous;File.WriteAllBytes(path,image.EncodeToPNG());Object.Destroy(image);Object.Destroy(screenshot);RenderTexture.ReleaseTemporary(rt);
 }
 static bool waiting{get=>SessionState.GetBool("TCard.RoyalQA",false);set=>SessionState.SetBool("TCard.RoyalQA",value);}
 static RoyalRaiseChecks(){EditorApplication.update+=Tick;}
 static void Tick(){if(EditorApplication.isCompiling||EditorApplication.isUpdating)return;if(File.Exists(Root+"royal-request")){File.Delete(Root+"royal-request");foreach(var window in Resources.FindObjectsOfTypeAll<EffectGalleryWindow>())window.Close();waiting=true;EditorApplication.isPaused=false;if(!EditorApplication.isPlaying){SessionState.SetBool("TCard.RoyalOwnsPlay",true);EditorApplication.isPlaying=true;return;}}if(!waiting||!EditorApplication.isPlaying||Time.frameCount<3)return;waiting=false;new GameObject("Royal QA runner").AddComponent<RoyalQARunner>().StartCoroutine(Run());}
 static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
 static IEnumerator Run(){
  bool previousBackground=Application.runInBackground;Application.runInBackground=true;
  File.WriteAllText(Root+"royal-result.txt","RUNNING");string error=null;var host=new GameObject("Royal gallery test");var stage=host.AddComponent<EffectGalleryStage>();stage.Paused=true;foreach(var listener in host.GetComponentsInChildren<AudioListener>())Object.Destroy(listener);host.GetComponentInChildren<Canvas>().sortingOrder=20000;
  try{stage.Select(42);Check(stage.Error==null,"Gallery: "+stage.Error);Check(Mathf.Abs(stage.Duration-2.44f)<.01f,"Wrong gallery duration");stage.SetBackground(null,null,new Color(.95f,.91f,.84f),true);stage.Seek(.51f);Check(stage.Error==null,"Reveal sample failed");Canvas.ForceUpdateCanvases();Check(Resources.Load<Texture2D>("TCardRoyalRaise/MonarchPreviewAE")!=null,"Missing AE Monarch");Check(Resources.Load<Texture2D>("TCardRoyalRaise/RipplePreviewAE")!=null,"Missing AE ripple");}catch(Exception ex){error=ex.ToString();}
  if(error==null){yield return new WaitForEndOfFrame();var image=ScreenCapture.CaptureScreenshotAsTexture();File.WriteAllBytes(Root+"royal-reveal.png",image.EncodeToPNG());Object.Destroy(image);stage.Seek(1.83f);yield return new WaitForEndOfFrame();image=ScreenCapture.CaptureScreenshotAsTexture();File.WriteAllBytes(Root+"royal-landing.png",image.EncodeToPNG());Object.Destroy(image);}

  if(error==null){
   var directory=Root+"royal-v2-frames/";Directory.CreateDirectory(directory);
   for(int frame=0;frame<74;frame++){
    stage.Seek(frame/30f);Canvas.ForceUpdateCanvases();yield return new WaitForEndOfFrame();SavePreview(directory+frame.ToString("D3")+".png");
   }
   stage.Select(25);stage.SetBackground(null,null,new Color(.12f,.10f,.16f),true);
   var waterView=host.GetComponentInChildren<LiquidResourceView>();waterView.enabled=false;
   for(int frame=0;frame<55;frame++){
    stage.Seek(frame/30f);Canvas.ForceUpdateCanvases();yield return new WaitForEndOfFrame();SavePreview(Root+"water-v2-"+frame.ToString("D3")+".png");
   }
   stage.Select(42);stage.Seek(1.83f);stage.SetBackground(null,null,new Color(.95f,.91f,.84f),true);
  }
  var canvas=host.GetComponentInChildren<Canvas>();var area=new GameObject("Test field",typeof(RectTransform));area.transform.SetParent(canvas.transform,false);((RectTransform)area.transform).sizeDelta=new Vector2(400,250);
  var baseGo=new GameObject("Raise base",typeof(RectTransform));baseGo.transform.SetParent(area.transform,false);var basis=baseGo.AddComponent<CardController>();basis.enabled=false;basis.data=AssetDatabase.LoadAssetAtPath<CardData>("Assets/CardData/Spade_7.asset");
  var king=AssetDatabase.LoadAssetAtPath<CardData>("Assets/CardData/Spade_K.asset");
  foreach(bool enemy in new[]{false,true}){
   if(error!=null)break;var play=CardPlayPresentation.Play(king,area.transform,basis,enemy);float began=Time.realtimeSinceStartup;bool saw=false,captured=false;
   while(true){bool more=false;try{more=play.MoveNext();if(more){var active=Object.FindFirstObjectByType<CardPlayPresentation>();Check(active!=null,"Missing live card play");if(active.PresentationElapsed>.8f){Check(active.Artwork.sprite==king.artwork,"King artwork not retained");saw=true;}}}catch(Exception ex){error=ex.ToString();break;}if(!more)break;
   var current=Object.FindFirstObjectByType<CardPlayPresentation>();
   if(!captured&&current!=null&&current.PresentationElapsed>.48f&&current.PresentationElapsed<.7f){captured=true;yield return new WaitForEndOfFrame();var snap=ScreenCapture.CaptureScreenshotAsTexture();File.WriteAllBytes(Root+(enemy?"royal-native-enemy.png":"royal-native-player.png"),snap.EncodeToPNG());Object.Destroy(snap);}
   yield return play.Current;if(Time.realtimeSinceStartup-began>5){error="Play timed out";break;}}
   (play as IDisposable)?.Dispose();if(!saw&&error==null)error="Royal play did not reach reveal";yield return new WaitForSecondsRealtime(.8f);
  }
  if(error==null)try{
   var liquidGo=new GameObject("Charge test",typeof(RectTransform));liquidGo.transform.SetParent(canvas.transform,false);
   var view=liquidGo.AddComponent<LiquidResourceView>();view.Initialize(Resources.Load<LiquidResourceSettings>("TCardResource/LiquidResourceSettings"),Resources.Load<TMPro.TMP_FontAsset>("Fonts & Materials/LiberationSans SDF"));view.SetAmount(4,8);view.PlayCharge();view.Advance(0);
   var water=view.GetComponentInChildren<LiquidResourceGraphic>(true);float kick=water.material.GetVector("_Motion").z;Check(kick>2.1f,"Charge surface impulse was not amplified");view.Advance(.3f);Check(water.material.GetVector("_Motion").z<kick,"Charge surface impulse does not settle");Check(!ShaderUtil.ShaderHasError(water.material.shader),"Liquid shader failed");Check(Mathf.Abs(water.material.GetVector("_SurfaceImpact").x-.3f)<.01f,"Surface event age is incorrect");
  }catch(Exception ex){error=ex.ToString();}
  File.WriteAllText(Root+"royal-result.txt",error==null?"PASS: gallery entry 42, reveal/landing samples on bright background, native player/enemy Raise playback with live King artwork, completion and landing tail; charge surface impulse above 2.1 and natural decay; liquid shader valid.":"FAIL: "+error);
  Application.runInBackground=previousBackground;Object.Destroy(host);yield return null;if(SessionState.GetBool("TCard.RoyalOwnsPlay",false)){SessionState.SetBool("TCard.RoyalOwnsPlay",false);EditorApplication.isPlaying=false;}
 }
}
public sealed class RoyalQARunner:MonoBehaviour{}
