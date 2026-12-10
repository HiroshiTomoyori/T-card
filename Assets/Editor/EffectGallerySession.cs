using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

// SessionState survives script reloads and closing/reopening the utility window.
[InitializeOnLoad]
internal static class EffectGallerySession
{
 const string Gallery="Assets/Scenes/EffectGallery.unity",Key="TCard.EffectGallery.";
 static EffectGallerySession(){EditorApplication.playModeStateChanged+=Changed;}
 internal static void Begin()
 {
  var scene=SceneManager.GetActiveScene();
  SessionState.SetString(Key+"scene",scene.path==Gallery?"Assets/Scenes/SampleScene.unity":scene.path);
  var start=EditorSceneManager.playModeStartScene;
  string previous=start!=null?AssetDatabase.GetAssetPath(start):"";
  SessionState.SetString(Key+"start",previous==Gallery?"":previous);
  SessionState.SetBool(Key+"active",true);
  EditorSceneManager.playModeStartScene=AssetDatabase.LoadAssetAtPath<SceneAsset>(Gallery);
  EditorApplication.isPlaying=true;
 }
 internal static void ReturnToGame()
 {
  SessionState.SetBool(Key+"return",true);
  EditorApplication.isPaused=false;
  RestoreStart();
  if(EditorApplication.isPlayingOrWillChangePlaymode)EditorApplication.isPlaying=false;
  else RestoreScene();
 }
 static void Changed(PlayModeStateChange state)
 {
  if(state!=PlayModeStateChange.EnteredEditMode)return;
  var start=EditorSceneManager.playModeStartScene;
  if(SessionState.GetBool(Key+"active",false)||SessionState.GetBool(Key+"return",false)||(start!=null&&AssetDatabase.GetAssetPath(start)==Gallery))
  {RestoreStart();EditorApplication.delayCall+=RestoreScene;}
 }
 static void RestoreStart()
 {
  string saved=SessionState.GetString(Key+"start","");
  EditorSceneManager.playModeStartScene=string.IsNullOrEmpty(saved)||saved==Gallery?null:AssetDatabase.LoadAssetAtPath<SceneAsset>(saved);
 }
 static void RestoreScene()
 {
  if(SceneManager.GetActiveScene().path==Gallery)
  {
   string path=SessionState.GetString(Key+"scene","Assets/Scenes/SampleScene.unity");
   if(string.IsNullOrEmpty(path)||path==Gallery)path="Assets/Scenes/SampleScene.unity";
   if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
   EditorSceneManager.OpenScene(path);
  }
  SessionState.SetBool(Key+"active",false);SessionState.SetBool(Key+"return",false);
 }
}
