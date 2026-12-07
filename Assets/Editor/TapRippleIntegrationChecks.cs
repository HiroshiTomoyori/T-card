using System;
using System.Collections;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

[InitializeOnLoad]
public static class TapRippleIntegrationChecks
{
    const string Key = "TCard.TapRippleChecks";
    const string Output = "C:/Users/misak/Documents/Codex/2026-10-23/new-chat/outputs/tap-integration";
    static bool started, launched;
    static TapRippleIntegrationChecks() { EditorApplication.update += Tick; }
    [MenuItem("Tools/T-card/Validate Tap Ripple Integration", false, -16)]
    static void Begin()
    {
        Directory.CreateDirectory(Output); File.WriteAllText(Output + "/result.txt", "RUNNING");
        started = launched = false; SessionState.SetBool(Key, true); EditorApplication.isPaused = false; EditorApplication.isPlaying = true;
    }
    static void Tick()
    {
        if (!SessionState.GetBool(Key, false) || !EditorApplication.isPlaying || EditorApplication.isCompiling || started) return;
        var title = UnityEngine.Object.FindFirstObjectByType<TitleManager>();
        if (!launched && title != null && title.difficultyScreen != null && title.difficultyScreen.activeInHierarchy)
        { launched = true; title.SelectDifficulty(); return; }
        var dealer = UnityEngine.Object.FindFirstObjectByType<HandDealer>();
        if (dealer == null || !dealer.IsOpeningDecisionReady) return;
        started = true; dealer.StartCoroutine(Guard(Run(dealer)));
    }
    static IEnumerator Guard(IEnumerator run)
    {
        while (true)
        {
            bool more; object current;
            try { more = run.MoveNext(); current = more ? run.Current : null; }
            catch (Exception e) { Finish("FAIL: " + e); yield break; }
            if (!more) break; yield return current;
        }
        Finish("PASS: AE 35-frame RGBA animation; exact tap position; unscaled playback and expiry while paused; pooled concurrent taps; non-intercepting overlay; both resource auras reduced and purple. Native runtime screenshot captured.");
    }
    static void Check(bool ok, string message) { if (!ok) throw new Exception(message); }
    static IEnumerator Run(HandDealer dealer)
    {
        var turn = dealer.turnManager; dealer.turnManager = null;
        typeof(HandDealer).GetMethod("CompleteOpeningSelection", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(dealer, null);
        dealer.turnManager = turn; turn.enabled = false;
        yield return new WaitForSecondsRealtime(.3f);
        var tap = UnityEngine.Object.FindFirstObjectByType<TapRipplePresentation>();
        Check(tap != null && tap.FrameCount == 35, "AE tap frames missing");
        Check(Resources.Load<TapRippleSettings>("TCardTap/TapRippleSettings") == tap.Settings, "Tap settings asset not linked");
        Check(!ShaderUtil.ShaderHasError(Resources.Load<Shader>("TCardTap/TapRipple")), "Tap shader compilation failed");
        Check(!ShaderUtil.ShaderHasError(Resources.Load<Shader>("TCardResource/LiquidResource")), "Resource shader compilation failed");
        Check(tap.GetComponent<GraphicRaycaster>() == null, "Overlay intercepts input");
        foreach (var s in new[] { Resources.Load<LiquidResourceSettings>("TCardResource/LiquidResourceSettings"), Resources.Load<LiquidResourceSettings>("TCardResource/EnemyLiquidResourceSettings") })
            Check(s != null && s.auraPadding <= 10 && s.auraStrength <= .15f && s.glowColor.b > s.glowColor.r && s.glowColor.r > s.glowColor.g, "Resource aura not quiet purple");
        Time.timeScale = 0;
        Vector2 point = new Vector2(Screen.width * .49f, Screen.height * .48f);
        tap.Play(point); yield return new WaitForSecondsRealtime(.25f);
        Check(tap.ActiveCount == 1, "Tap did not play while paused");
        foreach (var image in tap.GetComponentsInChildren<RawImage>())
        {
            Check(!image.raycastTarget && !image.maskable, "Tap image intercepts UI or is clipped");
            if (!image.enabled) continue;
            Check(Vector2.Distance(RectTransformUtility.WorldToScreenPoint(null, image.transform.position), point) < 1, "Ripple missed screen tap position");
            Check(image.texture != null && image.texture.name != "frame_000000", "AE frames did not advance");
        }
        yield return new WaitForEndOfFrame(); ScreenCapture.CaptureScreenshot(Output + "/Tap-And-Quiet-Resources.png");
        for (int i = 0; i < 20; i++) tap.Play(point + Vector2.right * i);
        Check(tap.ActiveCount <= tap.Settings.simultaneousTaps, "Tap pool grew beyond limit");
        yield return new WaitForSecondsRealtime(1.3f);
        Check(tap.ActiveCount == 0, "Tap did not expire while paused");
    }
    static void Finish(string result)
    {
        Time.timeScale = 1; File.WriteAllText(Output + "/result.txt", DateTime.Now.ToString("o") + "\n" + result);
        SessionState.SetBool(Key, false); EditorApplication.isPlaying = false;
    }
}

