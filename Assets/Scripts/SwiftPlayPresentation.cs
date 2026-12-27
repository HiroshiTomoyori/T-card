using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;

[DisallowMultipleComponent]
public sealed class SwiftPlayPresentation : MonoBehaviour
{
    const int Frames=60;
    public const float EnemyAnticipationDuration=.28f;
    static readonly Texture2D[] Pages=new Texture2D[8];
    public static int ActiveCount{get;private set;}
    public static bool IsPending(CardController card)=>card!=null&&card.TryGetComponent<SwiftPlayPresentation>(out var fx)&&fx.pending;
    public static bool IsJoker(CardController card)=>card!=null&&card.data!=null&&card.data.effectTypes!=null&&System.Array.IndexOf(card.data.effectTypes,EffectType.JokerClearBattleArea)>=0;
    public static bool Qualifies(CardController card)=>card!=null&&(IsJoker(card)||CardSwiftBadge.IsSwift(card.data)||(card.TryGetComponent<StackedCard>(out var stack)&&stack.baseCard!=null));
    bool pending,enemy;GameObject visual,auraRoot;CardCueGlowGraphic aura;RawImage image;PresentationSequenceLock.Lease lease;CardController card;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset(){ActiveCount=0;System.Array.Clear(Pages,0,Pages.Length);}
    static void Preload(){var go=new GameObject("Swift play preload");DontDestroyOnLoad(go);go.AddComponent<SwiftPlayPreloader>();}
    public static IEnumerator LoadPages(){for(int i=0;i<Pages.Length;i++){if(Pages[i]!=null)continue;var request=Resources.LoadAsync<Texture2D>("TCardSwiftPlay/Page"+i.ToString("00"));yield return request;Pages[i]=request.asset as Texture2D;}}
    public static void Begin(CardController target,bool isEnemy=false)
    {
        if(!Qualifies(target)||!target.isActiveAndEnabled||IsPending(target))return;
        var fx=target.GetComponent<SwiftPlayPresentation>();if(fx==null)fx=target.gameObject.AddComponent<SwiftPlayPresentation>();
        var turn=Object.FindFirstObjectByType<TurnManager>();
        fx.enemy=isEnemy||(turn!=null&&turn.enemyBattleArea!=null&&target.transform.IsChildOf(turn.enemyBattleArea));
        fx.card=target;fx.pending=true;ActiveCount++;fx.lease=PresentationSequenceLock.Acquire(fx);
        target.SetAttackable(target.IsAttackable());fx.StartCoroutine(fx.Run());
    }
    IEnumerator Run()
    {
        try{
            yield return null;
            while(card!=null&&InField()){
                var drag=card.GetComponent<CardDrag>();
                bool arriving=card.TryGetComponent<JokerArrivalPresentation>(out var arrival)&&arrival.IsMoving;
                if((drag==null||!drag.IsDropSnapPlaying)&&!arriving&&!RoyalRaiseVisual.IsLandingAt(card.transform.parent)&&!CardPlayPresentation.IsPlaying&&!DOTween.IsTweening(card.transform))break;
                yield return null;
            }
            if(card==null||!InField()||card.artworkImage==null)yield break;
            lease.PauseGame();yield return LoadPages();if(Pages[0]==null)yield break;
            if(enemy)yield return new WaitForSecondsRealtime(EnemyAnticipationDuration);
            if(card==null||!InField()||card.artworkImage==null)yield break;
            var art=card.artworkImage;var owner=art.GetComponentInParent<Canvas>();if(owner==null)yield break;
            visual=new GameObject("AE | Swift mint apparition",typeof(RectTransform),typeof(Canvas),typeof(RawImage));visual.layer=gameObject.layer;visual.transform.SetParent(art.transform,false);
            var canvas=visual.GetComponent<Canvas>();canvas.overrideSorting=true;canvas.sortingLayerID=owner.sortingLayerID;canvas.sortingOrder=owner.rootCanvas.sortingOrder+245;
            image=visual.GetComponent<RawImage>();image.maskable=false;image.raycastTarget=false;image.color=Color.white;
            auraRoot=new GameObject("Swift synchronized card glow",typeof(RectTransform),typeof(Canvas),typeof(CardCueGlowGraphic));auraRoot.layer=gameObject.layer;auraRoot.transform.SetParent(art.transform,false);aura=auraRoot.GetComponent<CardCueGlowGraphic>();var ac=auraRoot.GetComponent<Canvas>();ac.overrideSorting=true;ac.sortingLayerID=owner.sortingLayerID;ac.sortingOrder=canvas.sortingOrder-1;
            float age=0;
            while(age<1f&&card!=null&&InField()){
                Rect face=AttackMotionPresentation.ArtworkRect(art);var rect=image.rectTransform;rect.anchorMin=rect.anchorMax=rect.pivot=Vector2.one*.5f;rect.localScale=Vector3.one;rect.localRotation=Quaternion.identity;
                rect.localPosition=(Vector3)face.center+Vector3.up*(178f/280f*face.width);rect.sizeDelta=new Vector2(900,1124)*(face.width/280f);
                var ar=aura.rectTransform;ar.anchorMin=ar.anchorMax=ar.pivot=Vector2.one*.5f;ar.localPosition=face.center;ar.sizeDelta=face.size+Vector2.one*(face.width/118f*84f);
                float glow=Mathf.SmoothStep(0,1,Mathf.Clamp01(age/.16f))*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.30f,.85f,age)));aura.Configure(face.size,new Color(.37f,1f,.70f),glow*.95f,13);
                int frame=Mathf.Min(Frames-1,Mathf.FloorToInt(age*60));int cell=frame%8;image.texture=Pages[frame/8];image.uvRect=new Rect(((cell%4)*454+2f)/1816f,((1-cell/4)*566+2f)/1132f,450f/1816f,562f/1132f);
                yield return null;age+=Time.unscaledDeltaTime;
            }
        }finally{Release();}
    }
    bool InField()=>transform.parent!=null&&transform.parent.GetComponent<BattleAreaLayout>()!=null;
    void Release(){if(auraRoot!=null){auraRoot.SetActive(false);Destroy(auraRoot);auraRoot=null;}if(visual!=null){visual.SetActive(false);Destroy(visual);visual=null;}lease?.Dispose();lease=null;if(pending){pending=false;ActiveCount=Mathf.Max(0,ActiveCount-1);}if(card!=null)card.SetAttackable(card.IsAttackable());}
    void OnDisable(){StopAllCoroutines();Release();}
}
public sealed class SwiftPlayPreloader:MonoBehaviour
{
    IEnumerator Start(){yield return SwiftPlayPresentation.LoadPages();Destroy(gameObject);}
}
