using UnityEngine;
using UnityEngine.Sprites;
using UnityEngine.UI;

// Use the same rectangle/radius as the white boundary. Sprite aspect never shrinks the face.
[DisallowMultipleComponent]
public sealed class CardFaceFit : BaseMeshEffect
{
    Image image;
    Material owned,previous;
    Sprite lastSprite;
    Rect lastRect;
    float lastRadius=-1;
    CardShadowSettings config;
    // Draw previews are solid card stock, including backs with partially transparent pixels.
    public bool opaqueSurface;
    public static void SetDrawSprite(Image artwork, Sprite sprite)
    {
        if (artwork == null) return;
        artwork.sprite = sprite; artwork.overrideSprite = null; artwork.color = Color.white;
        Ensure(artwork);
        var fit = artwork.GetComponent<CardFaceFit>();
        if (fit != null) { fit.opaqueSurface = true; fit.Refresh(); }
    }
    public static Vector4 ArtworkUV(Sprite sprite)
    {
        if(sprite.texture.name=="EmeraldGem")return new Vector4(24f/1004f,23f/1567f,980f/1004f,1540f/1567f);
        return DataUtility.GetOuterUV(sprite);
    }
    public static void Ensure(Image image)
    {
        if(image==null||image.sprite==null)return;
        var fit=image.GetComponent<CardFaceFit>();if(fit==null)fit=image.gameObject.AddComponent<CardFaceFit>();
        fit.Refresh();
    }
    public void Refresh()
    {
        if(image==null)image=GetComponent<Image>();if(image==null||image.sprite==null)return;
        if(owned==null)
        {
            var shader=Resources.Load<Shader>("TCardCards/CardFaceFit");if(shader==null)return;
            previous=image.material;owned=new Material(shader){hideFlags=HideFlags.HideAndDontSave};
        }
        image.material=owned;image.preserveAspect=false;image.type=Image.Type.Simple;image.useSpriteMesh=false;
        owned.SetFloat("_OpaqueFace", opaqueSurface ? 1 : 0);
        if(image.canvas!=null){image.canvas.additionalShaderChannels|=AdditionalCanvasShaderChannels.TexCoord1|AdditionalCanvasShaderChannels.TexCoord2;image.canvas.rootCanvas.additionalShaderChannels|=AdditionalCanvasShaderChannels.TexCoord1|AdditionalCanvasShaderChannels.TexCoord2;}
        var rect=image.rectTransform.rect;if(config==null)config=Resources.Load<CardShadowSettings>("TCardCards/CardShadowSettings");
        float radius=config!=null?config.cornerRadiusRatio:.08f;
        if(lastSprite==image.overrideSprite&&lastRect==rect&&lastRadius==radius)return;
        lastSprite=image.overrideSprite;lastRect=rect;lastRadius=radius;
        owned.SetVector("_FaceRect",new Vector4(rect.center.x,rect.center.y,rect.width,rect.height));
        owned.SetFloat("_Radius",radius);
        owned.SetVector("_FaceUV",ArtworkUV(image.overrideSprite));
        image.SetVerticesDirty();
    }
    public override void ModifyMesh(VertexHelper vh)
    {
        if(!IsActive()||image==null)return;
        var rect=image.rectTransform.rect;var vertex=new UIVertex();
        for(int i=0;i<vh.currentVertCount;i++){vh.PopulateUIVertex(ref vertex,i);vertex.uv1=new Vector4((vertex.position.x-rect.xMin)/Mathf.Max(.001f,rect.width),(vertex.position.y-rect.yMin)/Mathf.Max(.001f,rect.height),0,0);vertex.uv2=new Vector4(rect.height/Mathf.Max(.001f,rect.width),0,0,0);vh.SetUIVertex(vertex,i);}
    }
    void LateUpdate(){Refresh();}
    protected override void OnDestroy(){if(image!=null&&image.material==owned)image.material=previous;if(owned!=null){if(Application.isPlaying)Destroy(owned);else DestroyImmediate(owned);}base.OnDestroy();}
}
