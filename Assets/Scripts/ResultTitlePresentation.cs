using System.Collections;
using UnityEngine;
public static class ResultTitlePresentation
{
 public static void Configure(GameStartLogoAnimator a,bool victory){a.headline=victory?"VICTORY":"DEFEAT";a.showTime=1.7f;a.fadeTime=.8f;a.holdReduction=0;a.exitDuration=.3f;a.widthRatio=1;a.isExtraTurn=victory;a.lettering=victory?new Color(1,.9f,.63f):new Color(.84f,.86f,.97f);}
 public static IEnumerator Play(HandDealer owner,bool victory)
 {
  var canvas=(owner.handArea!=null?owner.handArea.GetComponentInParent<Canvas>():owner.GetComponentInParent<Canvas>())?.rootCanvas;if(canvas==null)yield break;
  var go=new GameObject(victory?"VICTORY title":"DEFEAT title",typeof(RectTransform));go.transform.SetParent(canvas.transform,false);var a=go.AddComponent<GameStartLogoAnimator>();Configure(a,victory);
  try{a.Play();while(a!=null&&a.IsPlaying)yield return null;}finally{if(go!=null)Object.Destroy(go);}
 }
}
