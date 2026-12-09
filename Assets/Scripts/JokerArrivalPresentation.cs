using System.Collections;
using UnityEngine;

// The reveal ends in the center. Keep the real Joker hidden until the board clear completes.
[DisallowMultipleComponent]
public sealed class JokerArrivalPresentation : MonoBehaviour
{
    CardController card;CanvasGroup group;Transform field;float originalAlpha;
    PresentationSequenceLock.Lease lease;
    public bool WaitingForDestruction {get;private set;}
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
        field.GetComponent<BattleAreaLayout>()?.PlaceImmediately(card,true);
        for(float elapsed=0;elapsed<.18f;elapsed+=Time.unscaledDeltaTime){group.alpha=originalAlpha*Mathf.SmoothStep(0,1,elapsed/.18f);yield return null;}
        group.alpha=originalAlpha;SwiftPlayPresentation.Begin(card);Destroy(this);
    }
    void OnDisable(){if(group!=null)group.alpha=originalAlpha;WaitingForDestruction=false;lease?.Dispose();lease=null;}
}
