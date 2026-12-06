using UnityEngine;
using UnityEngine.UI;
[RequireComponent(typeof(CanvasRenderer))]
public sealed class CustomizeGlyph:MaskableGraphic
{
 public int Kind;
 void Line(VertexHelper vh,Vector2 a,Vector2 b,float width=2.4f){var r=rectTransform.rect;float scale=Mathf.Min(r.width,r.height)/100;Vector2 x=r.center+(a-Vector2.one*50)*scale,y=r.center+(b-Vector2.one*50)*scale;Vector2 n=new Vector2(-(y-x).y,(y-x).x).normalized*width*scale*.5f;int i=vh.currentVertCount;vh.AddVert(x-n,color,Vector2.zero);vh.AddVert(x+n,color,Vector2.zero);vh.AddVert(y+n,color,Vector2.zero);vh.AddVert(y-n,color,Vector2.zero);vh.AddTriangle(i,i+1,i+2);vh.AddTriangle(i,i+2,i+3);}
 void Box(VertexHelper v,float x,float y,float w,float h){Line(v,new Vector2(x,y),new Vector2(x+w,y));Line(v,new Vector2(x+w,y),new Vector2(x+w,y+h));Line(v,new Vector2(x+w,y+h),new Vector2(x,y+h));Line(v,new Vector2(x,y+h),new Vector2(x,y));}
 protected override void OnPopulateMesh(VertexHelper v){v.Clear();if(Kind==0){Box(v,22,15,49,63);Line(v,new Vector2(31,84),new Vector2(79,84));Line(v,new Vector2(79,84),new Vector2(79,25));Line(v,new Vector2(46,32),new Vector2(55,46));Line(v,new Vector2(55,46),new Vector2(46,60));Line(v,new Vector2(46,60),new Vector2(37,46));Line(v,new Vector2(37,46),new Vector2(46,32));}
 else if(Kind==1){Line(v,new Vector2(10,49),new Vector2(50,27));Line(v,new Vector2(50,27),new Vector2(90,49));Line(v,new Vector2(90,49),new Vector2(50,71));Line(v,new Vector2(50,71),new Vector2(10,49));Line(v,new Vector2(29,49),new Vector2(71,49));Box(v,40,76,20,20);Box(v,40,2,20,20);}
 else if(Kind==2){Box(v,12,16,76,68);Line(v,new Vector2(12,68),new Vector2(88,68));for(int i=0;i<3;i++)Line(v,new Vector2(27,53-i*12),new Vector2(73-i*8,53-i*12));}
 else if(Kind==3){Line(v,new Vector2(36,25),new Vector2(36,77));Line(v,new Vector2(36,77),new Vector2(77,85));Line(v,new Vector2(77,85),new Vector2(77,34));Line(v,new Vector2(36,67),new Vector2(77,75));Circle(v,new Vector2(25,24),11);Circle(v,new Vector2(66,33),11);}
 else {Line(v,new Vector2(22,50),new Vector2(77,50),3);Line(v,new Vector2(22,50),new Vector2(42,70),3);Line(v,new Vector2(22,50),new Vector2(42,30),3);}}
 void Circle(VertexHelper v,Vector2 center,float radius){for(int i=0;i<48;i++){float a=i*Mathf.PI/24,b=(i+1)*Mathf.PI/24;Line(v,center+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*radius,center+new Vector2(Mathf.Cos(b),Mathf.Sin(b))*radius,3);}}
}
