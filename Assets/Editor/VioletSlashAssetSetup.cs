using System;
using UnityEditor;
using UnityEngine;

public static class VioletSlashAssetSetup
{
    [MenuItem("Tools/T-card/Install Violet Slash Sources")]
    public static void Bind()
    {
        const string root="Assets/Resources/TCardAttackEffects/Violet20261217/";
        foreach(var name in new[]{"NormalWhiteGold","MonarchSlash","MonarchCross"})
        {
            var clip=AssetDatabase.LoadAssetAtPath<AEAttackClip>(root+name+".asset");
            if(clip==null)throw new Exception("Missing attack clip "+name);
            for(int frame=0;frame<clip.frameCount;frame++)
            {
                var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(root+name+"/Frame"+frame.ToString("00")+".png");
                if(texture==null&&clip.passes[0].rectangles[frame].width>0)throw new Exception("Missing native frame "+name+" "+frame);
                clip.passes[0].frames[frame]=texture;
            }
            EditorUtility.SetDirty(clip);AssetDatabase.SaveAssetIfDirty(clip);
        }
    }
}
