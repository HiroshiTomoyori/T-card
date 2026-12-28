using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Sprites;

public static class CardArtworkBounds
{
    [Serializable] sealed class Entry {public string texture;public float x,y,z,w;}
    [Serializable] sealed class Table {public Entry[] entries;}
    static Dictionary<string,Vector4> bounds;
    public static Vector4 UV(Sprite sprite)
    {
        if(bounds==null){bounds=new Dictionary<string,Vector4>();var file=Resources.Load<TextAsset>("TCardCards/ArtworkBounds");if(file!=null)foreach(var e in JsonUtility.FromJson<Table>(file.text).entries)bounds[e.texture]=new Vector4(e.x,e.y,e.z,e.w);}
        var uv=DataUtility.GetOuterUV(sprite);
        if(bounds.TryGetValue(sprite.texture.name,out var box))return new Vector4(Mathf.Max(uv.x,box.x),Mathf.Max(uv.y,box.y),Mathf.Min(uv.z,box.z),Mathf.Min(uv.w,box.w));
        return uv;
    }
}
