using System.Collections;
using UnityEngine;

// The reveal ends in the center. Keep the real Joker hidden until the board clear completes.
[DisallowMultipleComponent]
public sealed class JokerArrivalPresentation : MonoBehaviour
{
    CardController card;CanvasGroup group;Transform field;float originalAlpha;
    PresentationSequenceLock.Lease lease;
    public bool WaitingForDestruction {get;private set;}
    public bool IsMoving {get;private set;}
    public const float LandingDuration=.44f;
    public static void Begin(CardController card)
    {
        if(card==null||card.GetComponent<JokerArrivalPresentation>()!=null)return;
        var cue=card.gameObject.AddComponent<JokerArrivalPresentation>();cue.card=card;cue.field=card.transform.parent;
        cue.group=card.GetComponent<CanvasGroup>();if(cue.group==null)cue.group=card.gameObject.AddComponent<CanvasGroup>();
        cue.originalAlpha=cue.group.alpha;cue.group.alpha=0f;cue.WaitingForDestruction=true;
        cue.lease=PresentationSequenceLock.Acquire(cue);cue.lease.PauseGame();cue.StartCoroutine(cue.Arrive());
    }
    IEnumerator Arrive()
    {
        while(PetalDestructionPresentation.RemainingTime>.8f)yield return null;
        WaitingForDestruction=false;
        if(card==null||card.transform.parent!=field) {Destroy(this);yield break;}
        IsMoving=true;
        var layout=field.GetComponent<BattleAreaLayout>();layout?.PlaceImmediately(card,true);
        var rect=(RectTransform)card.transform;Vector3 destination=rect.localPosition,scale=rect.localScale;
        var owner=field.GetComponentInParent<Canvas>()?.rootCanvas;
        Vector3 origin=destination+Vector3.up*70;
        if(owner!=null){var settings=CardPlaySettings.Load();var turn=Object.FindFirstObjectByType<TurnManager>();bool enemy=turn!=null&&field==turn.enemyBattleArea;float fit=Mathf.Max(.01f,Mathf.Min(((RectTransform)owner.transform).rect.width/720f,((RectTransform)owner.transform).rect.height/760f));Vector2 point=(settings.centerOffset+(enemy?Vector2.up*settings.enemyCenterYOffset:Vector2.zero))*fit;origin=field.InverseTransformPoint(owner.transform.TransformPoint(point));}
        for(float elapsed=0;elapsed<LandingDuration;elapsed+=Time.unscaledDeltaTime){
            float t=Mathf.Clamp01(elapsed/LandingDuration),ease=1-Mathf.Pow(1-t,3);
            rect.localPosition=Vector3.LerpUnclamped(origin,destination,ease);rect.localScale=Vector3.Lerp(scale*1.55f,scale,ease);
            group.alpha=originalAlpha*Mathf.SmoothStep(0,1,Mathf.Clamp01(elapsed/.09f));yield return null;
        }
        rect.localPosition=destination;rect.localScale=scale;group.alpha=originalAlpha;IsMoving=false;layout?.MarkDirty();SwiftPlayPresentation.Begin(card);Destroy(this);
    }
    void OnDisable(){if(group!=null)group.alpha=originalAlpha;WaitingForDestruction=false;IsMoving=false;lease?.Dispose();lease=null;}
}
