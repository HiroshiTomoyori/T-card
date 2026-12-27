using System;
using System.Collections;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object=UnityEngine.Object;

[InitializeOnLoad] public static class VisualRefinementChecks
{
 const string Root="C:/Users/misak/Documents/Codex/2026-10-23/new-chat/work/visual-refinements/";
 static bool pending{get=>SessionState.GetBool("VisualRefinements.Pending",false);set=>SessionState.SetBool("VisualRefinements.Pending",value);}
 static VisualRefinementChecks(){EditorApplication.update+=Tick;}
 static void Tick(){if(EditorApplication.isCompiling||EditorApplication.isUpdating)return;if(File.Exists(Root+"request")){File.Delete(Root+"request");pending=true;EditorApplication.isPaused=false;foreach(var w in Resources.FindObjectsOfTypeAll<EffectGalleryWindow>())w.Close();if(!EditorApplication.isPlaying){SessionState.SetBool("VisualRefinements.OwnPlay",true);EditorApplication.isPlaying=true;return;}}if(!pending||!EditorApplication.isPlaying)return;pending=false;new GameObject("Visual refinement verification").AddComponent<VisualRefinementRunner>().StartCoroutine(Drive());}
 static void Require(bool ok,string message){if(!ok)throw new Exception(message);}
 static void Capture(string name){var t=ScreenCapture.CaptureScreenshotAsTexture();File.WriteAllBytes(Root+name+".png",t.EncodeToPNG());Object.Destroy(t);}
 static IEnumerator Drive(){File.WriteAllText(Root+"result.txt","RUNNING");var r=Run();string error=null;while(true){bool more=false;try{more=r.MoveNext();}catch(Exception ex){error=ex.ToString();}if(!more||error!=null)break;yield return r.Current;}(r as IDisposable)?.Dispose();File.WriteAllText(Root+"result.txt",error==null?"PASS: mode layout, shader rendering, preparation badge, both Joker landings and Raise-to-Swift sequencing.":"FAIL: "+error);if(SessionState.GetBool("VisualRefinements.OwnPlay",false)){SessionState.EraseBool("VisualRefinements.OwnPlay");EditorApplication.isPlaying=false;}}
 static CardController Add(HandDealer dealer,Transform area,string asset){var obj=Object.Instantiate(dealer.cardPrefab,area);var c=obj.GetComponent<CardController>();((RectTransform)obj.transform).sizeDelta=new Vector2(100,153.5766f);c.SetData(AssetDatabase.LoadAssetAtPath<CardData>("Assets/CardData/"+asset+".asset"));c.SetAttackable(false);return c;}
 static IEnumerator Run(){
  foreach(string path in new[]{"TCardResource/LiquidResource","TCardDiscard/DiscardZone","TCardField/PreparationIcon"}){var shader=Resources.Load<Shader>(path);Require(shader!=null&&!ShaderUtil.ShaderHasError(shader),"Shader failed: "+path);}
  var nav=Object.FindFirstObjectByType<MenuScreenNavigation>();float limit=Time.realtimeSinceStartup+10;while(nav==null&&Time.realtimeSinceStartup<limit){yield return null;nav=Object.FindFirstObjectByType<MenuScreenNavigation>();}Require(nav!=null,"Menu missing");while(Object.FindFirstObjectByType<CpuModeSelectView>(FindObjectsInactive.Include)==null&&Time.realtimeSinceStartup<limit)yield return null;yield return new WaitForSecondsRealtime(.2f);nav.GoTo(MenuScreenNavigation.Page.ModeSelect);while(nav.IsTransitioning)yield return null;yield return new WaitForEndOfFrame();Capture("mode-select");
  var select=Object.FindFirstObjectByType<CpuModeSelectView>();Require(select!=null,"Mode selector missing");foreach(var tile in select.GetComponentsInChildren<OpponentTileMotion>())Require(((RectTransform)tile.transform).rect.height<200,"Mode tile remains too tall");
  nav.StartMatch(CpuDifficulty.King,true);HandDealer dealer=null;limit=Time.realtimeSinceStartup+45;while(Time.realtimeSinceStartup<limit){dealer=Object.FindFirstObjectByType<HandDealer>();if(dealer!=null&&dealer.IsOpeningDecisionReady)break;yield return null;}Require(dealer!=null&&dealer.IsOpeningDecisionReady,"Opening failed");var tm=dealer.turnManager;dealer.turnManager=null;typeof(HandDealer).GetMethod("CompleteOpeningSelection",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(dealer,null);dealer.turnManager=tm;tm.enabled=false;
  yield return (IEnumerator)typeof(PetalDestructionPresentation).GetMethod("LoadPages",BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,null);yield return SwiftPlayPresentation.LoadPages();
  var preparing=Add(dealer,tm.playerBattleArea,"Spade_Q");preparing.SetSummonSickness(true);tm.playerBattleArea.GetComponent<BattleAreaLayout>().PlaceImmediately(preparing);yield return new WaitForSecondsRealtime(.7f);Require(preparing.GetComponent<CardReadinessVisual>().IconVisible,"Preparation badge missing");yield return new WaitForEndOfFrame();Capture("preparation-field");
  foreach(bool enemy in new[]{false,true}){
   var area=enemy?tm.enemyBattleArea:tm.playerBattleArea;var other=enemy?tm.playerBattleArea:tm.enemyBattleArea;
   Add(dealer,other,"Heart_7");var joker=Add(dealer,area,"Joker_1");tm.JokerClearBattleArea(joker);yield return null;
   var arrival=joker.GetComponent<JokerArrivalPresentation>();Require(arrival!=null,"Joker arrival not created");limit=Time.realtimeSinceStartup+4;while(arrival.WaitingForDestruction&&Time.realtimeSinceStartup<limit)yield return null;Require(arrival.IsMoving,"Joker skipped its landing movement");
   Vector3 start=joker.transform.position;yield return new WaitForSecondsRealtime(.12f);Require(Vector3.Distance(start,joker.transform.position)>1,"Joker did not travel toward field");yield return new WaitForEndOfFrame();Capture(enemy?"joker-enemy-landing":"joker-player-landing");
   while(joker.GetComponent<JokerArrivalPresentation>()!=null&&Time.realtimeSinceStartup<limit)yield return null;Require(joker.GetComponent<JokerArrivalPresentation>()==null,"Joker arrival did not finish");yield return new WaitForSecondsRealtime(1.1f);
  }
  var king=Add(dealer,tm.playerBattleArea,"Spade_K");king.gameObject.AddComponent<StackedCard>().baseCard=new GameObject("Test raise base");king.GetComponent<StackedCard>().baseCard.transform.SetParent(king.transform,false);var field=tm.playerBattleArea.GetComponent<BattleAreaLayout>();field.PlaceImmediately(king);yield return null;
  RoyalRaiseVisual.Land(tm.playerBattleArea,king.transform.position,new Vector2(100,150));SwiftPlayPresentation.Begin(king);yield return new WaitForSecondsRealtime(.24f);
  Require(SwiftPlayPresentation.IsPending(king)&&!Array.Exists(king.GetComponentsInChildren<RawImage>(),i=>i.name.Contains("Swift mint apparition")),"Swift overlaps the landing ripple");yield return new WaitForEndOfFrame();Capture("raise-landing-ripple");yield return new WaitForSecondsRealtime(.36f);Require(Array.Exists(king.GetComponentsInChildren<RawImage>(),i=>i.name.Contains("Swift mint apparition")),"Swift did not follow landing ripple");yield return new WaitForSecondsRealtime(1.2f);
  var host=new GameObject("Visual refinements gallery");var gallery=host.AddComponent<EffectGalleryStage>();gallery.Paused=true;foreach(var a in host.GetComponentsInChildren<AudioListener>())Object.Destroy(a);foreach(var c in host.GetComponentsInChildren<Canvas>())c.sortingOrder=32760;gallery.Select(24);gallery.Paused=true;var resource=host.GetComponentInChildren<LiquidResourceView>();if(resource!=null){ResourceColorPalette.Apply(resource.Settings,Resources.Load<LiquidResourceSettings>("TCardResource/LiquidResourceSettings"),0,false);resource.SetAmount(10,10);for(int i=0;i<30;i++)resource.Advance(.1f);}yield return new WaitForEndOfFrame();Capture("lemon-custard");
  gallery.Select(24);gallery.Paused=true;
  var panelGo=new GameObject("Discard mark inspection",typeof(RectTransform),typeof(Image));panelGo.transform.SetParent(host.GetComponentInChildren<Canvas>().transform,false);var panel=(RectTransform)panelGo.transform;panel.sizeDelta=new Vector2(230,352);DiscardZoneView.Ensure(panel,panel).Show(null,panel.sizeDelta);yield return new WaitForEndOfFrame();Capture("discard-mark");
  gallery.Select(42);gallery.Paused=true;gallery.Seek(RoyalRaiseVisual.LandingTime+.16f);yield return new WaitForEndOfFrame();Capture("raise-gallery");Object.Destroy(host);
 }
}
public sealed class VisualRefinementRunner:MonoBehaviour{}
