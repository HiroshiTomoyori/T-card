using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Cached vector filigree shared by the drag destination and the effect gallery.
[RequireComponent(typeof(CanvasRenderer))]
public sealed class RaiseTargetGraphic : MaskableGraphic
{
    public const float BreathPeriod=1.3f;
    public const float FadeInDuration=.16f,FadeOutDuration=.22f;
    readonly Vector3[] corners=new Vector3[4];
    static readonly Vector2[][] ornament=BuildOrnament();
    Vector2 face;float unit,clock;
    CardCueGlowGraphic violetGlow,whiteRim;
    CanvasGroup fadeGroup;
    bool showing,previewDriven;
    float fadeStart,fadeElapsed;
    public float Opacity=>fadeGroup!=null?fadeGroup.alpha:0;
    public CardController Target{get;private set;}
    public float CornerOffset=>(20+5*Pulse)*unit;
    float Pulse=>.5f-.5f*Mathf.Cos(clock*2*Mathf.PI/BreathPeriod);
    public void Show(CardController target,RectTransform parent,float time,float previewOpacity=-1)
    {
        bool changed=Target!=target;
        Target=target;var art=target.artworkImage!=null?target.artworkImage.rectTransform:(RectTransform)target.transform;
        if(transform.parent!=parent)transform.SetParent(parent,false);
        art.GetWorldCorners(corners);Vector2 min=Vector2.positiveInfinity,max=Vector2.negativeInfinity;
        foreach(var point in corners){Vector2 p=parent.InverseTransformPoint(point);min=Vector2.Min(min,p);max=Vector2.Max(max,p);}
        face=max-min;unit=face.x/144f;clock=time;
        var r=rectTransform;r.anchorMin=r.anchorMax=r.pivot=Vector2.one*.5f;
        r.localPosition=(min+max)*.5f;r.localRotation=Quaternion.identity;r.localScale=Vector3.one;r.sizeDelta=face+Vector2.one*(160*unit);
        raycastTarget=false;maskable=false;color=Color.white;enabled=true;canvasRenderer.cull=false;
        if(fadeGroup==null){fadeGroup=gameObject.AddComponent<CanvasGroup>();fadeGroup.alpha=0;fadeGroup.interactable=false;fadeGroup.blocksRaycasts=false;}
        previewDriven=previewOpacity>=0;
        if(changed){fadeGroup.alpha=0;showing=false;}
        SetShowing(true);
        if(previewDriven)fadeGroup.alpha=Mathf.Clamp01(previewOpacity);
        if(violetGlow==null)violetGlow=Glow("Raise violet edge glow");
        if(whiteRim==null)whiteRim=Glow("Raise white edge core");
        float brightness=Mathf.Lerp(.55f,1,Pulse);
        violetGlow.rectTransform.sizeDelta=r.sizeDelta;
        violetGlow.Configure(face+Vector2.one*2*unit,new Color(.63f,.29f,.96f),brightness*.66f,28,.7f);
        whiteRim.rectTransform.sizeDelta=r.sizeDelta;
        whiteRim.Configure(face+Vector2.one*unit,new Color(1,.98f,1),brightness*.67f,1.8f,.55f);
        violetGlow.enabled=whiteRim.enabled=true;SetVerticesDirty();
    }
    void SetShowing(bool value)
    {
        if(showing==value)return;showing=value;fadeStart=Opacity;fadeElapsed=0;
    }
    public void Hide()
    {
        previewDriven=false;SetShowing(false);
    }
    void Update()
    {
        if(previewDriven||fadeGroup==null)return;
        fadeElapsed+=Time.unscaledDeltaTime;
        float duration=showing?FadeInDuration:FadeOutDuration;
        fadeGroup.alpha=Mathf.Lerp(fadeStart,showing?1:0,Mathf.SmoothStep(0,1,Mathf.Clamp01(fadeElapsed/duration)));
        if(!showing&&fadeElapsed>=duration)enabled=false;
    }
    CardCueGlowGraphic Glow(string label)
    {
        var go=new GameObject(label,typeof(RectTransform),typeof(CanvasRenderer),typeof(CardCueGlowGraphic));
        go.layer=gameObject.layer;go.transform.SetParent(transform,false);
        var r=(RectTransform)go.transform;r.anchorMin=r.anchorMax=r.pivot=Vector2.one*.5f;
        return go.GetComponent<CardCueGlowGraphic>();
    }
    protected override void OnDisable()
    {
        showing=false;fadeStart=fadeElapsed=0;
        if(fadeGroup!=null)fadeGroup.alpha=0;
        if(violetGlow!=null)violetGlow.enabled=false;
        if(whiteRim!=null)whiteRim.enabled=false;
        base.OnDisable();
    }
    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();if(unit<=0)return;float brightness=Mathf.Lerp(.8f,1,Pulse);
        // Translate each corner diagonally, with identical X and Y clearance.
        for(int sx=-1;sx<=1;sx+=2)for(int sy=-1;sy<=1;sy+=2){
            var origin=new Vector2(sx*(face.x*.5f+CornerOffset),sy*(face.y*.5f+CornerOffset));
            foreach(var path in ornament){
                Stroke(vh,path,origin,sx,sy,5.5f,new Color(.15f,.045f,.23f,.19f));
                Stroke(vh,path,origin,sx,sy,13,new Color(.57f,.18f,1,.13f*brightness));
                Stroke(vh,path,origin,sx,sy,5,new Color(.67f,.29f,1,.30f*brightness));
                Stroke(vh,path,origin,sx,sy,1.15f,new Color(.46f,.20f,.78f,.94f*brightness));
            }
        }
    }
    // Continuous feathered strips avoid bright beads where curved segments meet.
    void Stroke(VertexHelper vh,Vector2[] path,Vector2 origin,int sx,int sy,float width,Color tint)
    {
        int start=vh.currentVertCount;
        for(int step=0;step<path.Length+2;step++){
            int i=Mathf.Clamp(step-1,0,path.Length-1);
            Vector2 d=path[Mathf.Min(i+1,path.Length-1)]-path[Mathf.Max(i-1,0)];
            Vector2 n=new Vector2(-d.y,d.x).normalized;
            float cap=step==0?-.5f:step==path.Length+1?.5f:0;
            for(int band=0;band<4;band++){
                float offset=band==0?-.5f:band==1?-.16f:band==2?.16f:.5f;
                Vector2 p=path[i]+n*(offset*width)+d.normalized*(cap*width);p=origin+new Vector2(-sx*p.x,-sy*p.y)*unit;
                Color c=tint;if(band==0||band==3||cap!=0)c.a=0;vh.AddVert(p,c,Vector2.zero);
            }
            if(step==0)continue;int a=start+(step-1)*4,b=start+step*4;
            for(int band=0;band<3;band++){vh.AddTriangle(a+band,b+band,b+band+1);vh.AddTriangle(a+band,b+band+1,a+band+1);}
        }
    }
    static Vector2[][] BuildOrnament()
    {
        var b=new Curves();
        b.Move(0,58).Line(0,25).Cubic(0,20,5,19,5,15).Cubic(5,10,-2,10,-2,15).Cubic(-2,19,4,19,3,15);
        b.Move(0,25).Line(0,12).Cubic(0,5,5,0,12,0).Line(25,0).Cubic(20,0,19,5,15,5).Cubic(10,5,10,-2,15,-2).Cubic(19,-2,19,4,15,3);
        b.Move(25,0).Line(58,0);
        b.Move(1,8).Cubic(-6,5,-4,-3,1,-3).Cubic(5,-3,6,3,2,3).Cubic(0,3,-1,1,1,0);
        b.Move(8,1).Cubic(5,-6,-3,-4,-3,1);
        b.Move(4,10).Cubic(10,10,12,4,9,3).Cubic(6,2,5,7,8,7);
        b.Move(10,4).Cubic(10,10,4,12,3,9);
        b.Move(1,21).Cubic(-5,22,-6,28,-3,30);
        b.Move(21,1).Cubic(22,-5,28,-6,30,-3);
        b.Move(3,5).Cubic(-2,4,-5,1,-4,-3).Cubic(1,-2,4,1,3,5);
        b.Move(5,3).Cubic(4,-2,1,-5,-3,-4).Cubic(-2,1,1,4,5,3);
        return b.Finish();
    }
    sealed class Curves
    {
        readonly List<Vector2[]> paths=new List<Vector2[]>();List<Vector2> points;
        public Curves Move(float x,float y){Commit();points=new List<Vector2>{new Vector2(x,y)};return this;}
        public Curves Line(float x,float y){points.Add(new Vector2(x,y));return this;}
        public Curves Cubic(float ax,float ay,float bx,float by,float x,float y){
            Vector2 p=points[points.Count-1],a=new Vector2(ax,ay),b=new Vector2(bx,by),end=new Vector2(x,y);
            for(int i=1;i<=10;i++){float t=i/10f,u=1-t;points.Add(u*u*u*p+3*u*u*t*a+3*u*t*t*b+t*t*t*end);}return this;
        }
        void Commit(){if(points!=null)paths.Add(points.ToArray());}
        public Vector2[][] Finish(){Commit();return paths.ToArray();}
    }
}
