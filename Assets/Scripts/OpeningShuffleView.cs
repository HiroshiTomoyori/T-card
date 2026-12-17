using UnityEngine;
using UnityEngine.UI;

// Two decks share one AE-authored animation. No per-card UI objects are created.
public sealed class OpeningShuffleView : MonoBehaviour
{
 RectTransform root,source,top;OpeningDeckBakedGraphic graphic;OpeningShuffleSettings liveSettings;bool settled;
 Matrix4x4 sampledSource,sampledRoot;Rect sampledRect;Vector2 landing;
 public RectTransform Source=>source;
 public RectTransform TopCardRect=>top!=null?top:source;
 public RectTransform AspectReference;
 public Vector2 RenderedCardSize {get;private set;}
 public Vector3 TopPosition=>top!=null?top.TransformPoint(top.rect.center):source.TransformPoint(source.rect.center);
 public Canvas OverlayCanvas {get;private set;}
 public int VisibleCardCount {get;private set;}
 public bool UsesBakedAnimation=>graphic!=null;
 public static OpeningShuffleView ForDeck(RectTransform deck){if(deck==null)return null;foreach(var v in FindObjectsByType<OpeningShuffleView>(FindObjectsSortMode.None))if(v.source!=null&&(v.source==deck||v.source.IsChildOf(deck)))return v;return null;}
 public static Vector3 DealPosition(RectTransform deck){var view=ForDeck(deck);return view!=null&&view.settled?view.TopPosition:deck.TransformPoint(deck.rect.center);}
 public void Initialize(RectTransform anchor,Sprite back,OpeningShuffleSettings settings)
 {
  source=anchor;liveSettings=settings;OpeningDeckBakedAnimation.EnsureLoaded();
  var canvas=anchor.GetComponentInParent<Canvas>().rootCanvas;
  var go=new GameObject("Opening AE baked deck",typeof(RectTransform),typeof(Canvas));go.layer=anchor.gameObject.layer;go.transform.SetParent(canvas.transform,false);root=(RectTransform)go.transform;
  root.anchorMin=Vector2.zero;root.anchorMax=Vector2.one;root.offsetMin=root.offsetMax=Vector2.zero;
  OverlayCanvas=go.GetComponent<Canvas>();OverlayCanvas.overrideSorting=true;OverlayCanvas.sortingLayerID=canvas.sortingLayerID;OverlayCanvas.sortingOrder=canvas.sortingOrder+settings.sortingOffset;
  var batch=new GameObject("Baked opening mesh",typeof(RectTransform),typeof(CanvasRenderer));batch.layer=go.layer;batch.transform.SetParent(root,false);var batchRect=(RectTransform)batch.transform;batchRect.anchorMin=Vector2.zero;batchRect.anchorMax=Vector2.one;batchRect.offsetMin=batchRect.offsetMax=Vector2.zero;
  graphic=batch.AddComponent<OpeningDeckBakedGraphic>();graphic.Initialize(back,settings.visualCardCount);
  var proxy=new GameObject("Baked deck top / interaction anchor",typeof(RectTransform));proxy.layer=go.layer;proxy.transform.SetParent(root,false);top=(RectTransform)proxy.transform;top.anchorMin=top.anchorMax=top.pivot=Vector2.one*.5f;
  UpdateGeometry(settings);Sample(settings,0);
 }
 public void KeepStack(OpeningShuffleSettings settings){liveSettings=settings;settled=true;PlaceBehindHands();UpdateGeometry(settings);Sample(settings,settings.ShuffleDuration);}
    void PlaceBehindHands()
    {
        if(root==null || source==null)return;
        var canvas=source.GetComponentInParent<Canvas>().rootCanvas;
        var dealer=canvas.GetComponentInChildren<HandDealer>(true);
        if(dealer==null || dealer.handArea==null)return;
        Transform common=source.parent;
        while(common!=null && (!dealer.handArea.IsChildOf(common) || (dealer.enemyHandArea!=null && !dealer.enemyHandArea.IsChildOf(common))))common=common.parent;
        if(common==null)return;
        root.SetParent(common,false);root.anchorMin=Vector2.zero;root.anchorMax=Vector2.one;root.offsetMin=root.offsetMax=Vector2.zero;
        int before=common.childCount-1;
        foreach(var hand in new[]{dealer.handArea,dealer.enemyHandArea})
        {
            if(hand==null)continue;Transform branch=hand;while(branch.parent!=common && branch.parent!=null)branch=branch.parent;
            before=Mathf.Min(before,branch.GetSiblingIndex());
        }
        root.SetSiblingIndex(before);
        OverlayCanvas.sortingOrder=canvas.sortingOrder;OverlayCanvas.sortingLayerID=canvas.sortingLayerID;OverlayCanvas.overrideSorting=false;
    }
 void LateUpdate(){if(settled&&source!=null&&root!=null&&(sampledSource!=source.localToWorldMatrix||sampledRoot!=root.worldToLocalMatrix||sampledRect!=source.rect))UpdateGeometry(liveSettings);}
 void UpdateGeometry(OpeningShuffleSettings settings)
 {
  if(source==null||root==null)return;sampledSource=source.localToWorldMatrix;sampledRoot=root.worldToLocalMatrix;sampledRect=source.rect;
  landing=root.InverseTransformPoint(source.TransformPoint(source.rect.center));
  Vector3 a=root.InverseTransformPoint(source.TransformPoint(new Vector3(source.rect.xMin,source.rect.yMin))),b=root.InverseTransformPoint(source.TransformPoint(new Vector3(source.rect.xMax,source.rect.yMax)));
  var size=new Vector2(Mathf.Abs(b.x-a.x),Mathf.Abs(b.y-a.y));
  if(AspectReference!=null){var w=root.InverseTransformVector(AspectReference.TransformVector(Vector3.right*AspectReference.rect.width));var h=root.InverseTransformVector(AspectReference.TransformVector(Vector3.up*AspectReference.rect.height));size.x=size.y*w.magnitude/Mathf.Max(.001f,h.magnitude);}
  RenderedCardSize=size;graphic.SetGeometry(landing,size,root.rect.xMin,root.rect.yMax,settings);
  int index=Mathf.Clamp(settings.visualCardCount,1,OpeningDeckBakedAnimation.Data.cards)-1;var pose=OpeningDeckBakedAnimation.At(index,OpeningDeckBakedAnimation.Data.duration);
  top.sizeDelta=size;top.anchoredPosition=landing+new Vector2(index*size.x*(.12f/146),pose.height*size.y*settings.stackThickness/.55f);
 }
 public void Sample(OpeningShuffleSettings settings,float time)
 {
  if(graphic==null)return;
  float seconds=settled?OpeningDeckBakedAnimation.Data.duration:time*Mathf.Max(.05f,settings.bakedPlaybackSpeed);graphic.Sample(seconds);
  int frame=Mathf.Clamp(Mathf.FloorToInt(seconds*OpeningDeckBakedAnimation.Data.fps),0,OpeningDeckBakedAnimation.Data.frames-1);VisibleCardCount=0;
  for(int i=0;i<Mathf.Min(settings.visualCardCount,OpeningDeckBakedAnimation.Data.cards);i++)if(OpeningDeckBakedAnimation.Data.poses[frame*OpeningDeckBakedAnimation.Data.cards+i].alpha>.001f)VisibleCardCount++;
 }
 public void Hide(){if(root!=null)root.gameObject.SetActive(false);}
 void OnDestroy(){if(root!=null){if(Application.isPlaying)Destroy(root.gameObject);else DestroyImmediate(root.gameObject);}}
}
