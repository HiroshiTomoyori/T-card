using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad] public static class CpuResilienceChecks
{
 const string Root="C:/Users/misak/Documents/Codex/2026-10-23/new-chat/work/cpu-resilience/";
 static CpuResilienceChecks(){EditorApplication.update+=Tick;}
 static CardData Data(string name)=>AssetDatabase.LoadAssetAtPath<CardData>("Assets/CardData/"+name+".asset");
 static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
 static void Tick(){if(EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlaying||!File.Exists(Root+"request"))return;File.Delete(Root+"request");var fixture=new GameObject("CPU reserve verification");bool regular=GameSettings.IsAdvancedRule;try{
  GameSettings.IsAdvancedRule=true;var brain=fixture.AddComponent<TCardEnemyAIBrain>();brain.showDecisionLog=false;
  var seven=fixture.AddComponent<CardController>();seven.data=Data("Spade_7");
  foreach(CpuDifficulty mode in new[]{CpuDifficulty.Jack,CpuDifficulty.Queen,CpuDifficulty.King}){
   brain.ApplyDifficulty(mode);brain.varyCloseDecisions=false;brain.MaximumResourceForAI=7;
   var empty=new List<CardController>();var body=new List<CardData>{Data("Heart_7")};
   Check(brain.SelectResourceCard(body,7,5,0,empty,empty,5)==null,mode+": charged away last playable body");
   Check(brain.SelectSummonCard(body,5,5,empty,empty,7)!=null,mode+": refused to rebuild empty field");
   Check(brain.SelectSummonCard(new List<CardData>{Data("Club_2")},0,5,new[]{seven},empty,2)!=null,mode+": refused emergency guard");
   brain.SelectSummonCard(body,5,0,empty,new[]{seven},7);
   Check(brain.PlannedWinningLine,mode+": reserve policy hid immediate winning attack");
   var withExpensive=new List<CardData>{Data("Joker"),Data("Heart_7")};
   var selected=brain.SelectSummonCard(withExpensive,5,5,empty,empty,7);
   Check(selected==null||selected.cost<=7,mode+": full-hand input selected unaffordable card");
  }
  File.WriteAllText(Root+"unity-result.txt","PASS: all 3 modes preserve last playable body, rebuild empty field, deploy emergency guard, retain winning attack and obey costs with full hand input.");
 }catch(Exception ex){File.WriteAllText(Root+"unity-result.txt","FAIL: "+ex);}finally{GameSettings.IsAdvancedRule=regular;UnityEngine.Object.DestroyImmediate(fixture);}}
}
