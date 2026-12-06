using UnityEngine;
using UnityEngine.UI;
[RequireComponent(typeof(CanvasRenderer))]
public sealed class DrawerSurface : MaskableGraphic
{
 public float radius=12;
 protected override void OnPopulateMesh(VertexHelper vh){vh.Clear();var r=rectTransform.rect;float rad=Mathf.Min(radius,Mathf.Min(r.width,r.height)*.5f);vh.AddVert(r.center,color,Vector2.one*.5f);for(int c=0;c<4;c++){Vector2 p=new Vector2(c<2?r.xMax-rad:r.xMin+rad,c==0||c==3?r.yMin+rad:r.yMax-rad);for(int n=0;n<=8;n++){float a=(-90+c*90+n*90f/8)*Mathf.Deg2Rad;vh.AddVert(p+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*rad,color,Vector2.zero);}}for(int i=0;i<36;i++)vh.AddTriangle(0,i+1,(i+1)%36+1);}
}
