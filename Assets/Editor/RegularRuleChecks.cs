using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object=UnityEngine.Object;
[InitializeOnLoad]
public static class RegularRuleChecks
{
 public const string Root="C:/Users/misak/Documents/Codex/2026-10-23/new-chat/work/regular-rules/";
 static bool running;
 static RegularRuleChecks(){EditorApplication.update+=Tick;EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredEditMode)running=false;};}
 static void Tick(){if(running||EditorApplication.isCompiling||EditorApplication.isUpdating||!File.Exists(Root+"request"))return;if(!EditorApplication.isPlaying){EditorApplication.isPaused=false;EditorApplication.isPlaying=true;return;}var nav=Object.FindFirstObjectByType<MenuScreenNavigation>();if(nav==null||nav.SwipeArea.width<1)return;running=true;EditorApplication.isPaused=false;File.Delete(Root+"request");new GameObject("Regular QA").AddComponent<RegularRuleHost>();}
 static void Check(bool b,string s){if(!b)throw new Exception(s);}
 static object Call(object o,string name,params object[] args)=>o.GetType().GetMethod(name,BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public).Invoke(o,args);
 static Transform Area(Transform parent,string name){var o=new GameObject(name,typeof(RectTransform));o.transform.SetParent(parent,false);return o.transform;}
 static CardController Card(Transform parent,CardData data){var go=new GameObject(data.cardName,typeof(RectTransform));go.transform.SetParent(parent,false);((RectTransform)go.transform).sizeDelta=new Vector2(160,245);var c=go.AddComponent<CardController>();c.data=data;var image=Area(go.transform,"Art").gameObject.AddComponent<Image>();image.sprite=data.artwork;image.rectTransform.sizeDelta=new Vector2(160,245);c.artworkImage=image;return c;}
 static IEnumerator Capture(string name){yield return new WaitForEndOfFrame();var shot=ScreenCapture.CaptureScreenshotAsTexture();File.WriteAllBytes(Root+name,shot.EncodeToPNG());Object.Destroy(shot);}
 public static IEnumerator Run()
 {
  yield return null;yield return null;
  var nav=Object.FindFirstObjectByType<MenuScreenNavigation>();nav.GoTo(MenuScreenNavigation.Page.ModeSelect);while(nav.IsTransitioning)yield return null;
  Check(GameObject.Find("ModeSelect menu screen/Casual")!=null&&GameObject.Find("ModeSelect menu screen/Regular")!=null,"Mode choices missing");yield return Capture("modes.png");
  var root=new GameObject("Regular QA canvas",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler));var canvas=root.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=900;
  var scaler=root.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(900,1950);
  var turn=root.AddComponent<TurnManager>();turn.enabled=false;turn.playerBattleArea=Area(root.transform,"Player");turn.enemyBattleArea=Area(root.transform,"Enemy");turn.playerGraveyard=Area(root.transform,"Player discard");turn.enemyGraveyard=Area(root.transform,"Enemy discard");
  var brain=root.AddComponent<TCardEnemyAIBrain>();brain.enabled=false;
  var a=ScriptableObject.CreateInstance<CardData>();a.name=a.cardName="J";a.effectTypes=new[]{EffectType.BreakableFace};a.artwork=Resources.Load<Sprite>("TCardCustomize/CrimsonBack");var b=Object.Instantiate(a);var ca=Card(turn.playerBattleArea,a);var cb=Card(turn.enemyBattleArea,b);
  bool old=GameSettings.IsAdvancedRule;bool skip=TitleManager.SkipActionConfirmations;typeof(TitleManager).GetProperty("SkipActionConfirmations").SetValue(null,true);
  try{
   int cases=0;for(int mode=0;mode<2;mode++)for(int i=0;i<4;i++)for(int j=0;j<4;j++){
    GameSettings.IsAdvancedRule=mode==1;a.suit=(Suit)i;b.suit=(Suit)j;int expected=mode==0?0:((i==0&&j==1)||(i==1&&j==2)||(i==2&&j==3)||(i==3&&j==0))?1:((j==0&&i==1)||(j==1&&i==2)||(j==2&&i==3)||(j==3&&i==0))?-1:0;
    Check((int)Call(turn,"CompareBattleCards",ca,cb)==expected,"Jack live mismatch "+i+"/"+j);Check((int)Call(brain,"BattleOutcome",a,b)==expected,"Jack CPU mismatch");cases++;
   }
   Object.Destroy(ca.gameObject);Object.Destroy(cb.gameObject);yield return null;
   var joker=Object.Instantiate(AssetDatabase.LoadAssetAtPath<CardData>("Assets/CardData/Joker_1.asset"));var source=Card(turn.playerBattleArea,joker);GameSettings.IsAdvancedRule=true;
   var manager=root.AddComponent<CardEffectManager>();var oldManager=CardEffectManager.I;manager.ActivateOnSummon(source);Check(turn.jokerEffectPanel.activeSelf&&turn.IsResolvingActCard,"Joker choice/input guard absent");Check(source.GetComponent<CanvasGroup>().alpha==0,"Unchosen Joker visible on field");yield return Capture("joker-choice.png");
   turn.OnSelectJokerExtraTurn();Check(!CardPlayPresentation.IsPlaying,"Removed Joker cue still plays");Check(!PresentationSequenceLock.IsLocked,"Joker cue leaked lock");Check(source.transform.parent==turn.playerGraveyard,"Extra-turn Joker not discarded");Check((bool)typeof(TurnManager).GetField("playerExtraTurnRequested",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(turn),"Extra turn not reserved");
   var source2=Card(turn.playerBattleArea,joker);var ally=Card(turn.playerBattleArea,a);var foe=Card(turn.enemyBattleArea,b);
   turn.ShowJokerEffectSelectPanel(source2);turn.jokerClearButton.onClick.Invoke();Check(ally.transform.parent==turn.playerGraveyard&&foe.transform.parent==turn.enemyGraveyard&&source2.transform.parent==turn.playerBattleArea,"Joker clear ownership mismatch");
   while(PresentationSequenceLock.IsLocked)yield return null;
   var enemyExtra=Card(turn.enemyBattleArea,joker);turn.ResolveJokerExtraTurn(enemyExtra,true);yield return new WaitForSecondsRealtime(.3f);Check(!CardPlayPresentation.IsPlaying,"Removed enemy Joker cue still plays");while(CardPlayPresentation.IsPlaying||PresentationSequenceLock.IsLocked)yield return null;yield return null;
   Check(enemyExtra.transform.parent==turn.enemyGraveyard,"Enemy Extra Turn Joker not discarded");Check((bool)typeof(TurnManager).GetField("enemyExtraTurnRequested",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(turn),"Enemy extra turn not reserved");
   var force=Card(turn.enemyBattleArea,a);force.SetSummonSickness(false);force.Untap();
   Check(!brain.ChooseJokerClear(new List<CardController>(),new List<CardController>{source2,force},2,5,source2),"CPU destroyed its own winning board instead of taking extra turn");
   var threat=Card(turn.playerBattleArea,b);var threat2=Card(turn.playerBattleArea,b);var threat3=Card(turn.playerBattleArea,b);
   Check(brain.ChooseJokerClear(new List<CardController>{threat,threat2,threat3},new List<CardController>{source2},5,1,source2),"CPU failed to clear a dangerous opposing board");
   var extra=ExtraTurnPresentation.Play(turn,false,null);var coroutine=root.AddComponent<RegularRuleRunner>();bool done=false;coroutine.StartCoroutine(Play(extra,()=>done=true));yield return new WaitForSecondsRealtime(.7f);Check(Object.FindFirstObjectByType<FaceOffPresentation>()!=null,"Extra Turn missing");yield return Capture("extra-turn.png");while(!done)yield return null;Check(!PresentationSequenceLock.IsLocked,"Extra turn leaked input lock");
   GameSettings.IsAdvancedRule=false;Check(brain.ChooseJokerClear(new List<CardController>(),new List<CardController>()),"Casual Joker choice changed");
   nav.StartMatch(true);Check(GameSettings.IsAdvancedRule&&TitleManager.isAdvancedRule,"Regular start did not enable both rule flags");
   File.WriteAllText(Root+"result.txt","PASS: 32 Jack suit/mode cases with live/CPU parity; Casual/Regular UI and Regular start flags; Joker play-to-choice route/hidden source/input guard; extra turn reservation/discard; clear both fields preserving caster; CPU chooses extra turn for its own strong board and clear against threats; extra-turn presentation/cleanup; Casual forced clear.");Object.Destroy(joker);
  }finally{GameSettings.IsAdvancedRule=old;typeof(TitleManager).GetProperty("SkipActionConfirmations").SetValue(null,skip);Object.Destroy(root);Object.Destroy(a);Object.Destroy(b);}
 }
 static IEnumerator Play(IEnumerator routine,Action end){yield return routine;end();}
}
public class RegularRuleRunner:MonoBehaviour{}
public class RegularRuleHost:MonoBehaviour{IEnumerator Start(){var e=RegularRuleChecks.Run();while(true){bool more;try{more=e.MoveNext();}catch(Exception ex){File.WriteAllText(RegularRuleChecks.Root+"result.txt","FAIL: "+ex);break;}if(!more)break;yield return e.Current;}(e as IDisposable)?.Dispose();Object.Destroy(gameObject);}}
