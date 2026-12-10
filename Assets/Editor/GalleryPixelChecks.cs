using System;
using System.Collections;
using System.IO;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;
[InitializeOnLoad]public static class GalleryPixelChecks
{
 public const string Root="C:/Users/misak/Documents/Codex/2026-10-23/new-chat/work/gallery-pixels/";
 static GalleryPixelChecks(){EditorApplication.update+=Tick;}
 static void Tick(){if(EditorApplication.isCompiling||EditorApplication.isUpdating||!File.Exists(Root+"request"))return;var s=Object.FindFirstObjectByType<EffectGalleryStage>();if(s==null){if(!EditorApplication.isPlaying){EditorSceneManagerBridge();}return;}File.Delete(Root+"request");new GameObject("Gallery pixel verification").AddComponent<GalleryPixelHost>();}
 static void EditorSceneManagerBridge(){EffectGalleryWindow.EnsureScene();EffectGallerySession.Begin();}
 static void VerifyWallEdges(){
  for(int side=0;side<2;side++){
   var host=new GameObject("Wall edge QA",typeof(RectTransform));var layout=host.AddComponent<WallAreaLayout>();var cards=new System.Collections.Generic.List<GameObject>();
   for(int n=0;n<5;n++){var card=new GameObject("Original "+n,typeof(RectTransform));layout.AddWall(card,false);cards.Add(card);}
   cards[2].SetActive(false);cards.RemoveAt(2);
   for(int n=0;n<2;n++){var card=new GameObject("King "+n,typeof(RectTransform));if(!layout.AddWall(card,true,side==1))throw new Exception("King placement rejected");if(side==1)cards.Insert(0,card);else cards.Add(card);}
   var field=typeof(WallAreaLayout).GetField("slots",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);var slots=(CCP.Card[])field.GetValue(layout);
   layout.StopAllCoroutines();for(int n=0;n<cards.Count;n++){if(slots[n].gameObject!=cards[n])throw new Exception("King edge order wrong");slots[n].isBeingMovedManually=false;}layout.LayoutWalls();
   for(int n=1;n<cards.Count;n++)if(cards[n].transform.localPosition.x<=cards[n-1].transform.localPosition.x)throw new Exception("Wall position order wrong");Object.Destroy(host);
  }
  var s=TurnSignalSettings.Load();float normal=s.playerFrames.Length/s.frameRate/Mathf.Max(.05f,s.speed);if(Mathf.Abs(ExtraTurnPresentation.Duration-normal-.15f)>.001f)throw new Exception("Extra turn duration wrong");
  File.WriteAllText(Root+"layout-result.txt","PASS: player right / enemy left, holes, repeated queued King additions, physical X order. Extra Turn = Your Turn + 0.15s.");
 }
 public static IEnumerator Run(){VerifyWallEdges();var s=Object.FindFirstObjectByType<EffectGalleryStage>();s.SetBackground(null,null,Color.black,true);s.Paused=true;var ownerGo=new GameObject("Result integration QA");ownerGo.SetActive(false);var dealer=ownerGo.AddComponent<HandDealer>();dealer.handArea=s.GetComponentInChildren<Canvas>().transform;yield return ResultTitlePresentation.Play(dealer,true);yield return ResultTitlePresentation.Play(dealer,false);if(PresentationSequenceLock.IsLocked)throw new Exception("Result leaked lock");Object.Destroy(ownerGo);File.WriteAllText(Root+"result-integration.txt","PASS: victory / defeat created through HandDealer canvas, completed, input lock released.");File.WriteAllText(Root+"result.txt","");for(int i=0;i<EffectGalleryStage.Effects.Length;i++){s.Select(i);s.Seek(s.Duration*.4f);yield return new WaitForEndOfFrame();var shot=ScreenCapture.CaptureScreenshotAsTexture();var rt=RenderTexture.GetTemporary(160,350);Graphics.Blit(shot,rt);var old=RenderTexture.active;RenderTexture.active=rt;var thumb=new Texture2D(160,350,TextureFormat.RGB24,false);thumb.ReadPixels(new Rect(0,0,160,350),0,0);thumb.Apply();RenderTexture.active=old;RenderTexture.ReleaseTemporary(rt);int lit=0;foreach(var p in thumb.GetPixels32())if(p.r+p.g+p.b>45)lit++;File.WriteAllBytes(Root+i.ToString("D2")+".png",thumb.EncodeToPNG());File.AppendAllText(Root+"result.txt",i+" "+EffectGalleryStage.Effects[i]+" visible="+lit+" error="+s.Error+"\n");Object.Destroy(shot);Object.Destroy(thumb);}s.Select(10);for(int n=0;n<8;n++){s.Seek(n*.15f);yield return new WaitForEndOfFrame();var shot=ScreenCapture.CaptureScreenshotAsTexture();File.WriteAllBytes(Root+"wall-"+n+".png",shot.EncodeToPNG());Object.Destroy(shot);var g=Object.FindFirstObjectByType<WallDestructionGraphic>();File.AppendAllText(Root+"result.txt","wall t="+s.Clock+" duration="+s.Duration+" frame="+g.FrameIndex+" texture="+g.mainTexture.name+" rect="+g.rectTransform.rect+" color="+g.color+"\n");}s.Paused=false;EffectGalleryWindow.Open();var window=Resources.FindObjectsOfTypeAll<EffectGalleryWindow>()[0];var so=new SerializedObject(window);so.FindProperty("selected").intValue=10;so.ApplyModifiedPropertiesWithoutUndo();}
}
public class GalleryPixelHost:MonoBehaviour{IEnumerator Start(){yield return GalleryPixelChecks.Run();Destroy(gameObject);}}
