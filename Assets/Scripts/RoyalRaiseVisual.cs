using UnityEngine;
using UnityEngine.UI;

// Live artwork stays outside the effect. Both game and gallery sample the same clock.
public sealed class RoyalRaiseVisual:MonoBehaviour
{
 public const float RevealRippleLead=-.06f;
 public const float LandingTime=1.72f,Duration=LandingTime+SharedIvoryRipple.Duration;
 public const float LandingRippleSpeed=.65f,LandingRippleTail=.56f;
 static readonly System.Collections.Generic.HashSet<RoyalRaiseVisual> active=new System.Collections.Generic.HashSet<RoyalRaiseVisual>();
 Transform landingArea;
 public static bool IsLandingAt(Transform area){foreach(var fx in active)if(fx!=null&&fx.autonomous&&fx.landingArea==area&&fx.age<LandingTime+LandingRippleTail)return true;return false;}
 void Awake(){active.Add(this);}
 RoyalRaiseGraphic waves,sparks;RectTransform cardRect;CardCueGlowGraphic revealRim,revealWhite;RawImage crown; RawImage[] rings; RectTransform foreground;CardCueGlowGraphic rim,white;float unit;Vector2 landing,size;
 float age;bool autonomous;float rippleRevealTime=.36f,rippleLandingTime=LandingTime;bool previewLanding=true;
 public void ConfigureRippleTimeline(float reveal,float landing,bool includeLanding=true){rippleRevealTime=Mathf.Max(0,reveal-RevealRippleLead);rippleLandingTime=landing;previewLanding=includeLanding;}
 public static RoyalRaiseVisual Create(RectTransform parent,Transform card,Vector2 reveal,Vector2 center,Vector2 landing,Vector2 size){
  var go=new GameObject("Royal Raise / live violet effects",typeof(RectTransform));go.layer=parent.gameObject.layer;go.transform.SetParent(parent,false);
  var fx=go.AddComponent<RoyalRaiseVisual>();fx.cardRect=card as RectTransform;fx.unit=reveal.x/230f;fx.landing=landing-center;fx.size=size;
  var r=(RectTransform)go.transform;r.anchoredPosition=center;r.sizeDelta=new Vector2(900,1100)*fx.unit;r.SetSiblingIndex(card.GetSiblingIndex());
  fx.waves=go.AddComponent<RoyalRaiseGraphic>();fx.waves.raycastTarget=false;fx.waves.maskable=false;
  var front=new GameObject("Royal Raise / unmasked AE foreground",typeof(RectTransform));front.layer=parent.gameObject.layer;front.transform.SetParent(parent,false);fx.foreground=(RectTransform)front.transform;fx.foreground.SetAsLastSibling();
  fx.rings=new RawImage[2];for(int i=0;i<2;i++){fx.rings[i]=Child<RawImage>(fx.foreground,"AE / luminous ripple "+i);fx.rings[i].texture=SharedIvoryRipple.Atlas;fx.rings[i].material=SharedIvoryRipple.RippleMaterial;}
  fx.crown=Child<RawImage>(fx.foreground,"AE / expanding Monarch");fx.crown.texture=Resources.Load<Texture2D>("TCardRoyalRaise/MonarchPreviewAE");
  fx.sparks=Child<RoyalRaiseGraphic>(fx.foreground,"Royal Raise / fine light and stars");fx.sparks.foregroundOnly=true;
  fx.revealRim=Child<CardCueGlowGraphic>(go.transform,"Royal Raise / reveal violet bloom");fx.revealWhite=Child<CardCueGlowGraphic>(go.transform,"Royal Raise / reveal luminous edge");
  fx.rim=Child<CardCueGlowGraphic>(go.transform,"Royal Raise / landing violet rim");fx.white=Child<CardCueGlowGraphic>(go.transform,"Royal Raise / white edge core");
  fx.Sample(0);return fx;
 }
 static T Child<T>(Transform parent,string name)where T:MaskableGraphic{
  var go=new GameObject(name,typeof(RectTransform),typeof(CanvasRenderer));go.layer=parent.gameObject.layer;go.transform.SetParent(parent,false);
  var g=go.AddComponent<T>();g.raycastTarget=false;g.maskable=false;return g;
 }
 static float Smooth(float t)=>Mathf.SmoothStep(0,1,Mathf.Clamp01(t));
 public void Sample(float time){
  waves.Sample(time,unit,landing);sparks.Sample(time,unit,landing);
  float revealAge=time-.36f,regalia=Smooth(revealAge/.10f)*(1-Smooth((revealAge-.48f)/.43f));
  float burst=revealAge<0?0:Mathf.Exp(-Mathf.Pow((revealAge-.025f)/.075f,2))*Smooth(revealAge/.025f);
  float edge=.8f*regalia+burst;
  if(cardRect!=null){
   Vector2 footprint=Vector2.Scale(cardRect.sizeDelta,new Vector2(Mathf.Abs(cardRect.localScale.x),Mathf.Abs(cardRect.localScale.y)));
   for(int glowIndex=0;glowIndex<2;glowIndex++){var g=glowIndex==0?revealRim:revealWhite;g.rectTransform.position=cardRect.position;g.rectTransform.rotation=cardRect.rotation;g.rectTransform.sizeDelta=footprint+Vector2.one*100*unit;g.enabled=edge>.001f;}
   revealRim.Configure(footprint,new Color(.67f,.30f,1),edge*1.15f,18,.9f);
   revealWhite.Configure(footprint,new Color(1,.94f,1),edge*.95f,3,.55f);
  }
  for(int i=0;i<2;i++){
   bool impact=i==1;float ringAge=time-(impact?rippleLandingTime:rippleRevealTime);
   float fade=SharedIvoryRipple.ImmediateProgress(ringAge*(impact?LandingRippleSpeed:1));
   var ring=rings[i];ring.rectTransform.anchoredPosition=((RectTransform)transform).anchoredPosition+(impact?landing:Vector2.zero);
   ring.rectTransform.sizeDelta=Vector2.one*((impact?108:288)*2*(1024f/690f)*unit);
   float fadeClock=ringAge*(impact?LandingRippleSpeed/.8f:1);
   float fadeOut=Smooth(impact?(fadeClock-.04f)/.40f:(fadeClock-.30f)/.42f);
   float opacity=.85f*Mathf.Pow(1-fadeOut,1.6f);
   SharedIvoryRipple.SampleRaw(ring,impact&&!previewLanding?-1:fade,opacity,new Color(.73f,.37f,1));
  }
  float p=Mathf.Clamp01((time-.36f)/.52f);
  float alpha=time<.36f||time>.88f?0:Mathf.SmoothStep(0,1,p/.16f)*(1-Mathf.SmoothStep(0,1,(p-.25f)/.75f))*.64f;
  crown.color=new Color(1,1,1,alpha);crown.rectTransform.anchoredPosition=((RectTransform)transform).anchoredPosition+Vector2.up*67*unit;
  crown.rectTransform.sizeDelta=Vector2.one*(350*(1024f/720f)*Mathf.Lerp(.72f,1.3f,1-Mathf.Pow(1-p,3))*(1+.055f*Mathf.Sin(time*4))*unit);
  float a=time-LandingTime,power=a<0||a>.72f?0:Mathf.SmoothStep(0,1,a/.045f)*Mathf.Exp(-a*4.8f);
  PositionGlow(rim,power);PositionGlow(white,power);
  rim.Configure(size,new Color(.66f,.30f,.95f),power*1.55f,17,.9f);white.Configure(size,Color.white,power*1.7f,3,1.2f);
 }
 void PositionGlow(CardCueGlowGraphic g,float power){g.rectTransform.anchoredPosition=landing;g.rectTransform.sizeDelta=size+Vector2.one*110*unit;g.enabled=power>0;}
 public static void Land(Transform area,Vector3 world,Vector2 localSize){
  var parent=area.parent as RectTransform;if(parent==null)return;
  var holder=new GameObject("Royal Raise landing anchor",typeof(RectTransform));holder.transform.SetParent(parent,false);
  Vector2 size=new Vector2(parent.InverseTransformVector(area.TransformVector(Vector3.right*localSize.x)).magnitude,parent.InverseTransformVector(area.TransformVector(Vector3.up*localSize.y)).magnitude);
  Vector2 point=parent.InverseTransformPoint(world);
  var fx=Create(parent,holder.transform,size*(230f/98f),point,point,size);fx.transform.SetSiblingIndex(area.GetSiblingIndex());fx.unit=size.x/98f;
  fx.landingArea=area;fx.age=LandingTime;fx.autonomous=true;Destroy(holder);fx.Sample(fx.age);
 }
 void Update(){if(!autonomous)return;age+=Time.unscaledDeltaTime;Sample(age);if(age>=Duration)Destroy(gameObject);}
 void OnDestroy(){active.Remove(this);if(foreground!=null)Destroy(foreground.gameObject);}
}

public sealed class RoyalRaiseGraphic:MaskableGraphic
{
 static Material softLight;
 protected override void Awake(){base.Awake();if(softLight==null)softLight=new Material(Resources.Load<Shader>("TCardField/AnalyticSoftLight")){hideFlags=HideFlags.HideAndDontSave};material=softLight;}
 public bool foregroundOnly;
 float time,unit;
 public void Sample(float t,float scale,Vector2 point){time=t;unit=scale;SetVerticesDirty();}
 static float Ease(float t)=>Mathf.SmoothStep(0,1,Mathf.Clamp01(t));
 void Glow(VertexHelper vh,Vector2 center,Vector2 radius,Color tint){
  int start=vh.currentVertCount;
  vh.AddVert((center-radius)*unit,tint,new Vector2(-1,-1));
  vh.AddVert((center+new Vector2(-radius.x,radius.y))*unit,tint,new Vector2(-1,1));
  vh.AddVert((center+radius)*unit,tint,new Vector2(1,1));
  vh.AddVert((center+new Vector2(radius.x,-radius.y))*unit,tint,new Vector2(1,-1));
  vh.AddTriangle(start,start+1,start+2);vh.AddTriangle(start,start+2,start+3);
 }
 void Star(VertexHelper vh,Vector2 point,float radius,float alpha,float rotation){
  int start=vh.currentVertCount;Color c=new Color(1,.94f,1,alpha);vh.AddVert(point*unit,c,Vector2.zero);
  for(int n=0;n<=8;n++){float a=n*Mathf.PI/4+rotation;float r=n%2==0?radius:radius*.16f;vh.AddVert((point+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*r)*unit,c,Vector2.zero);if(n>0)vh.AddTriangle(start,start+n,start+n+1);}
 }
 protected override void OnPopulateMesh(VertexHelper vh){
  vh.Clear();float age=time-.36f;if(age<0||age>1.16f)return;
  if(!foregroundOnly){
   float regalia=Ease(age/.10f)*(1-Ease((age-.48f)/.43f));
   float burst=Ease(age/.025f)*Mathf.Exp(-Mathf.Pow((age-.025f)/.075f,2));
   float aura=regalia*.46f+burst*.8f;
   Glow(vh,new Vector2(0,14),new Vector2(240,275),new Color(.73f,.37f,1,aura*.62f));
   Glow(vh,new Vector2(0,187),new Vector2(210,170),new Color(.73f,.37f,1,aura*.46f));
   Glow(vh,new Vector2(0,11),new Vector2(190,228),new Color(1,.95f,1,burst*.66f));
   Glow(vh,new Vector2(0,157),new Vector2(75,85),new Color(1,.95f,1,burst*.92f));
   return;
  }
  for(int n=0;n<76;n++){
   float a=age-(n%9)*.012f;if(a<0||a>1.05f)continue;
   float f=a/1.05f,seed=Mathf.Repeat(Mathf.Sin(n*713.47f+9.2f)*43758.54f,1),angle=n*2.399963f+.15f;
   float r=65+seed*155+(1-Mathf.Pow(1-f,3))*(16+seed*42);
   Vector2 point=new Vector2(Mathf.Cos(angle)*r,20+Mathf.Sin(angle)*r*1.2f+a*20);
   float alpha=Ease(a/.06f)*Mathf.Pow(1-f,1.7f)*(.3f+.7f*Mathf.Pow(Mathf.Sin(a*12+seed*6.28f),2));
   float size=2+seed*2;
   Glow(vh,point,Vector2.one*(n%8==0?size*5:size*3),new Color(.71f,.35f,1,alpha*.62f));
   if(n%8==0)Star(vh,point,size*3,alpha,angle*.1f);
   else Glow(vh,point,Vector2.one*size,new Color(.96f,.83f,1,alpha));
  }
 }
}
