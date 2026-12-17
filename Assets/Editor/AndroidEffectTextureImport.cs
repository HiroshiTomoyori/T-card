using System;
using UnityEditor;
using UnityEngine;

public sealed class AndroidEffectTextureImport : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (!assetPath.EndsWith(".png", StringComparison.OrdinalIgnoreCase) ||
            (!assetPath.StartsWith("Assets/Resources/TCardAttackEffects/Frames/", StringComparison.Ordinal) &&
             !assetPath.StartsWith("Assets/Resources/TCardTurnSignals/Frames/", StringComparison.Ordinal)))
            return;

        var importer = (TextureImporter)assetImporter;
        var android = importer.GetPlatformTextureSettings("Android");
        if (android.overridden)
            return;

        android.overridden = true;
        android.maxTextureSize = Mathf.Min(importer.maxTextureSize, 1024);
        android.format = TextureImporterFormat.ETC2_RGBA8;
        android.compressionQuality = (int)TextureCompressionQuality.Normal;
        importer.SetPlatformTextureSettings(android);
    }
}
