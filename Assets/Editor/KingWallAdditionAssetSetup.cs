using UnityEditor;
using UnityEngine;

public sealed class KingWallAdditionAssetSetup : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/Resources/TCardKingWall/Landing_")) return;
        var importer = (TextureImporter)assetImporter;
        importer.textureType = TextureImporterType.Default;
        importer.textureShape = TextureImporterShape.Texture2D;
        importer.alphaSource = TextureImporterAlphaSource.FromInput;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.isReadable = false;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.maxTextureSize = 2048;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.filterMode = FilterMode.Bilinear;
    }
    [MenuItem("Tools/T-card/King Wall Addition Settings")]
    static void OpenSettings()
    {
        AssetDatabase.ImportAsset("Assets/Resources/TCardKingWall/KingWallAdditionSettings.asset", ImportAssetOptions.ForceUpdate);
        Selection.activeObject = AssetDatabase.LoadAssetAtPath<KingWallAdditionSettings>("Assets/Resources/TCardKingWall/KingWallAdditionSettings.asset");
        EditorGUIUtility.PingObject(Selection.activeObject);
    }
}

[InitializeOnLoad]
public static class KingWallAdditionDiagnostics
{
    const string Key = "TCardKingWallProbe";
    const string Output = "C:/Users/misak/Documents/Codex/2026-10-23/new-chat/work/king-wall-integration/validation";
    static bool started, launched;
    static KingWallAdditionDiagnostics() { EditorApplication.update += Tick; }
    [MenuItem("Tools/T-card/Validate King Wall Addition (Play)", false, -1)]
    static void Begin() { started = launched = false; SessionState.SetBool(Key, true); EditorApplication.isPlaying = true; }
    static void Tick()
    {
        if (!SessionState.GetBool(Key, false) || started || !EditorApplication.isPlaying || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        var title = Object.FindFirstObjectByType<TitleManager>();
        if (!launched && title != null && title.difficultyScreen != null && title.difficultyScreen.activeInHierarchy) { launched = true; title.SelectDifficulty(); return; }
        var dealer = Object.FindFirstObjectByType<HandDealer>();
        if (dealer == null || !dealer.IsOpeningDecisionReady) return;
        started = true; dealer.StartCoroutine(Probe(dealer));
    }
    static void Finish(string result)
    {
        System.IO.Directory.CreateDirectory(Output);
        System.IO.File.WriteAllText(Output + "/result.txt", result);
        Debug.Log("[King wall validation] " + result);
        SessionState.SetBool(Key, false); EditorApplication.isPlaying = false;
    }
    static int DeckCount(HandDealer d, bool enemy) => ((System.Collections.ICollection)typeof(HandDealer).GetField(enemy ? "enemyDeck" : "currentDeck", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(d)).Count;
    static int WallCount(HandDealer d, bool enemy) => (int)typeof(HandDealer).GetField(enemy ? "enemyWallAliveCount" : "playerWallAliveCount", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(d);
    static void Capture(string name)
    {
        var image = ScreenCapture.CaptureScreenshotAsTexture();
        System.IO.File.WriteAllBytes(Output + "/" + name + ".png", image.EncodeToPNG()); Object.Destroy(image);
    }
    static System.Collections.IEnumerator Probe(HandDealer d)
    {
        System.IO.Directory.CreateDirectory(Output);
        var turn = d.turnManager;
        d.turnManager = null;
        typeof(HandDealer).GetMethod("CompleteOpeningSelection", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(d, null);
        d.turnManager = turn;
        typeof(TurnManager).GetField("inactivityTimersEnabled", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).SetValue(turn, false);
        yield return new WaitForSecondsRealtime(.4f);
        foreach (bool enemy in new[] { false, true })
        {
            var wallArea = enemy ? d.enemyWallArea : d.wallArea;
            var before = new System.Collections.Generic.HashSet<Transform>();
            foreach (Transform child in wallArea) before.Add(child);
            int deck = DeckCount(d, enemy), count = WallCount(d, enemy);
            var field = enemy ? turn.enemyBattleArea : turn.playerBattleArea;
            var go = Object.Instantiate(d.proHandCardPrefab, field);
            var king = go.GetComponent<CardController>();
            king.SetData(AssetDatabase.LoadAssetAtPath<CardData>("Assets/CardData/Spade_K.asset"));
            king.BeginNormalPlay(); king.SetSummonSickness(true);
            field.GetComponent<BattleAreaLayout>().PlaceImmediately(king);
            var input = Object.FindFirstObjectByType<UnityEngine.EventSystems.EventSystem>();
            CardEffectManager.I.ActivateOnSummon(king, false, enemy);
            yield return null;
            float end = Time.realtimeSinceStartup + 15f, maxScale = 0f;
            bool pulse = false, light = false, captured = false;
            string failure = null;
            while (CardEffectManager.I.IsResolvingSummon && Time.realtimeSinceStartup < end)
            {
                pulse |= Object.FindFirstObjectByType<SummonAbilityPulseGraphic>() != null;
                Transform wall = null;
                foreach (Transform child in wallArea) if (!before.Contains(child) && child.GetComponent<CardController>() != null) wall = child;
                if (wall != null)
                {
                    maxScale = Mathf.Max(maxScale, wall.localScale.x);
                    if (wall.GetComponent<CardController>().artworkImage.sprite != d.cardBackSprite) failure = "Wall leaked its face";
                    if (wall.GetComponent<KingWallHandLayer>() != null && wall.GetComponent<KingWallHandLayer>().IsActive)
                    {
                        int effectOrder = Mathf.Min(32760, wall.GetComponentInParent<Canvas>().rootCanvas.sortingOrder + KingWallAdditionSettings.Load().sortingOffset);
                        foreach (var canvas in wall.GetComponentsInChildren<Canvas>(true))
                            if (canvas.overrideSorting) effectOrder = Mathf.Max(effectOrder, canvas.sortingOrder);
                        foreach (var hand in new[] { d.handArea, d.enemyHandArea })
                        {
                            var handCanvas = hand != null ? hand.GetComponent<Canvas>() : null;
                            if (handCanvas == null || !handCanvas.overrideSorting || handCanvas.sortingOrder <= effectOrder)
                                failure = "King wall animation is not behind both hands: hand=" + (hand != null ? hand.name : "null") + ", canvas=" + (handCanvas != null ? handCanvas.sortingOrder.ToString() + "/" + handCanvas.overrideSorting : "missing") + ", effect=" + effectOrder + ", root=" + wall.GetComponentInParent<Canvas>().rootCanvas.name + ", wall canvases=" + string.Join(",", System.Array.ConvertAll(wall.GetComponentsInChildren<Canvas>(true), c => c.name + ":" + c.sortingOrder));
                        }
                    }
                }
                var fx = GameObject.Find("King wall landing - AE glow particles ripple");
                if (fx != null && fx.GetComponent<UnityEngine.UI.RawImage>().texture != null)
                {
                    light = true;
                    foreach (var hand in new[] { d.handArea, d.enemyHandArea })
                    {
                        var handCanvas = hand != null ? hand.GetComponent<Canvas>() : null;
                        if (handCanvas == null || !handCanvas.overrideSorting || handCanvas.sortingOrder <= fx.GetComponent<Canvas>().sortingOrder)
                            failure = "Landing glow is above a hand";
                    }
                    if (wall != null && Mathf.Abs(wall.localScale.x - 1f) > .001f) failure = "Wall did not return to normal size before light";
                    if (!captured)
                    {
                        yield return new WaitForSecondsRealtime(.10f);
                        yield return new WaitForEndOfFrame();
                        Capture(enemy ? "enemy-landing" : "player-landing"); captured = true;
                    }
                }
                if (!PresentationSequenceLock.IsLocked || input.enabled) failure = "Input unlocked before completion";
                yield return null;
            }
            if (failure == null && (!pulse || !light || !captured || maxScale < 1.24f)) failure = "A visible presentation phase was missing: pulse=" + pulse + ", light=" + light + ", captured=" + captured + ", scale=" + maxScale;
            if (failure == null && (DeckCount(d, enemy) != deck - 1 || (WallCount(d, enemy)) != count + 1)) failure = "Wall/deck changed more than once";
            if (failure == null && (CardEffectManager.I.IsResolvingSummon || PresentationSequenceLock.IsLocked || !input.enabled || Time.timeScale != 1f)) failure = "Sequence did not release input/time";
            if (failure != null) { Finish("FAIL " + (enemy ? "enemy" : "player") + ": " + failure); yield break; }
            yield return null;
            foreach (var hand in new[] { d.handArea, d.enemyHandArea })
                if (hand != null && hand.GetComponent<Canvas>() != null && hand.GetComponent<Canvas>().sortingOrder >= 241)
                { Finish("FAIL: temporary hand foreground layer remained"); yield break; }
            Object.Destroy(go); yield return null;
        }
        Finish("PASS: own/enemy King landing pulse, deck-to-wall transfer, 1.26 hover to normal-size landing, AE glow/dust/ripple, hidden wall face, exactly one deck card consumed and one wall added; input/time locked through sequence and restored; moving wall and landing light remain behind both hands and temporary hand layers are removed. No scene saved.");
    }
}
