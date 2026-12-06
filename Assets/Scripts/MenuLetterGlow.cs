using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Text))]
public sealed class MenuLetterGlow : BaseMeshEffect
{
 public override void ModifyMesh(VertexHelper vh)
 {
  if(!IsActive())return;
  var vertices=new List<UIVertex>();vh.GetUIVertexStream(vertices);vh.Clear();
  var glow=new List<UIVertex>(vertices.Count*61);
  // Dense inner light and a Gaussian falloff leave no visible outer contour.
  for(int ring=0;ring<5;ring++)for(int i=0;i<12;i++)
  {
   float radius=1f+ring*1.6f;
   float angle=(i+ring*.37f)*Mathf.PI/6;
   var offset=new Vector3(Mathf.Cos(angle),Mathf.Sin(angle),0)*radius;
   float opacity=.10f*Mathf.Exp(-radius*radius/(2*2.2f*2.2f));
   foreach(var original in vertices){var v=original;v.position+=offset;v.color=new Color(1,.98f,.91f,opacity*original.color.a/255f);glow.Add(v);}
  }
  glow.AddRange(vertices);vh.AddUIVertexTriangleStream(glow);
 }
}
