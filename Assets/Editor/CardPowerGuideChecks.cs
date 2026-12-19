using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
[InitializeOnLoad] public static class CardPowerGuideChecks {
 const string Root="C:/Users/misak/Documents/Codex/2026-10-23/new-chat/work/";
 static CardPowerGuideChecks(){EditorApplication.update+=Tick;}
 static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
 static void Tick(){
  if(EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode||!File.Exists(Root+"card-power-request"))return;
  File.Delete(Root+"card-power-request");GameObject root=null;
  try{
   var data=new CardGuideData();
   foreach(var card in data.Catalog.cards){
    if(card.id=="ace"||card.id=="nine"||card.id=="joker")Check(card.power==0,"Unexpected numeric power: "+card.id);
    else {int expected=card.rank=="J"?11:card.rank=="Q"?12:card.rank=="K"?13:int.Parse(card.rank);Check(card.power==expected,"Wrong power: "+card.id);Check(data.Stats(card,card.cost).Contains("Power "+expected),"Missing power caption");}
   }
   var joker=data.Catalog.cards.First(c=>c.id=="joker");foreach(bool regular in new[]{false,true})Check(data.Description(joker,regular).Contains("except 3 and Jack"),"Joker matchup missing");
   Check(Resources.Load<TextAsset>("TCardRulebook/rules-en").text.Contains("Joker defeats every other rank except 3 and Jack"),"Rulebook matchup missing");
   root=new GameObject("Card power layout verification",typeof(RectTransform),typeof(Canvas));root.hideFlags=HideFlags.HideAndDontSave;
   foreach(bool expanded in new[]{false,true}){
    var host=new GameObject("Guide",typeof(RectTransform));host.transform.SetParent(root.transform,false);host.GetComponent<RectTransform>().sizeDelta=new Vector2(300,560);
    var view=host.AddComponent<CardGuideView>();view.Initialize(null,expanded);Canvas.ForceUpdateCanvases();
    foreach(var t in host.GetComponentsInChildren<Text>())if(t.text.Contains("Power")||t.text.Contains("except 3 and Jack"))Check(t.preferredHeight<=t.rectTransform.rect.height+1,"Clipped label: "+t.text+" height "+t.preferredHeight+" / "+t.rectTransform.rect.height);
   }
   File.WriteAllText(Root+"card-power-result.txt","PASS: numeric powers, Act exclusions, Joker matchups in both modes, Rulebook text and compact/expanded text layout.");
  }catch(Exception ex){File.WriteAllText(Root+"card-power-result.txt","FAIL: "+ex);Debug.LogException(ex);}finally{if(root!=null)UnityEngine.Object.DestroyImmediate(root);}
 }
}
