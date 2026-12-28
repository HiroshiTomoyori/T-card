using System;
using System.IO;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class RaiseCounterChecks
{
    const string Report = "C:/Users/misak/Documents/Codex/2026-10-23/new-chat/work/raise-amethyst/unity-check.txt";
    static RaiseCounterChecks() { EditorApplication.delayCall += RunOnce; }
    static void RunOnce()
    {
        if (Application.isBatchMode || SessionState.GetBool("Amethyst.Checks.v2", false)) return;
        SessionState.SetBool("Amethyst.Checks.v2", true);
        Validate();
    }
    [MenuItem("T-card/Checks/Raise Amethyst")]
    public static void Validate()
    {
        try
        {
            foreach (string name in new[] { "Pulse", "Rim" })
            {
                var texture = Resources.Load<Texture2D>("TCardRaiseCounter/" + name);
                Check(texture != null && texture.width == (name == "Rim" ? 1960 : 1568) && texture.height == (name == "Rim" ? 3528 : 2352), "Atlas import: " + name);
            }
            for (int frame = 0; frame < 96; frame++)
            {
                Rect uv = RaiseCounterPresentation.FrameUV(frame);
                Check(uv.xMin >= 0 && uv.yMin >= 0 && uv.xMax <= 1 && uv.yMax <= 1, "UV bounds: " + frame);
            }
            for (int frame = 0; frame < 180; frame++)
            {
                Rect uv = RaiseCounterPresentation.FrameUV(frame, true);
                Check(uv.xMin >= 0 && uv.yMin >= 0 && uv.xMax <= 1 && uv.yMax <= 1, "Idle UV bounds: " + frame);
            }
            Check(RaiseCounterPresentation.IdleFrame(.5f) == 15, "Half-speed idle");
            Check(RaiseCounterPresentation.IdleFrame(179f / 30) == 179, "Idle final frame");
            Check(RaiseCounterPresentation.IdleFrame(6f) == 0, "Idle seamless loop");
            Check(RaiseCounterPresentation.SpentFrame(0) == 0, "Pulse start");
            Check(RaiseCounterPresentation.SpentFrame(.8f) == 48, "Pulse source speed");
            Check(RaiseCounterPresentation.SpentFrame(1.6f) == 95, "Pulse end");
            Check(RaiseCounterPresentation.SpentFrame(999) == 95, "Hold final frame");
            Check(RaiseCounterPresentation.SpentFrame(float.PositiveInfinity) == 95, "Restored used marker");
            File.WriteAllText(Report, "PASS: both RGBA atlases imported at full atlas resolution; all 96 frame UVs in bounds; half-speed idle; seamless loop; 1.6-second Pulse; final-frame hold, including already-used markers.");
        }
        catch (Exception e) { File.WriteAllText(Report, "FAIL: " + e); Debug.LogException(e); }
    }
    static void Check(bool ok, string message) { if (!ok) throw new Exception(message); }
}
