using System;
using System.Collections;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad] public static class OpeningTurnDrawChecks
{
 const string Root="C:/Users/misak/Documents/Codex/2026-10-23/new-chat/work/";
 static bool Pending{get=>SessionState.GetBool("TCard.OpeningDrawCheck",false);set=>SessionState.SetBool("TCard.OpeningDrawCheck",value);}
 static OpeningTurnDrawChecks(){EditorApplication.update+=Tick;}
 const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
 static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
 static void Tick(){
  if(EditorApplication.isCompiling||EditorApplication.isUpdating)return;
  if(File.Exists(Root+"opening-draw-request")){
   File.Delete(Root+"opening-draw-request");Pending=true;EditorApplication.isPaused=false;
   if(!EditorApplication.isPlaying){SessionState.SetBool("TCard.OpeningDrawOwnsPlay",true);EditorApplication.isPlaying=true;return;}
  }
  if(!Pending||!EditorApplication.isPlaying||Time.frameCount<3)return;
  Pending=false;GameObject root=null;
  try{
   root=new GameObject("Opening draw dispatch verification");root.SetActive(false);
   var tm=root.AddComponent<TurnManager>();tm.enabled=false;
   var dealer=root.AddComponent<HandDealer>();dealer.enabled=false;tm.handDealer=dealer;
   tm.playerBattleArea=new GameObject("Empty player field").transform;tm.playerBattleArea.SetParent(root.transform);
   tm.enemyBattleArea=new GameObject("Empty enemy field").transform;tm.enemyBattleArea.SetParent(root.transform);
   root.SetActive(true);tm.enemyAIBrain=null;
   var method=typeof(TurnManager).GetMethod("EnemyTurnRoutine",Private);
   foreach(bool opening in new[]{true,false})foreach(bool extra in new[]{false,true}){
    if(opening&&extra)continue;
    typeof(TurnManager).GetField("enemyExtraTurnRequested",Private).SetValue(tm,extra);
    var sequence=(IEnumerator)method.Invoke(tm,new object[]{opening});
    Check(sequence.MoveNext(),"Missing enemy turn signal");
    Check(sequence.MoveNext(),"Missing draw/resource transition");
    bool drew=sequence.Current is IEnumerator next&&next.GetType().Name.Contains("DrawEnemyTurnStartCard");
    Check(drew==!opening,"Incorrect enemy draw: opening="+opening+", extra="+extra);
    (sequence as IDisposable)?.Dispose();tm.StopAllCoroutines();
   }
   var player=typeof(TurnManager).GetMethod("StartPlayerTurnDrawRoutine",Private);
   foreach(bool first in new[]{false,true})foreach(int turn in new[]{1,2}){
    typeof(TurnManager).GetField("isPlayerFirst",Private).SetValue(tm,first);
    typeof(TurnManager).GetField("turnCount",Private).SetValue(tm,turn);
    var sequence=(IEnumerator)player.Invoke(tm,null);bool yielded=sequence.MoveNext();
    bool drew=yielded&&sequence.Current is IEnumerator next&&next.GetType().Name.Contains("DrawTurnStartCard");
    Check(drew==!(first&&turn==1),"Player opening draw regression");(sequence as IDisposable)?.Dispose();
   }
   File.WriteAllText(Root+"opening-draw-result.txt","PASS: enemy opening turn skips draw; enemy normal/Extra Turn draws; player opening/second/later turn dispatch unchanged.");
  }catch(Exception ex){File.WriteAllText(Root+"opening-draw-result.txt","FAIL: "+ex);Debug.LogException(ex);}
  finally{if(root!=null)UnityEngine.Object.DestroyImmediate(root);if(SessionState.GetBool("TCard.OpeningDrawOwnsPlay",false)){SessionState.SetBool("TCard.OpeningDrawOwnsPlay",false);EditorApplication.isPlaying=false;}}
 }
}
