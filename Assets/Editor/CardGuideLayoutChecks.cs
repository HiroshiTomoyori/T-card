using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object=UnityEngine.Object;

[InitializeOnLoad] public static class CardGuideLayoutChecks
{
 public const string Root="C:/Users/misak/Documents/Codex/2026-10-23/new-chat/work/guide-layout/";
 static bool running;
 static CardGuideLayoutChecks(){EditorApplication.update+=Tick;EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredEditMode)running=false;};}
 static void Tick(){if(running||EditorApplication.isCompiling||EditorApplication.isUpdating||!File.Exists(Root+"request"))return;if(!EditorApplication.isPlaying){EditorApplication.isPlaying=true;return;}if(Time.timeSinceLevelLoad<2)return;running=true;File.Delete(Root+"request");new GameObject("Guide layout QA").AddComponent<CardGuideLayoutHost>();}
 static void Check(bool ok,string reason){if(!ok)throw new Exception(reason);File.AppendAllText(Root+"checks.txt","PASS: "+reason+"\n");}
 static void CheckText(CardGuideView view){Canvas.ForceUpdateCanvases();foreach(var t in view.GetComponentsInChildren<Text>()){if(string.IsNullOrWhiteSpace(t.text))continue;Check(t.preferredHeight<=t.rectTransform.rect.height+1,"Unclipped: "+t.text);}}
 static IEnumerator Capture(string name){yield return new WaitForEndOfFrame();var image=ScreenCapture.CaptureScreenshotAsTexture();File.WriteAllBytes(Root+name+".png",image.EncodeToPNG());Object.Destroy(image);}
 public static IEnumerator Run(){
  File.WriteAllText(Root+"result.txt","RUNNING");File.WriteAllText(Root+"checks.txt","");
  bool initialMode=GameSettings.IsAdvancedRule;var nav=Object.FindFirstObjectByType<MenuScreenNavigation>();nav.GoTo(MenuScreenNavigation.Page.Options);while(nav.IsTransitioning)yield return null;yield return null;
  var library=Object.FindFirstObjectByType<OptionsLibraryView>();library.OpenCardList();library.SetReferenceMode(true);yield return null;
  var view=library.CardList;view.SetTab(false);yield return null;CheckText(view);
  var art=view.Scroll.content.GetComponentsInChildren<Image>().Where(i=>i.name=="Rank artwork").ToArray();Check(art.Length==15&&art.All(i=>i.rectTransform.rect.height==62),"Options card artwork reduced to 62 design units");
  Check(view.Scroll.content.rect.height<5000,"Options card rows compact");yield return Capture("options-cards");
  view.SetTab(true);yield return null;CheckText(view);yield return Capture("options-icons");view.SuitsTab.onClick.Invoke();yield return null;CheckText(view);yield return Capture("options-suits");
  // Exercise the exact shared drawer page in its normal 300 x 600 coordinate system.
  var host=new GameObject("Drawer guide layout QA",typeof(RectTransform));host.transform.SetParent(view.transform.parent,false);var rect=host.GetComponent<RectTransform>();rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(0,1);rect.anchoredPosition=((RectTransform)view.transform).anchoredPosition;rect.sizeDelta=new Vector2(300,600);rect.localScale=view.transform.localScale;
  view.gameObject.SetActive(false);var drawerView=host.AddComponent<CardGuideView>();drawerView.Initialize(Object.FindFirstObjectByType<HandDealer>(FindObjectsInactive.Include));drawerView.SetReferenceMode(true);
  drawerView.SetTab(false);yield return null;CheckText(drawerView);Check(drawerView.Scroll.content.GetComponentsInChildren<Image>().Where(i=>i.name=="Rank artwork").All(i=>i.rectTransform.rect.height==40),"Drawer artwork reduced to 40 design units");Check(drawerView.Scroll.content.rect.height<3500,"Drawer rows compact");yield return Capture("drawer-cards");
  drawerView.SetTab(true);yield return null;CheckText(drawerView);yield return Capture("drawer-icons");drawerView.SuitsTab.onClick.Invoke();yield return null;CheckText(drawerView);yield return Capture("drawer-suits");
  Object.Destroy(host);view.gameObject.SetActive(true);view.SetTab(false);Check(GameSettings.IsAdvancedRule==initialMode,"Reference mode did not change match rules");
  File.WriteAllText(Root+"result.txt","PASS: Options and drawer Cards / Icons / Suits text visible and unclipped; compact card artwork and rows.");
 }
}
public sealed class CardGuideLayoutHost:MonoBehaviour{
 IEnumerator Start(){var work=CardGuideLayoutChecks.Run();while(true){object next;try{if(!work.MoveNext())break;next=work.Current;}catch(Exception e){File.WriteAllText(CardGuideLayoutChecks.Root+"result.txt","FAIL: "+e);Debug.LogException(e);yield break;}yield return next;}Destroy(gameObject);}
}
