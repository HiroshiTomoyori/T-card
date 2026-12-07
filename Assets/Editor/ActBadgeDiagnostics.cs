using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

[InitializeOnLoad]
public static class ActBadgeDiagnostics
{
    const string Key = "TCardActBadgeProbe";
    const string Folder = "C:/Users/misak/Documents/Codex/2026-10-23/new-chat/work/act-badge-integration";
    static bool started, launched;
    static ActBadgeDiagnostics() { EditorApplication.update += Tick; }
    [MenuItem("Tools/T-card/Validate Act Hand Badge %#F10", false, -20)]
    public static void Begin()
    {
        started = launched = false;
        Directory.CreateDirectory(Folder);
        File.WriteAllText(Folder + "/result.txt", "RUNNING");
        SessionState.SetBool(Key, true);
        EditorApplication.isPaused = false;
        EditorApplication.isPlaying = true;
    }
    static void Tick()
    {
        if (!SessionState.GetBool(Key, false) || !EditorApplication.isPlaying || EditorApplication.isCompiling || started) return;
        var title = UnityEngine.Object.FindFirstObjectByType<TitleManager>();
        if (!launched && title != null && title.difficultyScreen != null && title.difficultyScreen.activeInHierarchy)
        { launched = true; title.SelectDifficulty(); return; }
        var dealer = UnityEngine.Object.FindFirstObjectByType<HandDealer>();
        if (dealer == null || dealer.handArea == null || dealer.handArea.childCount == 0 || !dealer.IsOpeningDecisionReady) return;
        started = true;
        dealer.StartCoroutine(Run(dealer));
    }
    static void Check(bool condition, string message) { if (!condition) throw new Exception(message); }
    static IEnumerator Run(HandDealer dealer)
    {
        var turn = dealer.turnManager;
        dealer.turnManager = null;
        typeof(HandDealer).GetMethod("CompleteOpeningSelection", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(dealer, null);
        dealer.turnManager = turn;
        var actData = AssetDatabase.FindAssets("t:CardData", new[] { "Assets/CardData" })
            .Select(g => AssetDatabase.LoadAssetAtPath<CardData>(AssetDatabase.GUIDToAssetPath(g)))
            .Where(BattleAreaLayout.IsSpell).ToArray();
        var settings = CardActionGlowSettings.Load();
        string failure = null;
        GameObject test = null;
        try
        {
            Check(actData.Length > 0, "No Act card data found");
            test = UnityEngine.Object.Instantiate(dealer.proHandCardPrefab, dealer.handArea);
            test.GetComponent<CardController>().SetData(actData[0]);
        }
        catch (Exception e) { failure = e.ToString(); }
        if (failure == null)
        {
            yield return new WaitForSecondsRealtime(.35f);
            try
            {
                var card = test.GetComponent<CardController>();
                var badge = test.GetComponent<CardActBadge>();
                Check(badge != null && badge.IsVisible, "Act badge missing from hand");
                var area = (Rect)typeof(AttackMotionPresentation).GetMethod("ArtworkRect", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).Invoke(null, new object[] { card.artworkImage });
                Check(Mathf.Abs(badge.BadgeRect.rect.width - area.width * settings.guardBadgeSize * settings.guardBadgeIdleSizeMultiplier) < .01f, "Badge size differs from Guard");
                var expected = area.min + Vector2.Scale(area.size, settings.guardBadgeInset);
                Check(Vector2.Distance(badge.BadgeRect.anchoredPosition, expected) < .01f, "Badge is not at the Guard inset");
                var images = badge.BadgeRect.GetComponentsInChildren<RawImage>();
                Check(images.Length == 2 && images.All(i => i.texture != null && !i.raycastTarget), "Missing textures or badge intercepts input");
                var halo = images.First(i => i.name.Contains("glow"));
                Check(Mathf.Abs(halo.rectTransform.rect.width / badge.BadgeRect.rect.width - 4.45f * settings.guardIdleGlowSpread / 1.15f) < .01f, "Glow extent is incorrect");
                Check(halo.material != null && halo.material.shader.name == "T-card/UI/Act Badge Glow", "Additive Act glow material missing");
                Check(!ShaderUtil.ShaderHasError(halo.material.shader), "Act glow shader has errors");
                var rose = images.First(i => i.name.Contains("artwork"));
                Check(Mathf.Abs(rose.rectTransform.rect.width / badge.BadgeRect.rect.width - 1.02f) < .01f, "Rose size correction missing");
                test.transform.SetParent(dealer.turnManager.playerBattleArea, false);
            }
            catch (Exception e) { failure = e.ToString(); }
            yield return null; yield return new WaitForEndOfFrame();
            if (failure == null)
                try { Check(!test.GetComponent<CardActBadge>().IsVisible, "Act badge remains visible on the field"); test.transform.SetParent(dealer.handArea, false); }
                catch (Exception e) { failure = e.ToString(); }
            yield return null; yield return new WaitForEndOfFrame();
            if (failure == null)
                try { Check(test.GetComponent<CardActBadge>().IsVisible, "Badge did not return to hand"); test.transform.SetParent(dealer.transform, false); }
                catch (Exception e) { failure = e.ToString(); }
            yield return null; yield return new WaitForEndOfFrame();
            if (failure == null)
                try { Check(!test.GetComponent<CardActBadge>().IsVisible, "Badge leaked into another zone"); }
                catch (Exception e) { failure = e.ToString(); }
        }
        if (test != null) UnityEngine.Object.Destroy(test);
        Directory.CreateDirectory(Folder);
        File.WriteAllText(Folder + "/result.txt", DateTime.Now.ToString("o") + "\n" +
            (failure ?? "PASS: real card prefab; Act classification; hand visibility; Guard size, inset and glow extent; noninteractive textures; field and other-zone hiding; return to hand."));
        SessionState.SetBool(Key, false);
        EditorApplication.isPlaying = false;
    }
}
