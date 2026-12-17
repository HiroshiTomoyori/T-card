using UnityEngine;
using UnityEngine.UI;

// The menu artwork supplies the symbols; this mesh draws their clockwise connections.
[RequireComponent(typeof(CanvasRenderer))]
public sealed class SuitAffinityGraphic:MaskableGraphic
{
 void Triangle(VertexHelper v,Vector2 a,Vector2 b,Vector2 c,Color tint){int n=v.currentVertCount;v.AddVert(a,tint,Vector2.zero);v.AddVert(b,tint,Vector2.zero);v.AddVert(c,tint,Vector2.zero);v.AddTriangle(n,n+1,n+2);}
 Vector2 Rotate(Vector2 p,int quadrant){for(int i=0;i<quadrant;i++)p=new Vector2(p.y,-p.x);return p;}
 Vector2 Curve(float t){float a=Mathf.Lerp(70,22,t)*Mathf.Deg2Rad;return new Vector2(Mathf.Cos(a),Mathf.Sin(a))*81;}
 public static Vector2 BonusCenter(int quadrant){float a=46*Mathf.Deg2Rad;Vector2 p=new Vector2(Mathf.Cos(a),Mathf.Sin(a))*81;for(int i=0;i<quadrant;i++)p=new Vector2(p.y,-p.x);return new Vector2(114+p.x,114-p.y);}
 void Strip(VertexHelper v,Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color start,Color end){int n=v.currentVertCount;v.AddVert(a,start,Vector2.zero);v.AddVert(b,start,Vector2.zero);v.AddVert(c,end,Vector2.zero);v.AddVert(d,end,Vector2.zero);v.AddTriangle(n,n+1,n+2);v.AddTriangle(n+1,n+3,n+2);}
 protected override void OnPopulateMesh(VertexHelper v)
 {
  v.Clear();float scale=Mathf.Min(rectTransform.rect.width,rectTransform.rect.height)/228;var center=rectTransform.rect.center;Color ink=new Color(.09f,.10f,.115f),cross=new Color(.27f,.29f,.31f,.8f);
  float arm=16*scale,thin=.65f*scale;
  Triangle(v,center+new Vector2(-arm,-thin),center+new Vector2(arm,-thin),center+new Vector2(arm,thin),cross);Triangle(v,center+new Vector2(-arm,-thin),center+new Vector2(arm,thin),center+new Vector2(-arm,thin),cross);
  Triangle(v,center+new Vector2(-thin,-arm),center+new Vector2(thin,-arm),center+new Vector2(thin,arm),cross);Triangle(v,center+new Vector2(-thin,-arm),center+new Vector2(thin,arm),center+new Vector2(-thin,arm),cross);
  // All four arrows follow one circular orbit, leaving room around the suits.
  for(int i=0;i<4;i++){
   for(int n=0;n<48;n++){
    float from=n/48f,to=(n+1)/48f,gap=16/(48*Mathf.Deg2Rad*81);
    if(from<.5f-gap)to=Mathf.Min(to,.5f-gap);
    else if(to>.5f+gap)from=Mathf.Max(from,.5f+gap);
    else continue;
    Vector2 p=Curve(from),q=Curve(to),d=(q-p).normalized,normal=new Vector2(-d.y,d.x);
    Vector2 a=center+Rotate(p+normal,i)*scale,b=center+Rotate(p-normal,i)*scale,c=center+Rotate(q+normal,i)*scale,e=center+Rotate(q-normal,i)*scale;
    Strip(v,a,b,c,e,ink,ink);
   }
   float angle=18*Mathf.Deg2Rad;Vector2 tip=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*81,forward=new Vector2(Mathf.Sin(angle),-Mathf.Cos(angle)),side=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
   Triangle(v,center+Rotate(tip,i)*scale,center+Rotate(tip-forward*9+side*4.5f,i)*scale,center+Rotate(tip-forward*9-side*4.5f,i)*scale,ink);
  }
 }
}
