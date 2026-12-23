using System;
using System.Collections;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

[InitializeOnLoad]
public static class CpuModeSelectionChecks
{
    const string Root="C:/Users/misak/Documents/Codex/2026-10-23/new-chat/work/cpu-modes/";
    static bool pending {get=>SessionState.GetBool("CpuModes.Pending",false);set=>SessionState.SetBool("CpuModes.Pending",value);}
    static CpuModeSelectionChecks(){EditorApplication.update+=Tick;}
    static void Tick()
    {
        if(EditorApplication.isCompiling||EditorApplication.isUpdating)return;
        if(File.Exists(Root+"request"))
        {SessionState.SetString("CpuModes.Case",File.ReadAllText(Root+"request").Trim());File.Delete(Root+"request");pending=true;EditorApplication.isPaused=false;
         if(!EditorApplication.isPlaying){SessionState.SetBool("CpuModes.OwnPlay",true);EditorApplication.isPlaying=true;return;}}
        if(!pending||!EditorApplication.isPlaying||Time.frameCount<4)return;
        pending=false;var go=new GameObject("CPU mode verification");Object.DontDestroyOnLoad(go);go.AddComponent<CpuModeCheckRunner>().StartCoroutine(Drive());
    }
    static void Require(bool condition,string message){if(!condition)throw new Exception(message);}
    static IEnumerator Drive()
    {
        Directory.CreateDirectory(Root);File.WriteAllText(Root+"result.txt","RUNNING");
        var check=Check();string error=null;
        while(true){bool more=false;try{more=check.MoveNext();}catch(Exception e){error=e.ToString();}if(!more||error!=null)break;yield return check.Current;}
        (check as IDisposable)?.Dispose();File.WriteAllText(Root+"result.txt",error==null?"PASS: "+SessionState.GetString("CpuModes.Case","")+"; UI availability, forbidden King/Casual, profile depths, aggressive/cautious board preferences, validated King policy, launch and rematch verified.":"FAIL: "+error);
        if(SessionState.GetBool("CpuModes.OwnPlay",false)){SessionState.SetBool("CpuModes.OwnPlay",false);EditorApplication.isPlaying=false;}
    }
    static float BoardScore(TCardEnemyAIBrain brain,int ownWalls,int foeWalls)
    {
        var flags=BindingFlags.NonPublic|BindingFlags.Instance;var type=typeof(TCardEnemyAIBrain);
        var stateType=type.GetNestedType("StrategicState",BindingFlags.NonPublic);var state=Activator.CreateInstance(stateType);
        stateType.GetField("ownWalls").SetValue(state,ownWalls);stateType.GetField("foeWalls").SetValue(state,foeWalls);
        var forecast=Activator.CreateInstance(type.GetNestedType("BattleForecast",BindingFlags.NonPublic),new object[]{null});
        return (float)type.GetMethod("ScoreAfterBattle",flags).Invoke(brain,new[]{state,forecast});
    }
    static void Screenshot(string file){var image=ScreenCapture.CaptureScreenshotAsTexture();File.WriteAllBytes(Root+file,image.EncodeToPNG());Object.Destroy(image);}
    static IEnumerator Check()
    {
        var old=CpuOpponentSettings.Selected;bool oldRule=GameSettings.IsAdvancedRule,oldTitle=TitleManager.isAdvancedRule;
        try
        {
            var parts=SessionState.GetString("CpuModes.Case","King Regular").Split(' ');
            var chosen=(CpuDifficulty)Enum.Parse(typeof(CpuDifficulty),parts[0]);bool regular=parts.Length<2||parts[1]=="Regular";
            float limit=Time.realtimeSinceStartup+15;MenuScreenNavigation nav=null;CpuModeSelectView selection=null;
            while(Time.realtimeSinceStartup<limit){nav=Object.FindFirstObjectByType<MenuScreenNavigation>();selection=Object.FindFirstObjectByType<CpuModeSelectView>(FindObjectsInactive.Include);if(nav!=null&&selection!=null)break;yield return null;}
            Require(nav!=null&&selection!=null,"CPU selection UI missing");nav.GoTo(MenuScreenNavigation.Page.ModeSelect);
            limit=Time.realtimeSinceStartup+4;while(nav.IsTransitioning&&Time.realtimeSinceStartup<limit)yield return null;
            Require(nav.CurrentPage==MenuScreenNavigation.Page.ModeSelect,"Mode screen did not open");
            if(SessionState.GetString("CpuModes.Case","")=="Jack Preview"){selection.SelectCpu(CpuDifficulty.Jack);yield return new WaitForSecondsRealtime(40);yield break;}
            var title=Object.FindFirstObjectByType<TitleManager>();var brain=Object.FindFirstObjectByType<TCardEnemyAIBrain>(FindObjectsInactive.Include);Require(brain!=null,"Match brain missing");
            foreach(CpuDifficulty cpu in Enum.GetValues(typeof(CpuDifficulty)))
            {
                selection.SelectCpu(cpu);Require((selection.CasualButton!=null)==(cpu!=CpuDifficulty.King),"Wrong Casual availability for "+cpu);Require(cpu==CpuDifficulty.King||selection.RegularButton.interactable,"Regular unavailable for "+cpu);
                brain.ApplyDifficulty(cpu);Require(brain.SearchDepth==(cpu==CpuDifficulty.Jack?2:cpu==CpuDifficulty.Queen?4:6),"Wrong search horizon for "+cpu);
                Require(CpuOpponentSettings.FromLegacy(CpuOpponentSettings.Legacy(cpu))==cpu,"Rematch mapping loses CPU rank");
                float attack=BoardScore(brain,2,3),defend=BoardScore(brain,4,4);
                if(cpu==CpuDifficulty.Jack)Require(attack>defend,"Jack does not favor wall pressure in the tradeoff");
                if(cpu==CpuDifficulty.Queen)Require(defend>attack,"Queen does not favor protecting two own walls");
                if(cpu==CpuDifficulty.King){Require(KingCpuPolicy.Version=="king-2026.12-selfplay-v2"&&brain.SearchDepth==6,"King policy was not loaded");Require(!brain.varyCloseDecisions&&brain.actionVarietyWindow==0&&brain.drawVarietyWindow==0,"King still uses randomized choices");}
            }
            selection.SetRules(CpuDifficulty.Jack,true);selection.SetRules(CpuDifficulty.Queen,false);selection.SelectCpu(CpuDifficulty.Jack);
            Require(selection.Regular&&!title.gameScreen.activeSelf,"Rule switch started a game or lost Jack's setting");
            var tiles=selection.GetComponentsInChildren<OpponentTileMotion>();Require(tiles.Length==3,"Expected three vertical opponent tiles");
            float previousY=float.PositiveInfinity,x=((RectTransform)tiles[0].transform).anchoredPosition.x;
            foreach(var tile in tiles){var rect=(RectTransform)tile.transform;Require(Mathf.Abs(rect.anchoredPosition.x-x)<.1f&&rect.anchoredPosition.y<previousY,"Opponent tiles are not vertical");previousY=rect.anchoredPosition.y;Require(tile.GetComponentInChildren<UnityEngine.UI.RawImage>().texture!=null,"Missing opponent silhouette");}
            var visual=(RectTransform)tiles[0].transform.Find("Tile and silhouette");var emblem=visual.GetComponentInChildren<UnityEngine.UI.RawImage>().rectTransform;var emblemPosition=emblem.anchoredPosition;
            tiles[0].OnPointerEnter(null);yield return new WaitForSecondsRealtime(.25f);
            Require(visual.anchoredPosition.y>8&&emblem.anchoredPosition==emblemPosition,"Tile and silhouette did not lift together");tiles[0].OnPointerExit(null);
            selection.SelectCpu(CpuDifficulty.King);nav.StartMatch(CpuDifficulty.King,false);yield return null;
            Require(!title.gameScreen.activeSelf&&selection.gameObject.activeInHierarchy,"Forbidden King/Casual started a match");
            selection.SelectCpu(chosen);yield return null;yield return new WaitForEndOfFrame();Screenshot(parts[0]+"-mode-select.png");
            selection.SetRules(chosen,regular);selection.PlayButton.onClick.Invoke();
            limit=Time.realtimeSinceStartup+15;while(!title.gameScreen.activeInHierarchy&&Time.realtimeSinceStartup<limit)yield return null;
            Require(title.gameScreen.activeInHierarchy,"Allowed match did not start");
            Require(GameSettings.IsAdvancedRule==regular&&TitleManager.isAdvancedRule==regular,"Selected rule was not applied");
            Require(brain.Difficulty==chosen,"Selected CPU was not applied to the live brain");
            foreach(var flow in Object.FindObjectsByType<GameFlowManager>(FindObjectsInactive.Include,FindObjectsSortMode.None))Require(flow.selectedDifficulty==CpuOpponentSettings.Legacy(chosen),"Difficulty did not reach match state");
            // Start an actual rematch, preserving rules and CPU rank across the scene reload.
            TitleManager.SetResultDestination(true,CpuOpponentSettings.Legacy(chosen));SceneManager.LoadScene(SceneManager.GetActiveScene().path);yield return null;
            limit=Time.realtimeSinceStartup+15;title=null;
            while(Time.realtimeSinceStartup<limit){title=Object.FindFirstObjectByType<TitleManager>();if(title!=null&&title.gameScreen.activeInHierarchy)break;yield return null;}
            Require(title!=null&&title.gameScreen.activeInHierarchy,"Rematch did not start");brain=Object.FindFirstObjectByType<TCardEnemyAIBrain>(FindObjectsInactive.Include);
            Require(brain.Difficulty==chosen&&GameSettings.IsAdvancedRule==regular,"Rematch changed CPU or rules");
        }
        finally{CpuOpponentSettings.Selected=old;GameSettings.IsAdvancedRule=oldRule;TitleManager.isAdvancedRule=oldTitle;Time.timeScale=1;}
    }
}
public sealed class CpuModeCheckRunner:MonoBehaviour{}

