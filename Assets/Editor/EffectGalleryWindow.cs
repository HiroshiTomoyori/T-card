using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Video;

public sealed class EffectGalleryWindow:EditorWindow
{
 const string ScenePath="Assets/Scenes/EffectGallery.unity";
 [SerializeField] int selected=3,preset;
 [SerializeField] string search="";
 [SerializeField] Texture texture;
 [SerializeField] VideoClip clip;
 [SerializeField] Color solid=new Color(.035f,.03f,.04f);
 [SerializeField] bool fill=true,loop=true;
 Vector2 scroll;[SerializeField] SceneAsset previousStart;[SerializeField] bool ownsStart;bool pendingStart;EffectGalleryStage stage;
 [MenuItem("Tools/T-card/Effect Gallery")]
 public static void Open(){foreach(var existing in Resources.FindObjectsOfTypeAll<EffectGalleryWindow>())existing.Close();var w=CreateInstance<EffectGalleryWindow>();w.titleContent=new GUIContent("Effect Gallery");w.minSize=new Vector2(360,550);w.position=new Rect(60,120,420,790);w.ShowUtility();w.Focus();}
 void OnEnable(){EditorApplication.playModeStateChanged+=PlayState;}
 void OnDisable(){EditorApplication.playModeStateChanged-=PlayState;}
 void PlayState(PlayModeStateChange state){if(state==PlayModeStateChange.EnteredEditMode){stage=null;if(pendingStart){pendingStart=false;EditorApplication.delayCall+=StartGallery;}}if(state==PlayModeStateChange.EnteredPlayMode)EditorApplication.delayCall+=Connect;}
 void Connect(){stage=Object.FindFirstObjectByType<EffectGalleryStage>();if(stage!=null){stage.Select(selected);stage.Loop=loop;ApplyBackground();}Repaint();}
 void Update(){if(EditorApplication.isPlaying&&stage==null)Connect();if(stage!=null)Repaint();}
 void StartGallery()
 {
  if(EditorApplication.isPlaying){Connect();if(stage==null){pendingStart=true;EditorApplication.isPlaying=false;}return;}
  EnsureScene();EffectGallerySession.Begin();
 }
 internal static void EnsureScene()
 {
  if(File.Exists(ScenePath))return;
  var original=SceneManager.GetActiveScene();var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
  var host=new GameObject("Effect Gallery Stage");SceneManager.MoveGameObjectToScene(host,scene);host.AddComponent<EffectGalleryStage>();
  EditorSceneManager.SaveScene(scene,ScenePath);EditorSceneManager.CloseScene(scene,true);SceneManager.SetActiveScene(original);AssetDatabase.Refresh();
 }
 void ApplyBackground()
 {
  if(stage==null)return;
  Texture chosen=texture;
  if(preset>=1&&preset<=4)chosen=MatchCosmetics.BackgroundSprite(preset-1)?.texture;
  if(preset==5)chosen=Resources.Load<Texture2D>("TCardMenu/VictorianLibraryBackground");
  if(preset==8)chosen=MatchCosmetics.BackgroundSprite(4)?.texture;
  stage.SetBackground(preset==0?null:chosen,preset==8?MatchCosmetics.BackgroundVideo(4):preset==7?clip:null,solid,fill);
 }
 void OnGUI()
 {
  GUILayout.Label("Effect Gallery",EditorStyles.boldLabel);GUILayout.Label("独立した演出を、選んだ背景で再生します。",EditorStyles.wordWrappedLabel);
  if(GUILayout.Button("Return to Game / 元のゲームへ戻る",GUILayout.Height(30))){EffectGallerySession.ReturnToGame();Close();GUIUtility.ExitGUI();}
  if(stage==null){EditorGUILayout.HelpBox("専用シーンをGameビューで再生します。元の編集シーンは保持され、再生停止で戻ります。",MessageType.Info);if(GUILayout.Button("Open Preview / プレビュー開始",GUILayout.Height(34)))StartGallery();}
  else{
   EditorGUILayout.BeginHorizontal();if(GUILayout.Button(stage.Paused?"Play":"Pause"))stage.Paused=!stage.Paused;if(GUILayout.Button("Replay"))stage.Select(selected);if(GUILayout.Button("Stop / 編集へ戻る"))EffectGallerySession.ReturnToGame();EditorGUILayout.EndHorizontal();
   loop=EditorGUILayout.Toggle("Loop",loop);stage.Loop=loop;stage.Speed=EditorGUILayout.Slider("Speed",stage.Speed,.1f,2);
   float seek=EditorGUILayout.Slider("Time",Mathf.Min(stage.Clock,stage.Duration),0,stage.Duration);if(Mathf.Abs(seek-Mathf.Min(stage.Clock,stage.Duration))>.015f){stage.Paused=true;stage.Seek(seek);}
   if(stage.Error!=null)EditorGUILayout.HelpBox(stage.Error,MessageType.Error);
  }
  GUILayout.Space(8);GUILayout.Label("Background",EditorStyles.boldLabel);EditorGUI.BeginChangeCheck();
  preset=EditorGUILayout.Popup("Preset",preset,new[]{"Solid Color","Crimson City","Mist Labyrinth","Field Original","Pastel Beach","Main Menu Library","Custom Image","Custom Video","Pastel Rain"});
  if(preset==0)solid=EditorGUILayout.ColorField("Color",solid);
  if(preset==6)texture=(Texture)EditorGUILayout.ObjectField("Image",texture,typeof(Texture),false);
  if(preset==7)clip=(VideoClip)EditorGUILayout.ObjectField("Video",clip,typeof(VideoClip),false);
  fill=EditorGUILayout.Toggle("Fill screen / 余白なし",fill);if(EditorGUI.EndChangeCheck())ApplyBackground();
  EditorGUILayout.HelpBox("画像・動画はProject内の素材を指定できます。Fit時の余白は黒です。マッチの背景設定は変更しません。",MessageType.None);
  GUILayout.Space(8);search=EditorGUILayout.TextField("Search",search);scroll=EditorGUILayout.BeginScrollView(scroll);
  for(int i=0;i<EffectGalleryStage.Effects.Length;i++){string label=EffectGalleryStage.Effects[i];if(!string.IsNullOrEmpty(search)&&label.IndexOf(search,System.StringComparison.OrdinalIgnoreCase)<0)continue;var old=GUI.backgroundColor;if(selected==i)GUI.backgroundColor=new Color(.75f,.88f,1);if(GUILayout.Button(label,GUILayout.Height(27))){selected=i;if(stage!=null)stage.Select(i);}GUI.backgroundColor=old;}
  EditorGUILayout.EndScrollView();GUILayout.Label("表示は既存の設定・素材・描画クラスを使用。勝敗や手札は進行しません。",EditorStyles.wordWrappedMiniLabel);
 }
}
