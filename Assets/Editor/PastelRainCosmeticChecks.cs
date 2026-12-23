using System;
using System.Collections;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;
using Object=UnityEngine.Object;

[InitializeOnLoad]
public static class PastelRainCosmeticChecks
{
 const string Root="C:/Users/misak/Documents/Codex/2026-10-23/new-chat/work/pastel-rain-check/";
 static bool nativePlaybackAvailable;
 static bool pending{get=>SessionState.GetBool("PastelRain.Pending",false);set=>SessionState.SetBool("PastelRain.Pending",value);}
 static PastelRainCosmeticChecks(){EditorApplication.update+=Tick;}
 static void Tick(){if(EditorApplication.isCompiling||EditorApplication.isUpdating)return;
  if(File.Exists(Root+"request")){File.Delete(Root+"request");pending=true;EditorApplication.isPaused=false;if(!EditorApplication.isPlaying){SessionState.SetBool("PastelRain.OwnsPlay",true);EditorApplication.isPlaying=true;return;}}
  if(!pending||!EditorApplication.isPlaying||Time.frameCount<3)return;pending=false;new GameObject("Cosmetic integration checks").AddComponent<PastelRainCheckRunner>().StartCoroutine(Drive());
 }
 static uint Signature(Texture texture){if(texture==null)return 0;var rt=RenderTexture.GetTemporary(32,64,0);var previous=RenderTexture.active;Graphics.Blit(texture,rt);RenderTexture.active=rt;var image=new Texture2D(32,64,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,32,64),0,0);image.Apply();RenderTexture.active=previous;uint hash=2166136261;foreach(var pixel in image.GetPixels32()){hash=unchecked((hash^pixel.r)*16777619);hash=unchecked((hash^pixel.g)*16777619);hash=unchecked((hash^pixel.b)*16777619);}Object.Destroy(image);RenderTexture.ReleaseTemporary(rt);return hash;}
 static void Snapshot(string path){var image=ScreenCapture.CaptureScreenshotAsTexture();File.WriteAllBytes(path,image.EncodeToPNG());Object.Destroy(image);}
 static void Require(bool condition,string message){if(!condition)throw new Exception(message);}
 static IEnumerator Drive(){Directory.CreateDirectory(Root);File.WriteAllText(Root+"result.txt","RUNNING");var check=Check();string error=null;
  while(true){bool more=false;try{more=check.MoveNext();}catch(Exception e){error=e.ToString();}if(!more||error!=null)break;yield return check.Current;}
  (check as IDisposable)?.Dispose();File.WriteAllText(Root+"result.txt",error==null?(nativePlaybackAvailable?"PASS: ":"PARTIAL: native video advancement blocked for both existing and new videos; ")+"updated Emerald Gem source and fitted UVs; fifth background available and persistent; static customization preview creates no video decoder; match video decodes at 900x2000/60fps and uses the replacement 40-second source at normal speed, remains idempotent and switches to still/Crimson/Pastel Rain; original preferences restored.":"FAIL: "+error);
  if(SessionState.GetBool("PastelRain.OwnsPlay",false)){SessionState.SetBool("PastelRain.OwnsPlay",false);EditorApplication.isPlaying=false;}
 }
 static void Click(CustomizeScreen screen,string label){foreach(var text in screen.GetComponentsInChildren<Text>(true))if(text.text==label){var button=text.GetComponentInParent<Button>();if(button!=null&&button.interactable){button.onClick.Invoke();return;}}throw new Exception("Missing option: "+label);}
 static IEnumerator Check()
 {
  bool hadBg=PlayerPrefs.HasKey(MatchCosmetics.BackgroundKey),hadBack=PlayerPrefs.HasKey(MatchCosmetics.BackKey),oldBackground=Application.runInBackground;
  int bg=PlayerPrefs.GetInt(MatchCosmetics.BackgroundKey),back=PlayerPrefs.GetInt(MatchCosmetics.BackKey);
  GameObject canvasObject=null;Application.runInBackground=true;
  try{
   Require(MatchCosmetics.BackgroundCount==5,"Wrong background count");var clip=MatchCosmetics.BackgroundVideo(4);Require(clip!=null,"New video not imported");Require(clip.frameCount>=2300,"Video clip contains too few frames: "+clip.frameCount);Require(clip.width==900&&clip.height==2000&&Math.Abs(clip.frameRate-60)<.01,"Wrong native video size/frame rate");
   var emerald=MatchCosmetics.BackSprite(1);Require(emerald!=null&&emerald.texture.width==1004&&emerald.texture.height==1567,"Back texture missing/resized");var uv=CardFaceFit.ArtworkUV(emerald);Require(Mathf.Abs(uv.x-19f/1004)<.0001f&&Mathf.Abs(uv.w-1546f/1567)<.0001f,"New card UV bounds not applied");
   var referenceObject=new GameObject("Known background decoder probe",typeof(VideoPlayer));var reference=referenceObject.GetComponent<VideoPlayer>();reference.playOnAwake=false;reference.renderMode=VideoRenderMode.APIOnly;reference.audioOutputMode=VideoAudioOutputMode.None;reference.clip=MatchCosmetics.BackgroundVideo(0);reference.Play();
   float referenceLimit=Time.realtimeSinceStartup+5;while(reference.frame<5&&Time.realtimeSinceStartup<referenceLimit)yield return null;
   long referenceFrame=reference.frame;double referenceTime=reference.time;reference.Stop();Object.Destroy(referenceObject);nativePlaybackAvailable=referenceFrame>=5;if(!nativePlaybackAvailable)Debug.LogWarning("Native playback validation blocked: existing Crimson video also stalls at frame="+referenceFrame+", time="+referenceTime);
   MatchCosmetics.Save(true,4);MatchCosmetics.Save(false,1);Require(MatchCosmetics.Background==4&&MatchCosmetics.Back==1,"Selection persistence failed");
   canvasObject=new GameObject("Cosmetics verification canvas",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler));var canvas=canvasObject.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=30000;var scaler=canvasObject.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(900,1950);scaler.matchWidthOrHeight=.5f;
   var ui=CustomizeScreen.Create((RectTransform)canvasObject.transform,()=>{});yield return null;Click(ui,"Emerald Gem");yield return new WaitForEndOfFrame();Snapshot(Root+"emerald-gem.png");
   ui.SelectCategory(1);yield return null;Click(ui,"Pastel Rain");
   Require(ui.GetComponentsInChildren<VideoPlayer>(true).Length==0,"Static customization preview created a video decoder");
   yield return new WaitForEndOfFrame();Snapshot(Root+"pastel-rain-customize.png");
   ui.SelectCategory(0);yield return null;ui.gameObject.SetActive(false);
   var match=new GameObject("Isolated match backdrop",typeof(RectTransform));match.SetActive(false);match.transform.SetParent(canvasObject.transform,false);var rect=match.GetComponent<RectTransform>();rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;match.AddComponent<Image>();var field=match.AddComponent<LoopingGameBackground>();MatchCosmetics.Apply(match);match.SetActive(true);
   float limit=Time.realtimeSinceStartup+12;while(!field.HasVideoFrame&&Time.realtimeSinceStartup<limit)yield return null;Require(field.HasVideoFrame&&field.Player.clip==clip,"Pastel Rain not displayed in match");Require(Mathf.Approximately(field.playbackSpeed,1f)&&Mathf.Approximately(field.Player.playbackSpeed,1f),"Pastel Rain must use the source video at normal speed");long first=field.Player.frame;uint pixels=Signature(field.Player.texture);limit=Time.realtimeSinceStartup+4;while(field.Player.frame<=first&&Signature(field.Player.texture)==pixels&&Time.realtimeSinceStartup<limit)yield return new WaitForSecondsRealtime(.15f);Require(!nativePlaybackAvailable||field.Player.frame>first||Signature(field.Player.texture)!=pixels,"Match video stalled: playing="+field.Player.isPlaying+", frame="+field.Player.frame+", time="+field.Player.time);var player=field.Player;MatchCosmetics.Apply(match);Require(field.Player==player,"Same preset restarted the video");
   var card=new GameObject("New Emerald Gem on match",typeof(RectTransform),typeof(Image));card.transform.SetParent(canvasObject.transform,false);card.GetComponent<RectTransform>().sizeDelta=new Vector2(250,384);var image=card.GetComponent<Image>();image.sprite=emerald;CardFaceFit.Ensure(image);yield return new WaitForEndOfFrame();Snapshot(Root+"pastel-rain-match.png");
   field.SetCosmetic(MatchCosmetics.BackgroundSprite(3),false);Require(field.Player==null&&field.GetComponent<Image>().enabled,"Static background did not replace video");field.SetCosmetic(MatchCosmetics.BackgroundSprite(0),true,MatchCosmetics.BackgroundVideo(0));Require(field.Player!=null&&field.Player.clip==MatchCosmetics.BackgroundVideo(0),"Default video not restored");field.SetCosmetic(MatchCosmetics.BackgroundSprite(4),true,clip);Require(field.Player!=null&&field.Player.clip==clip,"Switching back to Pastel Rain failed");
  }finally{
   if(hadBg)PlayerPrefs.SetInt(MatchCosmetics.BackgroundKey,bg);else PlayerPrefs.DeleteKey(MatchCosmetics.BackgroundKey);if(hadBack)PlayerPrefs.SetInt(MatchCosmetics.BackKey,back);else PlayerPrefs.DeleteKey(MatchCosmetics.BackKey);PlayerPrefs.Save();Application.runInBackground=oldBackground;
   if(canvasObject!=null)Object.Destroy(canvasObject);var title=Object.FindFirstObjectByType<TitleManager>();if(title!=null)MatchCosmetics.Apply(title.gameScreen);
  }
 }
}
public sealed class PastelRainCheckRunner:MonoBehaviour{}

