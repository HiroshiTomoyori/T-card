using UnityEngine;
using UnityEngine.Sprites;
using UnityEngine.UI;

// A foreground silhouette outline: follows the PNG alpha rather than a guessed rectangle.
public sealed class DeckEdgeGraphic : MaskableGraphic
{
    Material owned;
    Texture texture;
    public override Texture mainTexture => texture != null ? texture : Texture2D.whiteTexture;
    public void Show(Image artwork, CardShadowSettings settings)
    {
        if (owned == null)
        {
            var shader = Resources.Load<Shader>("TCardCards/DeckEdge");
            if (shader == null) { enabled = false; return; }
            owned = new Material(shader) { hideFlags = HideFlags.HideAndDontSave }; material = owned;
        }
        var sprite = artwork.sprite;
        if (texture != sprite.texture) { texture = sprite.texture; SetMaterialDirty(); }
        Vector2 size = artwork.rectTransform.rect.size;
        float width = settings.edgeLightWidth * size.x / Mathf.Max(1, settings.referenceWidth);
        float padding = Mathf.Max(2, width * 3);
        rectTransform.sizeDelta = size + Vector2.one * padding * 2;
        owned.SetVector("_Shape", new Vector4(size.x, size.y, padding, width));
        owned.SetVector("_SpriteUV", CardFaceFit.ArtworkUV(sprite));
        color = new Color(1, 1, 1, Mathf.Max(.55f, settings.edgeLightOpacity) * artwork.color.a);
        raycastTarget = false; maskable = false; enabled = settings.edgeLightEnabled;
    }
    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear(); var r = rectTransform.rect;
        vh.AddVert(new Vector3(r.xMin,r.yMin),color,Vector2.zero);
        vh.AddVert(new Vector3(r.xMin,r.yMax),color,Vector2.up);
        vh.AddVert(new Vector3(r.xMax,r.yMax),color,Vector2.one);
        vh.AddVert(new Vector3(r.xMax,r.yMin),color,Vector2.right);
        vh.AddTriangle(0,1,2);vh.AddTriangle(2,3,0);
    }
    protected override void OnDestroy()
    {
        if (owned != null) { if (Application.isPlaying) Destroy(owned); else DestroyImmediate(owned); }
        base.OnDestroy();
    }
}
