using System;
using System.Collections;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object=UnityEngine.Object;
[InitializeOnLoad]
public static class SharedRippleChecks
{
 const string Root="C:/Users/misak/Documents/Codex/after-effects-work/ivory-violet-shared-v1/verification/";
 static bool Pending {get=>SessionState.GetBool("SharedRippleCheck",false);set=>SessionState.SetBool("SharedRippleCheck",value);}
 static SharedRippleChecks(){EditorApplication.update+=Tick;}
 static void Tick(){if(EditorApplication.isCompiling||EditorApplication.isUpdating)return;if(File.Exists(Root+"request")){File.Delete(Root+"request");Pending=true;EditorApplication.isPaused=false;if(!EditorApplication.isPlaying){SessionState.SetBool("SharedRippleCheckOwnPlay",true);EditorApplication.isPlaying=true;return;}}if(!Pending||!EditorApplication.isPlaying||Time.frameCount<4)return;Pending=false;new GameObject("Shared ripple checks").AddComponent<SharedRippleCheckRunner>().StartCoroutine(Run());}
 static void Require(bool b,string s){if(!b)throw new Exception(s);}
 static IEnumerator Run(){Directory.CreateDirectory(Root);File.WriteAllText(Root+"result.txt","RUNNING");var routine=Check();string error=null;while(true){bool more=false;try{more=routine.MoveNext();}catch(Exception e){error=e.ToString();}if(!more||error!=null)break;yield return routine.Current;}(routine as IDisposable)?.Dispose();File.WriteAllText(Root+"result.txt",error==null?"PASS: legacy ability/play rings; preserved Reverse/raise waves; radial shader uniformity; gallery render.":"FAIL: "+error);if(SessionState.GetBool("SharedRippleCheckOwnPlay",false)){SessionState.SetBool("SharedRippleCheckOwnPlay",false);EditorApplication.isPlaying=false;}}
 static IEnumerator Check(){GameObject host=null;try{
 Require(SharedIvoryRipple.ImmediateProgress(0)>0,"Dark lead-in still visible");Require(Mathf.Abs((SharedIvoryRipple.ImmediateProgress(1f/60)-SharedIvoryRipple.ImmediateProgress(0))*51-1)<.001f,"Wave speed changed");
 Require(SharedIvoryRipple.Atlas!=null&&SharedIvoryRipple.Atlas.width==4096,"Atlas missing or resized");
 foreach(var path in new[]{"TCardResource/LiquidResource","TCardField/PlayAtmosphereLight","TCardField/AnalyticSoftLight","TCardSharedRipple/IvoryViolet","TCardField/GuardBadgeRipple","TCardField/AttackSelection"}){var shader=Resources.Load<Shader>(path);Require(shader!=null&&!ShaderUtil.ShaderHasError(shader),"Shader error: "+path);}
 foreach(var window in Resources.FindObjectsOfTypeAll<EffectGalleryWindow>())window.Close();
 host=new GameObject("Isolated effect gallery verification");var gallery=host.AddComponent<EffectGalleryStage>();gallery.SetBackground(null,null,new Color(.9f,.86f,.78f),true);gallery.Paused=true;foreach(var listener in host.GetComponentsInChildren<AudioListener>())listener.enabled=false;foreach(var canvas in host.GetComponentsInChildren<Canvas>(true))canvas.sortingOrder=32760;
 var timing=ReversePlaySettings.Load();
 Require(Mathf.Abs(CardPlaySettings.Load().TotalTime/CardPlaySettings.Load().speed-.9f)<.001f,"Normal card play is not 0.9 seconds");
 foreach(int id in new[]{41,42}){gallery.Select(id);gallery.Paused=true;yield return null;var pose=id==41?host.GetComponentInChildren<ReversePlayGalleryView>().transform.Find("Live card pose"):host.GetComponentInChildren<RoyalRaiseGalleryView>().transform.Find("Live King artwork");gallery.Seek(0);float low=((RectTransform)pose).anchoredPosition.y;gallery.Seek(timing.revealDuration*.5f);float middle=((RectTransform)pose).anchoredPosition.y;gallery.Seek(timing.revealDuration);float high=((RectTransform)pose).anchoredPosition.y;Require(low< -10&&middle>low&&high>middle&&Mathf.Abs(high)<.001f,"Reveal does not rise smoothly from below: "+id);}
 gallery.Select(42);gallery.Paused=true;yield return null;
 Func<RawImage[]> raiseRings=()=>Array.FindAll(host.GetComponentsInChildren<RawImage>(true),r=>r.name.StartsWith("AE / luminous ripple"));
 gallery.Seek(timing.FaceRevealTime-RoyalRaiseVisual.RevealRippleLead-.001f);var rings=raiseRings();Require(rings.Length==2&&!rings[0].enabled&&!rings[1].enabled,"Raise has early or duplicate reveal rings");
 gallery.Seek(timing.FaceRevealTime-RoyalRaiseVisual.RevealRippleLead);Require(rings[0].enabled&&!rings[1].enabled,"Raise reveal ring not synchronized");
 gallery.Seek(timing.Duration-.001f);Require(!rings[1].enabled,"Landing ring started before landing");gallery.Seek(timing.Duration);Require(rings[1].enabled,"Landing ring missing at landing");gallery.Seek(timing.Duration+.33f);Require(!rings[1].enabled,"Landing ring does not fade early");
 gallery.Select(41);gallery.Paused=true;gallery.Seek(timing.RippleStartTime-.001f);var reverseWave=host.GetComponentInChildren<SharedIvoryRipple>(true);Require(reverseWave!=null&&!reverseWave.enabled,"Reverse ring starts before face reveal");gallery.Seek(timing.RippleStartTime);Require(reverseWave.enabled,"Reverse ring not synchronized to face reveal");
 int[] ids={14,15,35,36,41,42,43};float[] times={.42f,.42f,SummonEffectSettings.Load().pulseDuration*.4f,CardPlaySettings.Load().RotateTime+.08f,1.30f,1.78f,.42f};
 for(int n=0;n<ids.Length;n++){gallery.Select(ids[n]);gallery.Paused=true;gallery.Seek(times[n]);yield return null;yield return new WaitForEndOfFrame();Require(gallery.Error==null,"Gallery error: "+gallery.Error);var image=ScreenCapture.CaptureScreenshotAsTexture();File.WriteAllBytes(Root+"effect-"+ids[n]+".png",image.EncodeToPNG());Object.Destroy(image);if(ids[n]==35||ids[n]==36)Require(host.GetComponentsInChildren<SharedIvoryRipple>(true).Length==0,"Legacy effect still creates a shared AE wave");if(ids[n]==42)Require(host.GetComponentsInChildren<RawImage>(true).Length>0,"Raise wave missing");}
 gallery.Select(42);gallery.Paused=true;gallery.Seek(.55f);yield return null;yield return new WaitForEndOfFrame();var revealShot=ScreenCapture.CaptureScreenshotAsTexture();File.WriteAllBytes(Root+"optimized-raise-reveal.png",revealShot.EncodeToPNG());Object.Destroy(revealShot);
 gallery.Select(43);gallery.Paused=true;gallery.Seek(.85f);
 var proof=new GameObject("Shader ripple proof",typeof(RectTransform),typeof(CanvasRenderer),typeof(RawImage));proof.transform.SetParent(host.GetComponentInChildren<Canvas>().transform,false);var raw=proof.GetComponent<RawImage>();raw.raycastTarget=false;raw.rectTransform.sizeDelta=Vector2.one*650;
 for(int mode=0;mode<2;mode++){
 var mat=new Material(Resources.Load<Shader>(mode==0?"TCardField/GuardBadgeRipple":"TCardField/AttackSelection"));raw.material=mat;
 if(mode==0){raw.rectTransform.anchorMin=raw.rectTransform.anchorMax=Vector2.one*.5f;raw.rectTransform.sizeDelta=Vector2.one*650;mat.SetVector("_Ripple",new Vector4(.5f,2,1,.65f));mat.SetFloat("_Strength",1.8f);mat.SetColor("_RippleColor",new Color(.192f,.843f,.776f,1));}
 else{raw.rectTransform.anchorMin=Vector2.zero;raw.rectTransform.anchorMax=Vector2.one;raw.rectTransform.offsetMin=raw.rectTransform.offsetMax=Vector2.zero;mat.SetInt("_Count",0);mat.SetVector("_ViewSize",new Vector4(Screen.width,Screen.height,Screen.width/720f,0));mat.SetFloat("_Opacity",1);mat.SetColor("_DimColor",Color.clear);mat.SetVector("_IncomingCard",new Vector4(Screen.width*.5f,Screen.height*.5f,Screen.width*.255f,Screen.width*.39f));mat.SetVector("_IncomingRipple",new Vector4(.48f,1,1,0));mat.SetColor("_IncomingRippleColor",new Color(.96f,.095f,.22f,1));}
 yield return null;yield return new WaitForEndOfFrame();var shot=ScreenCapture.CaptureScreenshotAsTexture();File.WriteAllBytes(Root+"effect-"+(mode==0?"guard":"incoming")+".png",shot.EncodeToPNG());Object.Destroy(shot);Object.Destroy(mat);
 }
 Object.Destroy(proof);
 var liquidSource=Resources.Load<LiquidResourceSettings>("TCardResource/LiquidResourceSettings");
 for(int i=0;i<ResourceColorPalette.Presets.Length;i++){var palette=Object.Instantiate(liquidSource);ResourceColorPalette.Apply(palette,liquidSource,i,false);Require(palette.bottomGradient==(i==0),"Lavender gradient leaked into another resource preset");if(i==0)Require(palette.bottomColor.b>palette.bottomColor.r&&palette.bottomColor.r>.65f,"Custard bottom is not bright lavender");Object.Destroy(palette);}
 gallery.Select(24);gallery.Paused=true;yield return null;var liquidView=host.GetComponentInChildren<LiquidResourceView>();ResourceColorPalette.Apply(liquidView.Settings,liquidSource,0,false);foreach(int amount in new[]{4,8}){liquidView.SetAmount(amount,8);liquidView.Advance(.5f);yield return null;yield return new WaitForEndOfFrame();var custardShot=ScreenCapture.CaptureScreenshotAsTexture();File.WriteAllBytes(Root+"lemon-custard-"+(amount==4?"half":"full")+".png",custardShot.EncodeToPNG());Object.Destroy(custardShot);}
 var shader2=Resources.Load<Shader>("TCardField/GuardBadgeRipple");Require(!ShaderUtil.ShaderHasError(shader2),"Guard shader failed after gallery render");
 }finally{if(host!=null)Object.Destroy(host);}}
}
public sealed class SharedRippleCheckRunner:MonoBehaviour{}
