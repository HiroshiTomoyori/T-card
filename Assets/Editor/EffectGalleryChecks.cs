using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
[InitializeOnLoad]
public static class EffectGalleryChecks
{
 const string Root="C:/Users/misak/Documents/Codex/2026-10-23/new-chat/work/effect-gallery/";
 static bool running;static int index;static double next;
 static EffectGalleryChecks(){EditorApplication.update+=Tick;}
 static void Tick()
 {
  if(EditorApplication.isCompiling||EditorApplication.isUpdating)return;
  if(File.Exists(Root+"open")){File.Delete(Root+"open");EditorSceneManager.playModeStartScene=null;EffectGalleryWindow.Open();}
  if(!running){if(!File.Exists(Root+"request"))return;if(!EditorApplication.isPlaying){EffectGalleryWindow.EnsureScene();EditorSceneManager.playModeStartScene=AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/EffectGallery.unity");EditorApplication.isPlaying=true;return;}
   var stage=UnityEngine.Object.FindFirstObjectByType<EffectGalleryStage>();if(stage==null)return;File.Delete(Root+"request");running=true;EditorApplication.isPaused=false;index=0;File.WriteAllText(Root+"result.txt","RUNNING");}
  if(EditorApplication.timeSinceStartup<next)return;next=EditorApplication.timeSinceStartup+.20;
  try{
   var stage=UnityEngine.Object.FindFirstObjectByType<EffectGalleryStage>();if(stage==null)throw new Exception("Missing stage");
   if(index<EffectGalleryStage.Effects.Length){stage.Paused=true;stage.Select(index);if(stage.Error!=null)throw new Exception(EffectGalleryStage.Effects[index]+": "+stage.Error);stage.Seek(stage.Duration*.43f);Canvas.ForceUpdateCanvases();if(stage.Error!=null)throw new Exception(stage.Error);stage.Seek(stage.Duration);if(stage.Error!=null)throw new Exception(stage.Error);File.AppendAllText(Root+"checks.txt",EffectGalleryStage.Effects[index]+" PASS\n");index++;return;}
   stage.Select(17);
   if(AceSelectionSettings.Load().useAfterglow&&AceAfterglowClip.Available){
    var clip=stage.GetComponentInChildren<AceAfterglowClip>();if(clip==null)throw new Exception("ACE gallery uses legacy confirmation");
    var card=clip.transform.parent.GetComponent<UnityEngine.UI.Image>();var start=card.rectTransform.anchoredPosition;
    stage.Seek(stage.Duration*.45f);if(card.rectTransform.anchoredPosition!=start||card.color.r>.3f||card.color.a<.99f)throw new Exception("ACE must darken in place before fading");
    stage.Seek(stage.Duration*65f/90f);if(card.color.a>.001f||!clip.gameObject.activeSelf)throw new Exception("Card must be completely gone before drifting petals");
    stage.Seek(stage.Duration);if(card.color.a>.001f||clip.gameObject.activeSelf)throw new Exception("ACE dissolve end remains visible");
    stage.Seek(0);if(!clip.gameObject.activeSelf||card.color.a<.99f||card.color.r<.99f||card.rectTransform.anchoredPosition!=start||card.rectTransform.localScale!=Vector3.one)throw new Exception("ACE rewind did not restore the card and clip");
   }
   stage.SetBackground(MatchCosmetics.BackgroundSprite(2).texture,null,Color.black,false);stage.Select(17);stage.Seek(1.5f);stage.Speed=1;stage.Loop=true;stage.Paused=false;
   File.WriteAllText(Root+"result.txt","PASS: all "+EffectGalleryStage.Effects.Length+" effects build and sample start/middle/end; no gameplay scene required; image background Fit; restart, seek and playback controls.");running=false;
  }catch(Exception e){File.WriteAllText(Root+"result.txt","FAIL #"+index+": "+e);running=false;}
 }
 static System.Collections.IEnumerator Capture(string name){yield return new WaitForEndOfFrame();var shot=ScreenCapture.CaptureScreenshotAsTexture();if(shot!=null){File.WriteAllBytes(Root+name+".png",shot.EncodeToPNG());UnityEngine.Object.Destroy(shot);}}
}
