using UnityEditor;

public sealed class NineSirenImporter:AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if(!assetPath.StartsWith("Assets/Resources/TCardNineSiren/Page"))return;
        var t=(TextureImporter)assetImporter;t.textureType=TextureImporterType.Default;t.sRGBTexture=true;t.alphaSource=TextureImporterAlphaSource.FromInput;t.alphaIsTransparency=false;t.mipmapEnabled=false;t.isReadable=false;t.npotScale=TextureImporterNPOTScale.None;t.wrapMode=UnityEngine.TextureWrapMode.Clamp;t.filterMode=UnityEngine.FilterMode.Bilinear;t.maxTextureSize=4096;t.textureCompression=TextureImporterCompression.CompressedHQ;
        var desktop=t.GetPlatformTextureSettings("Standalone");desktop.overridden=true;desktop.maxTextureSize=4096;desktop.format=TextureImporterFormat.BC7;t.SetPlatformTextureSettings(desktop);
        var android=t.GetPlatformTextureSettings("Android");android.overridden=true;android.maxTextureSize=4096;android.format=TextureImporterFormat.ASTC_6x6;t.SetPlatformTextureSettings(android);
    }
}
