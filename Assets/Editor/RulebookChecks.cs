using System;
using System.Collections;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object=UnityEngine.Object;

[InitializeOnLoad] public static class RulebookChecks
{
    public const string Root="C:/Users/misak/Documents/Codex/2026-10-23/new-chat/work/options-rulebook/";
    static bool running;
    static RulebookChecks(){EditorApplication.update+=Tick;EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredEditMode)running=false;};}
    static void Tick()
    {
        if(running||EditorApplication.isCompiling||EditorApplication.isUpdating||!File.Exists(Root+"request"))return;
        if(!EditorApplication.isPlaying){EditorApplication.isPaused=false;EditorApplication.isPlaying=true;return;}
        var nav=Object.FindFirstObjectByType<MenuScreenNavigation>();if(nav==null||Time.timeSinceLevelLoad<2)return;
        File.Delete(Root+"request");running=true;EditorApplication.isPaused=false;new GameObject("Options rulebook verification").AddComponent<RulebookCheckHost>();
    }
    static void Check(bool value,string message){if(!value)throw new Exception(message);}
    static IEnumerator Capture(string name){yield return new WaitForEndOfFrame();var image=ScreenCapture.CaptureScreenshotAsTexture();File.WriteAllBytes(Root+name+".png",image.EncodeToPNG());Object.Destroy(image);}
    public static IEnumerator Run()
    {
        File.WriteAllText(Root+"result.txt","RUNNING");var nav=Object.FindFirstObjectByType<MenuScreenNavigation>();bool mode=GameSettings.IsAdvancedRule;
        nav.GoTo(MenuScreenNavigation.Page.Options);while(nav.IsTransitioning)yield return null;yield return null;
        var library=Object.FindFirstObjectByType<OptionsLibraryView>();Check(library!=null&&library.CurrentView=="Index","Options index absent");
        var buttons=library.GetComponentsInChildren<Button>();Button rules=null,cards=null;foreach(var b in buttons){if(b.name=="Rulebook")rules=b;if(b.name=="Card List")cards=b;}
        Check(rules!=null&&cards!=null&&rules!=cards,"Separate entries missing");rules.onClick.Invoke();yield return null;Canvas.ForceUpdateCanvases();
        Check(library.CurrentView=="Rulebook"&&library.Document.language=="en"&&library.Document.sections.Length==9,"English chapters missing");
        int artCount=0,suitCount=0;foreach(var image in library.RuleScroll.content.GetComponentsInChildren<Image>())if(image.name=="Rank artwork"){artCount++;Check(image.sprite!=null&&image.rectTransform.rect.width>=42,"Card illustrations are missing or too small");}
        foreach(var image in library.RuleScroll.content.GetComponentsInChildren<RawImage>())if(image.name.StartsWith("Menu suit /")){suitCount++;Check(image.texture!=null,"Suit artwork missing");}
        Check(artCount==15&&suitCount==4,"Illustrated card and suit chapters incomplete");
        var icons=library.RuleScroll.content.Find("Illustrated icon rules");Check(icons!=null&&icons.childCount==5,"Five illustrated icon entries missing");
        Check(library.Document.sections[4].id=="walls"&&library.Document.sections[5].id=="keywords","Walls and icons must be separate chapters");
        Check(library.Document.sections[2].body.Contains("cannot return to an earlier step"),"Forward-only turn rule missing");
        Check(library.RuleScroll.GetComponentInParent<OptionsLibraryView>()!=null,"Reader absent");
        Check(CardReadinessSettings.Load().restDarkness>=.28f,"Rest lowlight not strengthened");
        library.RegularTab.onClick.Invoke();yield return null;Check(library.Regular&&library.CardList.Regular,"Regular reference tab not applied");
        bool extra=false;foreach(var t in library.RuleScroll.content.GetComponentsInChildren<Text>())if(t.transform.parent.name=="Card reference / joker"&&t.text.Contains("Extra Turn"))extra=true;
        Check(extra,"Regular Joker text missing from illustrated rules");
        library.CasualTab.onClick.Invoke();yield return null;Check(!library.Regular&&!library.CardList.Regular,"Casual reference tab not applied");
        var scroll=library.RuleScroll;Check(scroll.vertical&&!scroll.horizontal&&scroll.content.rect.height>scroll.viewport.rect.height*3,"Rulebook not scrollable");
        foreach(var text in scroll.content.GetComponentsInChildren<Text>())Check(text.preferredHeight<=text.rectTransform.rect.height+1,"Clipped text: "+text.name);
        Check(scroll.verticalNormalizedPosition>.99f,"Reader did not start at top");yield return Capture("rulebook-top");
        var illustrated=scroll.content.Find("Illustrated card rules") as RectTransform;scroll.verticalNormalizedPosition=1-Mathf.Clamp01(-illustrated.anchoredPosition.y/(scroll.content.rect.height-scroll.viewport.rect.height));yield return null;yield return Capture("illustrated-rulebook-cards");
        scroll.verticalNormalizedPosition=0;yield return null;
        Check(scroll.verticalNormalizedPosition<.01f,"Cannot reach final chapter");yield return Capture("rulebook-bottom");
        var back=library.transform.Find("Back").GetComponent<Button>();back.onClick.Invoke();Check(library.CurrentView=="Index"&&nav.CurrentPage==MenuScreenNavigation.Page.Options,"Back did not return to Options index");
        cards.onClick.Invoke();yield return null;Check(library.CardList.gameObject.activeInHierarchy&&!scroll.gameObject.activeInHierarchy,"Card list not independent");Check(library.CardList.VisibleEntryCount==15,"Card list missing ranks");yield return Capture("separate-card-list");
        library.RegularTab.onClick.Invoke();yield return null;Check(library.CardList.Regular&&library.CardList.SuitsTab.gameObject.activeInHierarchy,"Regular card list not selected");
        library.CardList.SuitsTab.onClick.Invoke();yield return null;Check(library.CardList.ShowingSuits,"Illustrated suit tab failed");yield return Capture("suit-images");
        back.onClick.Invoke();back.onClick.Invoke();while(nav.IsTransitioning)yield return null;Check(nav.CurrentPage==MenuScreenNavigation.Page.Main,"Cannot return to main menu");Check(GameSettings.IsAdvancedRule==mode,"Reader altered game mode");
        nav.GoTo(MenuScreenNavigation.Page.Options);while(nav.IsTransitioning)yield return null;library.OpenRulebook();
        File.WriteAllText(Root+"result.txt","PASS: expanded Options readers; 15 large card illustrations and 4 menu-suit images in rules; independent Casual/Regular tabs with correct Joker text; enlarged card list and suit diagram; measured unclipped text; scroll top/card chapter/bottom; back navigation; match mode unchanged.");
    }
}
public class RulebookCheckHost:MonoBehaviour
{
    IEnumerator Start(){var work=RulebookChecks.Run();while(true){bool next;try{next=work.MoveNext();}catch(Exception e){File.WriteAllText(RulebookChecks.Root+"result.txt","FAIL: "+e);break;}if(!next)break;yield return work.Current;}Destroy(gameObject);}
}
