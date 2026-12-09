using UnityEditor;
using UnityEngine;
[InitializeOnLoad]
public sealed class GuardInterceptAssets:AssetPostprocessor
{
    static GuardInterceptAssets(){EditorApplication.delayCall+=()=>{if(EditorApplication.isPlayingOrWillChangePlaymode)return;for(int i=0;i<8;i++){var t=AssetImporter.GetAtPath("Assets/Resources/TCardGuardIntercept/Page"+i.ToString("00")+".png") as TextureImporter;if(t!=null&&(t.textureCompression!=TextureImporterCompression.Uncompressed||t.GetPlatformTextureSettings("Standalone").format!=TextureImporterFormat.RGBA32)){t.textureCompression=TextureImporterCompression.Uncompressed;var p=t.GetPlatformTextureSettings("Standalone");p.overridden=true;p.format=TextureImporterFormat.RGBA32;p.maxTextureSize=2048;t.SetPlatformTextureSettings(p);t.SaveAndReimport();}}};}
    void OnPreprocessTexture(){if(!assetPath.StartsWith("Assets/Resources/TCardGuardIntercept/"))return;var t=(TextureImporter)assetImporter;t.textureType=TextureImporterType.Default;t.alphaSource=TextureImporterAlphaSource.FromInput;t.alphaIsTransparency=true;t.sRGBTexture=true;t.npotScale=TextureImporterNPOTScale.None;t.mipmapEnabled=false;t.wrapMode=TextureWrapMode.Clamp;t.filterMode=FilterMode.Bilinear;t.maxTextureSize=2048;t.textureCompression=TextureImporterCompression.Uncompressed;var p=t.GetPlatformTextureSettings("Standalone");p.overridden=true;p.maxTextureSize=2048;p.format=TextureImporterFormat.RGBA32;t.SetPlatformTextureSettings(p);}
}
