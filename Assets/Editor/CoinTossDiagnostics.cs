using System;
using System.IO;
using System.Collections;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public static class CoinTossDiagnostics
{
    [InitializeOnLoadMethod]
    private static void QueueValidation()
    {
        if (SessionState.GetBool("TCardCoinV4Validated", false)) return;
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating) { QueueValidation(); return; }
            SessionState.SetBool("TCardCoinV4Validated", true);
            Validate();
        };
    }

    [MenuItem("Tools/T-card/Validate 2D Coin Toss")]
    public static void Validate()
    {
        string dir = Path.Combine(Path.GetDirectoryName(Application.dataPath), "Temp", "TCardCoinValidation");
        Directory.CreateDirectory(dir);
        try
        {
            var s = Resources.Load<CoinTossSettings>("TCardCoin/CoinTossSettings");
            if (s == null || s.butterflyTexture == null || s.moonTexture == null || s.coinShader == null)
                throw new Exception("Coin asset references are missing.");
            if (ShaderUtil.ShaderHasError(s.coinShader)) throw new Exception("Coin shader has compiler errors.");
            var script = AssetDatabase.LoadAssetAtPath<MonoScript>("Assets/Scripts/CoinTossManager.cs");
            if (script == null || script.GetClass() != typeof(CoinTossManager)) throw new Exception("Manager MonoScript is not bound.");
            foreach (bool front in new[] { true, false })
            {
                var p = CoinTossMotion.Evaluate(s, 1f, front);
                if ((p.cosine > 0) != front || Mathf.Abs(p.sine) > 0.0001f) throw new Exception("Result face mismatch.");
            }
            if(s.useTarotMotion)
            {
                var start=CoinTossMotion.EvaluateTime(s,0,true);
                var apex=CoinTossMotion.EvaluateTime(s,s.duration*.47f,true);
                if(apex.depth>=start.depth||apex.arc<.99f)throw new Exception("Tarot depth jump failed.");
                float a=CoinTossMotion.EvaluateTime(s,s.duration-.0001f,true).angleDegrees;
                float b=CoinTossMotion.EvaluateTime(s,s.duration,true).angleDegrees;
                float c=CoinTossMotion.EvaluateTime(s,s.duration+.0001f,true).angleDegrees;
                if(Mathf.Abs((b-a)-(c-b))>.03f)throw new Exception("Angular momentum breaks at settling transition.");
                var held=CoinTossMotion.EvaluateTime(s,s.ResultStart,true);
                if(held.exitProgress!=0||s.ExitStart<=s.ResultStart)throw new Exception("Coin exits before the result hold.");
            }
            RenderSamples(s, dir);
            File.WriteAllText(Path.Combine(dir, "result.txt"), "PASS: C# compiled; shader compiled; textures/settings referenced; both result faces correct; Unity camera samples rendered.\nUnity " + Application.unityVersion);
            Debug.Log("T-card 2D Coin Toss validated. " + dir);
        }
        catch (Exception ex)
        {
            File.WriteAllText(Path.Combine(dir, "result.txt"), "FAIL: " + ex);
            Debug.LogException(ex);
        }
    }

    private static void RenderSamples(CoinTossSettings s, string dir)
    {
        Scene preview = EditorSceneManager.NewPreviewScene();
        RenderTexture rt = null;
        Texture2D image = null;
        TMP_FontAsset contrastFont=null;Material contrastMaterial=null;
        try
        {
            var cameraObject = new GameObject("Coin validation camera", typeof(Camera));
            SceneManager.MoveGameObjectToScene(cameraObject, preview);
            var camera = cameraObject.GetComponent<Camera>();
            camera.scene = preview;
            camera.transform.position = new Vector3(0, 0, -10000);
            camera.orthographic = true; camera.orthographicSize = 462;
            camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = Color.black;
            camera.cullingMask = 1 << 31; camera.nearClipPlane = 0.1f; camera.farClipPlane = 10;
            rt = new RenderTexture(432, 924, 24); camera.targetTexture = rt;
            var canvasObject = new GameObject("Coin validation canvas", typeof(Canvas));
            SceneManager.MoveGameObjectToScene(canvasObject, preview); canvasObject.layer = 31;
            var canvas = canvasObject.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera; canvas.planeDistance = 1;
            var board = new GameObject("Original board", typeof(RectTransform), typeof(RawImage));
            board.layer = 31; board.transform.SetParent(canvasObject.transform, false);
            var br = board.GetComponent<RectTransform>(); br.anchorMin = Vector2.zero; br.anchorMax = Vector2.one; br.offsetMin = br.offsetMax = Vector2.zero;
            board.GetComponent<RawImage>().texture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Image/gameScreen.png");
            var go = new GameObject("Coin validation graphic", typeof(RectTransform), typeof(CoinTossGraphic));
            go.layer = 31; go.transform.SetParent(canvasObject.transform, false);
            var gr = go.GetComponent<RectTransform>(); gr.anchorMin = Vector2.zero; gr.anchorMax = Vector2.one; gr.offsetMin = gr.offsetMax = Vector2.zero;
            var graphic = go.GetComponent<CoinTossGraphic>();
            image = new Texture2D(432, 924, TextureFormat.RGB24, false);
            Canvas.ForceUpdateCanvases();
            foreach(bool front in new[]{true,false})
            foreach (float t in s.useTarotMotion?new[] { 0f,.25f,.46f,.78f,1.02f,1.7f,2.99f,3.16f,3.5f }:new[] { 0f, 0.4f, 0.64f, 0.9f, 1.64f, 2f })
            {
                graphic.ShowFrame(s,s.useTarotMotion?CoinTossMotion.EvaluateTime(s,t,front):CoinTossMotion.Evaluate(s,t/2f,front));
                Canvas.ForceUpdateCanvases(); camera.Render();
                var previous = RenderTexture.active;
                RenderTexture.active = rt;
                image.ReadPixels(new Rect(0, 0, 432, 924), 0, 0); image.Apply();
                RenderTexture.active = previous;
                File.WriteAllBytes(Path.Combine(dir, "unity-"+(front?"front-":"reverse-") + t.ToString("F2", System.Globalization.CultureInfo.InvariantCulture) + ".png"), image.EncodeToPNG());
            }
            if(s.useTarotMotion)
            {
                board.SetActive(false);
                var labelObject=new GameObject("Contrast result",typeof(RectTransform),typeof(TextMeshProUGUI));labelObject.layer=31;labelObject.transform.SetParent(canvasObject.transform,false);
                var label=labelObject.GetComponent<TextMeshProUGUI>();
                if(s.resultFont!=null)label.font=s.resultFont;
                else if(s.resultSourceFont!=null){contrastFont=TMP_FontAsset.CreateFontAsset(s.resultSourceFont,90,12,UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA,1024,1024);label.font=contrastFont;}
                else label.font=TMP_Settings.defaultFontAsset;
                label.alignment=TextAlignmentOptions.Center;label.textWrappingMode=TextWrappingModes.NoWrap;label.extraPadding=true;label.color=s.resultColor;label.fontSize=s.resultFontSize*s.overallScale;
                label.rectTransform.anchorMin=label.rectTransform.anchorMax=Vector2.one*.5f;label.rectTransform.sizeDelta=new Vector2(400,80);label.rectTransform.anchoredPosition=new Vector2(s.resultOffset.x,-s.resultOffset.y)*s.overallScale;
                CoinTossGraphic.StyleResult(label,s,ref contrastMaterial);
                foreach(bool front in new[]{true,false})foreach(bool bright in new[]{true,false})
                {
                    camera.backgroundColor=bright?Color.white:Color.black;label.text=front==s.justiceMeansFirst?"FIRST":"SECOND";
                    graphic.ShowFrame(s,CoinTossMotion.EvaluateTime(s,s.ResultStart+s.resultFadeSeconds+.1f,front));label.ForceMeshUpdate();Canvas.ForceUpdateCanvases();camera.Render();
                    var old=RenderTexture.active;RenderTexture.active=rt;image.ReadPixels(new Rect(0,0,432,924),0,0);image.Apply();RenderTexture.active=old;
                    File.WriteAllBytes(Path.Combine(dir,"contrast-"+(front?"front-":"reverse-")+(bright?"white":"black")+".png"),image.EncodeToPNG());
                }
            }

        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(preview);
            if(contrastMaterial!=null)UnityEngine.Object.DestroyImmediate(contrastMaterial);
            if(contrastFont!=null){foreach(var atlas in contrastFont.atlasTextures)if(atlas!=null)UnityEngine.Object.DestroyImmediate(atlas);if(contrastFont.material!=null)UnityEngine.Object.DestroyImmediate(contrastFont.material);UnityEngine.Object.DestroyImmediate(contrastFont);}
            if (rt != null) UnityEngine.Object.DestroyImmediate(rt);
            if (image != null) UnityEngine.Object.DestroyImmediate(image);
        }
    }
}

[InitializeOnLoad]
public static class TarotCoinFlowDiagnostics
{
    static bool started,opened;
    static double deadline;
    static readonly string Folder="C:/Users/misak/Documents/Codex/2026-10-23/new-chat/work/tarot-coin-install/runtime";
    static TarotCoinFlowDiagnostics(){EditorApplication.update+=Tick;}
    [MenuItem("Tools/T-card/Validate Tarot Coin Flow (Play) %#F8", false, 0)]
    static void Begin(){Directory.CreateDirectory(Folder);CoinTossDiagnostics.Validate();SessionState.SetBool("TarotCoinFlowTest",true);started=opened=false;deadline=0;EditorApplication.isPlaying=true;}
    static void Tick()
    {
        if(!SessionState.GetBool("TarotCoinFlowTest",false)||!EditorApplication.isPlaying||EditorApplication.isCompiling)return;
        if(deadline==0)deadline=EditorApplication.timeSinceStartup+40;
        if(EditorApplication.timeSinceStartup>deadline){Finish("FAIL: timed out waiting for the menu/coin");return;}
        if(!opened){var title=UnityEngine.Object.FindFirstObjectByType<TitleManager>();if(title!=null){title.SelectNormal();opened=true;}}
        if(started)return;var coin=UnityEngine.Object.FindFirstObjectByType<CoinTossManager>();
        if(coin!=null&&coin.IsSpinning){started=true;coin.StartCoroutine(Probe(coin));}
    }
    static void Finish(string message){File.WriteAllText(Path.Combine(Folder,"result.txt"),message);Debug.Log(message);SessionState.SetBool("TarotCoinFlowTest",false);EditorApplication.isPlaying=false;}
    static void Check(bool value,string message){if(!value)throw new Exception(message);}
    static void Capture(string name){var t=ScreenCapture.CaptureScreenshotAsTexture();File.WriteAllBytes(Path.Combine(Folder,name+".png"),t.EncodeToPNG());UnityEngine.Object.Destroy(t);}
    static IEnumerator Probe(CoinTossManager coin)
    {
        var flow=UnityEngine.Object.FindFirstObjectByType<GameFlowManager>();var s=coin.settings;
        float start=Time.realtimeSinceStartup;bool sawLabel=false,sawExit=false,front=false;string failure=null;
        float labelSample=s.ResultStart+s.resultFadeSeconds+Mathf.Min(.12f,s.resultHoldSeconds*.5f);
        foreach(var sample in new[]{0f,.05f,s.duration*.48f,s.duration+.1f,labelSample,s.ExitStart+s.exitSeconds*.25f,s.ExitStart+s.exitSeconds*.6f})
        {
            while(Time.realtimeSinceStartup-start<sample/Mathf.Max(.05f,s.playbackSpeed))yield return null;
            yield return new WaitForEndOfFrame();Capture("coin-"+sample.ToString("F2",System.Globalization.CultureInfo.InvariantCulture));
            try
            {
                Check(coin.IsSpinning,"Coin stopped before the result/exit completed");
                Check(PresentationSequenceLock.IsLocked,"Coin input lock missing");
                Check(flow.turnResultPanel==null||!flow.turnResultPanel.activeInHierarchy,"Legacy result panel overlaps tarot result");
                var label=typeof(CoinTossManager).GetField("tarotLabel",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(coin) as TMPro.TextMeshProUGUI;
                if(Mathf.Abs(sample-labelSample)<.001f)
                {
                    Check(label!=null&&label.color.a>.9f,"Result label is not visible");
                    Check(label.fontSharedMaterial.GetFloat("_OutlineWidth")>0,"Result outline missing");
                    Check(s.ResultHighlightAt(sample)>.99f,"Coin result highlight did not fade in with label");
                    front=label.text=="FIRST";sawLabel=true;
                }
                if(sample>s.ExitStart)sawExit=true;
            }catch(Exception e){failure=e.ToString();break;}
        }
        if(failure!=null){Finish("FAIL: "+failure);yield break;}
        // Run this completion check on the persistent test callback, not the
        // coin host that GameFlowManager may deactivate after completion.
        SessionState.SetBool("TarotAwaitFinish",true);SessionState.SetBool("TarotExpectedFirst",front);SessionState.SetFloat("TarotEndEarliest",start+s.TotalSeconds/Mathf.Max(.05f,s.playbackSpeed)-.12f);
        SessionState.SetBool("TarotSawResult",sawLabel&&sawExit);
        EditorApplication.update+=FinishTick;
    }
    static void FinishTick()
    {
        if(!SessionState.GetBool("TarotAwaitFinish",false)){EditorApplication.update-=FinishTick;return;}
        var coin=UnityEngine.Object.FindFirstObjectByType<CoinTossManager>(FindObjectsInactive.Include);if(coin==null||coin.IsSpinning)return;
        SessionState.SetBool("TarotAwaitFinish",false);EditorApplication.update-=FinishTick;
        try{
            Check(Time.realtimeSinceStartup>=SessionState.GetFloat("TarotEndEarliest",0),"Match proceeded before the exit ended");
            Check(!PresentationSequenceLock.IsLocked,"Input lock leaked after coin completion");
            var flow=UnityEngine.Object.FindFirstObjectByType<GameFlowManager>();Check(flow!=null&&flow.PlayerFirst==SessionState.GetBool("TarotExpectedFirst",false),"Result face does not match turn order");
            Check(SessionState.GetBool("TarotSawResult",false),"Result/exit not observed");
            Finish("PASS: menu starts Tarot coin; input stays blocked through flight, settling, result and exit; label visible; no duplicate result window; turn order matches face; completion waits for exit; input restored.");
        }catch(Exception e){Finish("FAIL: "+e);}
    }
}
