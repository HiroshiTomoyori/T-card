using System;
using UnityEditor;
using UnityEngine;

public sealed class VioletSlashFrameImporter : AssetPostprocessor
{
    const string Root="Assets/Resources/TCardAttackEffects/Violet20261217/";
    void OnPreprocessTexture()
    {
        if(!assetPath.StartsWith(Root,StringComparison.Ordinal))return;
        var t=(TextureImporter)assetImporter;
        t.textureType=TextureImporterType.Default;t.textureShape=TextureImporterShape.Texture2D;t.sRGBTexture=true;
        t.alphaSource=TextureImporterAlphaSource.FromInput;t.alphaIsTransparency=false;
        t.npotScale=TextureImporterNPOTScale.None;t.mipmapEnabled=false;t.isReadable=false;
        t.wrapMode=TextureWrapMode.Clamp;t.filterMode=FilterMode.Bilinear;t.maxTextureSize=2048;
        t.textureCompression=TextureImporterCompression.CompressedHQ;t.compressionQuality=100;
        t.SetPlatformTextureSettings(new TextureImporterPlatformSettings{name="Standalone",overridden=true,maxTextureSize=2048,format=TextureImporterFormat.BC7,compressionQuality=100});
        t.SetPlatformTextureSettings(new TextureImporterPlatformSettings{name="Android",overridden=true,maxTextureSize=2048,format=TextureImporterFormat.ASTC_6x6,compressionQuality=100});
    }
}
