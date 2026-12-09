using System;
using System.Collections;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object=UnityEngine.Object;
[InitializeOnLoad]
public static class SwiftPlayChecks
{
 const string R="C:/Users/misak/Documents/Codex/2026-10-23/new-chat/work/swift-play-v8/";static bool running;
 static SwiftPlayChecks(){EditorApplication.update+=Tick;EditorApplication.playModeStateChanged+=state=>{if(state==PlayModeStateChange.EnteredEditMode)running=false;};}
 static void Tick(){if(running||EditorApplication.isCompiling||EditorApplication.isUpdating||!File.Exists(R+"request"))return;if(!EditorApplication.isPlaying){CardShadowDiagnostics.Validate();EditorApplication.isPaused=false;EditorApplication.isPlaying=true;return;}EditorApplication.isPaused=false;File.Delete(R+"request");running=true;new GameObject("Swift presentation checks").AddComponent<SwiftPlayCheckHost>();}
 public static IEnumerator Run(){
  var old=CardEffectManager.I;GameObject root=null;CardData swift=null,king=null;
  try{
   foreach(var shaderName in new[]{"TCardField/AttackMotionFocus","TCardField/AttackSelection","TCardField/CardActionGlow"}){var shader=Resources.Load<Shader>(shaderName);Check(shader!=null&&!ShaderUtil.ShaderHasError(shader),"Shader failed: "+shaderName);}
   yield return new WaitForSecondsRealtime(2);yield return SwiftPlayPresentation.LoadPages();
   root=new GameObject("Swift play QA canvas",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler));var canvas=root.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=500;var scaler=root.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(900,1950);scaler.matchWidthOrHeight=.5f;
   var bg=new GameObject("QA background",typeof(RectTransform),typeof(Image));bg.transform.SetParent(root.transform,false);var br=(RectTransform)bg.transform;br.anchorMin=Vector2.zero;br.anchorMax=Vector2.one;br.offsetMin=br.offsetMax=Vector2.zero;bg.GetComponent<Image>().color=new Color(.035f,.04f,.045f);
   var field=new GameObject("QA field",typeof(RectTransform),typeof(BattleAreaLayout));field.transform.SetParent(root.transform,false);field.GetComponent<BattleAreaLayout>().enabled=false;field.GetComponent<CCP.CardGroup>().enabled=false;
   swift=ScriptableObject.CreateInstance<CardData>();swift.cardName="7";swift.effectTypes=new[]{EffectType.NoSummonSickness};swift.artwork=Resources.Load<Sprite>("TCardCustomize/CrimsonBack");
   king=ScriptableObject.CreateInstance<CardData>();king.cardName="K";king.effectTypes=new[]{EffectType.SpecialSummonK};king.artwork=swift.artwork;
   var go=new GameObject("Swift test card",typeof(RectTransform));go.transform.SetParent(field.transform,false);var rt=(RectTransform)go.transform;rt.sizeDelta=new Vector2(280,440);
   var card=go.AddComponent<CardController>();var art=new GameObject("Artwork",typeof(RectTransform),typeof(Image));art.transform.SetParent(go.transform,false);var ar=(RectTransform)art.transform;ar.sizeDelta=rt.sizeDelta;card.artworkImage=art.GetComponent<Image>();card.artworkImage.sprite=swift.artwork;card.data=swift;card.SetAttackable(true);
   var glow=go.AddComponent<CardActionGlow>();glow.SetAvailability(field.transform,true,false);
   var manager=root.AddComponent<CardEffectManager>();manager.ActivateOnSummon(card);
   Check(SwiftPlayPresentation.IsPending(card)&&!CardActionIcon.CanAttack(card),"Swift did not block availability immediately");SwiftPlayPresentation.Begin(card);Check(SwiftPlayPresentation.ActiveCount==1,"Duplicate cue");
   yield return new WaitForSecondsRealtime(.30f);Check(SwiftPlayPresentation.IsPending(card)&&glow.Opacity<.001f,"Highlight shown before cue completed");
   Check(card.GetComponentInChildren<CardCueGlowGraphic>()!=null,"Synchronized Swift card glow missing");var raw=card.GetComponentInChildren<RawImage>();Check(raw!=null&&raw.texture!=null,"AE frames not displayed");yield return new WaitForEndOfFrame();var capture=ScreenCapture.CaptureScreenshotAsTexture();if(capture!=null){File.WriteAllBytes(R+"swift-live.png",capture.EncodeToPNG());Object.Destroy(capture);}
   yield return new WaitForSecondsRealtime(.95f);Check(!SwiftPlayPresentation.IsPending(card)&&CardActionIcon.CanAttack(card),"Swift did not become available");yield return new WaitForSecondsRealtime(.4f);Check(glow.Opacity>.5f,"Action highlight missing after cue");
   card.data=king;Check(!SwiftPlayPresentation.Qualifies(card),"Ordinary King qualified");go.AddComponent<StackedCard>().baseCard=new GameObject("Raise base");go.GetComponent<StackedCard>().baseCard.transform.SetParent(go.transform);
   Check(SwiftPlayPresentation.Qualifies(card),"Raised King did not qualify");manager.ActivateOnSummon(card,false,true);Check(SwiftPlayPresentation.IsPending(card),"Enemy raised King cue missing");yield return new WaitForSecondsRealtime(.3f);Check(glow.Opacity<.001f,"Raised King glow not suppressed");go.SetActive(false);yield return null;Check(SwiftPlayPresentation.ActiveCount==0,"Cancelled cue leaked");Check(Time.timeScale>0,"Cue left gameplay paused");
   go.SetActive(true);card.data=swift;
   Check(PetalDestructionPresentation.Play(card),"Destruction failed to start");
   float expected=(2f-PetalDestructionPresentation.CutStart)/Mathf.Max(.1f,PetalDestructionSettings.Load().speed);
   Check(Mathf.Abs(PetalDestructionPresentation.RemainingTime-expected)<.06f,"Destruction did not start at cut");
   var jgo=new GameObject("QA Joker",typeof(RectTransform));jgo.transform.SetParent(field.transform,false);var joker=jgo.AddComponent<CardController>();var jdata=Object.Instantiate(swift);jdata.cardName="Joker";jdata.effectTypes=new[]{EffectType.JokerClearBattleArea};joker.data=jdata;
   var ja=new GameObject("Joker artwork",typeof(RectTransform),typeof(Image));ja.transform.SetParent(jgo.transform,false);ja.GetComponent<RectTransform>().sizeDelta=new Vector2(280,440);joker.artworkImage=ja.GetComponent<Image>();joker.artworkImage.sprite=swift.artwork;
   Check(SwiftPlayPresentation.Qualifies(joker),"Joker did not qualify for Swift");
   JokerArrivalPresentation.Begin(joker);Check(jgo.GetComponent<CanvasGroup>().alpha==0,"Joker not hidden before arrival");
   while(PetalDestructionPresentation.RemainingTime>.8f)yield return null;
   yield return new WaitForSecondsRealtime(.23f);Check(jgo.GetComponent<CanvasGroup>().alpha>.99f&&SwiftPlayPresentation.IsPending(joker),"Joker did not arrive and emit Swift before destruction finished");
   yield return new WaitForSecondsRealtime(1.3f);Object.Destroy(jdata);
   File.WriteAllText(R+"result.txt","PASS: native RGBA frames; Swift summon cue; duplicate prevention; no highlight during cue; action highlight after cue; normal King excluded; raised King included through enemy summon; cancellation and pause cleanup; cut-start destruction; Joker arrival 0.8 seconds before completion; Joker Swift cue.");
  }finally{if(root!=null)Object.Destroy(root);if(swift!=null)Object.Destroy(swift);if(king!=null)Object.Destroy(king);CardEffectManager.I=old;}
 }
 static void Check(bool ok,string text){if(!ok)throw new Exception(text);}
}
public sealed class SwiftPlayCheckHost:MonoBehaviour
{
 IEnumerator Start(){var job=SwiftPlayChecks.Run();while(true){bool next=false;try{next=job.MoveNext();}catch(Exception e){File.WriteAllText("C:/Users/misak/Documents/Codex/2026-10-23/new-chat/work/swift-play-v8/result.txt","FAIL: "+e);break;}if(!next)break;yield return job.Current;}(job as IDisposable)?.Dispose();Destroy(gameObject);}
}
