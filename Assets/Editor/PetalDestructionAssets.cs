using UnityEditor;
using UnityEngine;
[InitializeOnLoad]
public static class PetalDestructionAssets
{
    static PetalDestructionAssets(){EditorApplication.delayCall+=Configure;EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredEditMode)EditorApplication.delayCall+=Configure;};}
    static void Configure()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)return;
        const string dir="Assets/Resources/TCardPetalDestruction/";
        if(!AssetDatabase.IsValidFolder(dir.TrimEnd('/')))return;
        for(int i=0;i<30;i++){
            string path=dir+"Page"+i.ToString("00")+".png";var importer=AssetImporter.GetAtPath(path) as TextureImporter;
            if(importer==null||importer.userData=="IvoryPetal1")continue;
            importer.textureType=TextureImporterType.Default;importer.alphaSource=TextureImporterAlphaSource.FromInput;importer.alphaIsTransparency=true;importer.sRGBTexture=true;
            importer.npotScale=TextureImporterNPOTScale.None;importer.mipmapEnabled=false;importer.isReadable=false;importer.wrapMode=TextureWrapMode.Clamp;importer.filterMode=FilterMode.Bilinear;importer.maxTextureSize=2048;
            importer.textureCompression=TextureImporterCompression.CompressedHQ;
            var platform=importer.GetPlatformTextureSettings("Standalone");platform.overridden=true;platform.format=TextureImporterFormat.BC7;platform.maxTextureSize=2048;importer.SetPlatformTextureSettings(platform);
            importer.userData="IvoryPetal1";importer.SaveAndReimport();
        }
        string settings=dir+"Settings.asset";if(AssetDatabase.LoadAssetAtPath<PetalDestructionSettings>(settings)==null){AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<PetalDestructionSettings>(),settings);AssetDatabase.SaveAssets();}
    }
}
