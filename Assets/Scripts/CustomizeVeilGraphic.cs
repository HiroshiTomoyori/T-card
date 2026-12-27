using UnityEngine;
using UnityEngine.UI;

// A quiet central veil feathered into the menu background at both vertical edges.
[RequireComponent(typeof(CanvasRenderer))]
public sealed class CustomizeVeilGraphic:MaskableGraphic
{
    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();var rect=rectTransform.rect;const int steps=64;
        for(int i=0;i<=steps;i++)
        {
            float y=i/(float)steps;
            var tint=color;tint.a*=Mathf.SmoothStep(0,1,y/.16f)*Mathf.SmoothStep(0,1,(1-y)/.16f);
            mesh.AddVert(new Vector3(rect.xMin,Mathf.Lerp(rect.yMin,rect.yMax,y)),tint,new Vector2(0,y));
            mesh.AddVert(new Vector3(rect.xMax,Mathf.Lerp(rect.yMin,rect.yMax,y)),tint,new Vector2(1,y));
            if(i==0)continue;int a=(i-1)*2;mesh.AddTriangle(a,a+2,a+3);mesh.AddTriangle(a,a+3,a+1);
        }
    }
}
