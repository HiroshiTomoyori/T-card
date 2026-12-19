using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object=UnityEngine.Object;

[InitializeOnLoad] public static class RaiseTargetVisualChecks
{
 const string Root="C:/Users/misak/Documents/Codex/2026-10-23/new-chat/work/raise-target/";
 static bool waiting{get=>SessionState.GetBool("TCard.RaiseTargetCheck",false);set=>SessionState.SetBool("TCard.RaiseTargetCheck",value);}
 static bool ownsPlay{get=>SessionState.GetBool("TCard.RaiseTargetCheck.OwnsPlay",false);set=>SessionState.SetBool("TCard.RaiseTargetCheck.OwnsPlay",value);}
 static RaiseTargetVisualChecks(){EditorApplication.update+=Tick;}
 static void Tick(){
  if(EditorApplication.isCompiling||EditorApplication.isUpdating)return;
  if(File.Exists(Root+"request")){File.Delete(Root+"request");waiting=true;ownsPlay=!EditorApplication.isPlaying;EditorApplication.isPaused=false;if(ownsPlay){EditorApplication.isPlaying=true;return;}}
  if(!waiting||!EditorApplication.isPlaying||Time.frameCount<3)return;
  waiting=false;new GameObject("Raise target check runner").AddComponent<RaiseTargetCheckRunner>().StartCoroutine(Run());
 }
 static void Check(bool value,string message){if(!value)throw new Exception(message);}
 static IEnumerator Capture(string name){yield return new WaitForEndOfFrame();var texture=ScreenCapture.CaptureScreenshotAsTexture();File.WriteAllBytes(Root+name+".png",texture.EncodeToPNG());Object.Destroy(texture);}
 static IEnumerator Run(){
  File.WriteAllText(Root+"result.txt","RUNNING");
  var root=new GameObject("Temporary raise target visual check",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler));
  var canvas=root.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=20000;
  var scaler=root.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(720,924);scaler.matchWidthOrHeight=.5f;
  var bgGo=new GameObject("Background",typeof(RectTransform),typeof(Image));bgGo.transform.SetParent(root.transform,false);
  var bg=bgGo.GetComponent<Image>();bg.raycastTarget=false;var bgRect=bg.rectTransform;bgRect.anchorMin=Vector2.zero;bgRect.anchorMax=Vector2.one;bgRect.offsetMin=bgRect.offsetMax=Vector2.zero;
  var effect=new GameObject("Raise target",typeof(RectTransform),typeof(RaiseTargetGraphic)).GetComponent<RaiseTargetGraphic>();effect.transform.SetParent(root.transform,false);
  var art=new GameObject("Card",typeof(RectTransform),typeof(Image)).GetComponent<Image>();art.transform.SetParent(root.transform,false);art.rectTransform.sizeDelta=new Vector2(144,224);
  art.sprite=AssetDatabase.LoadAssetAtPath<CardData>("Assets/CardData/Spade_7.asset").artwork;art.raycastTarget=false;
  var card=art.gameObject.AddComponent<CardController>();card.enabled=false;card.artworkImage=art;
  string failure=null;yield return null;
  try{
   Canvas.ForceUpdateCanvases();effect.Show(card,(RectTransform)root.transform,0);
   Check(Mathf.Abs(effect.CornerOffset-20)<.01f,"Near corner clearance differs from preview");
   effect.Show(card,(RectTransform)root.transform,RaiseTargetGraphic.BreathPeriod*.5f);
   Check(Mathf.Abs(effect.CornerOffset-25)<.01f,"Far corner clearance differs from preview");
   Canvas.ForceUpdateCanvases();var mesh=effect.canvasRenderer.GetMesh();
   Check(mesh.vertexCount>1000&&mesh.vertexCount<65000,"Invalid filigree mesh budget: "+mesh.vertexCount);
   var bounds=mesh.bounds;Check(Mathf.Abs(bounds.center.x)<.1f&&Mathf.Abs(bounds.center.y)<.1f,"Asymmetric corner positions");
   var lights=effect.GetComponentsInChildren<CardCueGlowGraphic>();Check(lights.Length==2&&lights.All(g=>g.enabled&&!g.raycastTarget),"Missing contour lights or blocked input");
   Check(lights.All(g=>!ShaderUtil.ShaderHasError(g.material.shader)),"Glow shader error");
   effect.enabled=false;Check(lights.All(g=>!g.enabled),"Glow remains after drag ends");
   effect.Show(card,(RectTransform)root.transform,.65f);Check(lights.All(g=>g.enabled),"Glow did not return for next target");
   var other=new GameObject("Alternate target",typeof(RectTransform)).GetComponent<RectTransform>();other.SetParent(root.transform,false);other.sizeDelta=new Vector2(144,224);other.anchoredPosition=new Vector2(120,60);
   var next=other.gameObject.AddComponent<CardController>();next.enabled=false;effect.Show(next,(RectTransform)root.transform,0);
   Check(effect.Target==next&&Vector2.Distance(effect.rectTransform.anchoredPosition,other.anchoredPosition)<.1f,"Target switching does not track the card");Object.Destroy(other.gameObject);
   effect.Show(card,(RectTransform)root.transform,.65f);bg.color=new Color(.97f,.94f,.88f);
   Check(effect.Opacity<.001f,"New target did not start transparent");
  }catch(Exception ex){failure=ex.ToString();}
  if(failure==null){
   yield return new WaitForSecondsRealtime(.06f);
   if(effect.Opacity<=0||effect.Opacity>=1)failure="Fade-in has no intermediate opacity";
   yield return new WaitForSecondsRealtime(.18f);
   if(effect.Opacity<.99f)failure="Fade-in did not finish";
   float before=effect.Opacity;effect.Hide();effect.Hide();
   if(effect.Opacity!=before)failure="Hide snaps instead of fading";
   yield return new WaitForSecondsRealtime(.08f);
   if(effect.Opacity<=0||effect.Opacity>=before||!effect.enabled)failure="Fade-out has no intermediate opacity";
   before=effect.Opacity;effect.Show(card,(RectTransform)root.transform,.65f);
   if(Mathf.Abs(effect.Opacity-before)>.001f)failure="Interrupted fade snaps on re-entry";
   yield return new WaitForSecondsRealtime(.2f);effect.Hide();
   yield return new WaitForSecondsRealtime(.28f);
   if(effect.enabled||effect.Opacity>.001f||effect.GetComponentsInChildren<CardCueGlowGraphic>().Any(g=>g.enabled))failure="Fade-out did not hide all layers";
   effect.Show(card,(RectTransform)root.transform,.65f,1);
  }
  if(failure==null){yield return Capture("bright");bg.color=new Color(.065f,.055f,.08f);yield return Capture("dark");}
  File.WriteAllText(Root+"result.txt",failure==null?"PASS: geometry and shader checks; 0.16-second fade-in; 0.22-second fade-out; intermediate opacity; repeated Hide; smooth re-entry during fade-out; all layers hidden after completion; bright/dark captures.":"FAIL: "+failure);
  Object.Destroy(root);if(ownsPlay){ownsPlay=false;EditorApplication.isPlaying=false;}
 }
}
public sealed class RaiseTargetCheckRunner:MonoBehaviour{}
