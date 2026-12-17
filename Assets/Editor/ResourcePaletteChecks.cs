using System.Collections;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
[InitializeOnLoad] public static class ResourcePaletteChecks
{
 const string Root="C:/Users/misak/Documents/Codex/2026-10-23/new-chat/work/resource-palettes/";
 static bool running;
 static ResourcePaletteChecks(){EditorApplication.update+=Tick;}
 static void Tick(){if(running||EditorApplication.isCompiling||EditorApplication.isUpdating||!File.Exists(Root+"request"))return;if(!EditorApplication.isPlaying){EditorApplication.isPlaying=true;return;}var nav=Object.FindFirstObjectByType<MenuScreenNavigation>();if(nav==null)return;running=true;File.Delete(Root+"request");nav.StartCoroutine(Run(nav));}
 static void Check(bool value,string why){if(!value){File.WriteAllText(Root+"result.txt","FAIL: "+why);throw new System.Exception(why);}}
 static void Click(CustomizeScreen ui,string label){var t=ui.GetComponentsInChildren<Text>().First(x=>x.text==label);var b=t.GetComponentInParent<Button>();Check(b!=null&&b.interactable,"Button "+label);b.onClick.Invoke();}
 static IEnumerator Shot(string name){yield return new WaitForEndOfFrame();var t=ScreenCapture.CaptureScreenshotAsTexture();File.WriteAllBytes(Root+name+".png",t.EncodeToPNG());Object.Destroy(t);}
 static IEnumerator Run(MenuScreenNavigation nav){
 File.WriteAllText(Root+"result.txt","RUNNING");int old=ResourceColorPalette.Selected;bool reverse=ResourceColorPalette.Reversed;
 var source=Resources.Load<LiquidResourceSettings>("TCardResource/LiquidResourceSettings");Color dry=source.dryColor,liquid=source.liquidColor;
 try{
 Check(ResourceColorPalette.Presets.Length==11,"Missing presets");
 foreach(var p in ResourceColorPalette.Presets)Check(!string.IsNullOrEmpty(p.Name)&&p.Vessel.a==1&&p.Liquid.a==1,"Invalid preset");
 yield return new WaitForSecondsRealtime(1);nav.GoTo(MenuScreenNavigation.Page.Customize);while(nav.IsTransitioning)yield return null;
 var ui=Object.FindFirstObjectByType<CustomizeScreen>();ui.SelectResource();yield return new WaitForSecondsRealtime(.5f);yield return Shot("default");
 Click(ui,"Ivory Noir");yield return null;yield return Shot("ivory-legibility");
 Click(ui,"Celestial Blush");yield return null;yield return Shot("blush");
 yield return new WaitForSecondsRealtime(1);yield return Shot("blush-shimmer");
 var preview=ui.GetComponentsInChildren<LiquidResourceView>().Single();var before=preview.Settings.dryColor;var water=preview.Settings.liquidColor;
 var numbers=preview.GetComponentsInChildren<TMPro.TextMeshProUGUI>().Select(t=>t.text).ToArray();Click(ui,"Play Charge");yield return new WaitForSecondsRealtime(.2f);yield return Shot("preview-charge");Check(preview.ForegroundCanvas.gameObject.activeInHierarchy,"Preview charge invisible");Check(numbers.SequenceEqual(preview.GetComponentsInChildren<TMPro.TextMeshProUGUI>().Select(t=>t.text)),"Preview charge changed numbers");
 var rb=ui.GetComponentsInChildren<Button>().First(b=>b.GetComponentInChildren<Text>()?.text.StartsWith("Reverse")==true);rb.onClick.Invoke();yield return null;
 Check(preview.Settings.dryColor==water&&preview.Settings.liquidColor==before,"Reverse did not swap");yield return Shot("reverse");
 Click(ui,"Apply");Check(ResourceColorPalette.Selected==9,"Selection not saved");
 foreach(var color in new[]{preview.Settings.beamColor,preview.Settings.rootGlowColor,preview.Settings.glowColor,preview.Settings.targetHighlightColor})Check(color==preview.Settings.liquidColor,"Effect hue mismatch");
 nav.GoTo(MenuScreenNavigation.Page.ModeSelect);while(nav.IsTransitioning)yield return null;nav.StartTemporaryMatch();yield return new WaitForSecondsRealtime(3);
 var title=Object.FindFirstObjectByType<TitleManager>();var views=title.gameScreen.GetComponentsInChildren<LiquidResourceView>(true);Check(views.Length>=2,"Missing match resource views");
 foreach(var v in views){Check(v.Settings.dryColor==water&&v.Settings.liquidColor==before,"Match palette not applied");v.PlayCharge();}yield return new WaitForSecondsRealtime(.2f);yield return Shot("match-charge");
 Check(source.dryColor==dry&&source.liquidColor==liquid,"Source asset changed");
 File.WriteAllText(Root+"result.txt","PASS: 11 named presets; live preview; Reverse swaps vessel/liquid; Apply persists; both match resource zones refresh; charge, target and aura follow liquid; source asset unchanged.");
 }finally{ResourceColorPalette.Save(old,reverse);}
 }
}
