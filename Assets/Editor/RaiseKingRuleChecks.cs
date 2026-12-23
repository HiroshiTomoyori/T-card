using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

[InitializeOnLoad]
public static class RaiseKingRuleChecks
{
    const string Root="C:/Users/misak/Documents/Codex/2026-10-23/new-chat/work/";
    static RaiseKingRuleChecks(){EditorApplication.update+=Tick;}
    static void Check(bool condition,string message){if(!condition)throw new Exception(message);}
    static void Tick()
    {
        if(EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode||!File.Exists(Root+"raise-rule-request"))return;
        File.Delete(Root+"raise-rule-request");
        GameObject fixture=null;
        try{
            fixture=new GameObject("Temporary Raise King rule verification");fixture.hideFlags=HideFlags.HideAndDontSave;
            // A legacy nine-slot layout must still enforce the six-wall game rule.
            var wallHost=new GameObject("Six wall cap",typeof(RectTransform));wallHost.transform.SetParent(fixture.transform);
            for(int i=0;i<WallAreaLayout.MaximumWalls;i++){
                var wall=new GameObject("Wall "+i,typeof(RectTransform),typeof(CardController));wall.transform.SetParent(wallHost.transform);
            }
            var wallLayout=wallHost.AddComponent<WallAreaLayout>();
            typeof(WallAreaLayout).GetField("slotCount",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(wallLayout,9);
            Check(wallLayout.Capacity==6&&!wallLayout.HasSpace,"Legacy layout allowed a seventh Wall");
            var dealer=fixture.AddComponent<HandDealer>();dealer.enabled=false;dealer.wallArea=dealer.enemyWallArea=wallHost.transform;
            var deck=new System.Collections.Generic.List<CardData>{AssetDatabase.LoadAssetAtPath<CardData>("Assets/CardData/Spade_7.asset")};
            typeof(HandDealer).GetField("currentDeck",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(dealer,deck);
            typeof(HandDealer).GetField("enemyDeck",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(dealer,new System.Collections.Generic.List<CardData>(deck));
            var recover=typeof(HandDealer).GetMethod("RecoverWallFromDeck",BindingFlags.Instance|BindingFlags.NonPublic,null,new[]{typeof(bool),typeof(bool)},null);
            Check(!(bool)recover.Invoke(dealer,new object[]{false,true})&&!(bool)recover.Invoke(dealer,new object[]{true,true}),"King exceeded six Walls");
            Check(deck.Count==1&&dealer.EnemyKingRecoveryRemaining==1&&
                (int)typeof(HandDealer).GetField("playerKingWallsAdded",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(dealer)==0&&
                (int)typeof(HandDealer).GetField("enemyKingWallsAdded",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(dealer)==0,"Blocked King recovery consumed a card or lifetime allowance");
            string serializedScene=File.ReadAllText("Assets/Scenes/SampleScene.unity");
            Check(!serializedScene.Contains("slotCount: 9"),"Scene retains an asymmetric nine-Wall capacity");
            var manager=fixture.AddComponent<CardEffectManager>();
            var queue=typeof(CardEffectManager).GetMethod("QueueDeckSummon",BindingFlags.Instance|BindingFlags.NonPublic);
            foreach(string suit in new[]{"Spade","Heart","Club","Diamond"}){
                var data=AssetDatabase.LoadAssetAtPath<CardData>("Assets/CardData/"+suit+"_K.asset");Check(data!=null,"Missing King: "+suit);
                var go=new GameObject(suit+" King",typeof(RectTransform));go.transform.SetParent(fixture.transform);
                var card=go.AddComponent<CardController>();card.data=data;
                Check(CardEffectManager.CanRecoverWallOnSummon(card),"Ordinary King lost Wall recovery");
                var stack=go.AddComponent<StackedCard>();
                Check(CardEffectManager.CanRecoverWallOnSummon(card),"Empty stack marker incorrectly blocks ordinary King");
                stack.baseCard=new GameObject("Raise base",typeof(RectTransform),typeof(Image));stack.baseCard.transform.SetParent(go.transform);
                card.artworkImage=go.AddComponent<Image>();card.artworkImage.color=Color.white;
                var baseCard=stack.baseCard.AddComponent<CardController>();baseCard.data=AssetDatabase.LoadAssetAtPath<CardData>("Assets/CardData/Spade_7.asset");baseCard.artworkImage=stack.baseCard.GetComponent<Image>();baseCard.artworkImage.color=Color.white;
                card.Tap();Check(baseCard.artworkImage.color.r<.99f,"Base artwork stayed bright when King rested");
                card.Untap();Check(baseCard.artworkImage.color.r>.99f,"Base artwork did not recover when King readied");
                baseCard.Tap();card.RefreshStateVisuals();Check(baseCard.artworkImage.color.r<.99f,"Rested base lost its own rest tint");baseCard.Untap();
                Check(!CardEffectManager.CanRecoverWallOnSummon(card),"Raised King still recovers Wall");
                Check(SwiftPlayPresentation.Qualifies(card),"Raised King lost Swift");
                Check(data.effectTypes.Contains(EffectType.DoubleWallBreak),"King lost Monarch");
                foreach(bool enemy in new[]{false,true})foreach(bool reverse in new[]{false,true})
                    Check(!(bool)queue.Invoke(manager,new object[]{card,reverse,enemy}),"Raised King queues a Wall addition for player/enemy");
                Check(data.effectTypes.Contains(EffectType.RecoverWall),"Shared King data was mutated");
                UnityEngine.Object.DestroyImmediate(stack.baseCard);stack.baseCard=null;
                Check(CardEffectManager.CanRecoverWallOnSummon(card),"Non-raised replay lost Wall recovery");
            }
            string guide=Resources.Load<TextAsset>("TCardRulebook/en").text,rules=Resources.Load<TextAsset>("TCardRulebook/rules-en").text;
            Check(guide.Contains("No Wall is added")&&!guide.Contains("Add 1 Wall (max 6). Twice"),"Card List uses old Raise rule");
            Check(guide.Contains("The base stays underneath")&&rules.Contains("it is not discarded when you Raise"),"Incorrect base-card instructions");
            Check(rules.Contains("Raising does not add a Wall")&&rules.Contains("does not add a Wall or consume"),"Rulebook uses old Raise rule");
            File.WriteAllText(Root+"raise-rule-result.txt","PASS: six-wall cap for both sides, including legacy nine-slot assets; full fields reject King recovery without consuming deck or lifetime allowance; all four normal Kings retain recovery; raised Kings skip the Wall queue for both sides, retain Swift and Monarch, leave shared card data intact, and do not consume recovery allowance; empty/removed stack bases restore ordinary behavior. Base tint follows King rest/ready and preserves its own rest tint. English Card List and Rulebook updated.");
        }catch(Exception error){File.WriteAllText(Root+"raise-rule-result.txt","FAIL: "+error);Debug.LogException(error);}
        finally{if(fixture!=null)UnityEngine.Object.DestroyImmediate(fixture);}
    }
}
