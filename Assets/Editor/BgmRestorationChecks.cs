using System;
using System.Collections;
using System.IO;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class BgmRestorationChecks
{
    const string Root="C:/Users/misak/Documents/Codex/2026-10-23/new-chat/work/bgm-playback/";
    static bool running;
    static BgmRestorationChecks(){EditorApplication.update+=Tick;EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredEditMode)running=false;};}
    static void Tick()
    {
        if(running||EditorApplication.isCompiling||EditorApplication.isUpdating||!File.Exists(Root+"request"))return;
        if(!EditorApplication.isPlaying){EditorApplication.isPaused=false;EditorApplication.isPlaying=true;return;}
        var nav=UnityEngine.Object.FindFirstObjectByType<MenuScreenNavigation>();if(nav==null)return;
        running=true;EditorApplication.isPaused=false;File.Delete(Root+"request");nav.StartCoroutine(Run(nav));
    }
    static IEnumerator Run(MenuScreenNavigation nav)
    {
        File.WriteAllText(Root+"result.txt","RUNNING");
        yield return new WaitForSecondsRealtime(.7f);
        nav.GoTo(MenuScreenNavigation.Page.ModeSelect);while(nav.IsTransitioning)yield return null;
        nav.StartTemporaryMatch();
        float deadline=Time.realtimeSinceStartup+60;
        HandDealer dealer=null;
        while(Time.realtimeSinceStartup<deadline){dealer=UnityEngine.Object.FindFirstObjectByType<HandDealer>();if(dealer!=null&&dealer.bgmSource!=null&&dealer.bgmSource.isPlaying)break;yield return null;}
        string failure=null;
        if(dealer==null||dealer.bgmSource==null||!dealer.bgmSource.isPlaying)failure="Match music did not begin";
        else if(AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(dealer.bgmSource.clip))!="1d67d095c4a0e424fb2bee7db61fa7a1")failure="Wrong playing track: "+dealer.bgmSource.clip?.name;
        if(failure!=null){File.WriteAllText(Root+"result.txt","FAIL: "+failure);yield break;}
        yield return new WaitForSecondsRealtime(2);
        File.WriteAllText(Root+"result.txt","PASS: actual Casual match source is playing "+AssetDatabase.GetAssetPath(dealer.bgmSource.clip)+"; time="+dealer.bgmSource.time+"; sourceVolume="+dealer.bgmSource.volume+"; BGMSetting="+GameAudioSettings.BGM);
    }
}
