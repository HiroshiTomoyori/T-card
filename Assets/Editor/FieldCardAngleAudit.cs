using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class FieldCardAngleAudit
{
    const string ProbeKey = "TCardFieldAngleCapture";
    static bool launched;
    static FieldCardAngleAudit() { EditorApplication.update += Tick; EditorApplication.playModeStateChanged += state => { if (state == PlayModeStateChange.EnteredEditMode) SessionState.SetBool(ProbeKey, false); }; }
    [MenuItem("Tools/T-card/Audit Field Angles With Normal Play", false, -5)]
    public static void BeginProbe()
    {
        launched = false;
        SessionState.SetBool(ProbeKey, true);
        EditorApplication.ExecuteMenuItem("Tools/T-card/Validate Field Highlight (Play)");
    }
    static void Tick()
    {
        if (!SessionState.GetBool(ProbeKey, false) || EditorApplication.isCompiling) return;
        if (!EditorApplication.isPlaying) return;
        var title = UnityEngine.Object.FindFirstObjectByType<TitleManager>();
        if (!launched && title != null && title.difficultyScreen != null && title.difficultyScreen.activeInHierarchy)
        { launched = true; title.SelectDifficulty(); }
        var turn = UnityEngine.Object.FindFirstObjectByType<TurnManager>();
        if (turn == null || turn.playerBattleArea == null || CardPlayPresentation.IsPlaying) return;
        var layouts = turn.playerBattleArea.GetComponentsInChildren<CardController>();
        if (layouts.Length > 0) Run();
    }
    [Serializable] class CardAngles
    {
        public string side, card;
        public Vector3 rootLocal, rootWorld, artworkLocal, artworkWorld, tilter, dragRotator;
        public float topEdgeDegrees, bottomEdgeDegrees, leftLeanDegrees, rightLeanDegrees;
        public bool ccpEnabled;
    }
    [Serializable] class Report
    {
        public string time; public bool playing;
        public Vector3 playerFieldRotation, enemyFieldRotation;
        public List<CardAngles> cards = new List<CardAngles>();
    }
    static Vector3 Angles(Transform t)
    {
        if (t == null) return Vector3.zero;
        var e = t.localEulerAngles;
        return new Vector3(Mathf.DeltaAngle(0,e.x),Mathf.DeltaAngle(0,e.y),Mathf.DeltaAngle(0,e.z));
    }
    [MenuItem("Tools/T-card/Audit Field Card Angles", false, -4)]
    public static void Run()
    {
        var report = new Report { time = DateTime.Now.ToString("o"), playing = EditorApplication.isPlaying };
        var turn = UnityEngine.Object.FindFirstObjectByType<TurnManager>();
        if (turn != null)
        {
            report.playerFieldRotation = turn.playerBattleArea.eulerAngles;
            report.enemyFieldRotation = turn.enemyBattleArea.eulerAngles;
            foreach (var field in new[] { turn.playerBattleArea, turn.enemyBattleArea })
                foreach (Transform child in field)
                {
                    var card = child.GetComponent<CardController>();
                    if (card == null || card.data == null || card.artworkImage == null || !child.gameObject.activeInHierarchy) continue;
                    var artwork = card.artworkImage.rectTransform;
                    var canvas = artwork.GetComponentInParent<Canvas>();
                    var camera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
                    var corners = new Vector3[4]; artwork.GetWorldCorners(corners);
                    var p = new Vector2[4];
                    for (int i=0;i<4;i++) p[i] = RectTransformUtility.WorldToScreenPoint(camera,corners[i]);
                    var pro = child.GetComponent<CCP.Card>();
                    var top = p[2]-p[1]; var bottom = p[3]-p[0]; var left = p[1]-p[0]; var right = p[2]-p[3];
                    report.cards.Add(new CardAngles {
                        side = field == turn.playerBattleArea ? "player" : "enemy", card = card.data.cardName,
                        rootLocal = Angles(child), rootWorld = child.eulerAngles,
                        artworkLocal = Angles(artwork), artworkWorld = artwork.eulerAngles,
                        tilter = Angles(pro != null && pro.cardTilter != null ? pro.cardTilter.transform : null),
                        dragRotator = Angles(pro != null && pro.cardDragRotator != null ? pro.cardDragRotator.transform : null),
                        ccpEnabled = pro != null && pro.enabled,
                        topEdgeDegrees = Mathf.Atan2(top.y,top.x)*Mathf.Rad2Deg,
                        bottomEdgeDegrees = Mathf.Atan2(bottom.y,bottom.x)*Mathf.Rad2Deg,
                        leftLeanDegrees = Mathf.Atan2(left.x,left.y)*Mathf.Rad2Deg,
                        rightLeanDegrees = Mathf.Atan2(right.x,right.y)*Mathf.Rad2Deg
                    });
                }
        }
        File.WriteAllText("C:/Users/misak/Documents/Codex/2026-10-23/new-chat/work/field-card-angle-audit/result.json",JsonUtility.ToJson(report,true));

    }
}
