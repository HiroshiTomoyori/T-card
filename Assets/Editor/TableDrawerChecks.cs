using System.Collections;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;

[InitializeOnLoad]
public static class TableDrawerChecks
{
 const string Root="C:/Users/misak/Documents/Codex/2026-10-23/new-chat/work/table-drawer/";
 static bool running;
 static TableDrawerChecks(){EditorApplication.update+=Tick;}
 static void Tick()
 {
  if(SessionState.GetBool("TableDrawer.ReturnCheck",false)&&EditorApplication.isPlaying&&!EditorApplication.isCompiling)
  {
   var nav=Object.FindFirstObjectByType<MenuScreenNavigation>();
   if(nav!=null&&nav.CurrentPage==MenuScreenNavigation.Page.ModeSelect){SessionState.SetBool("TableDrawer.ReturnCheck",false);File.WriteAllText(Root+"result.txt","PASS: drawer opened, independent BGM/SE mixer gains, cancel preserves match, confirm reloads into Mode Select. Input and motion snap decisions checked.");ScreenCapture.CaptureScreenshot(Root+"mode-select.png");}
  }
  if(!File.Exists(Root+"request")||running||EditorApplication.isCompiling||EditorApplication.isUpdating)return;
  if(!EditorApplication.isPlaying){EditorApplication.isPlaying=true;return;}
  var title=Object.FindFirstObjectByType<TitleManager>();var navigation=Object.FindFirstObjectByType<MenuScreenNavigation>();if(title==null||navigation==null||!title.difficultyScreen.activeInHierarchy)return;
  running=true;File.Delete(Root+"request");title.StartCoroutine(Run(navigation));
 }
 static IEnumerator Run(MenuScreenNavigation nav)
 {
  File.WriteAllText(Root+"result.txt","RUNNING: English drawer verification");
  yield return new WaitForSecondsRealtime(1);nav.GoTo(MenuScreenNavigation.Page.ModeSelect);yield return new WaitForSecondsRealtime(1);nav.StartTemporaryMatch();
  yield return new WaitForSecondsRealtime(3);
  var drawer=Object.FindFirstObjectByType<TableDrawer>();if(drawer==null)throw new System.Exception("No table drawer");
  var pull=drawer.GetComponentInChildren<DrawerPullGraphic>();if(pull==null)throw new System.Exception("Missing half-circle pull");
  var canvas=drawer.tablePanel.GetComponentInParent<Canvas>().rootCanvas;var camera=canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera;
  var corners=new Vector3[4];pull.rectTransform.GetWorldCorners(corners);float rightEdge=RectTransformUtility.WorldToScreenPoint(camera,corners[2]).x;
  float gap=Screen.width-rightEdge;if(gap<Screen.width*.015f||gap>Screen.width*.04f)throw new System.Exception("Incorrect pull inset: "+gap);
  ScreenCapture.CaptureScreenshot(Root+"closed.png");yield return new WaitForSecondsRealtime(.25f);
  drawer.Open();yield return new WaitForSecondsRealtime(1);if(Mathf.Abs(drawer.tablePanel.rect.height-470)>.1f)throw new System.Exception("Drawer height incorrect");File.WriteAllText(Root+"geometry.txt","panel="+drawer.tablePanel.rect+" scale="+drawer.tablePanel.localScale+" parent="+((RectTransform)drawer.tablePanel.parent).rect+" position="+drawer.tablePanel.anchoredPosition+" closed pull right edge="+rightEdge);ScreenCapture.CaptureScreenshot(Root+"table.png");yield return new WaitForSecondsRealtime(.25f);yield return null;
  Click(drawer,"Audio");yield return null;
  float bgm=GameAudioSettings.BGM,se=GameAudioSettings.SE;
  drawer.BgmSlider.value=.35f;drawer.SeSlider.value=.7f;yield return null;
  var mixer=Resources.Load<AudioMixer>("TCardAudio/GameAudioMixer");float music,effects;mixer.GetFloat("MusicVolume",out music);mixer.GetFloat("SfxVolume",out effects);
  if(Mathf.Abs(music-GameAudioSettings.Db(.35f))>.01f||Mathf.Abs(effects-GameAudioSettings.Db(.7f))>.01f)throw new System.Exception("Independent mixer gain failed");
  ScreenCapture.CaptureScreenshot(Root+"audio.png");yield return new WaitForSecondsRealtime(.25f);yield return null;
  GameAudioSettings.SetBGM(bgm);GameAudioSettings.SetSE(se);GameAudioSettings.Save();
  Click(drawer,"Back");drawer.RequestSurrender();yield return null;drawer.CancelSurrender();if(drawer.SurrenderConfirmation.activeSelf)throw new System.Exception("Cancel failed");
  if(!TableDrawer.ResolveOpen(100,-300,0,300)||TableDrawer.ResolveOpen(100,300,0,300))throw new System.Exception("Flick directions incorrect");
  drawer.RequestSurrender();bool restoredCopy=false;foreach(var text in drawer.SurrenderConfirmation.GetComponentsInChildren<Text>())if(text.text=="Surrender this match?")restoredCopy=true;if(!restoredCopy)throw new System.Exception("Missing surrender heading");if(drawer.SurrenderConfirmation.GetComponentsInChildren<Button>().Length!=2)throw new System.Exception("Surrender must contain only Back and Confirm");yield return null;ScreenCapture.CaptureScreenshot(Root+"surrender.png");yield return null;
  SessionState.SetBool("TableDrawer.ReturnCheck",true);drawer.ConfirmSurrender();
 }
 static void Click(TableDrawer d,string label){foreach(var t in d.tablePanel.GetComponentsInChildren<Text>())if(t.text==label){var b=t.GetComponentInParent<Button>();if(b!=null){b.onClick.Invoke();return;}}throw new System.Exception("Missing table action "+label);}
}

[InitializeOnLoad]
public static class TableUISettingsChecks
{
 const string Dir="C:/Users/misak/Documents/Codex/2026-10-23/new-chat/work/table-ui-settings/";
 static bool running;
 static TableUISettingsChecks(){EditorApplication.update+=Tick;}
 static void Tick(){
  if(running||EditorApplication.isCompiling||EditorApplication.isUpdating||!File.Exists(Dir+"request"))return;
  if(!EditorApplication.isPlaying){SessionState.SetBool("TableUI.StartedPlay",true);EditorApplication.isPaused=false;EditorApplication.isPlaying=true;return;}
  var title=Object.FindFirstObjectByType<TitleManager>();var nav=Object.FindFirstObjectByType<MenuScreenNavigation>();if(title==null||nav==null)return;
  File.Delete(Dir+"request");running=true;EditorApplication.isPaused=false;title.StartCoroutine(Run(nav));
 }
 static void Check(bool ok,string message){if(!ok)throw new System.Exception(message);}
 static CardController Add(HandDealer d,Transform parent,string name){var go=Object.Instantiate(d.proHandCardPrefab,parent);var c=go.GetComponent<CardController>();c.SetData(AssetDatabase.LoadAssetAtPath<CardData>("Assets/CardData/"+name+".asset"));return c;}
 static void Click(TableDrawer d,string text){foreach(var t in d.tablePanel.GetComponentsInChildren<Text>())if(t.text==text){var b=t.GetComponentInParent<Button>();if(b!=null){b.onClick.Invoke();return;}}throw new System.Exception("Missing button "+text);}
 static IEnumerator Run(MenuScreenNavigation nav){
  File.WriteAllText(Dir+"result.txt","RUNNING");bool hadKey=PlayerPrefs.HasKey(GameUISettings.HandCardIconsKey),old=GameUISettings.ShowHandCardIcons;CardController guard=null,act=null,field=null;
  try{
   yield return new WaitForSecondsRealtime(1f);nav.GoTo(MenuScreenNavigation.Page.ModeSelect);yield return new WaitForSecondsRealtime(.6f);nav.StartTemporaryMatch();
   float deadline=Time.realtimeSinceStartup+40;HandDealer d=null;
   while(Time.realtimeSinceStartup<deadline){d=Object.FindFirstObjectByType<HandDealer>();if(d!=null&&d.IsOpeningDecisionReady)break;yield return null;}
   Check(d!=null&&d.IsOpeningDecisionReady,"Opening hand not ready");
   var turn=d.turnManager;d.turnManager=null;typeof(HandDealer).GetMethod("CompleteOpeningSelection",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Invoke(d,null);d.turnManager=turn;
   GameUISettings.SetShowHandCardIcons(true);
   guard=Add(d,d.handArea,"Spade_8");act=Add(d,d.handArea,"Spade_9");field=Add(d,turn.playerBattleArea,"Spade_8");
   var drawer=Object.FindFirstObjectByType<TableDrawer>();Check(drawer!=null,"Missing table drawer");drawer.Open();yield return new WaitForSecondsRealtime(.8f);
   ScreenCapture.CaptureScreenshot(Dir+"table-home.png");yield return null;Click(drawer,"UI");yield return new WaitForSecondsRealtime(.2f);
   Check(drawer.UIPage.activeSelf&&drawer.HandCardIconsToggle.isOn,"UI page or initial toggle missing");
   Check(guard.GetComponent<CardGuardBadge>().IsVisible&&act.GetComponent<CardActBadge>().IsVisible,"Hand icons did not appear");
   drawer.HandCardIconsToggle.isOn=false;yield return null;yield return new WaitForEndOfFrame();
   Check(!guard.GetComponent<CardGuardBadge>().IsVisible&&!act.GetComponent<CardActBadge>().IsVisible,"Hand icons remain visible when disabled");
   Check(field.GetComponent<CardGuardBadge>().IsVisible,"Field guard icon incorrectly hidden");Check(PlayerPrefs.GetInt(GameUISettings.HandCardIconsKey,1)==0,"Setting not saved");
   ScreenCapture.CaptureScreenshot(Dir+"ui-off.png");yield return null;drawer.HandCardIconsToggle.isOn=true;yield return null;yield return new WaitForEndOfFrame();
   Check(guard.GetComponent<CardGuardBadge>().IsVisible&&act.GetComponent<CardActBadge>().IsVisible,"Hand icons did not return");
   Click(drawer,"Back");Check(!drawer.UIPage.activeSelf,"Back did not close UI page");Click(drawer,"UI");Check(drawer.HandCardIconsToggle.isOn,"Toggle state lost on reopening");
   typeof(GameUISettings).GetMethod("ResetCache",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic).Invoke(null,null);Check(GameUISettings.ShowHandCardIcons,"Saved setting did not reload");
   ScreenCapture.CaptureScreenshot(Dir+"ui-on.png");
   File.WriteAllText(Dir+"result.txt","PASS: table UI navigation and Back; actual hand Guard/Act icons hide and restore; field Guard remains visible; toggle persists and reloads. Original preference restored.");
  }finally{
   GameUISettings.SetShowHandCardIcons(old);if(!hadKey){PlayerPrefs.DeleteKey(GameUISettings.HandCardIconsKey);PlayerPrefs.Save();}
   if(guard!=null)Object.Destroy(guard.gameObject);if(act!=null)Object.Destroy(act.gameObject);if(field!=null)Object.Destroy(field.gameObject);
   running=false;if(SessionState.GetBool("TableUI.StartedPlay",false)){SessionState.EraseBool("TableUI.StartedPlay");EditorApplication.isPlaying=false;}
  }
 }
}



