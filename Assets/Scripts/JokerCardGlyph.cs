using UnityEngine;
using UnityEngine.UI;

// A single, gently rounded card with a quiet diamond inset.
[RequireComponent(typeof(CanvasRenderer))]
public sealed class JokerCardGlyph : MaskableGraphic
{
    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Vector2 center = rectTransform.rect.center;
        float unit = Mathf.Min(rectTransform.rect.width, rectTransform.rect.height) / 100f;
        Vector2 previous = Vector2.zero, first = Vector2.zero;
        for (int corner = 0; corner < 4; corner++)
        {
            Vector2 pivot = new Vector2(corner == 0 || corner == 3 ? 20 : -20, corner < 2 ? 32 : -32);
            for (int step = 0; step <= 10; step++)
            {
                float angle = (corner * 90f + step * 9f) * Mathf.Deg2Rad;
                Vector2 point = center + (pivot + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * 6f) * unit;
                if (corner == 0 && step == 0) first = point;
                else Line(mesh, previous, point, 2.1f * unit);
                previous = point;
            }
        }
        Line(mesh, previous, first, 2.1f * unit);
        int index = mesh.currentVertCount;
        mesh.AddVert(center + Vector2.up * 10f * unit, color, Vector2.zero);
        mesh.AddVert(center + Vector2.right * 6f * unit, color, Vector2.zero);
        mesh.AddVert(center + Vector2.down * 10f * unit, color, Vector2.zero);
        mesh.AddVert(center + Vector2.left * 6f * unit, color, Vector2.zero);
        mesh.AddTriangle(index, index + 1, index + 2);
        mesh.AddTriangle(index, index + 2, index + 3);
    }

    void Line(VertexHelper mesh, Vector2 a, Vector2 b, float width)
    {
        Vector2 normal = new Vector2(-(b-a).y, (b-a).x).normalized * width * .5f;
        int index = mesh.currentVertCount;
        mesh.AddVert(a-normal, color, Vector2.zero);mesh.AddVert(a+normal, color, Vector2.zero);
        mesh.AddVert(b+normal, color, Vector2.zero);mesh.AddVert(b-normal, color, Vector2.zero);
        mesh.AddTriangle(index,index+1,index+2);mesh.AddTriangle(index,index+2,index+3);
    }
}
