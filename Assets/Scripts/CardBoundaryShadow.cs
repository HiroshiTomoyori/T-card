using UnityEngine;
using UnityEngine.UI;
[DisallowMultipleComponent]
public sealed class CardBoundaryShadow : MonoBehaviour
{
    public CardShadowSettings settings;
    public bool edgeOnly;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void InstallStaticBackEdges(){
        foreach(var image in Object.FindObjectsByType<Image>(FindObjectsInactive.Include,FindObjectsSortMode.None))
            if(image.sprite!=null && image.sprite.name=="Back_0" && image.GetComponentInParent<CardController>()==null && image.GetComponent<CardBoundaryShadow>()==null)
                image.gameObject.AddComponent<CardBoundaryShadow>().edgeOnly=true;
    }
    public static void EnsureDeckEdges(HandDealer dealer)
    {
        if(dealer==null)return;
        AddDeckEdge(DeckArtwork(dealer.deckPosition));
        AddDeckEdge(dealer.enemyDeckImage!=null?dealer.enemyDeckImage:DeckArtwork(dealer.enemyDeckPosition));
    }
    static Image DeckArtwork(RectTransform area)
    {
        if(area==null)return null;
        var image=area.GetComponent<Image>();
        if(image!=null&&image.sprite!=null)return image;
        foreach(var child in area.GetComponentsInChildren<Image>(true))if(child.sprite!=null)return child;
        return image;
    }
    static void AddDeckEdge(Image image)
    {
        if(image==null)return;
        var edge=image.GetComponent<CardBoundaryShadow>();
        if(edge==null)edge=image.gameObject.AddComponent<CardBoundaryShadow>();
        edge.edgeOnly=true;edge.RefreshShadow();
    }
    CardController controller;
    Image artwork;
    CardShadowGraphic graphic;
    DeckEdgeGraphic deckEdge;
    public void RefreshShadow()
    {
        if(settings==null)settings=Resources.Load<CardShadowSettings>("TCardCards/CardShadowSettings");
        if(controller==null)TryGetComponent(out controller);
        var source=controller!=null?controller.artworkImage:null;
        if(source==null)TryGetComponent(out source);
        if(source==null || settings==null || settings.shadowShader==null){Hide();return;}
        if((!settings.shadowsEnabled&&!settings.edgeLightEnabled) || !source.enabled || source.sprite==null || !source.gameObject.activeInHierarchy){Hide();return;}
        CardFaceFit.Ensure(source);
        artwork=source;
        if(edgeOnly)
        {
            if(graphic!=null)graphic.gameObject.SetActive(false);
            if(deckEdge==null){var edgeObject=new GameObject("Deck foreground alpha outline",typeof(RectTransform),typeof(CanvasRenderer),typeof(DeckEdgeGraphic));edgeObject.layer=source.gameObject.layer;deckEdge=edgeObject.GetComponent<DeckEdgeGraphic>();}
            var er=deckEdge.rectTransform;if(er.parent!=source.rectTransform)er.SetParent(source.rectTransform,false);
            er.anchorMin=er.anchorMax=er.pivot=new Vector2(.5f,.5f);
            er.localPosition=source.rectTransform.rect.center;er.localScale=Vector3.one;er.localRotation=Quaternion.identity;
            if(er.GetSiblingIndex()!=er.parent.childCount-1)er.SetAsLastSibling();deckEdge.gameObject.SetActive(true);deckEdge.Show(source,settings);return;
        }
        if(graphic==null)
        {
            var go=new GameObject("Card boundary shadow",typeof(RectTransform),typeof(CanvasRenderer),typeof(CardShadowGraphic));
            go.layer=source.gameObject.layer;graphic=go.GetComponent<CardShadowGraphic>();
        }
        var rt=graphic.rectTransform;var sr=source.rectTransform;
        // The artwork's previous sibling is behind its face, but remains inside the card.
        if(rt.parent!=sr.parent)rt.SetParent(sr.parent,false);
        int index=sr.GetSiblingIndex();if(rt.GetSiblingIndex()<index)index--;
        if(rt.GetSiblingIndex()!=index)rt.SetSiblingIndex(index);
        rt.anchorMin=rt.anchorMax=new Vector2(.5f,.5f);rt.pivot=new Vector2(.5f,.5f);
        rt.localRotation=sr.localRotation;rt.localScale=sr.localScale;
        var size=sr.rect.size;float scale=size.x/Mathf.Max(1,settings.referenceWidth);
        float padding=(edgeOnly?settings.edgeLightWidth*4+2:Mathf.Max(settings.blur,settings.contactBlur)*3+settings.offset.magnitude+2)*scale;
        rt.sizeDelta=size+Vector2.one*padding*2;
        rt.localPosition=sr.localPosition+sr.localRotation*Vector3.Scale(new Vector3((.5f-sr.pivot.x)*size.x,(.5f-sr.pivot.y)*size.y),sr.localScale);
        graphic.gameObject.SetActive(true);graphic.color=new Color(1,1,1,source.color.a);graphic.Configure(settings,size,edgeOnly,source);
    }
    void LateUpdate(){RefreshShadow();}
    void Hide(){if(graphic!=null)graphic.gameObject.SetActive(false);if(deckEdge!=null)deckEdge.gameObject.SetActive(false);}
    void OnDisable(){Hide();}
    void OnDestroy(){if(deckEdge!=null){if(Application.isPlaying)Destroy(deckEdge.gameObject);else DestroyImmediate(deckEdge.gameObject);}if(graphic!=null){if(Application.isPlaying)Destroy(graphic.gameObject);else DestroyImmediate(graphic.gameObject);}}
}
