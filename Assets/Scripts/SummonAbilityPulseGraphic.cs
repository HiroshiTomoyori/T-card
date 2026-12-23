using UnityEngine;
using UnityEngine.UI;
[RequireComponent(typeof(CanvasRenderer))]
public sealed class SummonAbilityPulseGraphic:MaskableGraphic
{
    Vector2 cardSize;Color tint;float phase,strength,expansion;
    static Material lightMaterial;
    protected override void Awake(){base.Awake();if(lightMaterial==null)lightMaterial=new Material(Resources.Load<Shader>("TCardField/PlayAtmosphereLight")){hideFlags=HideFlags.HideAndDontSave};material=lightMaterial;if(canvas!=null)canvas.additionalShaderChannels|=AdditionalCanvasShaderChannels.TexCoord1;}
    public bool Circular { get; set; }
    public void Configure(Vector2 size,Color c,float progress,float power,float expand){cardSize=size;tint=c;phase=Mathf.Clamp01(progress);strength=power;expansion=expand;raycastTarget=false;maskable=false;SetVerticesDirty();}
    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();float envelope=Mathf.SmoothStep(0,1,phase/.12f)*(1-Mathf.SmoothStep(0,1,(phase-.35f)/.65f))*strength;
        if(envelope<=.0001f)return;
        float eased=1-Mathf.Pow(1-phase,2);var ringSize=Circular?Vector2.one*Mathf.Min(cardSize.x,cardSize.y):cardSize;
        var radius=ringSize*Mathf.Lerp(.54f,expansion*.58f,eased);
        Ring(vh,radius,.026f,new Color(.025f,.12f,.17f),envelope*.42f);
        Ring(vh,radius,.085f,tint,envelope*.30f);
        Ring(vh,radius,.025f,tint,envelope*.85f);
        Ring(vh,radius,.009f,Color.Lerp(tint,Color.white,.82f),envelope*.95f);
        Quad(vh,cardSize*.62f,tint,envelope*.23f,new Vector4(1,0,0,0));
    }
    void Ring(VertexHelper vh,Vector2 radius,float softness,Color color,float alpha){float pad=1+softness*3;Quad(vh,radius*pad,color,alpha,new Vector4(3,1/pad,softness/pad,0));}
    void Quad(VertexHelper vh,Vector2 half,Color color,float alpha,Vector4 shape){
        int start=vh.currentVertCount;var v=UIVertex.simpleVert;v.color=new Color(color.r,color.g,color.b,Mathf.Clamp01(color.a*alpha));v.uv1=shape;
        v.position=new Vector2(-half.x,-half.y);v.uv0=new Vector2(-1,-1);vh.AddVert(v);
        v.position=new Vector2(-half.x,half.y);v.uv0=new Vector2(-1,1);vh.AddVert(v);
        v.position=new Vector2(half.x,half.y);v.uv0=new Vector2(1,1);vh.AddVert(v);
        v.position=new Vector2(half.x,-half.y);v.uv0=new Vector2(1,-1);vh.AddVert(v);
        vh.AddTriangle(start,start+1,start+2);vh.AddTriangle(start,start+2,start+3);
    }
}
