using System.Collections;
using UnityEngine;
public static class ExtraTurnPresentation
{
    public static float Duration{get{var s=TurnSignalSettings.Load();return s!=null&&s.playerFrames!=null?Mathf.Max(.6f,s.playerFrames.Length/Mathf.Max(1,s.frameRate)/Mathf.Max(.05f,s.speed)+.15f):1.35f;}}
    public static void Configure(GameStartLogoAnimator animator,bool opponent)
    {
        animator.isExtraTurn=true;animator.fadeTime=.8f;animator.showTime=(Duration-.25f)/.7f-.8f;animator.holdReduction=0;animator.exitDuration=.25f;
        animator.widthRatio=1.06f;animator.lettering=opponent?new Color(1,.79f,.84f):new Color(1,.89f,.59f);
    }
    public static IEnumerator Play(TurnManager turn,bool opponent,AudioClip sound)
    {
        var canvas=turn.playerBattleArea.GetComponentInParent<Canvas>().rootCanvas;
        var go=new GameObject("EXTRA TURN / climax",typeof(RectTransform));go.transform.SetParent(canvas.transform,false);
        var animator=go.AddComponent<GameStartLogoAnimator>();Configure(animator,opponent);animator.seSource=turn.seSource;animator.gameStartSE=sound;
        try{animator.Play();while(animator!=null&&animator.IsPlaying)yield return null;}
        finally{if(go!=null)Object.Destroy(go);}
    }
}
