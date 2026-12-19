using System.Collections;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
[InitializeOnLoad] public static class ResourcePaletteChecks
{
 const string Root="C:/Users/misak/Documents/Codex/2026-10-23/new-chat/work/resource-palettes/";
 static bool running;
 static ResourcePaletteChecks(){EditorApplication.update+=Tick;}
 static void Tick(){if(running||EditorApplication.isCompiling||EditorApplication.isUpdating||!File.Exists(Root+"request"))return;if(!EditorApplication.isPlaying){EditorApplication.isPaused=false;EditorApplication.isPlaying=true;return;}var nav=Object.FindFirstObjectByType<MenuScreenNavigation>();if(nav==null)return;running=true;File.Delete(Root+"request");nav.StartCoroutine(Run(nav));}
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
 var ui=Object.FindFirstObjectByType<CustomizeScreen>();ui.SelectCategory(0);yield return null;
 var interaction=ui.GetComponentInChildren<CustomizePreviewInteraction>();
 Check(interaction!=null&&interaction.Artwork.sprite==MatchCosmetics.BackSprite(MatchCosmetics.Back),"Card back preview missing");
 Check(interaction.GetComponentsInChildren<CardCueGlowGraphic>().Any(),"White card edge glow missing");
 var pointer=new PointerEventData(EventSystem.current);
 interaction.OnPointerClick(pointer);yield return new WaitForSecondsRealtime(CustomizePreviewInteraction.RotationDuration*.5f);
 var dealer=Object.FindFirstObjectByType<HandDealer>(FindObjectsInactive.Include);var ace=dealer.cardList.Find(c=>c!=null&&c.suit==Suit.Spade&&CardGuideData.Rank(c)=="A");
 Check(!ShaderUtil.ShaderHasError(Resources.Load<Shader>("TCardCustomize/CardSheen")),"Card sheen shader failed");
 var reflection=interaction.Artwork.transform.Find("Subtle moving card reflection").GetComponent<Image>();Check(reflection.material.GetTexture("_ArtworkTex")==ace.artwork.texture,"Reflection does not follow current card colors");Check(reflection.material.GetFloat("_Strength")>0,"Rotating card has no reflection");
 Check(interaction.FaceUp&&interaction.Turning&&interaction.Artwork.sprite==ace.artwork,"Tap did not turn to current Ace artwork");
 yield return new WaitForSecondsRealtime(CustomizePreviewInteraction.RotationDuration*.6f);Check(!interaction.FaceUp&&!interaction.Turning,"Tap did not complete a full rotation back to the original face");Check(reflection.material.GetFloat("_Strength")==0,"Reflection remained after rotation");
 pointer.pressPosition=new Vector2(150,100);pointer.position=new Vector2(50,100);interaction.OnBeginDrag(pointer);interaction.OnEndDrag(pointer);yield return new WaitForSecondsRealtime(CustomizePreviewInteraction.RotationDuration+.12f);
 Check(!interaction.FaceUp&&!interaction.Turning&&interaction.Artwork.rectTransform.localRotation==Quaternion.identity,"Swipe did not return to an unmirrored back");
 ui.SelectResource();yield return new WaitForSecondsRealtime(.5f);yield return Shot("default");
 Click(ui,"Cookies & Cream");yield return null;yield return Shot("ivory-legibility");
 Click(ui,"Cotton Candy");yield return null;yield return Shot("blush");
 yield return new WaitForSecondsRealtime(1);yield return Shot("blush-shimmer");
 var preview=ui.GetComponentsInChildren<LiquidResourceView>().Single();
 var digits=preview.GetComponentsInChildren<TMPro.TextMeshProUGUI>().Select(t=>t.text).ToArray();int plays=interaction.ChargePlays;
 interaction.OnPointerClick(new PointerEventData(EventSystem.current));yield return new WaitForSecondsRealtime(.2f);
 Check(interaction.ChargePlays==plays+1&&preview.ForegroundCanvas.gameObject.activeInHierarchy,"Resource tap did not play charge");
 Check(preview.Settings.beamHeight>source.beamHeight&&digits.SequenceEqual(preview.GetComponentsInChildren<TMPro.TextMeshProUGUI>().Select(t=>t.text)),"Charge is not enlarged or changed resource numbers");var before=preview.Settings.dryColor;var water=preview.Settings.liquidColor;
 Check(!ui.GetComponentsInChildren<Text>(true).Any(t=>t.text=="Play Charge"),"Removed charge button still exists");
 var rb=ui.GetComponentsInChildren<Button>().First(b=>b.GetComponentInChildren<Text>()?.text.StartsWith("Reverse")==true);rb.onClick.Invoke();yield return null;
 Check(preview.Settings.dryColor==water&&preview.Settings.liquidColor==before,"Reverse did not swap");yield return Shot("reverse");
 Click(ui,"Apply");Check(ResourceColorPalette.Selected==9,"Selection not saved");
 foreach(var color in new[]{preview.Settings.beamColor,preview.Settings.rootGlowColor,preview.Settings.glowColor,preview.Settings.targetHighlightColor})Check(color==preview.Settings.liquidColor,"Effect hue mismatch");
 var applied=ResourceColorPalette.Create(source);Check(applied.dryColor==water&&applied.liquidColor==before,"Saved palette not applied to match settings");Object.Destroy(applied);
 foreach(int i in System.Linq.Enumerable.Range(0,ResourceColorPalette.Presets.Length)){
   Click(ui,ResourceColorPalette.Presets[i].Name);yield return null;
   var reverseControl=ui.GetComponentsInChildren<Button>(true).Single(b=>b.GetComponentInChildren<Text>(true)?.text.StartsWith("Reverse")==true);
   Check(reverseControl.gameObject.activeInHierarchy==ResourceColorPalette.CanReverse(i),"Reverse visible for wrong preset: "+i);
   ResourceColorPalette.Colors(source,i,false,out var v,out var l);ResourceColorPalette.Colors(source,i,true,out var rv,out var rl);
   Check(ResourceColorPalette.CanReverse(i)?rv==l&&rl==v:rv==v&&rl==l,"Palette reversal policy failed: "+i);
   ResourceColorPalette.Save(i,true);Check(ResourceColorPalette.Reversed==ResourceColorPalette.CanReverse(i),"Saved Reverse accepted for unsupported preset: "+i);
 }
 Check(source.dryColor==dry&&source.liquidColor==liquid,"Source asset changed");
 File.WriteAllText(Root+"result.txt","PASS: delicate card edge glow, rotation-only reflection and cleanup, 360-degree tap/swipe rotation, current Ace visible midway, original face restored without mirroring, enlarged resource tap charge without number change; 11 food-named presets; charge preview button removed; only Cotton Candy exposes Reverse; all other presets ignore and refuse reversed settings; Cotton Candy swaps vessel/liquid and applies to match settings; source asset unchanged.");
 }finally{ResourceColorPalette.Save(old,reverse);running=false;EditorApplication.isPlaying=false;}
 }
}
