using UnityEngine;
using UnityEngine.UI;

// Vector geometry stays crisp at any Canvas scale, with a softly feathered edge.
[RequireComponent(typeof(CanvasRenderer))]
public sealed class DrawerCheckmark : MaskableGraphic
{
    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear(); var r = rectTransform.rect;
        Vector2 a = new Vector2(r.xMin + r.width * .14f, r.yMin + r.height * .48f);
        Vector2 b = new Vector2(r.xMin + r.width * .40f, r.yMin + r.height * .22f);
        Vector2 c = new Vector2(r.xMin + r.width * .91f, r.yMin + r.height * .82f);
        Segment(vh, a, b, 1.6f, 2.1f); Segment(vh, b, c, 2.1f, .8f);
    }
    void Segment(VertexHelper vh, Vector2 a, Vector2 b, float startWidth, float endWidth)
    {
        var normal = new Vector2(-(b-a).y, (b-a).x).normalized;
        var clear = color; clear.a = 0;
        int first = vh.currentVertCount;
        foreach (bool end in new[] { false, true }) {
            var p = end ? b : a; float w = end ? endWidth : startWidth;
            vh.AddVert(p + normal * (w + .45f), clear, Vector2.zero);
            vh.AddVert(p + normal * w, color, Vector2.zero);
            vh.AddVert(p - normal * w, color, Vector2.zero);
            vh.AddVert(p - normal * (w + .45f), clear, Vector2.zero);
        }
        for (int i = 0; i < 3; i++) {
            vh.AddTriangle(first+i, first+i+1, first+i+4);
            vh.AddTriangle(first+i+1, first+i+5, first+i+4);
        }
    }
}
