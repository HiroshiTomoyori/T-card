using System.Collections;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

[InitializeOnLoad]
public static class CustomizePreviewCheck
{
    const string Root="C:/Users/misak/Documents/Codex/2026-10-23/new-chat/work/customize/";
    const string Key="TCard.CustomizePreview.Once";
    static bool running;
    static CustomizePreviewCheck(){EditorApplication.update+=Tick;}
    [MenuItem("Tools/T-card/Check Customize Screen")]
    public static void Begin(){SessionState.SetBool(Key,true);running=false;EditorApplication.isPaused=false;EditorApplication.isPlaying=true;}
    static void Tick()
    {
        if(!File.Exists(Root+"preview.request")&&!SessionState.GetBool(Key,false))return;
        if(EditorApplication.isCompiling||EditorApplication.isUpdating)return;
        if(!EditorApplication.isPlaying){if(File.Exists(Root+"preview.request"))File.Delete(Root+"preview.request");Begin();return;}
        if(running)return;
        var title=Object.FindFirstObjectByType<TitleManager>();var nav=Object.FindFirstObjectByType<MenuScreenNavigation>();
        if(title==null||nav==null||title.difficultyScreen==null||!title.difficultyScreen.activeInHierarchy)return;
        running=true;SessionState.SetBool(Key,false);title.StartCoroutine(Check(nav));
    }
    static IEnumerator Check(MenuScreenNavigation nav)
    {
        yield return new WaitForSecondsRealtime(1);
        nav.GoTo(MenuScreenNavigation.Page.Customize);
        yield return new WaitForSecondsRealtime(1);
        var ui=Object.FindFirstObjectByType<CustomizeScreen>();
        if(ui==null){File.WriteAllText(Root+"preview-result.txt","FAIL: Customize not visible");yield break;}
        ui.SelectCategory(1);yield return null;
        ScreenCapture.CaptureScreenshot(Root+"customize-live.png");
        // Save/readback check restores the user's original choices immediately.
        bool hadBg=PlayerPrefs.HasKey(MatchCosmetics.BackgroundKey),hadBack=PlayerPrefs.HasKey(MatchCosmetics.BackKey);
        int bg=PlayerPrefs.GetInt(MatchCosmetics.BackgroundKey),back=PlayerPrefs.GetInt(MatchCosmetics.BackKey);
        bool passed=false;
        try
        {
            if(MatchCosmetics.Background==1){Click(ui,"Crimson City");Click(ui,"Apply");}
            Click(ui,"Mist Labyrinth");yield return null;
            ScreenCapture.CaptureScreenshot(Root+"customize-field.png");
            Click(ui,"Apply");yield return null;
            Click(ui,"Pastel Beach");yield return null;Click(ui,"Apply");yield return null;
            ScreenCapture.CaptureScreenshot(Root+"customize-pastel-beach.png");yield return new WaitForSecondsRealtime(.2f);
            ui.SelectCategory(0);yield return null;
            if(MatchCosmetics.Back==1){Click(ui,"Crimson Diamond");Click(ui,"Apply");}
            Click(ui,"Emerald Gem");yield return null;
            ScreenCapture.CaptureScreenshot(Root+"customize-back.png");
            Click(ui,"Apply");yield return null;
            var title=Object.FindFirstObjectByType<TitleManager>();
            MatchCosmetics.Apply(title.gameScreen);
            passed=MatchCosmetics.Background==3&&MatchCosmetics.Back==1;
            foreach(var dealer in title.gameScreen.GetComponentsInChildren<HandDealer>(true))passed&=dealer.cardBackSprite==MatchCosmetics.BackSprite(1)&&(dealer.enemyDeckImage==null||dealer.enemyDeckImage.sprite==MatchCosmetics.BackSprite(1));
            foreach(var field in title.gameScreen.GetComponentsInChildren<LoopingGameBackground>(true))passed&=field.Player==null&&field.GetComponent<Image>().sprite==MatchCosmetics.BackgroundSprite(3)&&field.GetComponent<Image>().enabled;
        }
        finally{if(hadBg)PlayerPrefs.SetInt(MatchCosmetics.BackgroundKey,bg);else PlayerPrefs.DeleteKey(MatchCosmetics.BackgroundKey);if(hadBack)PlayerPrefs.SetInt(MatchCosmetics.BackKey,back);else PlayerPrefs.DeleteKey(MatchCosmetics.BackKey);PlayerPrefs.Save();}
        MatchCosmetics.Apply(Object.FindFirstObjectByType<TitleManager>().gameScreen);
        ui.SelectCategory(0);yield return null;Click(ui,"Emerald Gem");
        ui.SelectCategory(2);yield return null;if(ui.GetComponentsInChildren<Text>().Length==0)throw new System.Exception("Missing menu category");ui.SelectCategory(3);yield return null;ui.SelectCategory(0);yield return null;
        File.WriteAllText(Root+"preview-result.txt",passed?"PASS: Pastel Beach selectable, previewed and applied as static match background; live selection and APPLY buttons, independent persistence, new back on dealer and enemy deck, static match backdrop replaces video, original settings restored.":"FAIL: cosmetics integration");
    }
    static void Click(CustomizeScreen ui,string label)
    {
        foreach(var text in ui.GetComponentsInChildren<Text>())if(text.text==label){var button=text.GetComponentInParent<Button>();if(button!=null&&button.interactable){button.onClick.Invoke();return;}}
        throw new System.Exception("Missing enabled customization button: "+label);
    }
}
