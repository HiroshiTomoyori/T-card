using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class CardFitAudit
{
    const string Root="C:/Users/misak/Documents/Codex/2026-10-23/new-chat/work/card-fit/";
    static bool running;
    static CardFitAudit(){EditorApplication.update+=Tick;}
    static void Tick()
    {
        if(!File.Exists(Root+"request")||running||EditorApplication.isCompiling||EditorApplication.isUpdating)return;
        if(!EditorApplication.isPlaying){EditorApplication.isPlaying=true;return;}
        var nav=Object.FindFirstObjectByType<MenuScreenNavigation>();var title=Object.FindFirstObjectByType<TitleManager>();
        if(nav==null||title==null||!title.difficultyScreen.activeInHierarchy)return;
        running=true;File.Delete(Root+"request");title.StartCoroutine(Run(nav));
    }
    static IEnumerator Run(MenuScreenNavigation nav)
    {
        yield return new WaitForSecondsRealtime(1);nav.GoTo(MenuScreenNavigation.Page.ModeSelect);yield return new WaitForSecondsRealtime(1);nav.StartTemporaryMatch();
        for(int n=0;n<90;n++){yield return new WaitForSecondsRealtime(1);var layouts=Object.FindObjectsByType<WallAreaLayout>(FindObjectsSortMode.None);bool ready=layouts.Length>=2;foreach(var a in layouts)ready&=!a.IsAnimating&&a.GetComponentsInChildren<CardController>().Length>=5;if(ready)break;}
        var lines=new List<string>();
        foreach(var area in Object.FindObjectsByType<WallAreaLayout>(FindObjectsSortMode.None))
        {
            lines.Add(area.name+" configured="+area.CardSize);
            var cards=new List<CardController>(area.GetComponentsInChildren<CardController>());cards.Sort((a,b)=>a.transform.position.x.CompareTo(b.transform.position.x));
            foreach(var c in cards){var rt=c.artworkImage.rectTransform;var pts=new Vector3[4];rt.GetWorldCorners(pts);lines.Add(c.name+" root="+((RectTransform)c.transform).rect.size+" scale="+c.transform.localScale+" art="+rt.rect.size+" artScale="+rt.localScale+" rotation="+rt.eulerAngles+" worldWidth="+Vector3.Distance(pts[0],pts[3])+" preserve="+c.artworkImage.preserveAspect+" sprite="+c.artworkImage.sprite.name);}
        }
        File.WriteAllLines(Root+"wall-audit.txt",lines);ScreenCapture.CaptureScreenshot(Root+"match.png");
    }
}
