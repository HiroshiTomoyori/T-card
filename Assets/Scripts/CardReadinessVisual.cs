using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;
[DefaultExecutionOrder(300),DisallowMultipleComponent]
public sealed class CardReadinessVisual:MonoBehaviour
{
    CardController card;CardReadinessIconGraphic icon;bool restInitialized,lastTapped;float lastRestDarkness;Image lastArtwork;readonly Vector3[] corners=new Vector3[4];
    bool preparationLanded,preparingObserved;float preparationStarted=-1;PresentationSequenceLock.Lease preparationLock;
    public bool IconVisible=>icon!=null&&icon.gameObject.activeInHierarchy;
    public bool PreparationLanded=>preparationLanded;
    public float PreparationBlend
    {
        get{if(card==null||!card.hasSummonSickness||!preparationLanded)return 0;float duration=CardReadinessSettings.Load().preparationTransitionDuration;return duration<=0?1:Mathf.SmoothStep(0,1,Mathf.Clamp01((Time.unscaledTime-preparationStarted)/duration));}
    }
    public bool IsPreparationTransitioning=>preparationLanded&&PreparationBlend<1;
    public float PreparationTimeRemaining=>Mathf.Max(0,CardReadinessSettings.Load().preparationTransitionDuration-(Time.unscaledTime-preparationStarted));
    public void ResetPreparationTransition(){ReleasePreparationLock();preparationLanded=false;preparationStarted=-1;preparingObserved=card!=null&&card.hasSummonSickness;if(preparingObserved&&isActiveAndEnabled)preparationLock=PresentationSequenceLock.Acquire(this);Hide();}
    void ReleasePreparationLock(){preparationLock?.Dispose();preparationLock=null;}
    public void ClearPreparationTransition(){ReleasePreparationLock();preparationLanded=false;preparationStarted=-1;preparingObserved=false;Hide();}
    public void NotifyFieldLanded()
    {
        if(card==null)card=GetComponent<CardController>();
        if(card==null||!card.hasSummonSickness||preparationLanded||transform.parent==null||transform.parent.GetComponent<BattleAreaLayout>()==null)return;
        preparationLanded=true;preparingObserved=true;preparationStarted=Time.unscaledTime;if(preparationLock==null)preparationLock=PresentationSequenceLock.Acquire(this);preparationLock.PauseGame();transform.parent.GetComponent<BattleAreaLayout>().MarkDirty();
    }
    void Awake(){card=GetComponent<CardController>();}
    public void RefreshVisual()
    {
        if(card==null)return;
        if(card.hasSummonSickness&&(card.PlayedFromReverse||!CardController.CanReceiveSummonSickness(card.data)))card.SetSummonSickness(false);
        BattleAreaLayout layout=null;
        if(transform.parent!=null)transform.parent.TryGetComponent(out layout);
        if(layout==null){if(transform.parent!=null&&transform.parent.TryGetComponent<StackedCard>(out var stack)&&stack.baseCard==gameObject)card.RefreshStateVisuals();restInitialized=false;ClearPreparationTransition();return;}
        if(card.hasSummonSickness&&!preparingObserved)ResetPreparationTransition();
        if(!card.hasSummonSickness)ClearPreparationTransition();
        if(preparationLanded&&PreparationBlend>=1)ReleasePreparationLock();
        if(card.hasSummonSickness&&!preparationLanded)
        {
            var drag=GetComponent<CardDrag>();
            bool arriving=TryGetComponent<JokerArrivalPresentation>(out var arrival)&&arrival.IsMoving;
            if((drag==null||!drag.IsDropSnapPlaying)&&!arriving&&!CardPlayPresentation.IsPlaying&&!DOTween.IsTweening(transform))NotifyFieldLanded();
        }
        float darkness=CardReadinessSettings.Load().restDarkness;
        if(!restInitialized||lastTapped!=card.isTapped||lastRestDarkness!=darkness||lastArtwork!=card.artworkImage){card.RefreshStateVisuals();restInitialized=true;lastTapped=card.isTapped;lastRestDarkness=darkness;lastArtwork=card.artworkImage;}
        if(!card.hasSummonSickness||!preparationLanded||PreparationBlend<=0||layout==null||card.artworkImage==null||!card.artworkImage.gameObject.activeInHierarchy){Hide();return;}
        if(icon==null){var go=new GameObject("Deployment preparation",typeof(RectTransform),typeof(CanvasRenderer));go.layer=gameObject.layer;go.transform.SetParent(transform,false);icon=go.AddComponent<CardReadinessIconGraphic>();icon.raycastTarget=false;}
        var source=card.artworkImage.rectTransform;source.GetWorldCorners(corners);var topLeft=transform.InverseTransformPoint(corners[1]);var topRight=transform.InverseTransformPoint(corners[2]);float width=(topRight-topLeft).magnitude;
        var settings=CardReadinessSettings.Load();float scale=width/110f;var rt=icon.rectTransform;rt.anchorMin=rt.anchorMax=rt.pivot=new Vector2(.5f,.5f);rt.localRotation=Quaternion.identity;rt.localScale=Vector3.one;rt.sizeDelta=Vector2.one*settings.iconSize*scale;rt.localPosition=topRight+(Vector3)(settings.iconOffset*scale);rt.SetAsLastSibling();
        icon.Configure(settings,PreparationBlend);icon.gameObject.SetActive(true);
    }
    void LateUpdate(){RefreshVisual();if(card!=null)card.TickRestVisual(Time.unscaledDeltaTime);}
    void Hide(){if(icon!=null)icon.gameObject.SetActive(false);}
    void OnDisable(){ClearPreparationTransition();}
    void OnDestroy(){ReleasePreparationLock();if(icon!=null)Destroy(icon.gameObject);}
}
public sealed class CardReadinessIconGraphic:MaskableGraphic
{
    Material owned;
    public void Configure(CardReadinessSettings settings,float transitionOpacity=1)
    {
        if(owned==null){owned=new Material(Resources.Load<Shader>("TCardField/PreparationIcon")){hideFlags=HideFlags.HideAndDontSave};material=owned;}
        raycastTarget=false;maskable=false;color=new Color(1,1,1,Mathf.Clamp01(transitionOpacity));
        owned.SetColor("_Ink",settings.iconColor);owned.SetColor("_Background",settings.iconBackground);
        owned.SetFloat("_Pulse",.8f+.2f*(1-Mathf.Cos(Time.unscaledTime/Mathf.Max(.2f,settings.pulsePeriod)*Mathf.PI*2))*.5f);
    }
    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();var r=rectTransform.rect;
        vh.AddVert(new Vector3(r.xMin,r.yMin),color,new Vector2(-1,-1));vh.AddVert(new Vector3(r.xMin,r.yMax),color,new Vector2(-1,1));
        vh.AddVert(new Vector3(r.xMax,r.yMax),color,new Vector2(1,1));vh.AddVert(new Vector3(r.xMax,r.yMin),color,new Vector2(1,-1));
        vh.AddTriangle(0,1,2);vh.AddTriangle(0,2,3);
    }
    protected override void OnDestroy(){if(owned!=null)Destroy(owned);base.OnDestroy();}
}