using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasRenderer))]
public sealed class AEAttackMaskGraphic : MaskableGraphic
{
    Texture2D frame,nextFrame;
    Rect crop,nextCrop,bounds;
    Material owned;
    bool colorMaterial;
    public override Texture mainTexture=>frame!=null?frame:Texture2D.blackTexture;
    public int FrameIndex {get;private set;}=-1;
    public float FrameBlend {get;private set;}
    protected override void Awake()
    {
        base.Awake();UseMaterial(false);raycastTarget=false;maskable=false;
    }
    void UseMaterial(bool fullColor)
    {
        var shader=Resources.Load<Shader>(fullColor?"TCardAttackEffects/AEAttackColor":"TCardAttackEffects/AEAttackMask");
        if(shader==null)return;if(owned!=null)Destroy(owned);
        owned=new Material(shader){hideFlags=HideFlags.HideAndDontSave};material=owned;colorMaterial=fullColor;
    }
    public void Sample(AEAttackClip clip,int pass,float time,Color tint)
    {
        float position=time*clip.frameCount/clip.Duration;
        int index=time>=0&&time<clip.Duration?Mathf.Clamp(Mathf.FloorToInt(position),0,clip.frameCount-1):-1;
        FrameIndex=index;FrameBlend=index>=0?position-index:0;
        if(owned==null||colorMaterial!=clip.fullColor)UseMaterial(clip.fullColor);
        var p=clip.passes[pass];int following=index>=0&&index+1<clip.frameCount?index+1:-1;
        var current=index>=0&&p.frames!=null&&index<p.frames.Length?p.frames[index]:null;
        nextFrame=following>=0&&p.frames!=null&&following<p.frames.Length?p.frames[following]:null;
        crop=current!=null?p.rectangles[index]:default;nextCrop=nextFrame!=null?p.rectangles[following]:default;
        if(frame!=current){frame=current;SetMaterialDirty();}
        if(colorMaterial)
        {
            owned.SetTexture("_NextTex",nextFrame!=null?nextFrame:Texture2D.blackTexture);
            owned.SetVector("_Crop",new Vector4(crop.x,crop.y,crop.width,crop.height));
            owned.SetVector("_NextCrop",new Vector4(nextCrop.x,nextCrop.y,nextCrop.width,nextCrop.height));
            owned.SetFloat("_FrameBlend",FrameBlend);
            owned.SetFloat("_CentralGlowReduction",clip.centralGlowReduction);
            owned.SetFloat("_ContrastStrength",clip.contrastStrength);
            owned.SetFloat("_EmissionSharpness",clip.emissionSharpness);
            owned.SetVector("_ShadowStep",new Vector4(clip.contrastRadius/clip.sourceSize.x,clip.contrastRadius/clip.sourceSize.y,0,0));
            if(frame==null)bounds=nextCrop;else if(nextFrame==null)bounds=crop;
            else bounds=Rect.MinMaxRect(Mathf.Min(crop.xMin,nextCrop.xMin),Mathf.Min(crop.yMin,nextCrop.yMin),Mathf.Max(crop.xMax,nextCrop.xMax),Mathf.Max(crop.yMax,nextCrop.yMax));
            if(frame!=null||nextFrame!=null){bounds.xMin-=36f/clip.sourceSize.x;bounds.xMax+=36f/clip.sourceSize.x;bounds.yMin-=36f/clip.sourceSize.y;bounds.yMax+=36f/clip.sourceSize.y;}
        }
        else bounds=crop;
        color=tint;SetVerticesDirty();
    }
    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();if((frame==null&&(!colorMaterial||nextFrame==null))||bounds.width<=0||bounds.height<=0)return;
        Rect full=GetPixelAdjustedRect();
        float x=full.x+bounds.x*full.width,y=full.y+bounds.y*full.height,w=bounds.width*full.width,h=bounds.height*full.height;
        var uv=colorMaterial?bounds:new Rect(0,0,1,1);
        vh.AddVert(new Vector3(x,y),color,new Vector2(uv.xMin,uv.yMin));
        vh.AddVert(new Vector3(x,y+h),color,new Vector2(uv.xMin,uv.yMax));
        vh.AddVert(new Vector3(x+w,y+h),color,new Vector2(uv.xMax,uv.yMax));
        vh.AddVert(new Vector3(x+w,y),color,new Vector2(uv.xMax,uv.yMin));
        vh.AddTriangle(0,1,2);vh.AddTriangle(2,3,0);
    }
    protected override void OnDestroy(){if(owned!=null)Destroy(owned);base.OnDestroy();}
}
