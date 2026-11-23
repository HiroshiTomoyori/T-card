using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;

[InitializeOnLoad]
public static class RaiseGlowDiagnostics
{
    const string Key = "TCardRaiseGlowProbe";
    const string Folder = "C:/Users/misak/Documents/Codex/2026-10-23/new-chat/work/raise-glow-refinement";
    const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;
    static bool launched, started;
    static RaiseGlowDiagnostics() { EditorApplication.update += Tick; }
    [MenuItem("Tools/T-card/Validate Raise Glow (Play)", false, -3)]
    static void Begin()
    {
        launched = started = false;
        File.WriteAllText(Folder + "/result.txt", "RUNNING");
        SessionState.SetBool(Key, true); EditorApplication.isPlaying = true;
    }
    static void Tick()
    {
        if (!SessionState.GetBool(Key, false) || !EditorApplication.isPlaying || EditorApplication.isCompiling || started) return;
        var title = UnityEngine.Object.FindFirstObjectByType<TitleManager>();
        if (!launched && title != null && title.difficultyScreen != null && title.difficultyScreen.activeInHierarchy)
        { launched = true; title.SelectDifficulty(); return; }
        var d = UnityEngine.Object.FindFirstObjectByType<HandDealer>();
        if (d != null && d.IsOpeningDecisionReady) { started = true; d.StartCoroutine(Probe(d)); }
    }
    static void Finish(string text)
    {
        File.WriteAllText(Folder + "/result.txt", text); Debug.Log("[Raise glow] " + text);
        SessionState.SetBool(Key, false); EditorApplication.isPlaying = false;
    }
    static void Check(bool value, string message) { if (!value) throw new Exception(message); }
    static void Flag(TurnManager t, string name, bool value) { typeof(TurnManager).GetField(name, Private).SetValue(t, value); }
    static TurnDrawHighlightGraphic Halo(FieldDropPresentation v) => (TurnDrawHighlightGraphic)typeof(FieldDropPresentation).GetField("raiseCore", Private).GetValue(v);
    static IEnumerator Probe(HandDealer d)
    {
        var t = d.turnManager; d.turnManager = null;
        typeof(HandDealer).GetMethod("CompleteOpeningSelection", Private).Invoke(d, null); d.turnManager = t;
        typeof(TurnManager).GetField("inactivityTimersEnabled", Private).SetValue(t, false);
        yield return new WaitForSecondsRealtime(.4f);
        Flag(t, "isPlayerTurnActive", true); Flag(t, "isPlayerMainPhase", true);
        Flag(t, "isBattlePhase", false); Flag(t, "isEndingTurn", false);
        var hand = d.handArea.GetComponent<HandController>(); hand.ChangeState(false);
        var king = d.handArea.GetComponentsInChildren<CardController>().First(c => c.data != null);
        king.SetData(AssetDatabase.LoadAssetAtPath<CardData>("Assets/CardData/Spade_K.asset"));
        var cards = new CardController[3];
        for (int i = 0; i < 3; i++)
        {
            cards[i] = UnityEngine.Object.Instantiate(d.proHandCardPrefab, t.playerBattleArea).GetComponent<CardController>();
            cards[i].SetData(AssetDatabase.LoadAssetAtPath<CardData>("Assets/CardData/Spade_" + new[] { "7", "8", "6" }[i] + ".asset"));
            t.playerBattleArea.GetComponent<BattleAreaLayout>().PlaceImmediately(cards[i]);
        }
        yield return new WaitForSecondsRealtime(.5f);
        var zone = t.playerBattleArea.GetComponent<BattleDropZone>(); zone.useCostCheck = false;
        var view = zone.FieldPresentation; var drag = king.GetComponent<CardDrag>();
        var ev = new PointerEventData(EventSystem.current) { pointerDrag = king.gameObject,
            position = RectTransformUtility.WorldToScreenPoint(null, king.transform.position) };
        drag.OnBeginDrag(ev);
        string failure = null;
        foreach (var basis in cards)
        {
            ev.position = RectTransformUtility.WorldToScreenPoint(null, basis.artworkImage.rectTransform.position);
            drag.OnDrag(ev); yield return null; yield return new WaitForEndOfFrame();
            try
            {
                Check(drag.IsDragging, "Real hand drag failed");
                var halo = Halo(view); bool valid = basis != cards[2];
                Check(halo != null && halo.enabled == valid, "Raise glow did not follow eligible targets");
                Check(GameObject.Find("Dragged King violet glow") == null, "Dragged King aura remains");
                if (valid)
                {
                    Check(halo.GetComponent<CanvasRenderer>() != null, "White core renderer missing");
                    Check(!halo.surface && !halo.raycastTarget && !halo.maskable, "Normal card-play halo profile/input changed");
                    var tint = (Color)typeof(TurnDrawHighlightGraphic).GetField("tint", Private).GetValue(halo);
                    Check(tint == Color.white, "Fine core is not white");
                    var aura = (FieldHighlightGraphic)typeof(FieldDropPresentation).GetField("raiseGlow", Private).GetValue(view);
                    Check(aura != null && aura.enabled && aura.material.GetColor("_FieldColor") == new Color(.41f, .095f, .84f), "Original purple aura changed");
                    Check(halo.rimWidth <= 1.21f, "White core is too broad");
                    var s = FieldHighlightSettings.Load();
                    float unit = view.TargetRect.rect.width / view.ScreenRectangle.width * Screen.width / 720f * .42f;
                    float spread = (float)typeof(TurnDrawHighlightGraphic).GetField("spread", Private).GetValue(halo);
                    Check(Mathf.Abs(spread - 1.8f * unit) < .01f, "White core softness changed");
                    var oldExtent = (Vector2)aura.material.GetVector("_PanelSize");
                    var corners = new Vector3[4]; basis.artworkImage.rectTransform.GetWorldCorners(corners);
                    var cornerA = view.TargetRect.InverseTransformPoint(corners[0]); var cornerB = view.TargetRect.InverseTransformPoint(corners[2]);
                    var cardSize = new Vector2(Mathf.Abs(cornerB.x - cornerA.x), Mathf.Abs(cornerB.y - cornerA.y));
                    Check(Vector2.Distance(oldExtent, cardSize + Vector2.one * (s.outwardSpread + s.blur * 4 + 30) * unit * 2) < .1f, "Purple glow extent changed");
                }
            }
            catch (Exception e) { failure = e.ToString(); break; }
            if (basis == cards[0])
            {
                var image = ScreenCapture.CaptureScreenshotAsTexture();
                File.WriteAllBytes(Folder + "/raise-target.png", image.EncodeToPNG()); UnityEngine.Object.Destroy(image);
                var group = king.GetComponent<CanvasGroup>(); float opacity = group.alpha; group.alpha = 0;
                yield return new WaitForEndOfFrame();
                var detail = ScreenCapture.CaptureScreenshotAsTexture();
                File.WriteAllBytes(Folder + "/purple-white-core.png", detail.EncodeToPNG()); UnityEngine.Object.Destroy(detail); group.alpha = opacity;
                float before = (float)typeof(TurnDrawHighlightGraphic).GetField("amount", Private).GetValue(Halo(view));
                yield return new WaitForSecondsRealtime(.45f);
                float after = (float)typeof(TurnDrawHighlightGraphic).GetField("amount", Private).GetValue(Halo(view));
                if (Mathf.Abs(before - after) < .001f) { failure = "Breathing did not animate"; break; }
            }
        }
        if (failure != null) { Finish("FAIL: " + failure); yield break; }
        ev.position = new Vector2(view.ScreenRectangle.xMin + 12, view.ScreenRectangle.center.y);
        drag.OnDrag(ev); yield return new WaitForSecondsRealtime(.2f);
        try
        {
            Check(!Halo(view).enabled && view.IsTargeted, "Normal field-play highlight changed");
            Check(view.Glow is FieldHighlightGraphic, "Regular field glow renderer changed");
        }
        catch (Exception e) { failure = e.ToString(); }
        ev.position = new Vector2(-30, -30); drag.OnDrag(ev); drag.OnEndDrag(ev);
        yield return new WaitForSecondsRealtime(.4f);
        if (Halo(view).enabled || king.transform.parent != d.handArea) failure = "Cancel did not clean up and return King";
        Finish(failure != null ? "FAIL: " + failure : "PASS: real King drag; eligible 7/8 targets keep original purple aura and exact outer extent, plus a separate ultra-fine white core; breathing animates; no King drag aura; invalid target, normal field highlight and cancel verified. No scene saved.");
    }
}
