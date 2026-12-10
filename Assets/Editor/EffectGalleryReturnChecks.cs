using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
[InitializeOnLoad]
internal static class EffectGalleryReturnChecks
{
 const string Root="C:/Users/misak/Documents/Codex/2026-10-23/new-chat/work/effect-gallery/";
 static EffectGalleryReturnChecks(){EditorApplication.update+=Tick;}
 static void Tick()
 {
  if(EditorApplication.isCompiling||EditorApplication.isUpdating)return;
  int phase=SessionState.GetInt("GalleryReturnCheck",0);
  if(phase==0&&File.Exists(Root+"return-request"))
  {
   if(EditorApplication.isPlaying)return;
   File.Delete(Root+"return-request");SessionState.SetString("GalleryReturnOriginal",SceneManager.GetActiveScene().path);
   // Simulate the stale preview override that caused normal Play to reopen the gallery.
   EditorSceneManager.playModeStartScene=AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/EffectGallery.unity");
   SessionState.SetInt("GalleryReturnCheck",1);EffectGallerySession.Begin();return;
  }
  if(phase==1&&EditorApplication.isPlaying&&SceneManager.GetActiveScene().path.Contains("EffectGallery"))
  {SessionState.SetInt("GalleryReturnCheck",2);EffectGallerySession.ReturnToGame();return;}
  if(phase==2&&!EditorApplication.isPlayingOrWillChangePlaymode)
  {
   bool pass=SceneManager.GetActiveScene().path==SessionState.GetString("GalleryReturnOriginal","")&&EditorSceneManager.playModeStartScene==null;
   File.WriteAllText(Root+"return-result.txt",pass?"PASS: stale gallery start override cleared; preview entered and exited; original scene restored; normal Play uses game scene.":"FAIL: gallery return did not restore original scene/start settings");
   SessionState.SetInt("GalleryReturnCheck",0);
   foreach(var w in UnityEngine.Resources.FindObjectsOfTypeAll<EffectGalleryWindow>())w.Close();
  }
 }
}
