using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

// Explicit request only: does not run while editing or during normal matches.
[InitializeOnLoad]
public static class KingCpuChecks
{
    const string Root="C:/Users/misak/Documents/Codex/2026-10-23/new-chat/work/king-cpu-lab/";
    const BindingFlags Private=BindingFlags.NonPublic|BindingFlags.Instance;
    static bool pending;
    static KingCpuChecks(){EditorApplication.update+=Tick;}
    static void Tick()
    {
        if(EditorApplication.isCompiling||EditorApplication.isUpdating)return;
        if(File.Exists(Root+"unity-request"))
        {
            File.Delete(Root+"unity-request");pending=true;
            SessionState.SetBool("KingChecks.OwnPlay",!EditorApplication.isPlaying);
            if(!EditorApplication.isPlaying){SessionState.SetBool("KingChecks.Pending",true);EditorApplication.isPlaying=true;return;}
        }
        if(SessionState.GetBool("KingChecks.Pending",false)){pending=true;SessionState.SetBool("KingChecks.Pending",false);}
        if(!pending||!EditorApplication.isPlaying||Time.frameCount<4)return;
        pending=false;var go=new GameObject("King CPU test runner");go.AddComponent<KingCpuCheckRunner>().StartCoroutine(Drive(go));
    }
    static void Check(bool yes,string message){if(!yes)throw new Exception(message);}
    static void Set(object obj,string name,object value)=>obj.GetType().GetField(name,Private).SetValue(obj,value);
    static Transform Area(Transform root,string name){var go=new GameObject(name,typeof(RectTransform));go.transform.SetParent(root,false);return go.transform;}
    static CardData Data(string name){var data=AssetDatabase.LoadAssetAtPath<CardData>("Assets/CardData/"+name+".asset");if(data==null)throw new Exception("Missing test card asset: "+name);return data;}
    static CardController Card(Transform root,CardData data){var go=new GameObject(data.cardName,typeof(RectTransform));go.transform.SetParent(root,false);var c=go.AddComponent<CardController>();c.SetData(data);return c;}
    static IEnumerator Drive(GameObject runner)
    {
        File.WriteAllText(Root+"unity-result.txt","RUNNING");
        string failure=null;var stack=new Stack<IEnumerator>();stack.Push(Run());
        float deadline=Time.realtimeSinceStartup+120;
        while(stack.Count>0)
        {
            if(Time.realtimeSinceStartup>deadline){failure="Timeout / unresolved presentation sequence";break;}
            bool next=false;object current=null;
            try{next=stack.Peek().MoveNext();if(next)current=stack.Peek().Current;}
            catch(Exception e){failure=e.ToString();break;}
            if(!next){(stack.Pop() as IDisposable)?.Dispose();continue;}
            if(current is IEnumerator nested)stack.Push(nested);else yield return current;
        }
        while(stack.Count>0)(stack.Pop() as IDisposable)?.Dispose();
        if(failure!=null)File.WriteAllText(Root+"unity-result.txt","FAIL: "+failure);
        if(SessionState.GetBool("KingChecks.OwnPlay",false)){SessionState.SetBool("KingChecks.OwnPlay",false);EditorApplication.isPlaying=false;}
        else Object.Destroy(runner);
    }
    static IEnumerator Run()
    {
        var roots=SceneManager.GetActiveScene().GetRootGameObjects().Where(x=>x.name!="King CPU test runner"&&x.activeSelf).ToArray();
        foreach(var root in roots)root.SetActive(false);
        GameObject fixture=null;bool oldRule=GameSettings.IsAdvancedRule;
        try
        {
            fixture=new GameObject("Isolated King CPU verification");
            var brain=fixture.AddComponent<TCardEnemyAIBrain>();brain.showDecisionLog=false;brain.ApplyDifficulty(CpuDifficulty.King);
            var manager=fixture.AddComponent<TurnManager>();manager.enabled=false;manager.enemyAIBrain=brain;
            manager.playerBattleArea=Area(fixture.transform,"Player field");manager.enemyBattleArea=Area(fixture.transform,"CPU field");
            manager.playerGraveyard=Area(fixture.transform,"Player discard");manager.enemyGraveyard=Area(fixture.transform,"CPU discard");
            var dealer=fixture.AddComponent<HandDealer>();dealer.enabled=false;dealer.turnManager=manager;manager.handDealer=dealer;
            dealer.handArea=Area(fixture.transform,"Player hand");dealer.enemyWallArea=Area(fixture.transform,"CPU walls");dealer.wallArea=Area(fixture.transform,"Player walls");
            dealer.cardPrefab=new GameObject("Test card template",typeof(RectTransform),typeof(CardController));dealer.cardPrefab.transform.SetParent(fixture.transform,false);dealer.cardPrefab.SetActive(false);
            // The live prefab is active; keep it outside the field and activate just before placement.
            dealer.cardPrefab.SetActive(true);dealer.SuppressAttackWallSlash=true;
            var effect=fixture.AddComponent<CardEffectManager>();effect.nineEffectDuration=.5f;
            var assets=AssetDatabase.FindAssets("t:CardData",new[]{"Assets/CardData"}).Select(AssetDatabase.GUIDToAssetPath).Select(AssetDatabase.LoadAssetAtPath<CardData>).Where(x=>x!=null).OrderBy(x=>x.cardName).ToArray();
            var samples=assets.Select(x=>Card(fixture.transform,x)).ToArray();
            var live=typeof(TurnManager).GetMethod("CompareBattleCards",Private);var model=typeof(TCardEnemyAIBrain).GetMethod("BattleOutcome",Private);int comparisons=0;
            foreach(bool regular in new[]{false,true})
            {
                GameSettings.IsAdvancedRule=regular;
                foreach(var a in samples)foreach(var b in samples)
                {int expected=(int)live.Invoke(manager,new object[]{a,b});int actual=(int)model.Invoke(brain,new object[]{a.data,b.data});Check(expected==actual,"Combat mismatch "+regular+" "+a.data.cardName+" / "+b.data.cardName);comparisons++;}
            }
            foreach(var c in samples)Object.DestroyImmediate(c.gameObject);
            GameSettings.IsAdvancedRule=true;
            var seven=Card(manager.playerBattleArea,Data("Spade_7"));var two=Card(manager.enemyBattleArea,Data("Club_2"));
            var guards=new List<CardController>{two};
            Check(brain.SelectBestBlocker(seven,guards,0,new[]{seven},guards,5)==two,"CPU surrendered with a legal zero-Wall guard");
            var eight=Card(manager.enemyBattleArea,Data("Club_8"));eight.Tap();
            var selected=typeof(TurnManager).GetMethod("SelectEnemyBlocker",Private).Invoke(manager,new object[]{seven,eight});
            Check(selected==null||selected is CardController,"Targeted defense did not return a legal choice");
            Object.DestroyImmediate(two.gameObject);Object.DestroyImmediate(eight.gameObject);Object.DestroyImmediate(seven.gameObject);
            // Double break: one ordinary card must enter the hand; the Reverse guard must be free and ready.
            var incoming=Card(manager.playerBattleArea,Data("Spade_7"));incoming.Tap();
            var first=Card(dealer.enemyWallArea,Data("Club_2"));var second=Card(dealer.enemyWallArea,Data("Heart_7"));
            Set(dealer,"enemyWallAliveCount",2);
            yield return dealer.DamageEnemyWallsAndWait(new[]{first.gameObject,second.gameObject,first.gameObject});
            var deployed=TCardAIUnityBridge.GetCards(manager.enemyBattleArea);
            Check(deployed.Count==1&&deployed[0].data==Data("Club_2"),"CPU did not deploy its revealed Reverse guard");
            Check(deployed[0].PlayedFromReverse&&!deployed[0].hasSummonSickness&&!deployed[0].isTapped,"Reverse gained sickness or entered rested");
            Check(dealer.enemyHandCards.Count==1&&dealer.enemyHandCards[0]==Data("Heart_7"),"Broken normal card or Reverse duplicated/lost");
            Check((int)typeof(HandDealer).GetField("enemyWallAliveCount",Private).GetValue(dealer)==0&&!dealer.IsResolvingEnemyWallAttack&&!PresentationSequenceLock.IsLocked,"Double break did not finish cleanly");
            Object.DestroyImmediate(deployed[0].gameObject);Object.DestroyImmediate(incoming.gameObject);
            // Actual 9 resolution must preserve Two immunity and finish before returning.
            var immune=Card(manager.playerBattleArea,Data("Club_2"));var affected=Card(manager.playerBattleArea,Data("Spade_7"));
            var nine=Card(dealer.enemyWallArea,Data("Club_9"));Set(dealer,"enemyWallAliveCount",1);
            yield return dealer.DamageEnemyWallsAndWait(new[]{nine.gameObject});
            Check(!immune.isTapped&&affected.isTapped,"Reverse Nine or Two immunity disagrees with live rules");
            Check(!effect.IsResolvingNine&&!dealer.IsResolvingEnemyWallAttack&&!PresentationSequenceLock.IsLocked,"Reverse Nine left a pending sequence");
            Check(TCardAIUnityBridge.GetCards(manager.enemyBattleArea).Count==0,"Reverse Act remained on the field");
            // Every selectable difficulty uses the same complete Reverse execution path.
            foreach(var difficulty in new[]{CpuDifficulty.Jack,CpuDifficulty.Queen})
            foreach(bool regular in new[]{false,true})
            {
                brain.ApplyDifficulty(difficulty);GameSettings.IsAdvancedRule=regular;
                foreach(var area in new[]{manager.playerBattleArea,manager.enemyBattleArea,dealer.enemyWallArea})
                    foreach(var c in area.GetComponentsInChildren<CardController>())Object.DestroyImmediate(c.gameObject);
                dealer.enemyHandCards.Clear();
                var spent=Card(manager.playerBattleArea,Data("Spade_7"));spent.Tap();
                var freeGuard=Card(dealer.enemyWallArea,Data("Club_2"));var normal=Card(dealer.enemyWallArea,Data("Heart_7"));Set(dealer,"enemyWallAliveCount",2);
                yield return dealer.DamageEnemyWallsAndWait(new[]{freeGuard.gameObject,normal.gameObject});
                var field=TCardAIUnityBridge.GetCards(manager.enemyBattleArea);
                Check(field.Count==1&&field[0].data==Data("Club_2")&&field[0].PlayedFromReverse&&!field[0].hasSummonSickness&&!field[0].isTapped,difficulty+" Reverse guard failed in "+regular);
                Check(dealer.enemyHandCards.Count==1&&dealer.enemyHandCards[0]==Data("Heart_7"),difficulty+" double break lost/duplicated cards");
                var guardEightWall=Card(dealer.enemyWallArea,Data("Club_8"));Set(dealer,"enemyWallAliveCount",1);
                yield return dealer.DamageEnemyWallsAndWait(new[]{guardEightWall.gameObject});
                Check(TCardAIUnityBridge.GetCards(manager.enemyBattleArea).Any(c=>c.data==Data("Club_8")&&c.PlayedFromReverse&&!c.hasSummonSickness&&!c.isTapped),difficulty+" Reverse Eight failed");

                foreach(var area in new[]{manager.playerBattleArea,manager.enemyBattleArea,dealer.enemyWallArea})
                    foreach(var c in area.GetComponentsInChildren<CardController>())Object.DestroyImmediate(c.gameObject);
                var safe=Card(manager.playerBattleArea,Data("Club_2"));var threat=Card(manager.playerBattleArea,Data("Spade_7"));
                var rest=Card(dealer.enemyWallArea,Data("Club_9"));Set(dealer,"enemyWallAliveCount",1);
                yield return dealer.DamageEnemyWallsAndWait(new[]{rest.gameObject});
                Check(!safe.isTapped&&threat.isTapped&&!effect.IsResolvingNine&&!PresentationSequenceLock.IsLocked,difficulty+" Reverse Nine failed in "+regular);
                foreach(var area in new[]{manager.playerBattleArea,manager.enemyBattleArea,dealer.enemyWallArea})
                    foreach(var c in area.GetComponentsInChildren<CardController>())Object.DestroyImmediate(c.gameObject);
                manager.enemyAceSelectionDuration=.01f;
                Card(manager.playerBattleArea,Data("Spade_7"));var ace=Card(dealer.enemyWallArea,Data("Club_A"));Set(dealer,"enemyWallAliveCount",1);
                yield return dealer.DamageEnemyWallsAndWait(new[]{ace.gameObject});
                Check(TCardAIUnityBridge.GetCards(manager.playerBattleArea).Count==0&&TCardAIUnityBridge.GetCards(manager.enemyBattleArea).Count==0&&!manager.IsSelectingDestroyTarget(),difficulty+" Reverse Ace did not resolve");
                foreach(var area in new[]{manager.playerBattleArea,manager.enemyBattleArea,dealer.enemyWallArea})
                    foreach(var c in area.GetComponentsInChildren<CardController>())Object.DestroyImmediate(c.gameObject);
                var monsters=new[]{Card(manager.playerBattleArea,Data("Heart_K")),Card(manager.playerBattleArea,Data("Spade_7"))};
                var freeQueen=Card(dealer.enemyWallArea,Data("Club_Q"));var freeJoker=Card(dealer.enemyWallArea,Data("Joker_1"));Set(dealer,"enemyWallAliveCount",2);
                yield return dealer.DamageEnemyWallsAndWait(new[]{freeQueen.gameObject,freeJoker.gameObject});
                var army=TCardAIUnityBridge.GetCards(manager.enemyBattleArea);
                Check(TCardAIUnityBridge.GetCards(manager.playerBattleArea).Count==0&&army.Count==2&&army.Any(c=>c.data==Data("Club_Q"))&&army.Any(c=>c.data==Data("Joker_1")),difficulty+" Joker / Queen Reverse order failed");
                Check(!dealer.IsResolvingEnemyWallAttack&&!PresentationSequenceLock.IsLocked,difficulty+" Reverse left a locked sequence");
            }
            foreach(var area in new[]{manager.playerBattleArea,manager.enemyBattleArea,dealer.enemyWallArea})
                foreach(var c in area.GetComponentsInChildren<CardController>())Object.DestroyImmediate(c.gameObject);
            brain.ApplyDifficulty(CpuDifficulty.King);GameSettings.IsAdvancedRule=true;
            Check(CpuOpponentSettings.Allows(CpuDifficulty.King,true)&&!CpuOpponentSettings.Allows(CpuDifficulty.King,false),"King must remain Regular-only");
            Check(brain.SearchDepth==6&&!brain.varyCloseDecisions&&brain.actionVarietyWindow==0,"King profile did not load");
            // Nine must remain searchable before a later Swift, even with an empty own field.
            foreach(var c in TCardAIUnityBridge.GetCards(manager.playerBattleArea))Object.DestroyImmediate(c.gameObject);
            var guardEight=Card(manager.playerBattleArea,Data("Club_8"));
            var combo=new List<CardData>{Data("Club_9"),Data("Spade_7")};
            var opening=brain.SelectSummonCard(combo,5,0,new[]{guardEight},Array.Empty<CardController>(),16,6);
            Check(opening!=null&&brain.PlannedWinningLine,"Nine + Swift forced win was pruned");
            var joker=Data("Joker_1");var monarch=Card(manager.enemyBattleArea,Data("Heart_K"));var swift=Card(manager.enemyBattleArea,Data("Spade_7"));
            Check(!brain.ChooseJokerClear(Array.Empty<CardController>(),new[]{monarch,swift},3,5),"Extra Turn discarded a strong uncontested field");
            Check(brain.ChooseJokerClear(new[]{monarch,swift},Array.Empty<CardController>(),5,1),"Joker did not clear a losing field");
            var reverseOrder=brain.SelectReverseOrder(new[]{Data("Club_Q"),joker},0,5,new[]{monarch,swift},Array.Empty<CardController>());
            Check(reverseOrder.SequenceEqual(new[]{1,0}),"Double Reverse must clear with Joker before deploying Queen");
            Object.DestroyImmediate(guardEight.gameObject);Object.DestroyImmediate(monarch.gameObject);Object.DestroyImmediate(swift.gameObject);
            // A recorded self-play failure: retain the soon-playable Seven instead of hoarding expensive face cards.
            var budgetOwn=new[]{Card(manager.enemyBattleArea,Data("Club_2")),Card(manager.enemyBattleArea,Data("Club_3"))};
            var budgetFoe=Card(manager.playerBattleArea,Data("Heart_2"));
            var budgetHand=new List<CardData>{Data("Spade_J"),Data("Heart_Q"),Data("Diamond_7")};
            var budgetCharge=brain.SelectResourceCard(budgetHand,5,5,1,new[]{budgetFoe},budgetOwn,5);
            Check(budgetCharge==Data("Spade_J")||budgetCharge==Data("Heart_Q"),"King charged away its near-term Seven while hoarding expensive face cards");
            foreach(var c in budgetOwn)Object.DestroyImmediate(c.gameObject);Object.DestroyImmediate(budgetFoe.gameObject);
            // Keep timing separate from the deterministic, node-only headless benchmark.
            foreach(var c in TCardAIUnityBridge.GetCards(manager.playerBattleArea))Object.DestroyImmediate(c.gameObject);
            var own=new List<CardController>();var foe=new List<CardController>();
            foreach(var name in new[]{"Spade_7","Heart_8","Club_10","Diamond_Q"})own.Add(Card(manager.enemyBattleArea,Data(name)));
            foreach(var name in new[]{"Heart_K","Spade_4","Club_8","Diamond_7"})foe.Add(Card(manager.playerBattleArea,Data(name)));
            var hand=new List<CardData>{Data("Spade_K"),Data("Club_9"),Data("Heart_A"),Data("Spade_5"),Data("Club_6"),Data("Diamond_4")};
            var timings=new List<double>();
            for(int i=0;i<4;i++){var sw=System.Diagnostics.Stopwatch.StartNew();var choice=brain.SelectSummonCard(hand,3,3,foe,own,13,6);sw.Stop();Check(choice==null||hand.Contains(choice),"Illegal summon choice");timings.Add(sw.Elapsed.TotalMilliseconds);yield return null;}
            var busyHand=new List<CardData>{Data("Spade_K"),Data("Heart_K"),Data("Club_9"),Data("Heart_A"),Data("Spade_5"),Data("Club_6"),Data("Diamond_4"),joker,Data("Club_8"),Data("Spade_7")};
            own[0].Tap();foe[2].Tap();
            var busy=System.Diagnostics.Stopwatch.StartNew();brain.SelectResourceCard(busyHand,16,2,foe.Count,foe,own,3);busy.Stop();
            File.WriteAllText(Root+"unity-result.txt","PASS: "+comparisons+" live/model combat comparisons (Casual and Regular); zero-Wall guard; targeted defense callback; real two-Wall CPU Reverse resolution and normal-card retention; free ready Reverse guard; real Nine / Two immunity; Act discard; no leaked locks; Nine + Swift forced win; Joker Clear / Extra Turn; Joker-before-Queen double Reverse; Jack and Queen Reverse Two, Eight, double break, Nine, Ace, Joker and Queen execution in BOTH Casual and Regular; Regular-only King profile; recorded hand-affordability regression. Summon timings ms="+string.Join(",",timings.Select(x=>x.ToString("F1")))+"; 10-card resource decision ms="+busy.Elapsed.TotalMilliseconds.ToString("F1")+". Policy="+KingCpuPolicy.Version);
        }
        finally
        {
            if(fixture!=null)Object.DestroyImmediate(fixture);
            foreach(var root in roots)if(root!=null)root.SetActive(true);
            GameSettings.IsAdvancedRule=oldRule;Time.timeScale=1;
        }
    }
}
public sealed class KingCpuCheckRunner:MonoBehaviour{}
