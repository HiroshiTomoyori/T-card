using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

[InitializeOnLoad] public static class RestFadeTimingChecks
{
 const string Root="C:/Users/misak/Documents/Codex/2026-10-23/new-chat/work/";
 const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
 static bool pending{get=>SessionState.GetBool("TCard.RestFadeQA",false);set=>SessionState.SetBool("TCard.RestFadeQA",value);}
 static RestFadeTimingChecks(){EditorApplication.update+=Tick;}
 static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
 static CardController Card(Transform parent,string name){
  var go=new GameObject(name,typeof(RectTransform),typeof(Image));go.transform.SetParent(parent,false);
  var card=go.AddComponent<CardController>();card.enabled=false;card.artworkImage=go.GetComponent<Image>();card.artworkImage.color=Color.white;
  return card;
 }
 static void Tick(){
  if(EditorApplication.isCompiling||EditorApplication.isUpdating)return;
  if(File.Exists(Root+"rest-fade-request")){File.Delete(Root+"rest-fade-request");pending=true;EditorApplication.isPaused=false;if(!EditorApplication.isPlaying){SessionState.SetBool("TCard.RestFadeOwnsPlay",true);EditorApplication.isPlaying=true;return;}}
  if(!pending||!EditorApplication.isPlaying||Time.frameCount<3)return;pending=false;GameObject root=null;
  try{
   root=new GameObject("Rest fade timing verification",typeof(RectTransform),typeof(Canvas));
   var host=new GameObject("Isolated turn owner");host.SetActive(false);host.transform.SetParent(root.transform);var tm=host.AddComponent<TurnManager>();tm.enabled=false;
   tm.playerBattleArea=new GameObject("Player field",typeof(RectTransform)).transform;tm.playerBattleArea.SetParent(root.transform);
   tm.enemyBattleArea=new GameObject("Enemy field",typeof(RectTransform)).transform;tm.enemyBattleArea.SetParent(root.transform);host.SetActive(true);
   var dealerHost=new GameObject("Isolated wall owner");dealerHost.SetActive(false);dealerHost.transform.SetParent(root.transform);
   tm.handDealer=dealerHost.AddComponent<HandDealer>();tm.handDealer.enabled=false;
   tm.handDealer.wallArea=tm.playerBattleArea;tm.handDealer.enemyWallArea=tm.enemyBattleArea;
   var card=Card(tm.playerBattleArea,"Test card");var settings=CardReadinessSettings.Load();
   card.artworkImage.color=new Color(.8f,.9f,1,.73f);Color original=card.artworkImage.color;
   card.Tap();Check(card.isTapped&&card.artworkImage.color==original,"Rest state/initial fade incorrect");
   card.TickRestVisual(settings.restFadeDuration*.5f);float halfway=card.artworkImage.color.r;
   Check(halfway<original.r&&halfway>original.r*(1-settings.restDarkness),"Rest has no intermediate tint");
   card.RefreshStateVisuals();card.TickRestVisual(settings.restFadeDuration*.5f);
   Check(Mathf.Abs(card.artworkImage.color.r-original.r*(1-settings.restDarkness))<.001f,"Repeated refresh restarted rest fade");
   Check(card.UnrestedArtworkColor==original&&card.artworkImage.color.a==original.a,"Original artwork/alpha lost");
   float dim=card.artworkImage.color.r;card.Untap();Check(!card.isTapped&&card.artworkImage.color.r==dim,"Recovery snaps");
   card.TickRestVisual(settings.readyFadeDuration*.5f);Check(card.artworkImage.color.r>dim&&card.artworkImage.color.r<original.r,"Recovery has no intermediate tint");
   card.TickRestVisual(settings.readyFadeDuration*.5f);Check(card.artworkImage.color==original,"Recovery incomplete");
   card.Tap();card.TickRestVisual(settings.restFadeDuration*.4f);float before=card.artworkImage.color.r;card.Untap();Check(card.artworkImage.color.r==before,"Interrupted fade jumps");card.TickRestVisual(settings.readyFadeDuration);Check(card.artworkImage.color==original,"Interrupted recovery incomplete");
   card.artworkImage.color=Color.white;
   var basis=Card(card.transform,"Raised base");card.gameObject.AddComponent<StackedCard>().baseCard=basis.gameObject;
   foreach(bool enemy in new[]{false,true})foreach(bool extra in new[]{false,true}){
    card.transform.SetParent(enemy?tm.enemyBattleArea:tm.playerBattleArea,false);card.Tap();card.TickRestVisual(1);basis.TickRestVisual(1);
    Check(basis.artworkImage.color.r<.99f,"Raised base did not rest");
    var logo=(IEnumerator)typeof(TurnManager).GetMethod("ShowTurnLogo",Private).Invoke(tm,new object[]{null,null,enemy,extra});logo.MoveNext();
    Check(!card.isTapped,"Refresh was delayed until after logo/draw");(logo as IDisposable)?.Dispose();
    card.TickRestVisual(settings.readyFadeDuration);basis.TickRestVisual(settings.readyFadeDuration);
    Check(card.artworkImage.color.r>.99f&&basis.artworkImage.color.r>.99f,"Turn refresh left raised stack dark");
   }
   foreach(bool enemy in new[]{false,true}){
    var attack=(IEnumerator)typeof(TurnManager).GetMethod(enemy?"EnemyWallAttackMotion":"PlayerWallAttackMotion",Private).Invoke(tm,enemy?new object[]{card,new List<GameObject>()}:new object[]{card,new List<GameObject>(),null});
    Check(attack.MoveNext()&&card.AttackPresentationActive&&card.isTapped,"Wall attack failed to retain clean artwork");
    card.TickRestVisual(1);basis.TickRestVisual(1);Check(card.artworkImage.color.r>.99f&&basis.artworkImage.color.r>.99f,"Wall sequence darkens before destruction is done");
    (attack as IDisposable)?.Dispose();Check(!card.AttackPresentationActive,"Wall hold leaked");
    card.TickRestVisual(settings.restFadeDuration*.5f);Check(card.artworkImage.color.r<1&&card.artworkImage.color.r>1-settings.restDarkness,"Wall completion did not begin rest fade");card.TickRestVisual(1);
   }
   Check(Mathf.Abs(AttackMotionPresentation.BattleLateralFactor(700,100,.1f)-.1f)<.001f,"Distant target forces large X movement");
   Check(700*AttackMotionPresentation.BattleLateralFactor(700,100,.1f,56)<=56.01f,"X motion exceeds reduced slot cap");
   File.WriteAllText(Root+"rest-fade-result.txt","PASS: rest/recovery intermediate colors and final tint, no restart on refresh, reversible fade, alpha/original color preserved, player/enemy normal/Extra Turn refresh before logo, raised bases, wall-sequence suppression and post-sequence fade, reduced lateral movement.");
  }catch(Exception ex){File.WriteAllText(Root+"rest-fade-result.txt","FAIL: "+ex);Debug.LogException(ex);}
  finally{if(root!=null)UnityEngine.Object.DestroyImmediate(root);if(SessionState.GetBool("TCard.RestFadeOwnsPlay",false)){SessionState.SetBool("TCard.RestFadeOwnsPlay",false);EditorApplication.isPlaying=false;}}
 }
}
