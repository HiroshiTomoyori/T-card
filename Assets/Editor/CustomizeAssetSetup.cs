using UnityEditor;
using UnityEngine;
public sealed class CustomizeAssetSetup : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if(!assetPath.StartsWith("Assets/Resources/TCardCustomize/"))return;
        var t=(TextureImporter)assetImporter;t.textureType=TextureImporterType.Sprite;t.spriteImportMode=SpriteImportMode.Single;t.spritePixelsPerUnit=100;t.mipmapEnabled=false;t.alphaIsTransparency=true;t.maxTextureSize=2048;t.textureCompression=TextureImporterCompression.Uncompressed;
        var settings=new TextureImporterSettings();t.ReadTextureSettings(settings);settings.spriteMeshType=SpriteMeshType.FullRect;t.SetTextureSettings(settings);
    }
    public static void Validate()
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        foreach(var n in new[]{"MistLabyrinth","EmeraldGem","CustomizeBase","CrimsonBack","CrimsonCity"})if(Resources.Load<Sprite>("TCardCustomize/"+n)==null)throw new System.Exception("Missing cosmetic: "+n);
        var root=new GameObject("Customize validation",typeof(RectTransform));root.GetComponent<RectTransform>().sizeDelta=new Vector2(900,1950);
        var ui=CustomizeScreen.Create(root.GetComponent<RectTransform>(),()=>{});
        if(ui.GetComponentsInChildren<UnityEngine.UI.ScrollRect>(true).Length!=1)throw new System.Exception("Missing list scroll");
        if(ui.GetComponentsInChildren<UnityEngine.UI.Button>(true).Length<10)throw new System.Exception("Missing selectors");
        Object.DestroyImmediate(root);
        System.IO.File.WriteAllText("C:/Users/misak/Documents/Codex/2026-10-23/new-chat/work/customize/validation.txt","PASS: five sprite assets, customize screen, selectors and scroll list compiled and constructed.");
    }
}
