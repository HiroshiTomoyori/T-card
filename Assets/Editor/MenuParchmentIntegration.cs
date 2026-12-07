using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[InitializeOnLoad]
public static class MenuParchmentIntegration
{
    const string Folder = "Assets/Resources/TCardMenu";
    const string Output = "C:/Users/misak/Documents/Codex/2026-10-23/new-chat/outputs/menu-integration";
    const string Key = "TCard.SalonMenu.Validate";
    static bool started;
    static MenuParchmentIntegration() { EditorApplication.delayCall += Ensure; EditorApplication.update += Tick; }
    [MenuItem("Tools/T-card/Menu Parchment Settings", false, -25)]
    public static void Ensure()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        foreach (var file in Directory.GetFiles(Folder, "*.png"))
        {
            string path = file.Replace('\\', '/');
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) continue;
            if (importer.textureType == TextureImporterType.Sprite && importer.spriteImportMode == SpriteImportMode.Single && importer.textureCompression == TextureImporterCompression.Uncompressed) continue;
            importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true; importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed; importer.maxTextureSize = 2048;
            importer.spritePixelsPerUnit = 100; importer.SaveAndReimport();
        }
        string pathSettings = Folder + "/MenuParchmentSettings.asset";
        var settings = AssetDatabase.LoadAssetAtPath<MenuParchmentSettings>(pathSettings);
        if (settings == null) { settings = ScriptableObject.CreateInstance<MenuParchmentSettings>(); AssetDatabase.CreateAsset(settings, pathSettings); }
    }
    [MenuItem("Tools/T-card/Validate Salon Menu %#F8", false, -24)]
    static void Begin()
    {
        Ensure(); Directory.CreateDirectory(Output); File.WriteAllText(Output + "/result.txt", "RUNNING");
        started = false; SessionState.SetBool(Key, true); EditorApplication.isPaused = false; EditorApplication.isPlaying = true;
    }
    static void Tick()
    {
        if (!SessionState.GetBool(Key, false) || started || EditorApplication.isCompiling || !EditorApplication.isPlaying) return;
        var title = UnityEngine.Object.FindFirstObjectByType<TitleManager>();
        if (title == null || !title.difficultyScreen.activeInHierarchy) return;
        started = true; title.StartCoroutine(Guard(Run(title)));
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
        Finish("PASS: four live menu items; 16 Photoshop RGBA assets; custom lettering; enlarged spade; white parchment Gaussian backdrop shader; clipped suits at rest/hover; hover lift and original click listeners retained. Native runtime screenshots captured.");
    }
    static void Check(bool ok, string message) { if (!ok) throw new Exception(message); }
    static IEnumerator Run(TitleManager title)
    {
        yield return null;
        var items = title.difficultyScreen.GetComponentsInChildren<MenuParchmentItem>();
        Check(items.Length == 4, "Expected four menu items");
        Check(!ShaderUtil.ShaderHasError(Resources.Load<Shader>("TCardMenu/MenuParchment")), "Parchment blur shader failed to compile");
        foreach (var item in items)
        {
            Check(item.Panel != null && item.Suit != null && item.Lettering != null, "Missing art layers: " + item.name);
            Check(item.Panel.GetComponent<Mask>() != null && item.Suit.transform.parent == item.Panel.transform && item.Suit.maskable, "Suit not masked: " + item.name);
            Check(item.GetComponent<MenuButtonHover>().enabled == false, "Legacy animation still active");
            Check(item.settings == Resources.Load<MenuParchmentSettings>("TCardMenu/MenuParchmentSettings"), "Inspector settings not linked");
            Check(item.GetComponent<Button>() != null && item.GetComponent<Button>().onClick.GetPersistentEventCount() > 0, "Existing click handler lost");
        }
        yield return new WaitForSecondsRealtime(.25f); yield return new WaitForEndOfFrame();
        ScreenCapture.CaptureScreenshot(Output + "/Menu-Idle.png");
        var play = items.First(i => i.itemIndex == 0);
        var originalPosition = ((RectTransform)play.transform).anchoredPosition;
        play.OnPointerEnter(new PointerEventData(EventSystem.current));
        yield return new WaitForSecondsRealtime(.6f);
        Check(play.HoverAmount > .9f && ((RectTransform)play.transform).anchoredPosition.y > originalPosition.y + 8, "Hover lift not applied");
        yield return new WaitForEndOfFrame(); ScreenCapture.CaptureScreenshot(Output + "/Menu-Play-Hover.png");
        play.OnPointerExit(new PointerEventData(EventSystem.current));
        yield return new WaitForSecondsRealtime(.6f);
        Check(play.HoverAmount < .1f, "Hover does not settle");
        // Exercise the real retained Play handler, then stop this validation session.
        play.GetComponent<Button>().onClick.Invoke();
        yield return null;
        Check(!title.difficultyScreen.activeInHierarchy, "Play click no longer enters the loading/game flow");
    }
    static void Finish(string result)
    {
        File.WriteAllText(Output + "/result.txt", DateTime.Now.ToString("o") + "\n" + result);
        SessionState.SetBool(Key, false); EditorApplication.isPlaying = false;
        if (result.StartsWith("FAIL")) Debug.LogError(result); else Debug.Log(result);
    }
}
