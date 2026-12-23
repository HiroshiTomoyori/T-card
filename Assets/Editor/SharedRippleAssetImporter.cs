using UnityEditor;
using UnityEngine;
public sealed class SharedRippleAssetImporter:AssetPostprocessor
{
 void OnPreprocessTexture(){if(!assetPath.StartsWith("Assets/Resources/TCardSharedRipple/"))return;var t=(TextureImporter)assetImporter;t.textureType=TextureImporterType.Default;t.alphaSource=TextureImporterAlphaSource.FromInput;t.alphaIsTransparency=false;t.sRGBTexture=true;t.mipmapEnabled=false;t.wrapMode=TextureWrapMode.Clamp;t.filterMode=FilterMode.Bilinear;t.maxTextureSize=4096;t.textureCompression=TextureImporterCompression.Uncompressed;t.npotScale=TextureImporterNPOTScale.None;var a=t.GetPlatformTextureSettings("Android");a.overridden=true;a.maxTextureSize=4096;a.format=TextureImporterFormat.ASTC_6x6;t.SetPlatformTextureSettings(a);}
}
