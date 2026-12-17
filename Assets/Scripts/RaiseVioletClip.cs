using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Sprites;

// The original video corners drive both the matte and the replacement image.
public sealed class RaiseVioletClip:MonoBehaviour {
 [Serializable] public class Pose {public Vector2[] points;}
 [Serializable] public class Track {public Pose[] frames;}
 public const float FadeStart=.80f,FadeSpeed=8f,VideoDuration=.825f,LandingDuration=.075f,Duration=.90f;
 public static float SourceTime(float time)=>time<=FadeStart?time:FadeStart+(time-FadeStart)*FadeSpeed;
 static Track track;static readonly Texture2D[] pages=new Texture2D[15];
 Material emissionMaterial;
 RawImage light;RaiseFittedCardImage face;CanvasGroup group;Sprite front,back;
 readonly Vector2[] points=new Vector2[4];
 public static bool Available=>Resources.Load<TextAsset>("TCardRaiseViolet/fit")!=null;
 public static IEnumerator Preload(){for(int i=0;i<pages.Length;i++){if(pages[i]!=null)continue;var request=Resources.LoadAsync<Texture2D>("TCardRaiseViolet/Page"+i.ToString("00"));yield return request;pages[i]=request.asset as Texture2D;}}
 static RectTransform Rect(Transform parent,string name,Vector2 size){var go=new GameObject(name,typeof(RectTransform));go.layer=parent.gameObject.layer;go.transform.SetParent(parent,false);var r=(RectTransform)go.transform;r.anchorMin=r.anchorMax=r.pivot=Vector2.one*.5f;r.sizeDelta=size;return r;}
 public static RaiseVioletClip Create(Transform parent,Sprite artwork,float cardWidth){
  var rt=Rect(parent,"AE | Violet Raise King",new Vector2(1920,1080)*(cardWidth/360));
  var fx=rt.gameObject.AddComponent<RaiseVioletClip>();fx.group=rt.gameObject.AddComponent<CanvasGroup>();fx.group.blocksRaycasts=false;
  fx.front=artwork;fx.back=MatchCosmetics.BackSprite(MatchCosmetics.Back)??artwork;
  var lightRect=Rect(rt,"Full-frame original AE light",rt.sizeDelta);fx.light=lightRect.gameObject.AddComponent<RawImage>();fx.light.raycastTarget=false;fx.light.maskable=false;
  var shader=Resources.Load<Shader>("TCardRaiseViolet/Emission");if(shader!=null){fx.emissionMaterial=new Material(shader){hideFlags=HideFlags.HideAndDontSave};fx.light.material=fx.emissionMaterial;}
  var holder=Rect(rt,"Continuous card flip",rt.sizeDelta);
  fx.face=Rect(holder,"Selected front and back",rt.sizeDelta).gameObject.AddComponent<RaiseFittedCardImage>();fx.face.raycastTarget=false;fx.face.maskable=false;
  if(track==null)track=JsonUtility.FromJson<Track>(Resources.Load<TextAsset>("TCardRaiseViolet/fit").text);
  fx.Sample(0);return fx;
 }
 void OnDestroy(){if(emissionMaterial!=null)Destroy(emissionMaterial);}
 public void Sample(float time,float opacity=1){
  float clock=Mathf.Clamp(SourceTime(time)*60,0,59);int frame=Mathf.FloorToInt(clock),page=frame/4,cell=frame%4;
  if(pages[page]==null)pages[page]=Resources.Load<Texture2D>("TCardRaiseViolet/Page"+page.ToString("00"));
  light.texture=pages[page];light.uvRect=new Rect((cell%2*964f+2)/1928,((1-cell/2)*544f+2)/1088,960f/1928,540f/1088);
  light.color=new Color(1,1,1,1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(FadeStart,VideoDuration,time)));
  var a=track.frames[frame].points;var b=track.frames[Mathf.Min(59,frame+1)].points;
  for(int i=0;i<4;i++)points[i]=Vector2.Lerp(a[i],b[i],clock-frame);
  face.Corners=points;face.sprite=clock<16?back:front;face.color=new Color(1,1,1,Mathf.SmoothStep(0,1,Mathf.Clamp01(time/.11f)));face.SetVerticesDirty();group.alpha=opacity;
 }
}
// Subdivision carries a projective mapping, avoiding a diagonal crease in the card artwork.
public sealed class RaiseFittedCardImage:Image {
 public Vector2[] Corners;
 protected override void OnPopulateMesh(VertexHelper v){
  v.Clear();if(sprite==null||Corners==null||Corners.Length!=4)return;
  var p=Corners;float dx1=p[1].x-p[2].x,dx2=p[3].x-p[2].x,dx3=p[0].x-p[1].x+p[2].x-p[3].x;
  float dy1=p[1].y-p[2].y,dy2=p[3].y-p[2].y,dy3=p[0].y-p[1].y+p[2].y-p[3].y;
  float determinant=dx1*dy2-dx2*dy1,g=0,h=0;if(Mathf.Abs(determinant)>.0000001f){g=(dx3*dy2-dx2*dy3)/determinant;h=(dx1*dy3-dx3*dy1)/determinant;}
  float a=p[1].x-p[0].x+g*p[1].x,b=p[3].x-p[0].x+h*p[3].x,c=p[0].x;
  float d=p[1].y-p[0].y+g*p[1].y,e=p[3].y-p[0].y+h*p[3].y,f=p[0].y;
  Vector4 uv=DataUtility.GetOuterUV(sprite);const int nx=12,ny=18;Vector2 size=rectTransform.rect.size;
  for(int y=0;y<=ny;y++)for(int x=0;x<=nx;x++){float u=x/(float)nx,w=y/(float)ny,den=g*u+h*w+1;if(Mathf.Abs(den)<.00001f)den=.00001f;var pos=new Vector2((a*u+b*w+c)/den,(d*u+e*w+f)/den);v.AddVert(Vector2.Scale(pos,size),color,new Vector2(Mathf.Lerp(uv.x,uv.z,u),Mathf.Lerp(uv.w,uv.y,w)));}
  for(int y=0;y<ny;y++)for(int x=0;x<nx;x++){int i=y*(nx+1)+x;v.AddTriangle(i,i+1,i+nx+2);v.AddTriangle(i,i+nx+2,i+nx+1);}
 }
}
