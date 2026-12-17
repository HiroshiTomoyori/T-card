using UnityEngine;
using UnityEngine.UI;

// A single baked mesh clip. Artwork can change without rebuilding the animation.
[RequireComponent(typeof(CanvasRenderer))]
public sealed class OpeningDeckBakedGraphic : MaskableGraphic
{
 Material owned;Sprite artwork;int cardCount,currentFrame;Mesh[] frames;
 public override Texture mainTexture=>artwork!=null?artwork.texture:Texture2D.whiteTexture;
 public void Initialize(Sprite back,int count)
 {
  OpeningDeckBakedAnimation.EnsureLoaded();artwork=back;cardCount=Mathf.Clamp(count,1,OpeningDeckBakedAnimation.Data.cards);
  owned=new Material(OpeningDeckBakedAnimation.Shader){name="Opening deck / AE baked clip"};material=owned;raycastTarget=false;
  Rect uv=back!=null?back.textureRect:new Rect(0,0,1,1);var tex=mainTexture;
  owned.SetVector("_ArtworkUV",back!=null?new Vector4(uv.xMin/tex.width,uv.yMin/tex.height,uv.xMax/tex.width,uv.yMax/tex.height):new Vector4(0,0,1,1));SetMaterialDirty();
 }
 public void SetGeometry(Vector2 landing,Vector2 size,float left,float top,OpeningShuffleSettings settings)
 {
  ClearMeshes();owned.SetVector("_CardSize",new Vector4(size.x,size.y,0,0));var clip=OpeningDeckBakedAnimation.Data;frames=new Mesh[clip.frames];
  var indices=new int[cardCount*6];var uv=new Vector2[cardCount*4];
  for(int i=0;i<cardCount;i++){int v=i*4,k=i*6;indices[k]=v;indices[k+1]=v+1;indices[k+2]=v+2;indices[k+3]=v+2;indices[k+4]=v+3;indices[k+5]=v;uv[v]=new Vector2(-.07f,-.07f);uv[v+1]=new Vector2(1.07f,-.07f);uv[v+2]=new Vector2(1.07f,1.07f);uv[v+3]=new Vector2(-.07f,1.07f);}
  for(int f=0;f<clip.frames;f++){
   var vertices=new Vector3[cardCount*4];var colors=new Color32[cardCount*4];
   for(int i=0;i<cardCount;i++){
    var p=clip.poses[f*clip.cards+i];var center=new Vector2(Mathf.Lerp(left-size.x*.75f-settings.offscreenPadding,landing.x+i*size.x*(.12f/146f),p.travel)+p.drift*size.x,landing.y+p.height*size.y*settings.stackThickness/.55f);
    for(int j=0;j<4;j++){vertices[i*4+j]=center+Vector2.Scale(new Vector2(p.corners[j*2],p.corners[j*2+1])*1.14f,size);colors[i*4+j]=new Color(1,1,1,p.alpha);}
   }
   var mesh=new Mesh{name="AE deck frame "+f};mesh.vertices=vertices;mesh.uv=uv;mesh.colors32=colors;mesh.triangles=indices;mesh.RecalculateBounds();mesh.UploadMeshData(false);frames[f]=mesh;
  }
  SetVerticesDirty();
 }
 public void Sample(float seconds)
 {
  if(frames==null)return;currentFrame=Mathf.Clamp(Mathf.RoundToInt(seconds*OpeningDeckBakedAnimation.Data.fps),0,frames.Length-1);canvasRenderer.SetMesh(frames[currentFrame]);
 }
 protected override void OnPopulateMesh(VertexHelper vh){vh.Clear();}
 protected override void UpdateGeometry(){if(frames!=null&&frames[currentFrame]!=null)canvasRenderer.SetMesh(frames[currentFrame]);}
 void ClearMeshes(){if(frames==null)return;foreach(var mesh in frames)if(mesh!=null)Destroy(mesh);frames=null;}
 protected override void OnDestroy(){ClearMeshes();if(owned!=null)Destroy(owned);base.OnDestroy();}
}
