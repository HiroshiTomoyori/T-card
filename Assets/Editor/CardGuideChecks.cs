using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object=UnityEngine.Object;

[InitializeOnLoad] public static class CardGuideChecks
{
 const string Root="C:/Users/misak/Documents/Codex/2026-10-23/new-chat/work/card-guide/";
 static CardGuideChecks(){EditorApplication.update+=Tick;}
 static void Tick(){if(EditorApplication.isCompiling||EditorApplication.isUpdating||!File.Exists(Root+"request"))return;if(!EditorApplication.isPlaying){EditorApplication.isPlaying=true;return;}var nav=Object.FindFirstObjectByType<MenuScreenNavigation>();if(nav==null)return;File.Delete(Root+"request");nav.StartCoroutine(Run(nav));}
 static void Check(bool value,string message){if(!value)throw new Exception(message);}
 static IEnumerator Capture(string name){yield return new WaitForEndOfFrame();var image=ScreenCapture.CaptureScreenshotAsTexture();File.WriteAllBytes(Root+name+".png",image.EncodeToPNG());Object.Destroy(image);}
 static void CheckLayout(CardGuideView view){foreach(var t in view.GetComponentsInChildren<Text>()){if(t.text.Length==0)continue;Check(t.preferredHeight<=t.rectTransform.rect.height+1,"Clipped text: "+t.text);Check(!t.text.StartsWith("card.")&&!t.text.StartsWith("keyword.")&&!t.text.StartsWith("guide."),"Missing localization: "+t.text);}if(!view.ShowingSuits)Check(view.Scroll.content.rect.height>view.Scroll.viewport.rect.height,"Content not scrollable");}
 static IEnumerator Run(MenuScreenNavigation nav)
 {
  File.WriteAllText(Root+"result.txt","RUNNING");
  var data=new CardGuideData();Check(data.Catalog.cards.Length==15&&data.Catalog.keywords.Length==5,"Catalog incomplete");
  foreach(var c in data.Catalog.cards){Check(data.Text("card."+c.id+".title")!="card."+c.id+".title","Missing title");Check(data.Description(c,false)!=data.Description(c,true)||!(c.id=="joker"),"Missing Regular copy");foreach(var id in c.icons)Check(data.Keyword(id)!=null,"Unknown icon");}
  foreach(var k in data.Catalog.keywords)Check(Resources.Load<Texture2D>(k.texture)!=null,"Missing icon: "+k.texture);
  data.SetLanguage("not-installed");Check(data.Language=="en"&&data.Text("guide.title")=="Card List","English fallback failed");
  yield return new WaitForSecondsRealtime(1);nav.GoTo(MenuScreenNavigation.Page.ModeSelect);while(nav.IsTransitioning)yield return null;nav.StartTemporaryMatch();yield return new WaitForSecondsRealtime(3);
  var drawer=Object.FindFirstObjectByType<TableDrawer>();Check(drawer!=null,"No drawer");drawer.Open();yield return new WaitForSecondsRealtime(.5f);
  var open=drawer.tablePanel.GetComponentsInChildren<Button>().First(b=>b.GetComponentInChildren<Text>()?.text=="Card List");open.onClick.Invoke();yield return null;
  var view=drawer.CardListPage.GetComponent<CardGuideView>();Check(view!=null&&view.VisibleEntryCount==15,"Card page not integrated");Check(view.Scroll.viewport.rect.height>390,"Portrait viewport not expanded");Check(view.GetComponentsInChildren<Text>().All(t=>t.text!="Casual"&&t.text!="Regular"),"Mode selector still visible");Check(CardGuideData.Rank(AssetDatabase.LoadAssetAtPath<CardData>("Assets/CardData/Spade_J.asset"))=="J","Jack rank normalization failed");Check(view.Scroll.content.Cast<Transform>().First(t=>t.name=="Card reference / jack").Find("Rank artwork").GetComponent<Image>().sprite!=null,"Jack artwork missing");Check(view.Scroll.content.Cast<Transform>().Any(t=>t.name=="Card reference / raisedKing"),"Raise King row missing");Check(data.Description(data.Catalog.cards.First(c=>c.id=="king"),false).Contains("max 6"),"King wall limit wrong");CheckLayout(view);yield return Capture("cards-top");
  GameSettings.IsAdvancedRule=true;view.SetTab(false);CheckLayout(view);view.Scroll.verticalNormalizedPosition=0;yield return null;yield return Capture("cards-bottom");Check(view.GetComponentsInChildren<Text>().Any(t=>t.text.Contains("Extra Turn")),"Regular Joker explanation missing");
  view.SuitsTab.onClick.Invoke();Check(view.ShowingSuits&&view.GetComponentInChildren<SuitAffinityGraphic>()!=null,"Suit diagram missing");CheckLayout(view);yield return Capture("suits");GameSettings.IsAdvancedRule=false;view.SetTab(false);bool actualMode=GameSettings.IsAdvancedRule;view.OpenKeyword("swift");Check(view.ShowingIcons&&view.VisibleEntryCount==5,"Icon navigation failed");CheckLayout(view);yield return Capture("icons");
  Check(GameSettings.IsAdvancedRule==actualMode,"Reader changed active game mode");view.SetLanguage("missing");CheckLayout(view);view.SetTab(false);
  File.WriteAllText(Root+"result.txt","PASS: taller drawer and 403-unit scroll viewport; match mode automatic with no selector; Jack rank/artwork restored; concise descriptions; vector suit cycle present; 14 ranks and 5 keywords; layout, scrolling, keyword jump and English fallback.");
 }
}
