using UnityEngine;
using UnityEngine.UI;
// A soft annulus and sparse drifting lights, with no texture or input handlers.
public sealed class CardPlayAtmosphereGraphic : MaskableGraphic
{
    public bool UseLegacyRipple=true;
    SharedIvoryRipple sharedRipple;public bool Autonomous;bool waveStarted;public float? RippleElapsed;
    static Material lightMaterial;
    protected override void Awake(){base.Awake();if(lightMaterial==null)lightMaterial=new Material(Resources.Load<Shader>("TCardField/PlayAtmosphereLight")){hideFlags=HideFlags.HideAndDontSave};material=lightMaterial;if(canvas!=null)canvas.additionalShaderChannels|=AdditionalCanvasShaderChannels.TexCoord1;}
    CardPlaySettings settings;Vector2 cardSize;float elapsed,scale;bool isEnemy;
    public float RippleAlpha {get;private set;}
    public void Configure(CardPlaySettings value,Vector2 size,float time,float factor,bool enemy=false)
    {settings=value;isEnemy=enemy;cardSize=size;elapsed=time;scale=factor;
     if(UseLegacyRipple){SetVerticesDirty();return;}
     if(sharedRipple==null)sharedRipple=SharedIvoryRipple.Create(transform);
     float waveAge=RippleElapsed??(time-value.RotateTime*.08f);float p=SharedIvoryRipple.ImmediateProgress(waveAge);
     float radius=size.magnitude*.5f+(11+value.rippleExpansion)*factor;
     if(Autonomous){if(!waveStarted&&p>=0){waveStarted=true;SharedIvoryRipple.PlayOnce(transform,Vector2.one*radius*2,value.rippleStrength,value.Ripple(enemy));}}else sharedRipple.Sample(p,Vector2.one*radius*2,value.rippleStrength,value.Ripple(enemy));SetVerticesDirty();}
    float Smooth(float a,float b,float t)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));
    void Quad(VertexHelper vh,Vector2 center,float radius,Color tint,float alpha,Vector4 shape){
        int start=vh.currentVertCount;var v=UIVertex.simpleVert;v.color=new Color(tint.r,tint.g,tint.b,Mathf.Clamp01(tint.a*alpha));v.uv1=shape;
        v.position=center+new Vector2(-radius,-radius);v.uv0=new Vector2(-1,-1);vh.AddVert(v);
        v.position=center+new Vector2(-radius,radius);v.uv0=new Vector2(-1,1);vh.AddVert(v);
        v.position=center+new Vector2(radius,radius);v.uv0=new Vector2(1,1);vh.AddVert(v);
        v.position=center+new Vector2(radius,-radius);v.uv0=new Vector2(1,-1);vh.AddVert(v);
        vh.AddTriangle(start,start+1,start+2);vh.AddTriangle(start,start+2,start+3);
    }
    void Spot(VertexHelper vh,Vector2 center,float radius,Color tint,float alpha)=>Quad(vh,center,radius,tint,alpha,new Vector4(2,0,0,0));
    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();RippleAlpha=0;if(settings==null)return;
        float turn=settings.RotateTime,arrival=turn+settings.HoldTime,total=settings.TotalTime;
        float strength=Smooth(turn*.08f,turn*.84f,elapsed)*(1-Smooth(arrival,total,elapsed));
        float radius=285*scale;
        Quad(vh,Vector2.zero,radius,settings.Aura(isEnemy),strength*settings.auraStrength,new Vector4(1,0,0,0));
        for(int i=0;i<Mathf.Clamp(settings.particleCount,0,60);i++)
        {
            float u=Mathf.Repeat(i*.618f+elapsed*.13f,1),theta=i*2.399f+elapsed*.07f,r=(145+u*110)*scale;
            var point=new Vector2(Mathf.Cos(theta),Mathf.Sin(theta)*1.1f)*r;
            float a=strength*settings.particleStrength*Mathf.Sin(Mathf.PI*u);
            Spot(vh,point,(6+i%3)*scale,settings.Highlight(isEnemy),a*.22f);Spot(vh,point,(1.2f+i%3*.4f)*scale,settings.Highlight(isEnemy),a);
        }
        float duration=Mathf.Max(.01f,settings.rippleDuration),progress=Mathf.Clamp01((elapsed-turn)/duration);
        RippleAlpha=elapsed<turn||elapsed>=turn+duration?0:settings.rippleStrength*Smooth(turn,turn+Mathf.Min(.03f,duration*.2f),elapsed)*Mathf.Pow(1-progress,1.5f);
        if(RippleAlpha<=0||!UseLegacyRipple)return;
        float ring=cardSize.magnitude*.5f+(11+settings.rippleExpansion*(1-Mathf.Pow(1-progress,3)))*scale;
        float softness=Mathf.Max(1,settings.rippleSoftness)*scale;
        float outer=ring+3*softness;
        Quad(vh,Vector2.zero,outer,settings.Ripple(isEnemy),RippleAlpha*.48f,new Vector4(3,ring/outer,softness/outer,0));
    }
}
