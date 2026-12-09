using System;
using System.Collections;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

[InitializeOnLoad]
public static class GuardInterceptChecks
{
    public const string Root = "C:/Users/misak/Documents/Codex/after-effects-work/guard-intercept-v6/";
    static bool running;
    static GuardInterceptChecks()
    {
        EditorApplication.update += Tick;
        EditorApplication.playModeStateChanged += s => { if (s == PlayModeStateChange.EnteredEditMode) running = false; };
    }
    static void Tick()
    {
        if (running || EditorApplication.isCompiling || EditorApplication.isUpdating || !File.Exists(Root + "request")) return;
        if (!EditorApplication.isPlaying) { EditorApplication.isPaused = false; EditorApplication.isPlaying = true; return; }
        File.Delete(Root + "request"); running = true; EditorApplication.isPaused = false;
        new GameObject("Guard presentation checks").AddComponent<GuardInterceptCheckHost>();
    }
    static void Check(bool value, string message) { if (!value) throw new Exception(message); }
    public static IEnumerator Run()
    {
        GameObject root = null; CardData data = null; Texture2D drawTexture = null; Sprite drawSprite = null;
        try
        {
            yield return GuardInterceptPresentation.LoadPages();
            root = new GameObject("Guard QA", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            var canvas = root.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 900;
            var scaler = root.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(900,1950);
            var bg = new GameObject("Charcoal", typeof(RectTransform), typeof(Image)); bg.transform.SetParent(root.transform,false);
            var br = (RectTransform)bg.transform; br.anchorMin = Vector2.zero; br.anchorMax = Vector2.one; br.offsetMin = br.offsetMax = Vector2.zero; bg.GetComponent<Image>().color = new Color(.035f,.04f,.045f);
            var go = new GameObject("Guard test", typeof(RectTransform)); go.transform.SetParent(root.transform,false); ((RectTransform)go.transform).sizeDelta = new Vector2(280,440);
            var guard = go.AddComponent<CardController>(); data = ScriptableObject.CreateInstance<CardData>(); data.cardName = "4"; data.effectTypes = new[]{EffectType.BlockOnly}; data.artwork = Resources.Load<Sprite>("TCardCustomize/CrimsonBack"); guard.data = data;
            var art = new GameObject("Artwork",typeof(RectTransform),typeof(Image)); art.transform.SetParent(go.transform,false); ((RectTransform)art.transform).sizeDelta = new Vector2(280,440); guard.artworkImage = art.GetComponent<Image>(); guard.artworkImage.sprite = data.artwork;
            guard.isTapped = true; var resting = GuardInterceptPresentation.Play(guard); Check(!resting.MoveNext(), "Resting Guard emitted interception"); (resting as IDisposable)?.Dispose();
            guard.isTapped = false; data.effectTypes = new EffectType[0]; var normal = GuardInterceptPresentation.Play(guard); Check(!normal.MoveNext(), "Non Guard emitted interception"); (normal as IDisposable)?.Dispose(); data.effectTypes = new[]{EffectType.BlockOnly};
            var routine = GuardInterceptPresentation.Play(guard); var host = root.AddComponent<GuardInterceptCheckRunner>(); host.StartCoroutine(routine);
            yield return new WaitForSecondsRealtime(.30f);
            Check(GuardInterceptPresentation.ActiveCount == 1 && PresentationSequenceLock.IsLocked && Time.timeScale == 0, "Interception did not pause battle");
            var image = go.GetComponentInChildren<RawImage>(); Check(image != null && image.texture != null && !image.raycastTarget, "Guard animation missing");
            var focus = root.GetComponentInChildren<AttackMotionFocusGraphic>();
            Check(focus != null && focus.Opacity > .9f && focus.EntryCount == 1, "Guard battle lowlight missing");
            yield return new WaitForEndOfFrame(); var capture = ScreenCapture.CaptureScreenshotAsTexture(); if (capture != null) { File.WriteAllBytes(Root+"guard-live.png",capture.EncodeToPNG()); Object.Destroy(capture); }
            yield return new WaitForSecondsRealtime(.85f);
            Check(GuardInterceptPresentation.ActiveCount == 0 && go.GetComponentInChildren<RawImage>() == null, "Interception did not clean up");
            Check(Time.timeScale > 0 && !PresentationSequenceLock.IsLocked, "Interception leaked progression lock");
            Check(root.GetComponentInChildren<AttackMotionFocusGraphic>() == null, "Guard lowlight leaked");
            // Exercise a translucent source: a solid draw face must hide the background.
            drawTexture = new Texture2D(32,48,TextureFormat.RGBA32,false); var pixels = new Color[32*48];
            for(int i=0;i<pixels.Length;i++)pixels[i]=new Color(1,0,0,.15f);
            drawTexture.SetPixels(pixels);drawTexture.Apply(); drawSprite=Sprite.Create(drawTexture,new Rect(0,0,32,48),Vector2.one*.5f);
            CardFaceFit.SetDrawSprite(guard.artworkImage,drawSprite); yield return null; yield return new WaitForEndOfFrame();
            var shot=ScreenCapture.CaptureScreenshotAsTexture();
            var center=RectTransformUtility.WorldToScreenPoint(null,guard.artworkImage.rectTransform.TransformPoint(guard.artworkImage.rectTransform.rect.center));
            var pixel=shot.GetPixel(Mathf.Clamp(Mathf.RoundToInt(center.x),0,shot.width-1),Mathf.Clamp(Mathf.RoundToInt(center.y),0,shot.height-1)); Object.Destroy(shot);
            Check(pixel.r>.9f && pixel.g<.1f,"Draw face still translucent: "+pixel);
            CardFaceFit.SetDrawSprite(guard.artworkImage,data.artwork); Canvas.ForceUpdateCanvases();
            Check(guard.artworkImage.overrideSprite == data.artwork && guard.artworkImage.material.GetFloat("_OpaqueFace") == 1,"Draw face swap retained the back");
            host.StartCoroutine(GuardInterceptPresentation.Play(guard)); yield return new WaitForSecondsRealtime(.18f); Object.Destroy(go); yield return new WaitForSecondsRealtime(.15f);
            Check(GuardInterceptPresentation.ActiveCount == 0 && Time.timeScale > 0, "Destroyed Guard leaked effect or pause");
            File.WriteAllText(Root+"result.txt", "PASS: larger native AE Guard; battle lowlight with card cutout and cleanup; resting and non Guard excluded; battle pause/resume; translucent draw-source rendered fully opaque (pixel checked); face swap clears previous sprite; cancellation cleanup.");
        }
        finally { if(root != null) Object.Destroy(root); if(data != null) Object.Destroy(data); if(drawSprite!=null)Object.Destroy(drawSprite); if(drawTexture!=null)Object.Destroy(drawTexture); }
    }
}
public sealed class GuardInterceptCheckRunner : MonoBehaviour { }
public sealed class GuardInterceptCheckHost : MonoBehaviour
{
    IEnumerator Start()
    {
        var job = GuardInterceptChecks.Run();
        while(true) { bool next; try { next = job.MoveNext(); } catch(Exception e) { File.WriteAllText(GuardInterceptChecks.Root+"result.txt", "FAIL: "+e); break; } if(!next) break; yield return job.Current; }
        (job as IDisposable)?.Dispose(); Destroy(gameObject);
    }
}
