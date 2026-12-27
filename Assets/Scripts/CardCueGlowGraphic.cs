using UnityEngine;
using UnityEngine.UI;
// A non-interactive feathered contour for short card cues and selection breathing.
[RequireComponent(typeof(CanvasRenderer))]
public sealed class CardCueGlowGraphic:MaskableGraphic
{
    Material owned;
    public void Configure(Vector2 size,Color tint,float strength,float blur=12f,float lineWidth=1.1f,bool softOnly=false)
    {
        if(owned==null){var shader=Resources.Load<Shader>("TCardField/CardActionGlow");if(shader==null)return;owned=new Material(shader){hideFlags=HideFlags.HideAndDontSave};material=owned;}
        float unit=size.x/118f;owned.SetVector("_PanelSize",rectTransform.rect.size);owned.SetVector("_Shape",new Vector4(size.x,size.y,size.x*.08f,blur*unit));owned.SetVector("_Light",new Vector4(Mathf.Max(0,strength),lineWidth*unit,softOnly?1:0,0));owned.SetColor("_GlowColor",tint);color=Color.white;raycastTarget=false;maskable=false;
    }
    protected override void OnPopulateMesh(VertexHelper v){v.Clear();var r=rectTransform.rect;v.AddVert(new Vector3(r.xMin,r.yMin),color,Vector2.zero);v.AddVert(new Vector3(r.xMin,r.yMax),color,Vector2.up);v.AddVert(new Vector3(r.xMax,r.yMax),color,Vector2.one);v.AddVert(new Vector3(r.xMax,r.yMin),color,Vector2.right);v.AddTriangle(0,1,2);v.AddTriangle(2,3,0);}
    protected override void OnDestroy(){if(owned!=null){if(Application.isPlaying)Destroy(owned);else DestroyImmediate(owned);}base.OnDestroy();}
}
