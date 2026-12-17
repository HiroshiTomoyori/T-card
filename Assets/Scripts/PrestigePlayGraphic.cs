using UnityEngine;
using UnityEngine.UI;

// Two distinct, deterministic effects; sampled identically in a match and the gallery.
public sealed class PrestigePlayGraphic : MaskableGraphic
{
    float age,duration=1,unit=1;bool extra;
    static readonly Color Violet=new Color(.57f,.14f,1),Lilac=new Color(.88f,.64f,1),Gold=new Color(1,.70f,.22f),Ivory=new Color(1,.95f,.73f),Teal=new Color(.16f,.85f,.9f);
    public static float Duration(bool extraTurn)=>extraTurn?1.4f:1.12f;
    static float S(float a,float b,float t)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));
    public static void Pose(float t,bool extraTurn,out Vector2 offset,out Vector3 scale,out float rotation,out float opacity){
        if(extraTurn){
            float enter=S(0,.24f,t),collapse=S(.70f,.96f,t);
            offset=new Vector2(Mathf.Sin(t*9)*8*(1-enter),0);
            scale=new Vector3((.76f+.24f*enter)*(1-collapse),(.76f+.24f*enter)*(1+.30f*collapse),1);
            rotation=Mathf.Lerp(-38,0,enter)-16*S(.45f,.88f,t);opacity=1-S(.78f,.97f,t);
        }else{
            float launch=1-Mathf.Pow(1-Mathf.Clamp01(t/.30f),4),settle=S(.30f,.58f,t);
            offset=Vector2.up*Mathf.Lerp(-56,34,launch)*(1-settle);
            float size=.60f+.58f*launch-.18f*settle;scale=Vector3.one*size;
            rotation=-17*(1-launch)+4*Mathf.Sin(settle*Mathf.PI);opacity=S(0,.08f,t);
        }
    }
    public void Configure(float time,float total,float factor,bool extraTurn){age=time;duration=total;unit=factor;extra=extraTurn;raycastTarget=false;maskable=false;SetVerticesDirty();}
    void V(VertexHelper v,Vector2 p,Color c,float a){v.AddVert(p*unit,new Color(c.r,c.g,c.b,Mathf.Clamp01(a)),Vector2.zero);}
    Vector2 P(float a,float r)=>new Vector2(Mathf.Cos(a),Mathf.Sin(a))*r;
    void Line(VertexHelper v,Vector2 a,Vector2 b,float w,Color c,float alpha){
        Vector2 n=new Vector2(-(b-a).y,(b-a).x).normalized*w;int k=v.currentVertCount;
        V(v,a-n,c,0);V(v,a,c,alpha);V(v,a+n,c,0);V(v,b-n,c,0);V(v,b,c,alpha*.2f);V(v,b+n,c,0);
        v.AddTriangle(k,k+3,k+1);v.AddTriangle(k+1,k+3,k+4);v.AddTriangle(k+1,k+4,k+2);v.AddTriangle(k+2,k+4,k+5);
    }
    void Star(VertexHelper v,Vector2 p,float r,Color c,float alpha){
        int k=v.currentVertCount;V(v,p,c,alpha);
        for(int i=0;i<8;i++)V(v,p+P(i*Mathf.PI/4,i%2==0?r:r*.13f),c,0);
        for(int i=0;i<8;i++)v.AddTriangle(k,k+1+i,k+1+(i+1)%8);
    }
    void Arc(VertexHelper v,float radius,float start,float length,float width,Color c,float alpha,float squash=1){
        int n=v.currentVertCount;const int count=80;
        for(int i=0;i<=count;i++){float p=i/(float)count;Vector2 d=P(start+p*length,1);float a=alpha*Mathf.Sin(p*Mathf.PI);
            for(int j=-1;j<=1;j++){Vector2 point=d*(radius+j*width);point.y*=squash;V(v,point,c,j==0?a:0);}}
        for(int i=0;i<count;i++){int k=n+i*3;v.AddTriangle(k,k+3,k+1);v.AddTriangle(k+1,k+3,k+4);v.AddTriangle(k+1,k+4,k+2);v.AddTriangle(k+2,k+4,k+5);}
    }
    void Raise(VertexHelper v,float t){
        float power=S(0,.13f,t)*(1-S(.66f,1,t)),impact=Mathf.Exp(-Mathf.Pow((t-.30f)/.085f,2));
        // Royal violet wings of light spring upward from below the card.
        for(int side=-1;side<=1;side+=2)for(int i=0;i<11;i++){
            float spread=i/10f,launch=S(.02f+spread*.04f,.45f+spread*.12f,t);
            Vector2 a=new Vector2(side*(80+spread*85),-210+launch*110);
            Vector2 b=new Vector2(side*(130+spread*180),-150+launch*(350+spread*180));
            Line(v,a,b,28+spread*16,Violet,power*.36f);Line(v,a,b,2.2f,Lilac,power*.85f);
        }
        float wave=S(.20f,.74f,t);for(int i=0;i<2;i++){
            // Flattened shockwaves read as an upward launch, not a clock or orbit.
            float radius=120+wave*(185+i*45);int before=v.currentVertCount;
            Arc(v,radius,0,Mathf.PI*2,18,Violet,(1-wave)*power*.7f,.32f);
            for(int n=before;n<v.currentVertCount;n++){UIVertex a=new UIVertex();v.PopulateUIVertex(ref a,n);a.position+=Vector3.down*175*unit;v.SetUIVertex(a,n);}
        }
        for(int i=0;i<110;i++){
            float seed=Mathf.Repeat(i*.618034f,1),life=Mathf.Clamp01((t-seed*.18f)/(.82f-seed*.18f));
            Vector2 p=new Vector2(Mathf.Sin(i*8.7f)*(125+seed*170),-215+life*(380+seed*190));
            p.x+=Mathf.Sin(life*4+i)*35;float alpha=power*Mathf.Sin(life*Mathf.PI);
            Line(v,p-Vector2.up*(8+life*25),p,5,Violet,alpha*.5f);
            Star(v,p,(i%13==0?15:3)+seed*4,i%4==0?Ivory:Lilac,alpha);
        }
        Line(v,new Vector2(-270,-160),new Vector2(270,-160),28,Lilac,impact*.8f);
        Star(v,new Vector2(0,-160),70,Lilac,impact);
    }
    void TimeRift(VertexHelper v,float t){
        float open=S(0,.23f,t),fade=1-S(.73f,1,t),power=open*fade;
        float rewind=-7.5f*(1-Mathf.Pow(1-t,3));float radius=270*(.52f+.48f*open);
        Arc(v,radius,rewind,Mathf.PI*2,20,Gold,power*.30f);
        Arc(v,radius,rewind,Mathf.PI*2,2.2f,Ivory,power);
        Arc(v,radius-27,-rewind*.65f,Mathf.PI*1.8f,2,Teal,power*.85f);
        Arc(v,radius+26,-rewind,Mathf.PI*1.2f,3,Gold,power*.9f);
        for(int i=0;i<60;i++){
            float a=i*Mathf.PI/30+rewind*.17f;bool hour=i%5==0;
            Line(v,P(a,radius-(hour?29:13)),P(a,radius-4),hour?2.8f:1.4f,hour?Ivory:Gold,power);
        }
        // Sweeping hands and their afterimages visibly reverse time.
        for(int i=0;i<7;i++){
            float a=rewind*1.8f+i*.08f;
            Line(v,Vector2.zero,P(a,radius-47),i==0?4:9,Gold,power*(i==0?1:.09f));
            Line(v,Vector2.zero,P(a*.27f+1.7f,radius*.51f),i==0?6:12,Ivory,power*(i==0?.9f:.05f));
        }
        float collapse=S(.67f,.96f,t),flash=Mathf.Exp(-Mathf.Pow((t-.76f)/.055f,2));
        for(int i=0;i<88;i++){
            float seed=Mathf.Repeat(i*.618034f,1),a=i*2.39996f+rewind;
            Vector2 p=P(a,(185+seed*160)*(1-collapse));
            Star(v,p,(i%8==0?12:3)+seed*3,i%3==0?Teal:Ivory,power*(.4f+.6f*Mathf.Sin(t*12+i)*Mathf.Sin(t*12+i)));
        }
        Line(v,new Vector2(-360,0),new Vector2(360,0),38,Ivory,flash);
        Line(v,new Vector2(0,-430),new Vector2(0,430),15,Gold,flash);
        Star(v,Vector2.zero,150,Ivory,flash);
    }
    protected override void OnPopulateMesh(VertexHelper v){v.Clear();float t=Mathf.Clamp01(age/Mathf.Max(.01f,duration));if(extra)TimeRift(v,t);else Raise(v,t);}
}
