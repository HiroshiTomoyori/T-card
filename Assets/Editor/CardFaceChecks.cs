using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object=UnityEngine.Object;

[InitializeOnLoad] public static class CardFaceChecks
{
 const string Root="C:/Users/misak/Documents/Codex/2026-10-23/new-chat/work/card-faces/";
 static bool Pending{get=>SessionState.GetBool("Faces.Pending",false);set=>SessionState.SetBool("Faces.Pending",value);}
 static CardFaceChecks(){EditorApplication.update+=Tick;}
 static void Tick(){if(EditorApplication.isCompiling||EditorApplication.isUpdating)return;if(File.Exists(Root+"request")){File.Delete(Root+"request");Pending=true;EditorApplication.isPaused=false;if(!EditorApplication.isPlaying){SessionState.SetBool("Faces.OwnPlay",true);EditorApplication.isPlaying=true;return;}}if(!Pending||!EditorApplication.isPlaying||Time.frameCount<4)return;Pending=false;new GameObject("Card face verification").AddComponent<CardFaceCheckRunner>().StartCoroutine(Drive());}
 static void Check(bool value,string message){if(!value)throw new Exception(message);}
 static IEnumerator Drive(){File.WriteAllText(Root+"result.txt","RUNNING");var run=Run();string failure=null;while(true){bool more=false;try{more=run.MoveNext();}catch(Exception e){failure=e.ToString();}if(!more||failure!=null)break;yield return run.Current;}File.WriteAllText(Root+"result.txt",failure==null?"PASS: original Joker PNG imported, both Joker CardData references replaced, 54 unique faces registered, all cards match collection, Card face UI and front/back preview available, selection persists, rules unchanged.":"FAIL: "+failure);if(SessionState.GetBool("Faces.OwnPlay",false)){SessionState.EraseBool("Faces.OwnPlay");EditorApplication.isPlaying=false;}}
 static IEnumerator Run(){
  var set=CardFaceCosmetics.Collection(0);Check(set.entries.Length==54&&set.entries.Select(e=>e.card).Distinct().Count()==54,"Face set is incomplete");
  Check(set.entries.All(e=>e.card!=null&&e.artwork!=null&&e.card.artwork==e.artwork),"Face map differs from current deck");
  var jokers=set.entries.Where(e=>e.card.suit==Suit.Joker).ToArray();Check(jokers.Length==2&&jokers.All(e=>e.artwork.texture.name=="JokerChic"),"Both Jokers were not replaced");
  var sprite=CardFaceCosmetics.Preview(0);Check(sprite.texture.width==1008&&sprite.texture.height==1568,"Joker image resolution changed");
  var nav=Object.FindFirstObjectByType<MenuScreenNavigation>();float deadline=Time.realtimeSinceStartup+15;
  while((nav==null||nav.IsTransitioning||Object.FindFirstObjectByType<CustomizeScreen>(FindObjectsInactive.Include)==null)&&Time.realtimeSinceStartup<deadline){yield return null;nav=Object.FindFirstObjectByType<MenuScreenNavigation>();}
  nav.GoTo(MenuScreenNavigation.Page.Customize);while(nav.IsTransitioning)yield return null;
  var ui=Object.FindFirstObjectByType<CustomizeScreen>();ui.SelectCategory(0);typeof(CustomizeScreen).GetMethod("SelectTarget",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(ui,new object[]{1});yield return null;yield return new WaitForEndOfFrame();
  Check(ui.GetComponentsInChildren<Text>().Any(t=>t.text==UILocalization.Text("Classic Chic")),"Face collection missing from UI");
  var preview=ui.GetComponentInChildren<CardFaceSlideshow>();Check(preview!=null,"Deck slideshow missing");string[] order={"Joker","A","2","9","K"};for(int i=0;i<5;i++){preview.Sample(i*3+.1f);Check(preview.CurrentIndex==i,"Wrong preview order");var art=preview.GetComponentsInChildren<Image>()[0].sprite;Check(set.entries.Any(e=>e.artwork==art&&CardGuideData.Rank(e.card)==order[i]),"Wrong slideshow card");}preview.Sample(0);
  foreach(var e in set.entries){var uv=CardFaceFit.ArtworkUV(e.artwork);Check(uv.x>=0&&uv.y>=0&&uv.z<=1&&uv.w<=1&&uv.z>uv.x&&uv.w>uv.y,"Invalid card artwork bounds");}
  var image=ScreenCapture.CaptureScreenshotAsTexture();File.WriteAllBytes(Root+"collection.png",image.EncodeToPNG());Object.Destroy(image);
  CardFaceCosmetics.Save(0);Check(PlayerPrefs.GetInt(CardFaceCosmetics.Key)==0,"Face preference not saved");Check(jokers.All(e=>e.card.cost==13),"Joker rule data changed");
 }
}
public sealed class CardFaceCheckRunner:MonoBehaviour{}
