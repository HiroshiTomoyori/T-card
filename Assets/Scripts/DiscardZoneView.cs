using UnityEngine;
using UnityEngine.Sprites;
using UnityEngine.UI;

// Presentation only. Cards remain in the graveyard for effects and inspection.
[DisallowMultipleComponent]
public sealed class DiscardZoneView : MonoBehaviour
{
    Image image;
    Material owned,blurMaterial;
    RenderTexture blurredCard,scratch;
    Sprite latest;
    public Sprite LatestArtwork => latest;
    public bool IsReady => owned!=null;
    public static DiscardZoneView Ensure(Transform graveyard,RectTransform background)
    {
        if(graveyard==null)return null;
        if(background==null)
        {
            var go=new GameObject("GraveBackground",typeof(RectTransform),typeof(CanvasRenderer),typeof(Image));
            go.layer=graveyard.gameObject.layer;go.transform.SetParent(graveyard,false);
            background=go.GetComponent<RectTransform>();background.SetAsFirstSibling();
        }
        if(!background.TryGetComponent<DiscardZoneView>(out var view))view=background.gameObject.AddComponent<DiscardZoneView>();
        return view;
    }
    public void Show(CardController card,Vector2 size)
    {
        if(image==null){image=GetComponent<Image>();if(image==null)image=gameObject.AddComponent<Image>();}
        if(owned==null)
        {
            var shader=Resources.Load<Shader>("TCardDiscard/DiscardZone");
            var artwork=Resources.Load<Texture2D>("TCardDiscard/WitheredFlower");
            if(shader==null||artwork==null)return;
            owned=new Material(shader);owned.SetTexture("_ArtworkTex",artwork);
            image.sprite=null;image.type=Image.Type.Simple;image.preserveAspect=false;image.material=owned;image.color=Color.white;image.raycastTarget=false;
        }
        image.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,size.x);
        image.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,size.y);
        var sprite=card!=null&&card.data!=null?card.data.artwork:null;
        if(latest!=sprite)
        {
            latest=sprite;
            if(sprite!=null)UpdateBlur(sprite);
            else owned.SetTexture("_CardTex",Texture2D.whiteTexture);
        }
        owned.SetFloat("_HasCard",latest!=null?1:0);
        owned.SetVector("_Size",new Vector4(Mathf.Max(1,size.x),Mathf.Max(1,size.y),0,0));
    }
    void UpdateBlur(Sprite sprite)
    {
        if(blurMaterial==null)
        {
            var shader=Resources.Load<Shader>("TCardDiscard/DiscardCardBlur");
            if(shader==null)return;
            blurMaterial=new Material(shader);
        }
        const int width=192;
        int height=Mathf.Max(1,Mathf.RoundToInt(width*sprite.rect.height/sprite.rect.width));
        if(blurredCard==null||blurredCard.height!=height)
        {
            ReleaseBuffers();
            blurredCard=Buffer(width,height);scratch=Buffer(width,height);
        }
        blurMaterial.SetVector("_SourceUV",DataUtility.GetOuterUV(sprite));
        blurMaterial.SetFloat("_Extract",1);
        Graphics.Blit(sprite.texture,blurredCard,blurMaterial);
        blurMaterial.SetFloat("_Extract",0);
        blurMaterial.SetVector("_Direction",new Vector4(1f/width,0,0,0));
        Graphics.Blit(blurredCard,scratch,blurMaterial);
        blurMaterial.SetVector("_Direction",new Vector4(0,1f/height,0,0));
        Graphics.Blit(scratch,blurredCard,blurMaterial);
        owned.SetTexture("_CardTex",blurredCard);
    }
    static RenderTexture Buffer(int width,int height)
    {
        var buffer=new RenderTexture(width,height,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear);
        buffer.wrapMode=TextureWrapMode.Clamp;buffer.filterMode=FilterMode.Bilinear;buffer.Create();return buffer;
    }
    void ReleaseBuffers()
    {
        if(blurredCard!=null){blurredCard.Release();Destroy(blurredCard);blurredCard=null;}
        if(scratch!=null){scratch.Release();Destroy(scratch);scratch=null;}
    }
    void OnDestroy(){ReleaseBuffers();if(owned!=null)Destroy(owned);if(blurMaterial!=null)Destroy(blurMaterial);}

}
