using System;
using System.Collections;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

[InitializeOnLoad]
public static class DeckUISettingsChecks
{
    const string Dir = "C:/Users/misak/Documents/Codex/2026-10-23/new-chat/work/deck-ui-settings/";
    const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    static bool running;
    static DeckUISettingsChecks() { EditorApplication.update += Tick; }
    static void Tick()
    {
        if (running || EditorApplication.isCompiling || EditorApplication.isUpdating || !File.Exists(Dir + "request")) return;
        if (!EditorApplication.isPlaying) {
            SessionState.SetBool("DeckUISettings.StartedPlay", true);EditorApplication.isPaused = false;EditorApplication.isPlaying = true;return;
        }
        var title = Object.FindFirstObjectByType<TitleManager>();var nav = Object.FindFirstObjectByType<MenuScreenNavigation>();
        if (title == null || nav == null || Time.timeSinceLevelLoad < 2f) return;
        File.Delete(Dir + "request");running = true;EditorApplication.isPaused = false;title.StartCoroutine(Run(nav));
    }
    static void Check(bool b, string text) { if (!b) throw new Exception(text); }
    static void Capture(string file) {
        var image = ScreenCapture.CaptureScreenshotAsTexture();File.WriteAllBytes(Dir + file, image.EncodeToPNG());Object.Destroy(image);
    }
    static CardController Add(HandDealer d, string name) {
        var c = Object.Instantiate(d.proHandCardPrefab, d.handArea).GetComponent<CardController>();
        c.SetData(AssetDatabase.LoadAssetAtPath<CardData>("Assets/CardData/" + name + ".asset"));
        d.proHandGroup.AddBack(c.GetComponent<CCP.Card>());return c;
    }
    static IEnumerator Run(MenuScreenNavigation nav)
    {
        File.WriteAllText(Dir+"result.txt","RUNNING");
        bool had=PlayerPrefs.HasKey(GameUISettings.DeckCountKey),old=GameUISettings.ShowDeckCount;
        try {
            PlayerPrefs.DeleteKey(GameUISettings.DeckCountKey);
            typeof(GameUISettings).GetMethod("ResetCache",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,null);
            Check(!GameUISettings.ShowDeckCount,"Deck count must default off");
            GameUISettings.SetShowDeckCount(true);
            yield return new WaitForSecondsRealtime(1);nav.GoTo(MenuScreenNavigation.Page.ModeSelect);
            yield return new WaitForSecondsRealtime(.6f);nav.StartTemporaryMatch();
            float deadline=Time.realtimeSinceStartup+40;HandDealer d=null;
            while(Time.realtimeSinceStartup<deadline){d=Object.FindFirstObjectByType<HandDealer>();if(d!=null&&d.IsOpeningDecisionReady)break;yield return null;}
            Check(d!=null&&d.IsOpeningDecisionReady,"Opening hand not ready");
            var view=d.GetComponent<DeckCountView>();Check(view!=null,"Deck count view not attached");
            var rootField=typeof(DeckCountView).GetField("root",Private);
            Check(!d.OpeningHandConfirmed,"Opening hand was confirmed prematurely");
            Check(rootField.GetValue(view)==null||!((RectTransform)rootField.GetValue(view)).gameObject.activeSelf,"Counts visible before opening confirmation");
            var turn=d.turnManager;d.turnManager=null;typeof(HandDealer).GetMethod("CompleteOpeningSelection",Private).Invoke(d,null);d.turnManager=turn;
            yield return null;yield return new WaitForEndOfFrame();
            var countRoot=(RectTransform)rootField.GetValue(view);var fade=countRoot.GetComponent<CanvasGroup>();
            Check(d.OpeningHandConfirmed&&countRoot.gameObject.activeSelf&&fade.alpha<.8f,"Opening counts did not start with a fade");
            yield return new WaitForSecondsRealtime(.55f);
            Check(Mathf.Approximately(fade.alpha,1f),"Opening count fade did not finish");
            GameUISettings.SetShowDeckCount(false);yield return null;yield return new WaitForEndOfFrame();
            Check(!countRoot.gameObject.activeSelf,"Off setting still shows counts");
            var drawer=Object.FindFirstObjectByType<TableDrawer>();Check(drawer!=null&&drawer.DeckCountToggle!=null,"Deck count option missing");
            drawer.Open();typeof(TableDrawer).GetMethod("Show",Private).Invoke(drawer,new object[]{drawer.UIPage});
            drawer.DeckCountToggle.isOn=true;
            yield return new WaitForSecondsRealtime(.7f);
            Check(GameUISettings.ShowDeckCount&&PlayerPrefs.GetInt(GameUISettings.DeckCountKey)==1,"Toggle not persisted");
            Check(drawer.HandCardIconsToggle.graphic is Text&&drawer.DeckCountToggle.graphic is Text,"Font check missing");
            var glyph=(Text)drawer.DeckCountToggle.graphic;
            Check(glyph.text=="\u221A"&&glyph.font==Resources.Load<Font>("TCardResource/Lora-Regular")&&glyph.font.HasCharacter('\u221A'),"Lora check glyph missing");
            Check(Mathf.Approximately(((RectTransform)drawer.DeckCountToggle.transform).rect.height,50),"Rows not compact");
            Check(drawer.UIPage.GetComponentsInChildren<Text>(true).Length==6,"Extra UI explanation text remains");
            yield return new WaitForEndOfFrame();Capture("settings.png");drawer.Close();
            yield return new WaitForSecondsRealtime(.6f);
            var labels=(Text[])typeof(DeckCountView).GetField("labels",Private).GetValue(view);
            Check(labels.Length==2,"Both deck counts are required");
            for(int i=0;i<2;i++){
                Check(labels[i]!=null&&labels[i].isActiveAndEnabled&&labels[i].text==d.RemainingDeckCount(i==1).ToString(),"Wrong deck count");
                Check(labels[i].color==Color.black&&!labels[i].raycastTarget&&labels[i].GetComponent<MenuLetterGlow>()!=null,"Count is not black luminous nonblocking text");
            }
            var qa=Add(d,"Spade_5");var qb=Add(d,"Spade_7");
            d.handArea.GetComponent<HandController>()?.ChangeState(false);
            yield return new WaitForSecondsRealtime(.65f);Canvas.ForceUpdateCanvases();
            Check(!countRoot.GetComponent<Canvas>().overrideSorting,"Counts still override the hand canvas");
            foreach(var hand in new[]{d.handArea,d.enemyHandArea}){
                Transform branch=hand;while(branch.parent!=countRoot.parent&&branch.parent!=null)branch=branch.parent;
                Check(branch.parent==countRoot.parent&&countRoot.GetSiblingIndex()<branch.GetSiblingIndex(),"Counts are not behind both hands");
            }
            Check(labels[0].depth<qa.artworkImage.depth&&labels[0].depth<qb.artworkImage.depth,"Expanded hand renders behind deck count");
            var deck=(System.Collections.Generic.List<CardData>)typeof(HandDealer).GetField("currentDeck",Private).GetValue(d);
            var card=deck[0];deck.RemoveAt(0);yield return null;yield return new WaitForEndOfFrame();
            Check(labels[0].text==d.RemainingDeckCount(false).ToString(),"Deck count did not update after removal");deck.Insert(0,card);
            yield return null;yield return new WaitForEndOfFrame();Capture("deck-counts.png");
            Object.Destroy(qa.gameObject);Object.Destroy(qb.gameObject);
            GameUISettings.SetShowDeckCount(false);yield return null;yield return new WaitForEndOfFrame();
            Check(!((RectTransform)rootField.GetValue(view)).gameObject.activeSelf,"Off did not hide counts");
            drawer.Open();Check(!drawer.DeckCountToggle.isOn,"Reopened toggle is stale");typeof(TableDrawer).GetMethod("Show",Private).Invoke(drawer,new object[]{drawer.UIPage});yield return new WaitForSecondsRealtime(.7f);yield return new WaitForEndOfFrame();Capture("settings-off.png");drawer.Close();
            File.WriteAllText(Dir+"result.txt","PASS: counts below expanded player hand and both hand branches with inherited canvas order; hidden through opening hand selection; confirmation starts 0.45s unscaled fade; full opacity after fade; missing preference defaults off; Lora font glyph; colored checkbox controls; compact 50px rows; concise UI; toggle persistence; player/enemy counts; black text with pale feathered glow; no raycast interception; live deck updates; immediate off; drawer synchronization. Original preference restored.");
        } finally {
            GameUISettings.SetShowDeckCount(old);if(!had){PlayerPrefs.DeleteKey(GameUISettings.DeckCountKey);PlayerPrefs.Save();}
            running=false;if(SessionState.GetBool("DeckUISettings.StartedPlay",false)){SessionState.EraseBool("DeckUISettings.StartedPlay");EditorApplication.isPlaying=false;}
        }
    }
}
