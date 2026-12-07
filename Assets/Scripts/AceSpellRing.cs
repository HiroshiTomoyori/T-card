using UnityEngine;
using UnityEngine.UI;

// A transparent, native AE contour. Only its reveal mesh changes; no per-frame texture uploads.
[RequireComponent(typeof(CanvasRenderer))]
public sealed class AceSpellRing : MaskableGraphic
{
    Texture contour;
    float reveal = 1f;
    public override Texture mainTexture => contour != null ? contour : Texture2D.whiteTexture;
    public void Configure(Texture texture) { contour = texture; raycastTarget = false; SetMaterialDirty(); }
    public void SetReveal(float value)
    {
        value = Mathf.Clamp01(value);
        if (Mathf.Approximately(value, reveal)) return;
        reveal = value; SetVerticesDirty();
    }
    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        if (contour == null || reveal <= 0f) return;
        Rect r = rectTransform.rect;
        mesh.AddVert(r.center, color, new Vector2(.5f, .5f));
        const int segments = 128;
        int count = Mathf.Max(1, Mathf.CeilToInt(segments * reveal));
        // Clockwise from the top, matching the approved AE trim-path introduction.
        for (int i = 0; i <= count; i++)
        {
            float angle = Mathf.Min((float)i / segments, reveal) * Mathf.PI * 2f;
            Vector2 d = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle));
            d *= .5f / Mathf.Max(Mathf.Abs(d.x), Mathf.Abs(d.y));
            Vector2 uv = Vector2.one * .5f + d;
            mesh.AddVert(r.min + Vector2.Scale(uv, r.size), color, uv);
            if (i > 0) mesh.AddTriangle(0, i, i + 1);
        }
    }
}
