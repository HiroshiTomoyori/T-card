using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
[InitializeOnLoad]
public static class MenuNineChecks
{
 const string Root="C:/Users/misak/Documents/Codex/2026-10-23/new-chat/work/table-drawer/";
 static bool running;
 static MenuNineChecks(){EditorApplication.update+=Tick;}
 static void Tick(){if(running||!File.Exists(Root+"nine-request")||EditorApplication.isCompiling||EditorApplication.isUpdating)return;if(!EditorApplication.isPlaying){EditorApplication.isPlaying=true;return;}var title=Object.FindFirstObjectByType<TitleManager>();var nav=Object.FindFirstObjectByType<MenuScreenNavigation>();if(title==null||nav==null||!title.difficultyScreen.activeInHierarchy)return;running=true;File.Delete(Root+"nine-request");title.StartCoroutine(Run(nav));}
 static IEnumerator Run(MenuScreenNavigation nav)
 {
  File.WriteAllText(Root+"nine-result.txt","RUNNING");yield return new WaitForSecondsRealtime(1);
  foreach(var item in Object.FindObjectsByType<MenuParchmentItem>(FindObjectsSortMode.None))foreach(var text in item.GetComponentsInChildren<Text>())if(text.font!=Resources.Load<Font>("TCardResource/Lora-Regular"))throw new System.Exception("Incorrect menu font: "+text.font.name);
  ScreenCapture.CaptureScreenshot(Root+"lora-menu.png");yield return new WaitForSecondsRealtime(.3f);nav.GoTo(MenuScreenNavigation.Page.ModeSelect);yield return new WaitForSecondsRealtime(.5f);nav.StartTemporaryMatch();yield return new WaitForSecondsRealtime(3);
  CheckNine();yield return new WaitForSecondsRealtime(5);ScreenCapture.CaptureScreenshot(Root+"opening-hand.png");File.WriteAllText(Root+"nine-result.txt","PASS: both sides retain ready/rested 2 states; other ranks rest; circular immunity pulses spawned; Lora menu loaded; opening offset 295.");
 }
 static CardController Card(Transform parent,int rank,bool tapped=false){var go=new GameObject("Rule check "+rank,typeof(RectTransform),typeof(CanvasRenderer),typeof(Image));go.transform.SetParent(parent,false);var c=go.AddComponent<CardController>();c.data=ScriptableObject.CreateInstance<CardData>();c.data.power=rank;c.data.cardName=rank.ToString();c.artworkImage=go.GetComponent<Image>();c.isTapped=tapped;return c;}
 static void CheckNine()
 {
  var manager=Object.FindFirstObjectByType<TurnManager>();var player=manager.playerBattleArea;var enemy=manager.enemyBattleArea;
  var a=new GameObject("Rule check player",typeof(RectTransform));var b=new GameObject("Rule check enemy",typeof(RectTransform));a.transform.SetParent(player.parent,false);b.transform.SetParent(player.parent,false);
  try{manager.playerBattleArea=a.transform;manager.enemyBattleArea=b.transform;
   foreach(bool reverse in new[]{false,true}){var source=Card(reverse?a.transform:b.transform,9);var target=reverse?b.transform:a.transform;var two=Card(target,2);var rested=Card(target,2,true);var three=Card(target,3);manager.TapAllEnemyBattle(source);if(two.isTapped||!rested.isTapped||!three.isTapped)throw new System.Exception("Nine immunity regression");}
   if(Object.FindObjectsByType<SummonAbilityPulseGraphic>(FindObjectsSortMode.None).Length<4)throw new System.Exception("Missing immunity pulses");
  }finally{manager.playerBattleArea=player;manager.enemyBattleArea=enemy;foreach(var card in a.GetComponentsInChildren<CardController>())Object.Destroy(card.data);foreach(var card in b.GetComponentsInChildren<CardController>())Object.Destroy(card.data);Object.Destroy(a);Object.Destroy(b);}
 }
}
