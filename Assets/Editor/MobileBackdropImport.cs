using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class MobileBackdropImport
{
    static MobileBackdropImport(){EditorApplication.delayCall+=Apply;}
    static void Apply()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)return;
        foreach(string guid in AssetDatabase.FindAssets("t:Texture2D",new[]{"Assets/Resources/TCardMenu","Assets/Resources/TCardCustomize"})) {
            string path=AssetDatabase.GUIDToAssetPath(guid);
            string file=System.IO.Path.GetFileNameWithoutExtension(path);
            if(!(path.Contains("Navigation/")||file=="VictorianLibraryBackground"||file=="FieldOriginal"||file=="PastelBeach"||file=="MistLabyrinth"||file=="CrimsonCity"))continue;
            var importer=AssetImporter.GetAtPath(path) as TextureImporter;if(importer==null)continue;
            var android=importer.GetPlatformTextureSettings("Android");
            if(importer.maxTextureSize==4096&&!importer.mipmapEnabled&&android.overridden&&android.format==TextureImporterFormat.RGBA32&&android.maxTextureSize==4096)continue;
            importer.maxTextureSize=4096;importer.mipmapEnabled=false;
            android.overridden=true;android.maxTextureSize=4096;android.format=TextureImporterFormat.RGBA32;android.textureCompression=TextureImporterCompression.Uncompressed;
            importer.SetPlatformTextureSettings(android);importer.SaveAndReimport();
        }
    }
}
