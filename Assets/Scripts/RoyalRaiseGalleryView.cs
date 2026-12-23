using UnityEngine;
using UnityEngine.UI;

public sealed class RoyalRaiseGalleryView:MonoBehaviour
{
 Image card,basis;RectTransform holder;RoyalRaiseVisual effects;Sprite front,back,baseSprite;
 public void Initialize(Sprite cardBack){
  back=cardBack;front=Sprite(Resources.Load<Texture2D>("TCardRoyalRaise/King"));baseSprite=Sprite(Resources.Load<Texture2D>("TCardRoyalRaise/Base"));
  basis=Image("Base card");basis.sprite=baseSprite;basis.rectTransform.sizeDelta=new Vector2(98,150);basis.rectTransform.anchoredPosition=new Vector2(170,-309);
  card=Image("Live King artwork");holder=card.rectTransform;effects=RoyalRaiseVisual.Create((RectTransform)transform,holder,new Vector2(230,345),Vector2.zero,new Vector2(170,-300),new Vector2(98,150));
  var timing=ReversePlaySettings.Load();effects.ConfigureRippleTimeline(timing.FaceRevealTime,timing.Duration);
  Sample(0);
 }
 Sprite Sprite(Texture2D texture)=>UnityEngine.Sprite.Create(texture,new Rect(0,0,texture.width,texture.height),Vector2.one*.5f,100);
 Image Image(string name){var go=new GameObject(name,typeof(RectTransform),typeof(CanvasRenderer),typeof(Image));go.transform.SetParent(transform,false);var image=go.GetComponent<Image>();image.raycastTarget=false;CardFaceFit.Ensure(image);return image;}
 public void Sample(float t){
  float u=Mathf.SmoothStep(0,1,Mathf.Clamp01(t/.72f)),e=1-Mathf.Pow(1-u,3),yaw=Mathf.PI*(1-Mathf.SmoothStep(0,1,u));
  float travel=Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.44f,1.72f,t));
  holder.anchoredPosition=Vector2.Lerp(ReversePlaySettings.Load().RevealOffset(t)*(230f/276),new Vector2(170,-300),travel);
  holder.sizeDelta=Vector2.Lerp(new Vector2(230,345)*(Mathf.Lerp(.58f,1,e)+.035f*Mathf.Sin(Mathf.PI*u)),new Vector2(98,150),travel);
  holder.localScale=new Vector3(t<.72f?Mathf.Max(.018f,Mathf.Abs(Mathf.Cos(yaw))):1,1,1);holder.localRotation=Quaternion.Euler(0,0,t<.72f?-18*(1-e):0);
  card.sprite=t<.72f&&Mathf.Cos(yaw)<0?back:front;effects.Sample(t);
 }
 void OnDestroy(){if(front!=null)Destroy(front);if(baseSprite!=null)Destroy(baseSprite);}
}
