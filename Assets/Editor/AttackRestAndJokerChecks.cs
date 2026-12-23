using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object=UnityEngine.Object;

[InitializeOnLoad] public static class AttackRestAndJokerChecks
{
 const string Root="C:/Users/misak/Documents/Codex/2026-10-23/new-chat/work/";
 const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
 static bool pending{get=>SessionState.GetBool("TCard.RestJokerQA",false);set=>SessionState.SetBool("TCard.RestJokerQA",value);}
 static AttackRestAndJokerChecks(){EditorApplication.update+=Tick;}
 static void Tick(){
  if(EditorApplication.isCompiling||EditorApplication.isUpdating)return;
  if(File.Exists(Root+"rest-joker-request")){File.Delete(Root+"rest-joker-request");pending=true;EditorApplication.isPaused=false;if(!EditorApplication.isPlaying){SessionState.SetBool("TCard.RestJokerOwnsPlay",true);EditorApplication.isPlaying=true;return;}}
  if(!pending||!EditorApplication.isPlaying||Time.frameCount<3)return;
  pending=false;new GameObject("Rest and Joker verification runner").AddComponent<RestJokerRunner>().StartCoroutine(Run());
 }
 static void Check(bool value,string message){if(!value)throw new Exception(message);}
 static RectTransform Rect(Transform parent,string name,Vector2 size,Vector2 position){var go=new GameObject(name,typeof(RectTransform));go.transform.SetParent(parent,false);var r=(RectTransform)go.transform;r.sizeDelta=size;r.anchoredPosition=position;return r;}
 static CardController Card(Transform parent,string asset){
  var go=Rect(parent,asset,new Vector2(110,170),Vector2.zero).gameObject;var image=go.AddComponent<Image>();
  var card=go.AddComponent<CardController>();card.enabled=false;card.data=AssetDatabase.LoadAssetAtPath<CardData>("Assets/CardData/"+asset+".asset");card.artworkImage=image;image.sprite=card.data.artwork;image.color=Color.white;return card;
 }
 static void Bright(CardController card,string message){Check(card.artworkImage.color.r>.99f&&card.artworkImage.color.g>.99f,message);}
 static void Call(TurnManager tm,string method)=>typeof(TurnManager).GetMethod(method,Private).Invoke(tm,null);
 static IEnumerator Run(){
  File.WriteAllText(Root+"rest-joker-result.txt","RUNNING");string error=null;
  var root=new GameObject("Rest/Joker test canvas",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler));
  var canvas=root.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;
  root.GetComponent<CanvasScaler>().uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;root.GetComponent<CanvasScaler>().referenceResolution=new Vector2(720,1280);
  var ownerGo=new GameObject("Isolated turn owner");ownerGo.SetActive(false);ownerGo.transform.SetParent(root.transform,false);var tm=ownerGo.AddComponent<TurnManager>();tm.enabled=false;
  tm.playerBattleArea=Rect(root.transform,"Player field",new Vector2(600,220),Vector2.down*150);
  tm.enemyBattleArea=Rect(root.transform,"Enemy field",new Vector2(600,220),Vector2.up*150);
  ownerGo.SetActive(true);tm.handDealer=null;
  var king=Card(tm.playerBattleArea,"Spade_K");var defender=Card(tm.enemyBattleArea,"Heart_7");
  var basis=Card(king.transform,"Spade_7");king.gameObject.AddComponent<StackedCard>().baseCard=basis.gameObject;
  try{
   king.Tap();basis.Tap();defender.Tap();king.TickRestVisual(1);basis.TickRestVisual(1);defender.TickRestVisual(1);Check(basis.artworkImage.color.r<.99f,"Raised base did not start rested");
   var outer=king.HoldAttackPresentation();var inner=king.HoldAttackPresentation();
   king.SetAttackPresentationActive(true);king.SetAttackPresentationActive(false);inner.Dispose();
   Bright(king,"Overlapping presentation released King suppression");Bright(basis,"Raised base remained dim during attack");
   outer.Dispose();king.TickRestVisual(1);basis.TickRestVisual(1);Check(king.artworkImage.color.r<.99f&&basis.artworkImage.color.r<.99f,"Rest tint was not restored");
  }catch(Exception ex){error=ex.ToString();}
  var motion=ownerGo.AddComponent<AttackMotionPresentation>();
  foreach(bool enemy in new[]{false,true}){
   if(error!=null)break;
   king.transform.SetParent(enemy?tm.enemyBattleArea:tm.playerBattleArea,false);defender.transform.SetParent(enemy?tm.playerBattleArea:tm.enemyBattleArea,false);
   var sequence=motion.Play(tm,king,new List<CardController>{defender},new List<CardController>{defender},null,enemy,true,null);
   try{
    Check(sequence.MoveNext(),"Attack did not start");
    Bright(king,"Attacker rest tint during execution");Bright(basis,"Raised base rest tint during execution");Bright(defender,"Defender rest tint during execution");
    BrightProxy(motion.MovingCard,"Attack proxy is dim");BrightProxy(motion.DefendingCard,"Defense proxy is dim");
    king.SetAttackPresentationActive(false);Bright(king,"Defense sync overrode attack hold");
   }catch(Exception ex){error=ex.ToString();}
   if(error==null){yield return null;try{king.RefreshStateVisuals();basis.RefreshStateVisuals();defender.RefreshStateVisuals();Bright(king,"Late refresh dimmed attacker");Bright(basis,"Late refresh dimmed raised base");Bright(defender,"Late refresh dimmed defender");}catch(Exception ex){error=ex.ToString();}}
   (sequence as IDisposable)?.Dispose();king.TickRestVisual(1);basis.TickRestVisual(1);defender.TickRestVisual(1);
   if(error==null)try{Check(!king.AttackPresentationActive&&!defender.AttackPresentationActive&&!AttackMotionPresentation.IsPlaying,"Aborted attack leaked suppression");Check(king.artworkImage.color.r<.99f&&basis.artworkImage.color.r<.99f&&defender.artworkImage.color.r<.99f,"Rest tint did not return after attack");}catch(Exception ex){error=ex.ToString();}
  }
  if(error==null)try{VerifyJoker(tm,Card(tm.playerBattleArea,"Joker_1"));}catch(Exception ex){error=ex.ToString();}
  File.WriteAllText(Root+"rest-joker-result.txt",error==null?"PASS: player/enemy attack actors and proxies remain bright; raised bases included; nested holds survive defense-sync changes; rest tint restored on disposal; Joker choice hidden during either confirmation, restored on Back, both commits and outside cancellation correct.":"FAIL: "+error);
  Object.Destroy(root);Object.Destroy(ownerGo);yield return null;
  if(SessionState.GetBool("TCard.RestJokerOwnsPlay",false)){SessionState.SetBool("TCard.RestJokerOwnsPlay",false);EditorApplication.isPlaying=false;}
 }
 static void BrightProxy(RectTransform rect,string message){Check(rect!=null&&rect.GetComponent<Image>().color.r>.99f,message);}
 static void VerifyJoker(TurnManager tm,CardController joker){
  int committed=0,cancelled=0;bool lastClear=false;
  Action open=()=>{typeof(TurnManager).GetField("pendingJokerHandCommit",Private).SetValue(tm,(Action<bool>)(clear=>{committed++;lastClear=clear;}));typeof(TurnManager).GetField("pendingJokerHandCancel",Private).SetValue(tm,(Action)(()=>cancelled++));tm.ShowJokerEffectSelectPanel(joker);};
  foreach(bool clear in new[]{false,true}){
   open();Check(tm.jokerEffectPanel.activeSelf,"Choice did not open");
   var choice=typeof(TurnManager).GetField("modernJokerWindow",Private).GetValue(tm);
   var choiceRect=(RectTransform)choice.GetType().GetProperty("Rect",Private|BindingFlags.Public).GetValue(choice);
   float oldChoiceWidth=Mathf.Min(ConfirmationTheme.Load().WindowSize.x*1.2f*Screen.width/720f,Screen.safeArea.width*.94f);
   Check(choiceRect.rect.width*choiceRect.GetComponentInParent<Canvas>().rootCanvas.scaleFactor>oldChoiceWidth+1,"Joker choice was not enlarged");
   (clear?tm.jokerClearButton:tm.jokerExtraTurnButton).onClick.Invoke();
   Check(tm.IsPlayerDecisionOpen&&!tm.jokerEffectPanel.activeSelf,"Choices remain visible behind confirmation");
   var overlay=(RectTransform)typeof(TurnManager).GetField("playerDecisionOverlay",Private).GetValue(tm);
   var body=(RectTransform)typeof(TurnManager).GetField("playerDecisionBody",Private).GetValue(tm);
   float oldConfirmWidth=ConfirmationTheme.Load().WindowSize.x*Screen.width/720f;
   Check(body.rect.width*body.GetComponentInParent<Canvas>().rootCanvas.scaleFactor>oldConfirmWidth+1,"Joker confirmation was not enlarged");
   var pointer=new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current);
   UnityEngine.EventSystems.ExecuteEvents.ExecuteHierarchy(body.gameObject,pointer,UnityEngine.EventSystems.ExecuteEvents.pointerClickHandler);
   Check(tm.IsPlayerDecisionOpen,"Tapping the window body cancelled");
   UnityEngine.EventSystems.ExecuteEvents.ExecuteHierarchy(overlay.gameObject,pointer,UnityEngine.EventSystems.ExecuteEvents.pointerClickHandler);
   Check(!tm.IsPlayerDecisionOpen&&tm.jokerEffectPanel.activeSelf,"Outside tap did not restore choices");
   Check(committed==(clear?1:0)&&cancelled==0,"Back committed/cancelled the hand play");
   (clear?tm.jokerClearButton:tm.jokerExtraTurnButton).onClick.Invoke();Call(tm,"AcceptPlayerDecision");
   Check(committed==(clear?2:1)&&lastClear==clear&&!tm.jokerEffectPanel.activeSelf,"Confirmed Joker choice did not commit cleanly");
  }
  open();tm.jokerExtraTurnButton.onClick.Invoke();Call(tm,"RejectPlayerDecision");tm.jokerEffectPanel.GetComponent<Button>().onClick.Invoke();
  Check(cancelled==1&&!tm.jokerEffectPanel.activeSelf&&joker.GetComponent<CanvasGroup>().alpha==1,"Outside cancellation after Back failed");
 }
}
public sealed class RestJokerRunner:MonoBehaviour{}
