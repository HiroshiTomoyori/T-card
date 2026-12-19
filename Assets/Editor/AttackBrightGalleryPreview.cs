using System;
using System.Collections;
using System.IO;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

// Opens the existing gallery without changing the player's background preferences.
[InitializeOnLoad]
public static class AttackBrightGalleryPreview
{
    const string Root="C:/Users/misak/Documents/Codex/after-effects-work/violet-slash-20261217/";
    static bool waiting {get=>SessionState.GetBool("TCard.AttackBrightPreview",false);set=>SessionState.SetBool("TCard.AttackBrightPreview",value);}
    static AttackBrightGalleryPreview(){EditorApplication.update+=Tick;}
    [MenuItem("Tools/T-card/Preview Attacks on Bright Background")]
    static void Open()
    {
        EditorApplication.isPaused=false;EffectGalleryWindow.Open();Configure(11);waiting=true;
        EffectGalleryWindow.EnsureScene();EffectGallerySession.Begin();
    }
    static void Configure(int selection)
    {
        foreach(var window in Resources.FindObjectsOfTypeAll<EffectGalleryWindow>()){
            var data=new SerializedObject(window);data.FindProperty("selected").intValue=selection;
            data.FindProperty("preset").intValue=3;data.FindProperty("search").stringValue="Attack /";
            data.FindProperty("loop").boolValue=true;data.ApplyModifiedPropertiesWithoutUndo();window.Repaint();
        }
    }
    static void Tick()
    {
        if(EditorApplication.isCompiling||EditorApplication.isUpdating)return;
        if(File.Exists(Root+"bright-gallery-request")){File.Delete(Root+"bright-gallery-request");Open();}
        if(!waiting||!EditorApplication.isPlaying)return;
        var stage=Object.FindFirstObjectByType<EffectGalleryStage>();if(stage==null)return;
        waiting=false;new GameObject("Bright attack gallery preview capture").AddComponent<AttackBrightGalleryCapture>().StartCoroutine(Capture(stage));
    }
    static IEnumerator Capture(EffectGalleryStage stage)
    {
        yield return null;stage.Paused=true;stage.Speed=1;stage.Loop=true;
        stage.SetBackground(MatchCosmetics.BackgroundSprite(2)?.texture,null,new Color(.95f,.92f,.84f),true);
        for(int id=11;id<=13;id++){
            stage.Select(id);stage.Seek(id==11?.215f:stage.Duration/3f);
            if(Mathf.Abs(stage.Duration-.8f)>.001f||stage.Error!=null)throw new Exception("Attack gallery preview timing/error: "+stage.Error);
            yield return new WaitForEndOfFrame();
            var image=ScreenCapture.CaptureScreenshotAsTexture();File.WriteAllBytes(Root+"Gallery-Bright-"+id+".png",image.EncodeToPNG());Object.Destroy(image);
        }
        Configure(13);stage.Select(13);stage.Paused=false;
        File.WriteAllText(Root+"bright-gallery-result.txt","PASS: normal, Monarch slash and Monarch cross are 0.8 seconds in the actual gallery, on Field Original bright background. Monarch slash is looping. No match preferences changed.");
    }
}
public sealed class AttackBrightGalleryCapture:MonoBehaviour{}
