using UnityEditor;
using UnityEngine;

// Preserve the smooth native AE alpha and avoid NPOT resampling or block-compressed red fringes.
public sealed class AceSelectionAssetSetup : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if ((!assetPath.StartsWith("Assets/Resources/TCardAceSelection/")&&!assetPath.StartsWith("Assets/Resources/TCardAceAfterglow/")&&!assetPath.StartsWith("Assets/Resources/TCardAceCrimsonReplica/")) || !assetPath.EndsWith(".png")) return;
        var importer = (TextureImporter)assetImporter;
        importer.textureType = TextureImporterType.Default;
        importer.sRGBTexture = true;
        importer.alphaSource = TextureImporterAlphaSource.FromInput;
        importer.alphaIsTransparency = true;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.mipmapEnabled = false; importer.isReadable = false;
        importer.maxTextureSize = 2048;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.filterMode = FilterMode.Bilinear; importer.wrapMode = TextureWrapMode.Clamp;
    }
    [InitializeOnLoadMethod]
    static void EnsureSettings()
    {
        EditorApplication.delayCall += () => {
            const string path = "Assets/Resources/TCardAceSelection/Settings.asset";
            if (EditorApplication.isPlayingOrWillChangePlaymode || AssetDatabase.LoadAssetAtPath<AceSelectionSettings>(path) != null) return;
            AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<AceSelectionSettings>(), path);
            AssetDatabase.SaveAssets();
        };
    }
}
