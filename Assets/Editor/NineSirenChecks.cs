using System;
using System.Collections;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

[InitializeOnLoad]
public static class NineSirenChecks
{
    const string Root="C:/Users/misak/Documents/Codex/2026-10-23/new-chat/work/siren-nine/";
    static bool running;
    static NineSirenChecks(){EditorApplication.update+=Tick;}
    static void Tick(){if(running||EditorApplication.isCompiling||EditorApplication.isUpdating||!File.Exists(Root+"request"))return;if(!EditorApplication.isPlaying){SessionState.SetBool("Siren.OwnPlay",true);EditorApplication.isPlaying=true;return;}File.Delete(Root+"request");EditorApplication.isPaused=false;running=true;var host=new GameObject("Siren verification");host.AddComponent<NineSirenCheckRunner>().StartCoroutine(Drive());}
    static void Require(bool value,string message){if(!value)throw new Exception(message);}
    static void Capture(string name){var image=ScreenCapture.CaptureScreenshotAsTexture();File.WriteAllBytes(Root+name,image.EncodeToPNG());Object.Destroy(image);}
    static IEnumerator Drive(){File.WriteAllText(Root+"result.txt","RUNNING");var r=Run();string error=null;while(true){bool more=false;try{more=r.MoveNext();}catch(Exception e){error=e.ToString();}if(!more||error!=null)break;yield return r.Current;}(r as IDisposable)?.Dispose();File.WriteAllText(Root+"result.txt",error==null?"PASS: solid note heads, 2.5 seconds, right-to-left enemy cast, pink shade/vignette fades, both opposing field placements, light/dark gallery, full clip before rest, both sides' 2 immunity, no meteor, cleanup.":"FAIL: "+error);running=false;if(SessionState.GetBool("Siren.OwnPlay",false)){SessionState.EraseBool("Siren.OwnPlay");EditorApplication.isPlaying=false;}}
    static CardController Add(HandDealer dealer,Transform area,string name){var obj=Object.Instantiate(dealer.cardPrefab,area);var card=obj.GetComponent<CardController>();((RectTransform)obj.transform).sizeDelta=new Vector2(100,153.5766f);card.SetData(AssetDatabase.LoadAssetAtPath<CardData>("Assets/CardData/"+name+".asset"));card.SetAttackable(false);return card;}
    static IEnumerator Run()
    {
        foreach(var w in Resources.FindObjectsOfTypeAll<EffectGalleryWindow>())w.Close();
        yield return NineSirenEffect.Warmup();Require(!ShaderUtil.ShaderHasError(Resources.Load<Shader>("TCardNineSiren/SirenMist")),"Siren shader error");
        for(int i=0;i<12;i++){var texture=Resources.Load<Texture2D>("TCardNineSiren/Page"+i.ToString("00"));Require(texture!=null&&texture.width==3088&&texture.height==2320,"Missing or resized atlas "+i);}
        var host=new GameObject("Siren gallery check");var gallery=host.AddComponent<EffectGalleryStage>();gallery.Paused=true;foreach(var canvas in host.GetComponentsInChildren<Canvas>(true))canvas.sortingOrder=32760;
        foreach(bool light in new[]{false,true})foreach(int id in new[]{33,34}){gallery.SetBackground(null,null,light?new Color(.93f,.89f,.81f):new Color(.025f,.025f,.04f),true);gallery.Select(id);gallery.Paused=true;yield return null;gallery.Seek(1.4f);yield return null;yield return new WaitForEndOfFrame();var effect=host.GetComponentInChildren<NineSirenEffect>();Require(effect!=null&&Mathf.Abs(effect.Duration-2.5f)<.001f,"Gallery duration differs from source");Require(id==33?effect.NotesRect.anchoredPosition.y>0:effect.NotesRect.anchoredPosition.y<0,"Wrong opposing field preview");var raw=effect.GetComponentInChildren<UnityEngine.UI.RawImage>();int step=Mathf.FloorToInt(1.4f*NineSirenSettings.Load().speed*60);int expectedFrame=id==34?191-step:step;Require(raw.texture.name=="Page"+(expectedFrame/16).ToString("00"),"Incorrect note direction");Require(effect.NotesRect.localScale.x>0,"Music glyphs are mirrored");var shade=effect.GetComponentInChildren<UnityEngine.UI.Image>();Require(shade.material.GetFloat("_Vignette")>.3f&&shade.material.GetColor("_ShadeColor").r>shade.material.GetColor("_ShadeColor").g*3,"Pink shade or vignette missing");gallery.Seek(0);Require(shade.color.a==0,"Shade does not fade in");gallery.Seek(1.4f);Capture("gallery-"+id+"-"+(light?"light":"dark")+".png");gallery.Seek(effect.Duration);Require(!effect.GetComponentInChildren<UnityEngine.UI.RawImage>().enabled,"Final frame remains visible");Require(shade.color.a==0,"Shade does not fade out");}
        Object.Destroy(host);yield return null;
        var nav=Object.FindFirstObjectByType<MenuScreenNavigation>();float deadline=Time.realtimeSinceStartup+10;while(nav==null&&Time.realtimeSinceStartup<deadline){yield return null;nav=Object.FindFirstObjectByType<MenuScreenNavigation>();}Require(nav!=null,"Menu missing");nav.GoTo(MenuScreenNavigation.Page.ModeSelect);while(nav.IsTransitioning)yield return null;nav.StartMatch(CpuDifficulty.King,true);
        HandDealer dealer=null;deadline=Time.realtimeSinceStartup+40;while(Time.realtimeSinceStartup<deadline){dealer=Object.FindFirstObjectByType<HandDealer>();if(dealer!=null&&dealer.IsOpeningDecisionReady)break;yield return null;}Require(dealer!=null&&dealer.IsOpeningDecisionReady,"Opening did not complete");var manager=dealer.turnManager;dealer.turnManager=null;typeof(HandDealer).GetMethod("CompleteOpeningSelection",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(dealer,null);dealer.turnManager=manager;
        foreach(bool enemy in new[]{false,true}){
            var own=enemy?manager.enemyBattleArea:manager.playerBattleArea;var target=enemy?manager.playerBattleArea:manager.enemyBattleArea;
            var source=Add(dealer,own,enemy?"Heart_9":"Spade_9");var immune=Add(dealer,target,"Spade_2");var victim=Add(dealer,target,"Spade_7");target.GetComponent<BattleAreaLayout>().Refresh();yield return new WaitForSecondsRealtime(.3f);
            CardEffectManager.I.ActivateOnSummon(source,false,enemy);yield return new WaitForSecondsRealtime(.3f);Require(CardEffectManager.I.IsResolvingNine&&!victim.isTapped,"Nine resolved before notes crossed field");
            var effect=Object.FindFirstObjectByType<NineSirenEffect>();Require(effect!=null&&Object.FindFirstObjectByType<NineMeteorEffect>()==null,"Meteor effect still active");var canvas=effect.GetComponentInParent<Canvas>().rootCanvas;var camera=canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera;var expected=RectTransformUtility.WorldToScreenPoint(camera,((RectTransform)target).TransformPoint(((RectTransform)target).rect.center));var actual=RectTransformUtility.WorldToScreenPoint(camera,effect.NotesRect.position);Require(Vector2.Distance(expected,actual)<2,"Notes do not cross opposing field center");
            yield return new WaitForSecondsRealtime(1.1f);yield return new WaitForEndOfFrame();Capture(enemy?"live-enemy-nine.png":"live-player-nine.png");yield return new WaitForSecondsRealtime(2.05f);Require(!CardEffectManager.I.IsResolvingNine&&effect==null,"Nine effect lock or object leaked");Require(victim.isTapped&&!immune.isTapped,"Rest or 2 immunity changed");Object.Destroy(immune.gameObject);Object.Destroy(victim.gameObject);yield return null;
        }
    }
}
public sealed class NineSirenCheckRunner:MonoBehaviour{}
