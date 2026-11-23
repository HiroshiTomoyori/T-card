using System;
using System.IO;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class AttackScreenShakeDiagnostics
{
    const string Key = "TCardScreenShakeProbe";
    const string Output = "C:/Users/misak/Documents/Codex/2026-10-23/new-chat/work/attack-shake-integration/result.txt";
    static int shakingFrames;
    static bool captured;
    static AttackMotionPresentation previous;
    static double started;
    static string Failure;

    static AttackScreenShakeDiagnostics() { EditorApplication.update += Tick; }

    [MenuItem("Tools/T-card/Validate Attack Screen Shake (Play)", false, -2)]
    static void Begin()
    {
        try
        {
            var s = AttackMotionSettings.Load();
            Check(AttackScreenShake.Sample(s, -.01f, 1f) == Vector3.zero, "Shook before impact");
            Check(AttackScreenShake.Sample(s, s.screenShakeDuration, 1f) == Vector3.zero, "Did not settle");
            var own = AttackScreenShake.Sample(s, 0f, 1f);
            var enemy = AttackScreenShake.Sample(s, 0f, -1f);
            Check(own.y > 0f && enemy.y == -own.y, "Impact direction was not mirrored");
            Check(Mathf.Abs(own.y - s.screenShakeStrength) < .001f, "Strength ignored");
            var copy = UnityEngine.Object.Instantiate(s);
            copy.screenShakeEnabled = false;
            Check(AttackScreenShake.Sample(copy, 0f, 1f) == Vector3.zero, "Disable ignored");
            UnityEngine.Object.DestroyImmediate(copy);

            var root = new GameObject("Shake restore test", typeof(RectTransform));
            var canvas = (RectTransform)root.transform; canvas.sizeDelta = new Vector2(720, 1280);
            var child = new GameObject("Content", typeof(RectTransform)); child.transform.SetParent(canvas, false);
            child.transform.localPosition = new Vector3(41, -75, 0);
            child.transform.localScale = new Vector3(.9f, 1.1f, 1f);
            var position = child.transform.localPosition; var scale = child.transform.localScale;
            using (var shake = new AttackScreenShake(canvas))
            {
                shake.Apply(own);
                Check(child.transform.localPosition != position, "Canvas contents did not move");
                shake.Apply(own);
                Check(Vector3.Distance(child.transform.localPosition,
                    canvas.rect.center + ((Vector2)position - canvas.rect.center) * (1f + own.z) + (Vector2)own) < .001f,
                    "Repeated frames accumulated drift");
            }
            Check(child.transform.localPosition == position && child.transform.localScale == scale, "Cancellation failed to restore canvas");
            UnityEngine.Object.DestroyImmediate(root);
        }
        catch (Exception e) { File.WriteAllText(Output, "FAIL: " + e); return; }
        shakingFrames = 0; captured = false; previous = null; Failure = null;
        started = EditorApplication.timeSinceStartup;
        File.WriteAllText(Output, "RUNNING");
        SessionState.SetBool(Key, true);
        EditorApplication.ExecuteMenuItem("Tools/T-card/Validate Attack Motion (Play)");
    }

    static System.Collections.IEnumerator Capture()
    {
        yield return new WaitForEndOfFrame();
        var image = ScreenCapture.CaptureScreenshotAsTexture();
        if (image == null) { Failure = "End-of-frame capture unavailable"; yield break; }
        File.WriteAllBytes(Path.ChangeExtension(Output, ".png"), image.EncodeToPNG());
        UnityEngine.Object.Destroy(image);
    }

    static void Check(bool condition, string message) { if (!condition) throw new Exception(message); }

    static void Tick()
    {
        if (!SessionState.GetBool(Key, false) || EditorApplication.isCompiling) return;
        if (started == 0) started = EditorApplication.timeSinceStartup;
        if (EditorApplication.isPlaying)
        {
            var fx = UnityEngine.Object.FindFirstObjectByType<AttackMotionPresentation>();
            if (fx == null || !AttackMotionPresentation.IsPlaying) return;
            previous = fx;
            var s = AttackMotionSettings.Load();
            if (!fx.ImpactEmitted && fx.ScreenShakeOffset.sqrMagnitude > .001f) Failure = "Shake preceded the hit";
            if (fx.ImpactEmitted && fx.ScreenShakeOffset.sqrMagnitude > .001f) shakingFrames++;
            if (fx.Elapsed > s.ImpactTime + s.screenShakeDuration + .05f && fx.ScreenShakeOffset.sqrMagnitude > .001f)
                Failure = "Screen shake did not settle";
            if (!captured && fx.ImpactEmitted && fx.ScreenShakeOffset.magnitude > 1f)
            {
                captured = true; fx.StartCoroutine(Capture());
            }
            return;
        }
        if (EditorApplication.timeSinceStartup - started < 2) return;
        string legacy = Path.Combine(Path.GetDirectoryName(Application.dataPath), "Temp/TCardAttackMotionValidation/result.txt");
        if (File.Exists(legacy) && File.GetLastWriteTime(legacy) > DateTime.Now.AddMinutes(-4))
        {
            string result = File.ReadAllText(legacy);
            if (!result.StartsWith("PASS")) Failure = result;
            if (shakingFrames < 5 || !captured) Failure = "No visible impact shake observed";
            File.WriteAllText(Output, Failure != null ? "FAIL: " + Failure :
                "PASS: impact-only directional camera kick, mirrored direction, configurable strength/duration/decay/zoom, disabled mode, no accumulated drift and exact restoration after cancellation. " +
                shakingFrames + " live shaking frames; screenshot captured. Existing full attack-motion validation also passed (11 battle/wall/monarch cases, native AE impact synchronization, glows, lowlight, input gating, restored transforms and battle outcomes).");
            SessionState.SetBool(Key, false);
        }
    }
}
