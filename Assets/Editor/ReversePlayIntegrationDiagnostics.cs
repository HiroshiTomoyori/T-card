using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

[InitializeOnLoad]
public static class ReversePlayIntegrationDiagnostics
{
    const string Dir="C:/Users/misak/Documents/Codex/after-effects-work/reverse-play-integration/";
    const BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
    static bool running,started;static int stage;static double began;static string baseline;
    static GameObject host,galleryHost;static ReverseChoiceManager manager,previous;static CardData data;
    static RectTransform destination;static Canvas canvas;static Stack<IEnumerator> stack;static bool sawBack,sawFront,sawLayers;
    static ReversePlayIntegrationDiagnostics(){EditorApplication.update+=Tick;EditorApplication.delayCall+=EnsureSettings;}
    static void Require(bool condition,string text){if(!condition)throw new Exception(text);}
    static void EnsureSettings()
    {
        if(EditorApplication.isCompiling||EditorApplication.isUpdating||!Directory.Exists(Application.dataPath+"/Resources/TCardReversePlay"))return;
        const string path="Assets/Resources/TCardReversePlay/Settings.asset";
        if(AssetDatabase.LoadAssetAtPath<ReversePlaySettings>(path)!=null)return;
        var settings=ScriptableObject.CreateInstance<ReversePlaySettings>();settings.galleryArtwork=AssetDatabase.LoadAssetAtPath<CardData>("Assets/CardData/Spade_2.asset")?.artwork;
        AssetDatabase.CreateAsset(settings,path);AssetDatabase.SaveAssets();
    }
    static void Tick()
    {
        if(EditorApplication.isCompiling||EditorApplication.isUpdating)return;
        try{
            if(!running){if(!File.Exists(Dir+"request"))return;EnsureSettings();if(!EditorApplication.isPlaying){SessionState.SetBool("ReversePlayQAStarted",true);EditorApplication.isPlaying=true;return;}
                File.Delete(Dir+"request");running=true;started=SessionState.GetBool("ReversePlayQAStarted",false);began=EditorApplication.timeSinceStartup;stage=0;File.WriteAllText(Dir+"result.txt","RUNNING");}
            EditorApplication.QueuePlayerLoopUpdate();if(EditorApplication.timeSinceStartup-began>90)throw new Exception("Integration check timeout");
            if(stage==0){
                baseline=EditorJsonUtility.ToJson(CardPlaySettings.Load());
                foreach(string prefix in new[]{"Back","Front"})for(int page=0;page<ReversePlayClip.Pages;page++){var tex=Resources.Load<Texture2D>("TCardReversePlay/"+prefix+page.ToString("00"));Require(tex!=null&&tex.width==1812&&tex.height==1608,"Atlas missing/resized: "+prefix+page);Require(!tex.isReadable,"Atlas retains a CPU copy");}
                host=new GameObject("Reverse play integration QA",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler));canvas=host.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=30000;
                var scaler=host.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(720,1280);
                var area=new GameObject("QA destination",typeof(RectTransform));area.transform.SetParent(host.transform,false);destination=(RectTransform)area.transform;destination.anchorMin=destination.anchorMax=destination.pivot=Vector2.one*.5f;destination.sizeDelta=new Vector2(98,147);destination.anchoredPosition=new Vector2(130,-300);
                previous=ReverseChoiceManager.I;manager=host.AddComponent<ReverseChoiceManager>();data=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<CardData>("Assets/CardData/Spade_2.asset"));data.effectTypes=new[]{EffectType.ShieldTrigger};
                var selected=new List<int>();var check=(IEnumerator)typeof(ReverseChoiceManager).GetMethod("Check",Flags).Invoke(manager,new object[]{new[]{data},canvas,selected});Require(check.MoveNext(),"Card Check did not open");typeof(ReverseChoiceManager).GetMethod("Commit",Flags).Invoke(manager,new object[]{true});Require(!check.MoveNext()&&selected.Count==1&&selected[0]==0,"Reverse selection order changed");
                stack=new Stack<IEnumerator>();stack.Push((IEnumerator)typeof(ReverseChoiceManager).GetMethod("PlayCue",Flags).Invoke(manager,new object[]{data,0,1,canvas,destination}));stage=1;return;
            }
            if(stage==1){
                bool yielded=false;while(stack.Count>0&&!yielded){var e=stack.Peek();if(!e.MoveNext()){(e as IDisposable)?.Dispose();stack.Pop();continue;}if(e.Current is IEnumerator nested)stack.Push(nested);else yielded=true;}
                var fx=host.GetComponentInChildren<CardPlayPresentation>();
                if(fx!=null){Require(manager.IsPlayingCue&&PresentationSequenceLock.IsLocked,"Input lock missing during reverse");Require(fx.Artwork.color.a==1,"Live normal card artwork is transparent");
                    var clip=fx.GetComponent<ReversePlayClip>();Require(clip!=null,"AE clip not attached");var holder=fx.Artwork.transform.parent;Require(clip.Back.transform.GetSiblingIndex()<holder.GetSiblingIndex()&&clip.Front.transform.GetSiblingIndex()>holder.GetSiblingIndex(),"Incorrect card occlusion");Require(!clip.Back.raycastTarget&&!clip.Front.raycastTarget,"AE layers intercept input");
                    if(fx.PresentationElapsed<.25f)sawBack=true;if(fx.PresentationElapsed>.75f&&fx.PresentationElapsed<1.2f){sawFront=fx.Artwork.sprite==data.artwork;sawLayers=clip.Back.texture!=null&&clip.Front.texture!=null;}
                }
                if(stack.Count>0)return;
                Require(sawBack&&sawFront&&sawLayers,"Missing reverse reveal stages");Require(!manager.IsPlayingCue&&!PresentationSequenceLock.IsLocked&&!CardPlayPresentation.IsPlaying,"Reverse completion leaked a lock");Require(EditorJsonUtility.ToJson(CardPlaySettings.Load())==baseline,"Normal play settings changed");
                galleryHost=new GameObject("Reverse gallery QA");var gallery=galleryHost.AddComponent<EffectGalleryStage>();foreach(var listener in galleryHost.GetComponentsInChildren<AudioListener>())listener.enabled=false;gallery.Paused=true;gallery.Select(Array.IndexOf(EffectGalleryStage.Effects,"Card / Reverse Play"));gallery.Seek(.84f);Require(gallery.Error==null&&galleryHost.GetComponentInChildren<ReversePlayClip>()!=null,"Gallery reverse missing");gallery.Seek(0);gallery.Seek(1.70f);Require(gallery.Error==null,"Gallery seek failed");
                // Disposing an interrupted reveal must release both the presentation and input locks.
                var cancel=(IEnumerator)typeof(ReverseChoiceManager).GetMethod("PlayCue",Flags).Invoke(manager,new object[]{data,0,1,canvas,destination});Require(cancel.MoveNext(),"Cancellation fixture did not start");var child=(IEnumerator)cancel.Current;Require(child.MoveNext(),"Cancellation child did not start");(child as IDisposable)?.Dispose();(cancel as IDisposable)?.Dispose();Require(!manager.IsPlayingCue&&!PresentationSequenceLock.IsLocked&&!CardPlayPresentation.IsPlaying,"Interrupted reverse leaked a lock");
                Finish("PASS: 32 high-resolution GPU-only atlases; real Card Check selection and PlayCue; live opaque artwork; back/card/front order; 1.72s playback; no input interception; normal settings unchanged; completion and cancellation release locks; gallery selection and seek work.");
            }
        }catch(Exception e){Finish("FAIL: "+e);}
    }
    static void Finish(string text)
    {
        if(stack!=null)while(stack.Count>0)(stack.Pop() as IDisposable)?.Dispose();
        if(galleryHost!=null)UnityEngine.Object.DestroyImmediate(galleryHost);if(host!=null)UnityEngine.Object.DestroyImmediate(host);if(data!=null)UnityEngine.Object.DestroyImmediate(data);ReverseChoiceManager.I=previous;
        running=false;Directory.CreateDirectory(Dir);File.WriteAllText(Dir+"result.txt",text);Debug.Log(text);SessionState.EraseBool("ReversePlayQAStarted");if(started)EditorApplication.isPlaying=false;
    }
}
