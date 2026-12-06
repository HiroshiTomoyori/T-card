using UnityEngine;
using UnityEngine.UI;

// Resolution-independent half disc with a feathered edge and a single engraved arc.
[RequireComponent(typeof(CanvasRenderer))]
public sealed class DrawerPullGraphic : MaskableGraphic
{
 protected override void OnPopulateMesh(VertexHelper vh)
 {
  vh.Clear();var rect=rectTransform.rect;float radius=rect.height*.5f;
  Vector2 center=new Vector2(rect.xMax,rect.center.y);
  const int segments=144;const float feather=.35f;
  var clear=color;clear.a=0;
  vh.AddVert(center,color,Vector2.zero);
  for(int n=0;n<=segments;n++)
  {
   float a=(90+180f*n/segments)*Mathf.Deg2Rad;
   var d=new Vector2(Mathf.Cos(a),Mathf.Sin(a));
   vh.AddVert(center+d*(radius-feather),color,Vector2.zero);
   vh.AddVert(center+d*radius,clear,Vector2.zero);
  }
  for(int n=0;n<segments;n++)
  {
   int i=1+n*2;vh.AddTriangle(0,i,i+2);
   vh.AddTriangle(i,i+1,i+2);vh.AddTriangle(i+1,i+3,i+2);
  }
  const int arcSegments=96;
  for(int track=0;track<2;track++){int start=vh.currentVertCount;
  var ornament=new Color(.73f,.67f,.54f,.48f);
  float r=radius*(track==0?.73f:.52f);
  for(int n=0;n<=arcSegments;n++)
  {
   float a=(112+136f*n/arcSegments)*Mathf.Deg2Rad;
   var d=new Vector2(Mathf.Cos(a),Mathf.Sin(a));
   float taper=Mathf.Sin(Mathf.PI*n/arcSegments);var ink=ornament;ink.a*=taper*(track==0?1f:.55f);
   var fade=ink;fade.a=0;
   vh.AddVert(center+d*(r+.25f),fade,Vector2.zero);
   vh.AddVert(center+d*r,ink,Vector2.zero);
   vh.AddVert(center+d*(r-.45f*taper),ink,Vector2.zero);
   vh.AddVert(center+d*(r-.45f*taper-.25f),fade,Vector2.zero);
  }
  for(int n=0;n<arcSegments;n++)for(int band=0;band<3;band++)
  {
   int i=start+n*4+band;
   vh.AddTriangle(i,i+1,i+4);vh.AddTriangle(i+1,i+5,i+4);
  }
  }
 }
}
