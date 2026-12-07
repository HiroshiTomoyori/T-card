using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

[InitializeOnLoad]
public static class HandLimitIntegrationChecks
{
    const string Key="TCard.HandLimitIntegrationTest";
    const string Output="C:/Users/misak/Documents/Codex/2026-10-23/new-chat/outputs/hand-limit-integration";
    static bool launched,started;static double began;
    const BindingFlags Any=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
    static HandLimitIntegrationChecks(){EditorApplication.update+=Tick;}
    [MenuItem("Tools/T-card/Validate Hand Limit Integration %#F3",false,-17)]
    public static void Begin(){Directory.CreateDirectory(Output);File.WriteAllText(Output+"/result.txt","RUNNING");launched=started=false;began=EditorApplication.timeSinceStartup;SessionState.SetString(Key+".Started",began.ToString("R",System.Globalization.CultureInfo.InvariantCulture));SessionState.SetBool(Key,true);EditorApplication.isPaused=false;EditorApplication.isPlaying=true;}
    static void Tick(){
        if(!SessionState.GetBool(Key,false)||!EditorApplication.isPlaying||EditorApplication.isCompiling||started)return;
        double.TryParse(SessionState.GetString(Key+".Started","0"),System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out began);
        if(began>0&&EditorApplication.timeSinceStartup-began>100){Finish("FAIL: timed out waiting for opening hand");return;}
        var title=UnityEngine.Object.FindFirstObjectByType<TitleManager>();
        if(!launched&&title!=null&&title.difficultyScreen!=null&&title.difficultyScreen.activeInHierarchy){launched=true;title.SelectDifficulty();return;}
        var dealer=UnityEngine.Object.FindFirstObjectByType<HandDealer>();
        if(dealer==null||dealer.handArea==null||dealer.handArea.childCount==0||!dealer.IsOpeningDecisionReady)return;
        started=true;dealer.StartCoroutine(Guard(Run(dealer)));
    }
    static IEnumerator Guard(IEnumerator sequence){while(true){bool more;object current;try{more=sequence.MoveNext();current=more?sequence.Current:null;}catch(Exception e){Finish("FAIL: "+e);yield break;}if(!more)break;yield return current;}Finish("PASS: 9+2, 10+1, 10+2; incoming batch grouping; exact multi-selection; toggle and clear; no partial or duplicate confirmation; selected-card discard; timeout completes outstanding selection; window and incoming row geometry. Native runtime screenshots captured.");}
    static void Check(bool condition,string message){if(!condition)throw new Exception(message);}
    static object Field(object obj,string name)=>obj.GetType().GetField(name,Any).GetValue(obj);
    static List<CardController> Cards(HandDealer dealer)=>dealer.handArea.GetComponentsInChildren<CardController>().Where(c=>c.transform.parent==dealer.handArea).ToList();
    static IEnumerator Run(HandDealer dealer){
        var turn=dealer.turnManager;dealer.turnManager=null;typeof(HandDealer).GetMethod("CompleteOpeningSelection",Any).Invoke(dealer,null);dealer.turnManager=turn;turn.enabled=false;
        yield return null;
        var create=typeof(HandDealer).GetMethod("CreateHandCard",Any);
        var data=AssetDatabase.FindAssets("t:CardData",new[]{"Assets/CardData"}).Select(g=>AssetDatabase.LoadAssetAtPath<CardData>(AssetDatabase.GUIDToAssetPath(g))).Where(c=>c!=null&&c.artwork!=null).ToArray();Check(data.Length>=12,"Not enough card fixtures");
        int[] counts={9,10,10},added={2,1,2};
        for(int scenario=0;scenario<3;scenario++){
            dealer.CancelHandLimitForBattleEnd();foreach(var card in Cards(dealer))turn.DiscardPlayerHandCard(card);
            dealer.maxHandSize=99;for(int i=0;i<counts[scenario];i++)create.Invoke(dealer,new object[]{data[i]});
            yield return null;yield return null;dealer.maxHandSize=10;
            var incoming=new List<GameObject>();for(int i=0;i<added[scenario];i++)incoming.Add((GameObject)create.Invoke(dealer,new object[]{data[counts[scenario]+i]}));
            for(int frame=0;frame<180&&!dealer.IsHandLimitDecisionReady;frame++)yield return null;
            Check(dealer.IsHandLimitDecisionReady,"Choice did not open");Check(dealer.handArea.GetComponent<CanvasGroup>().alpha==0,"Underlying hand overlaps modal");Check(dealer.HandLimitIncomingCards.Count==added[scenario],"Incoming batch lost its first card");
            var body=(RectTransform)Field(turn,"handLimitChoiceBody");
            Check(body.GetComponentsInChildren<Button>().Count(b=>b.name=="Existing Hand Card")==counts[scenario],"Existing hand count inside window wrong");
            Check(body.GetComponentsInChildren<Button>().Count(b=>b.name=="Incoming Card")==added[scenario],"Incoming row count wrong");
            Check(body.Find("Incoming Cards")==null,"Incoming heading still present");
            foreach(var candidate in body.GetComponentsInChildren<Button>())
                if(candidate.name=="Incoming Card")Check(((RectTransform)candidate.transform).sizeDelta==new Vector2(132,202),"Incoming card was not enlarged");
            var surface=(RectTransform)body.Find("Hand Limit Window");Check(surface.sizeDelta==new Vector2(660,670),"Approved taller surface missing");
            var button=(Button)Field(turn,"handLimitConfirmButton");Check(!button.interactable,"Discard enabled without selection");
            var all=Cards(dealer);var manual=all[0].gameObject;int required=dealer.RequiredHandLimitDiscards;
            dealer.SelectHandLimitDiscardCard(manual);dealer.SelectHandLimitDiscardCard(manual);Check(dealer.SelectedHandLimitDiscardCards.Count==0,"Tap did not deselect");
            dealer.SelectHandLimitDiscardCard(manual);dealer.CancelHandLimitDiscardSelection();Check(dealer.SelectedHandLimitDiscardCards.Count==0&&!button.interactable,"Clear selection failed");
            dealer.SelectHandLimitDiscardCard(manual);
            if(required==2){dealer.ConfirmHandLimitDiscard();Check(dealer.IsHandLimitDecisionReady&&Cards(dealer).Count==12,"Partial selection committed");dealer.SelectHandLimitDiscardCard(incoming[incoming.Count-1]);}
            Check(button.interactable,"Discard not enabled at exact required count");
            Check(body.GetComponentsInChildren<Outline>().Count(o=>o.enabled)==required,"Selected highlights missing");
            var chosen=dealer.SelectedHandLimitDiscardCards.ToArray();
            yield return new WaitForEndOfFrame();ScreenCapture.CaptureScreenshot(Output+"/Runtime-"+counts[scenario]+"-plus-"+added[scenario]+".png");
            dealer.ConfirmHandLimitDiscard();dealer.ConfirmHandLimitDiscard();
            float finishBy=Time.realtimeSinceStartup+8f;while(dealer.IsHandLimitSelecting&&Time.realtimeSinceStartup<finishBy)yield return null;
            Check(!dealer.IsHandLimitSelecting&&!dealer.IsHandLimitDiscardRunning,"Choice did not finish; running="+dealer.IsHandLimitDiscardRunning+" cards="+Cards(dealer).Count);Check(Cards(dealer).Count==10,"Final hand not 10");Check(dealer.handArea.GetComponent<CanvasGroup>().alpha>0,"Hand stays hidden after choice");
            foreach(var card in chosen)Check(card==null||card.transform.parent!=dealer.handArea,"Selected card remained in hand");
        }
        foreach(var card in Cards(dealer))turn.DiscardPlayerHandCard(card);
        dealer.maxHandSize=99;for(int i=0;i<10;i++)create.Invoke(dealer,new object[]{data[i]});yield return null;yield return null;dealer.maxHandSize=10;
        create.Invoke(dealer,new object[]{data[10]});create.Invoke(dealer,new object[]{data[11]});
        for(int frame=0;frame<180&&!dealer.IsHandLimitDecisionReady;frame++)yield return null;
        var picked=Cards(dealer)[0].gameObject;dealer.SelectHandLimitDiscardCard(picked);dealer.ResolveHandLimitInactivity();
        float timeoutFinishBy=Time.realtimeSinceStartup+8f;while(dealer.IsHandLimitSelecting&&Time.realtimeSinceStartup<timeoutFinishBy)yield return null;
        Check(Cards(dealer).Count==10&&picked.transform.parent!=dealer.handArea,"Timeout did not preserve manual selection and fill missing discard");
    }
    static void Finish(string result){SessionState.SetBool(Key,false);File.WriteAllText(Output+"/result.txt",result);if(result.StartsWith("FAIL"))Debug.LogError(result);EditorApplication.isPlaying=false;}
}
