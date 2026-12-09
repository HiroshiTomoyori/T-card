using UnityEngine;
using UnityEngine.UI;

// Open brackets and upward stacking cues, drawn at the current Canvas resolution.
[RequireComponent(typeof(CanvasRenderer))]
public sealed class RaiseTargetGraphic : MaskableGraphic
{
    readonly Vector3[] corners=new Vector3[4];
    Vector2 face;float unit,clock;
    public CardController Target{get;private set;}
    public void Show(CardController target,RectTransform parent,float time)
    {
        Target=target;var art=target.artworkImage!=null?target.artworkImage.rectTransform:(RectTransform)target.transform;
        if(transform.parent!=parent)transform.SetParent(parent,false);
        art.GetWorldCorners(corners);Vector2 min=Vector2.positiveInfinity,max=Vector2.negativeInfinity;
        foreach(var point in corners){Vector2 p=parent.InverseTransformPoint(point);min=Vector2.Min(min,p);max=Vector2.Max(max,p);}
        face=max-min;unit=face.x/110f;clock=time;
        var r=rectTransform;r.anchorMin=r.anchorMax=r.pivot=Vector2.one*.5f;
        r.localPosition=(min+max)*.5f;r.localRotation=Quaternion.identity;r.localScale=Vector3.one;r.sizeDelta=face+Vector2.one*(76*unit);
        raycastTarget=false;maskable=false;color=Color.white;enabled=true;canvasRenderer.cull=false;SetVerticesDirty();
    }
    static void Line(VertexHelper vh,Vector2 a,Vector2 b,float width,Color tint)
    {
        var delta=b-a;if(delta.sqrMagnitude<.00001f)return;
        var n=new Vector2(-delta.y,delta.x).normalized*width*.5f;int start=vh.currentVertCount;
        vh.AddVert(a+n,tint,Vector2.zero);vh.AddVert(b+n,tint,Vector2.zero);vh.AddVert(b-n,tint,Vector2.zero);vh.AddVert(a-n,tint,Vector2.zero);
        vh.AddTriangle(start,start+1,start+2);vh.AddTriangle(start,start+2,start+3);
    }
    void Light(VertexHelper vh,Vector2 a,Vector2 b,float opacity)
    {
        Line(vh,a,b,7*unit,new Color(.48f,.20f,.95f,.035f*opacity));
        Line(vh,a,b,4*unit,new Color(.60f,.34f,1,.09f*opacity));
        Line(vh,a,b,2*unit,new Color(.84f,.65f,1,.24f*opacity));
        Line(vh,a,b,1.1f*unit,new Color(1,.9f,.64f,.95f*opacity));
    }
    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();if(unit<=0)return;
        float pulse=.5f+.5f*Mathf.Sin(clock*3.4f);var extent=face*.5f+Vector2.one*(6+1.2f*pulse)*unit;
        for(int x=-1;x<=1;x+=2)for(int y=-1;y<=1;y+=2)
        {
            var corner=new Vector2(x*extent.x,y*extent.y);
            Light(vh,corner-new Vector2(x*15*unit,0),corner,.85f+.15f*pulse);
            Light(vh,corner-new Vector2(0,y*15*unit),corner,.85f+.15f*pulse);
        }
        // An offset outline indicates another card, leaving the target artwork unobscured.
        var half=face*.5f+Vector2.one*3*unit;var offset=Vector2.up*(10+1.5f*Mathf.Sin(clock*2.2f))*unit;
        float radius=7*unit;Vector2 prior=Vector2.zero,first=Vector2.zero;
        for(int c=0;c<4;c++)for(int step=0;step<=8;step++)
        {
            float angle=(c*90+step*90f/8)*Mathf.Deg2Rad;
            var center=Vector2.Scale(new Vector2(c==0||c==3?1:-1,c<2?1:-1),half-Vector2.one*radius);
            var point=center+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*radius+offset;
            if(c==0&&step==0)first=point;else Line(vh,prior,point,.8f*unit,new Color(.74f,.52f,1,.38f));prior=point;
        }
        Line(vh,prior,first,.8f*unit,new Color(.74f,.52f,1,.38f));
        for(int i=0;i<2;i++)
        {
            float y=face.y*.5f+(19+i*9+1.7f*Mathf.Sin(clock*3.4f-i*.5f))*unit;
            float opacity=.65f+.25f*Mathf.Sin(clock*3.4f-i*.7f);
            Light(vh,new Vector2(-7*unit,y-4*unit),new Vector2(0,y+2*unit),opacity);
            Light(vh,new Vector2(0,y+2*unit),new Vector2(7*unit,y-4*unit),opacity);
        }
    }
}
