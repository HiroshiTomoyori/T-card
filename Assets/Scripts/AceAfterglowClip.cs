using System.Collections;
using UnityEngine;
using UnityEngine.UI;
// Native AE replica composite: opaque botanical detail, separate emitted light, repaired stems.
public sealed class AceAfterglowClip:MonoBehaviour
{
 static readonly Texture2D[] pages=new Texture2D[23];
 RawImage image;
 public static bool Available=>Resources.Load<Texture2D>("TCardAceCrimsonReplica/Page00")!=null;
 public static Color CardTint(Color original,float progress){float dark=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.08f,.60f,progress));return new Color(original.r*dark,original.g*dark,original.b*dark,original.a*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.58f,64f/90f,progress))));}
 public static IEnumerator Warmup(){for(int i=0;i<pages.Length;i++){if(pages[i]!=null)continue;var request=Resources.LoadAsync<Texture2D>("TCardAceCrimsonReplica/Page"+i.ToString("00"));yield return request;pages[i]=request.asset as Texture2D;}}
 public static void Preload(){for(int i=0;i<pages.Length;i++)if(pages[i]==null)pages[i]=Resources.Load<Texture2D>("TCardAceCrimsonReplica/Page"+i.ToString("00"));}
 public static AceAfterglowClip Create(Transform parent,Vector2 cardSize,AceSelectionSettings settings){var go=new GameObject("AE | Crimson vines and roses",typeof(RectTransform),typeof(RawImage));go.layer=parent.gameObject.layer;go.transform.SetParent(parent,false);var fx=go.AddComponent<AceAfterglowClip>();fx.image=go.GetComponent<RawImage>();fx.image.raycastTarget=false;fx.image.maskable=false;var r=fx.image.rectTransform;r.anchorMin=r.anchorMax=r.pivot=Vector2.one*.5f;r.sizeDelta=Vector2.Scale(cardSize,new Vector2(360f/207,480f/324))*settings.afterglowSize;r.anchoredPosition=settings.afterglowOffset;fx.image.color=settings.afterglowTint;fx.Sample(0);return fx;}
 public void Sample(float progress){int frame=Mathf.Clamp(Mathf.FloorToInt(progress*90),0,89),page=frame/4,cell=frame%4;if(pages[page]==null)pages[page]=Resources.Load<Texture2D>("TCardAceCrimsonReplica/Page"+page.ToString("00"));image.texture=pages[page];image.uvRect=new Rect((cell%2*544f+2)/1088f,((1-cell/2)*724f+2)/1448f,540f/1088,720f/1448);}
}
