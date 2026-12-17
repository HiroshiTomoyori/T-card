using System;
using System.Collections;
using System.IO;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;
[InitializeOnLoad] public static class MobileOpeningChecks {
 public const string Root="C:/Users/misak/Documents/Codex/2026-10-23/new-chat/work/mobile-opening/";
 static bool running;
 static MobileOpeningChecks(){EditorApplication.update+=Tick;EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredEditMode)running=false;};}
 static void Tick(){if(running||EditorApplication.isCompiling||EditorApplication.isUpdating||!File.Exists(Root+"request"))return;if(!EditorApplication.isPlaying){EditorApplication.isPlaying=true;return;}if(Time.timeSinceLevelLoad<2)return;File.Delete(Root+"request");running=true;EditorApplication.isPaused=false;new GameObject("Opening preparation verification").AddComponent<MobileOpeningCheckHost>();}
}
public class MobileOpeningCheckHost:MonoBehaviour {
 IEnumerator Start(){
  string root=MobileOpeningChecks.Root;File.WriteAllText(root+"result.txt","RUNNING");
  float deadline=Time.realtimeSinceStartup+90;
  MatchPresentationWarmup.Begin();
  while(!MatchPresentationWarmup.Ready&&Time.realtimeSinceStartup<deadline)yield return null;
  if(!MatchPresentationWarmup.Ready){File.WriteAllText(root+"result.txt","FAIL: preparation timeout");yield break;}
  var nav=Object.FindFirstObjectByType<MenuScreenNavigation>();nav.GoTo(MenuScreenNavigation.Page.ModeSelect);while(nav.IsTransitioning)yield return null;
  nav.StartTemporaryMatch();
  var dealer=Object.FindFirstObjectByType<HandDealer>(FindObjectsInactive.Include);
  deadline=Time.realtimeSinceStartup+65;int frames=0,slow=0;float max=0;
  while(!dealer.IsOpeningDecisionReady&&Time.realtimeSinceStartup<deadline){float dt=Time.unscaledDeltaTime;max=Mathf.Max(max,dt);frames++;if(dt>.0334f)slow++;yield return null;}
  bool passed=dealer.IsOpeningDecisionReady&&dealer.handArea.GetComponentsInChildren<CardController>().Length==dealer.dealCount;
  File.WriteAllText(root+"result.txt",(passed?"PASS":"FAIL")+": sequential asset preparation completed before match; coin to initial hand completed; frames="+frames+", frames >33.4ms="+slow+", max editor frame ms="+(max*1000).ToString("F1")+". Editor timings are not phone measurements.");
  Destroy(gameObject);
 }
}
