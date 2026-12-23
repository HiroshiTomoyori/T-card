using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object=UnityEngine.Object;

[InitializeOnLoad]
public static class ReverseCardGeometryChecks
{
    const string Root="C:/Users/misak/Documents/Codex/2026-10-23/new-chat/work/reverse-geometry/";
    static ReverseCardGeometryChecks(){EditorApplication.update+=Tick;}
    static void Tick()
    {
        if(EditorApplication.isCompiling||EditorApplication.isUpdating)return;
        if(File.Exists(Root+"request")){File.Delete(Root+"request");SessionState.SetBool("ReverseGeometry.Pending",true);SessionState.SetBool("ReverseGeometry.OwnPlay",!EditorApplication.isPlaying);if(!EditorApplication.isPlaying){EditorApplication.isPlaying=true;return;}}
        if(!SessionState.GetBool("ReverseGeometry.Pending",false)||!EditorApplication.isPlaying||Time.frameCount<4)return;
        SessionState.SetBool("ReverseGeometry.Pending",false);new GameObject("Reverse geometry runner").AddComponent<ReverseGeometryRunner>().StartCoroutine(Run());
    }
    static IEnumerator Run()
    {
        File.WriteAllText(Root+"result.txt","RUNNING");var check=Check();string error=null;
        var stack=new System.Collections.Generic.Stack<IEnumerator>();stack.Push(check);
        while(stack.Count>0){bool more=false;object value=null;try{more=stack.Peek().MoveNext();if(more)value=stack.Peek().Current;}catch(Exception e){error=e.ToString();}if(error!=null)break;if(!more){(stack.Pop() as IDisposable)?.Dispose();continue;}if(value is IEnumerator nested)stack.Push(nested);else yield return value;}
        while(stack.Count>0)(stack.Pop() as IDisposable)?.Dispose();
        File.WriteAllText(Root+"result.txt",error??"PASS: actual enemy Reverse Joker prefab retains portrait geometry, including delayed arrival after destruction; Reverse Queen also verified.");
        if(SessionState.GetBool("ReverseGeometry.OwnPlay",false))EditorApplication.isPlaying=false;
    }
    static RectTransform Area(Transform parent,string name){var go=new GameObject(name,typeof(RectTransform));go.transform.SetParent(parent,false);return (RectTransform)go.transform;}
    static CardData Data(string name)=>AssetDatabase.LoadAssetAtPath<CardData>("Assets/CardData/"+name+".asset");
    static IEnumerator Check()
    {
        var sceneRoots=UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects().Where(x=>x.activeSelf&&x.name!="Reverse geometry runner").ToArray();foreach(var go in sceneRoots)go.SetActive(false);
        GameObject host=null;
        try{
            host=new GameObject("Reverse geometry fixture",typeof(RectTransform),typeof(Canvas));host.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;
            var manager=host.AddComponent<TurnManager>();manager.enabled=false;
            manager.playerBattleArea=Area(host.transform,"Player field");manager.enemyBattleArea=Area(host.transform,"Enemy field");manager.enemyBattleArea.gameObject.AddComponent<BattleAreaLayout>();
            manager.playerGraveyard=Area(host.transform,"Player discard");manager.enemyGraveyard=Area(host.transform,"Enemy discard");
            var dealer=host.AddComponent<HandDealer>();dealer.enabled=false;dealer.turnManager=manager;manager.handDealer=dealer;
            dealer.handArea=Area(host.transform,"Hand");dealer.enemyWallArea=Area(host.transform,"Enemy walls");dealer.wallArea=Area(host.transform,"Walls");
            dealer.cardPrefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/CardPrefab.prefab");
            var effects=host.AddComponent<CardEffectManager>();
            var resolve=typeof(HandDealer).GetMethod("ResolveBrokenEnemyReverse",BindingFlags.Instance|BindingFlags.NonPublic);
            for(int scenario=0;scenario<3;scenario++){
                foreach(var area in new[]{manager.playerBattleArea,manager.enemyBattleArea})foreach(var card in area.GetComponentsInChildren<CardController>())Object.DestroyImmediate(card.gameObject);
                if(scenario==1){var victim=Object.Instantiate(dealer.cardPrefab,manager.playerBattleArea);((RectTransform)victim.transform).sizeDelta=dealer.handCardSize;victim.GetComponent<CardController>().SetData(Data("Heart_K"));victim.GetComponent<CardDrag>().enabled=false;}
                var data=Data(scenario==2?"Club_Q":"Joker_1");
                yield return (IEnumerator)resolve.Invoke(dealer,new object[]{data,null});
                yield return new WaitForSecondsRealtime(.6f);
                var result=manager.enemyBattleArea.GetComponentsInChildren<CardController>().Single(c=>c.data==data);
                var art=result.artworkImage.rectTransform;var ratio=art.rect.width/art.rect.height;
                if(!float.IsFinite(ratio)||ratio<.5f||ratio>.85f)throw new Exception("Collapsed Reverse artwork in scenario "+scenario+": "+art.rect);
                var corners=new Vector3[4];art.GetWorldCorners(corners);if(Vector3.Distance(corners[0],corners[3])<30)throw new Exception("Reverse card displayed as a line");
                if(result.GetComponent<JokerArrivalPresentation>()!=null)throw new Exception("Joker arrival did not finish");
                Canvas.ForceUpdateCanvases();yield return new WaitForEndOfFrame();var shot=ScreenCapture.CaptureScreenshotAsTexture();File.WriteAllBytes(Root+"scenario-"+scenario+".png",shot.EncodeToPNG());Object.Destroy(shot);
            }
        }finally{if(host!=null)Object.DestroyImmediate(host);foreach(var go in sceneRoots)if(go!=null)go.SetActive(true);Time.timeScale=1;}
    }
}
public sealed class ReverseGeometryRunner:MonoBehaviour{}
