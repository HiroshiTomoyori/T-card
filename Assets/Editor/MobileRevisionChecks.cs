using System;
using System.Collections;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;
using Object=UnityEngine.Object;

[InitializeOnLoad]
public static class MobileRevisionChecks
{
 const string Root="C:/Users/misak/Documents/Codex/2026-10-23/new-chat/work/mobile-fixes/";
 static bool running;
 static MobileRevisionChecks(){EditorApplication.update+=Tick;EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredEditMode)running=false;};}
 static void Tick(){if(running||EditorApplication.isCompiling||EditorApplication.isUpdating||!File.Exists(Root+"request"))return;if(!EditorApplication.isPlaying){EditorApplication.isPaused=false;EditorApplication.isPlaying=true;return;}var nav=Object.FindFirstObjectByType<MenuScreenNavigation>();if(nav==null)return;running=true;EditorApplication.isPaused=false;File.Delete(Root+"request");new GameObject("Mobile revision QA").AddComponent<MobileRevisionHost>();}
 public static void Check(bool b,string reason){if(!b)throw new Exception(reason);File.AppendAllText(Root+"checks.txt","PASS: "+reason+"\n");}
 public static IEnumerator Run(){
  File.WriteAllText(Root+"result.txt","RUNNING");File.WriteAllText(Root+"checks.txt","");yield return new WaitForSecondsRealtime(1);
  var title=Object.FindFirstObjectByType<TitleManager>();Check(title.titleScreen==null||!title.titleScreen.activeInHierarchy,"Legacy opening disabled");
  Check(title.titleScreen.transform.parent.Find("Background")==null,"Unused legacy title backdrop removed");
  var video=Resources.Load<VideoClip>("TCardBackground/GothicCrimsonCityLoopHD60");Check(video!=null&&video.width>=842&&video.height>=1870&&video.frameRate>59,"High-definition 60fps background");
  var nav=Object.FindFirstObjectByType<MenuScreenNavigation>();nav.GoTo(MenuScreenNavigation.Page.ModeSelect);while(nav.IsTransitioning)yield return null;nav.StartTemporaryMatch();
  HandDealer dealer=null;float deadline=Time.realtimeSinceStartup+90;while(Time.realtimeSinceStartup<deadline){dealer=Object.FindFirstObjectByType<HandDealer>();if(dealer!=null&&dealer.IsOpeningDecisionReady)break;yield return null;}
  Check(dealer!=null&&dealer.IsOpeningDecisionReady,"Opening deal completed");
  Check(!dealer.enableClimaxBgm&&dealer.normalBGM==dealer.advancedBGM&&dealer.bgmSource.clip==dealer.normalBGM,"Confirmed music A, climax inactive");
  dealer.ConfirmHand();yield return new WaitForSecondsRealtime(3);
  var drawer=Object.FindFirstObjectByType<TableDrawer>();drawer.Open();yield return null;
  var fake=new GameObject("Prompt verification owner").AddComponent<TurnManager>();fake.enabled=false;
  var field=typeof(TableDrawer).GetField("promptOwner",BindingFlags.Instance|BindingFlags.NonPublic);var original=field.GetValue(drawer);field.SetValue(drawer,fake);
  typeof(TurnManager).GetField("pendingPlayerDecision",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(fake,(Action)(()=>{}));yield return null;yield return null;
  Check(drawer.IsOpen&&drawer.IsPromptSuspended&&drawer.tablePanel.GetComponent<CanvasGroup>().alpha==0,"Open drawer hidden while decision pending");
  typeof(TurnManager).GetField("pendingPlayerDecision",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(fake,null);yield return null;yield return null;
  Check(!drawer.IsPromptSuspended&&drawer.tablePanel.GetComponent<CanvasGroup>().alpha==1,"Drawer restored after decision");field.SetValue(drawer,original);Object.Destroy(fake.gameObject);drawer.Close();
  var cardGo=new GameObject("Rest-color QA",typeof(RectTransform),typeof(Image));var card=cardGo.AddComponent<CardController>();card.artworkImage=cardGo.GetComponent<Image>();card.artworkImage.color=Color.white;card.Tap();card.TickRestVisual(CardReadinessSettings.Load().restFadeDuration);Check(card.isTapped&&card.UnrestedArtworkColor==Color.white&&card.artworkImage.color.r<1,"Rest tint remains logical while clean artwork color is retained for battle");Object.Destroy(cardGo);
  File.WriteAllText(Root+"result.txt","PASS: opening, HD background, music, prompt suspension and rest visual.");
 }
}
public sealed class MobileRevisionHost:MonoBehaviour
{
 IEnumerator Start(){var run=MobileRevisionChecks.Run();while(true){object next;try{if(!run.MoveNext())break;next=run.Current;}catch(Exception e){File.WriteAllText("C:/Users/misak/Documents/Codex/2026-10-23/new-chat/work/mobile-fixes/result.txt","FAIL: "+e);Debug.LogException(e);yield break;}yield return next;}Destroy(gameObject);}
}
