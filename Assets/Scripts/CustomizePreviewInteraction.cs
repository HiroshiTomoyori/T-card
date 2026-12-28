using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Preview-only input: never changes the equipped cosmetics or resource totals.
public sealed class CustomizePreviewInteraction:MonoBehaviour,IPointerClickHandler,IBeginDragHandler,IDragHandler,IEndDragHandler
{
    public const float RotationDuration=1.12f;
    Material sheenMaterial;Image sheen;
    RectTransform cardRoot;Image artwork;CardCueGlowGraphic glow;Sprite back,front;
    LiquidResourceView resource;bool cardMode,turning,faceUp,startFace,suppressClick;float elapsed,direction=1;Vector2 dragStart;int dragEndedFrame=-100;
    public bool FaceUp=>faceUp;
    public bool Turning=>turning;
    public Image Artwork=>artwork;
    public int ChargePlays {get;private set;}
    void BuildCard()
    {
        if(cardRoot!=null)return;
        var go=new GameObject("Rotating card preview",typeof(RectTransform));go.layer=gameObject.layer;go.transform.SetParent(transform,false);
        cardRoot=(RectTransform)go.transform;cardRoot.anchorMin=cardRoot.anchorMax=cardRoot.pivot=Vector2.one*.5f;cardRoot.sizeDelta=new Vector2(300,460);
        var halo=new GameObject("White card edge glow",typeof(RectTransform),typeof(CanvasRenderer));halo.layer=gameObject.layer;halo.transform.SetParent(cardRoot,false);
        glow=halo.AddComponent<CardCueGlowGraphic>();glow.rectTransform.sizeDelta=new Vector2(380,540);
        var face=new GameObject("Card artwork",typeof(RectTransform),typeof(Image));face.layer=gameObject.layer;face.transform.SetParent(cardRoot,false);
        artwork=face.GetComponent<Image>();artwork.rectTransform.sizeDelta=cardRoot.sizeDelta;artwork.raycastTarget=false;
        var reflection=new GameObject("Subtle moving card reflection",typeof(RectTransform),typeof(Image));reflection.layer=gameObject.layer;reflection.transform.SetParent(artwork.transform,false);
        sheen=reflection.GetComponent<Image>();var sr=sheen.rectTransform;sr.anchorMin=Vector2.zero;sr.anchorMax=Vector2.one;sr.offsetMin=sr.offsetMax=Vector2.zero;sheen.raycastTarget=false;
        var shader=Resources.Load<Shader>("TCardCustomize/CardSheen");sheen.enabled=shader!=null;
        if(shader!=null){sheenMaterial=new Material(shader){hideFlags=HideFlags.HideAndDontSave};sheen.material=sheenMaterial;}
    }
    public void ShowCard(Sprite backSprite,Sprite ace,bool frontInitially=false)
    {
        BuildCard();resource=null;cardMode=true;turning=false;faceUp=frontInitially;back=backSprite;front=ace;
        cardRoot.gameObject.SetActive(true);cardRoot.localRotation=Quaternion.identity;artwork.rectTransform.localRotation=Quaternion.identity;ShowArtwork(faceUp?front:back);
        if(sheenMaterial!=null)sheenMaterial.SetFloat("_Strength",0);
        glow.Configure(cardRoot.sizeDelta,Color.white,.065f,1.2f,.12f);
    }
    void ShowArtwork(Sprite sprite){if(sheenMaterial!=null&&sprite!=null){sheenMaterial.SetTexture("_ArtworkTex",sprite.texture);sheenMaterial.SetVector("_ArtworkUV",CardFaceFit.ArtworkUV(sprite));}artwork.sprite=sprite;CardFaceFit.Ensure(artwork);var fit=artwork.GetComponent<CardFaceFit>();if(fit!=null){fit.opaqueSurface=true;fit.Refresh();}}
    public void ShowResource(LiquidResourceView view){HidePreview();resource=view;}
    public void HidePreview(){cardMode=false;turning=false;resource=null;if(cardRoot!=null){cardRoot.localRotation=Quaternion.identity;cardRoot.gameObject.SetActive(false);}suppressClick=false;}
    public void OnPointerClick(PointerEventData data)
    {
        if(suppressClick&&Time.frameCount<=dragEndedFrame+1){suppressClick=false;return;}suppressClick=false;
        if(cardMode){Flip(1);return;}
        if(resource!=null&&resource.gameObject.activeInHierarchy){resource.PlayCharge();ChargePlays++;}
    }
    public void OnBeginDrag(PointerEventData data){dragStart=data.pressPosition;suppressClick=true;}
    public void OnDrag(PointerEventData data){}
    public void OnEndDrag(PointerEventData data){dragEndedFrame=Time.frameCount;if(cardMode&&(data.position-dragStart).sqrMagnitude>=400)Flip(data.position.x<dragStart.x?-1:1);}
    void Flip(float sign){if(!cardMode||turning||front==null||back==null)return;turning=true;elapsed=0;direction=sign;startFace=faceUp;}
    void Update()
    {
        if(!cardMode||cardRoot==null)return;
        if(turning){elapsed+=Time.unscaledDeltaTime;float t=Mathf.Clamp01(elapsed/RotationDuration);float eased=t*t*t*(t*(t*6-15)+10);bool second=eased>=.25f&&eased<.75f;
            if(sheenMaterial!=null){sheenMaterial.SetFloat("_Phase",direction>0?Mathf.Repeat(eased*2+.22f,1):1-Mathf.Repeat(eased*2+.22f,1));sheenMaterial.SetFloat("_Strength",Mathf.Max(0,Mathf.Sin(t*Mathf.PI))*.12f);}
            faceUp=second?!startFace:startFace;var sprite=faceUp?front:back;if(artwork.sprite!=sprite)ShowArtwork(sprite);
            cardRoot.localRotation=Quaternion.Euler(0,direction*360*eased,0);artwork.rectTransform.localRotation=Quaternion.Euler(0,second?180:0,0);
            if(t>=1){if(sheenMaterial!=null)sheenMaterial.SetFloat("_Strength",0);turning=false;cardRoot.localRotation=Quaternion.identity;artwork.rectTransform.localRotation=Quaternion.identity;}
        }
        glow.Configure(cardRoot.sizeDelta,Color.white,.06f+.004f*Mathf.Sin(Time.unscaledTime*1.4f),1.2f,.12f);
    }
    void OnDestroy(){if(sheenMaterial!=null)Destroy(sheenMaterial);}
    void OnDisable(){if(sheenMaterial!=null)sheenMaterial.SetFloat("_Strength",0);turning=false;suppressClick=false;if(cardRoot!=null){cardRoot.localRotation=Quaternion.identity;if(artwork!=null)artwork.rectTransform.localRotation=Quaternion.identity;}}
}
