using UnityEngine;
using UnityEngine.UI;

public static class CrispTableText
{
    // Drawer geometry uses a small design grid and scales it up. Rasterize fonts at
    // the final scale instead of magnifying their small 9–25 px glyph textures.
    public static float PreferredDesignHeight(Text text) => text.preferredHeight * text.rectTransform.localScale.y;

    public static void SetDesignSize(Text text, float width, float height)
    {
        var scale=text.rectTransform.localScale;
        text.rectTransform.sizeDelta=new Vector2(width/scale.x,height/scale.y);
    }

    public static void Prepare(Text text)
    {
        const int density=3;
        text.fontSize*=density;
        text.rectTransform.sizeDelta*=density;
        text.rectTransform.localScale=Vector3.one/density;
    }
}
