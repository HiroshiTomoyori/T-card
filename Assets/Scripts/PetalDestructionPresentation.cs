using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// Transparent native AE animation. Logical destruction is immediate; the input/time lease
// keeps the next action from starting until the final petals have faded.
public sealed class PetalDestructionPresentation : MonoBehaviour
{
    internal static readonly Texture2D[] Pages=new Texture2D[30];
    public static int ActiveCount{get;private set;}
    public static int LayoutHoldCount{get;private set;}
    static readonly System.Collections.Generic.HashSet<PetalDestructionPresentation> playing=new System.Collections.Generic.HashSet<PetalDestructionPresentation>();
    public const float CutStart=.30f;
    public static float RemainingTime{get{float t=0;foreach(var fx in playing)if(fx!=null)t=Mathf.Max(t,Mathf.Max(0,2f-fx.age)/Mathf.Max(.1f,fx.settings.speed));return t;}}
    bool holdingLayout;
    RawImage image;PetalDestructionSettings settings;float age,lastSampleAt;
    PresentationSequenceLock.Lease lease;
    static string Path(int page)=>"TCardPetalDestruction/Page"+page.ToString("00");
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset(){System.Array.Clear(Pages,0,Pages.Length);ActiveCount=0;LayoutHoldCount=0;playing.Clear();}
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Preload(){var go=new GameObject("Petal destruction async preload");DontDestroyOnLoad(go);go.AddComponent<PetalDestructionPreloader>();}
    internal static IEnumerator LoadPages(){for(int i=0;i<Pages.Length;i++){if(Pages[i]!=null)continue;var request=Resources.LoadAsync<Texture2D>(Path(i));yield return request;Pages[i]=request.asset as Texture2D;}}
    public static bool Play(CardController card)
    {
        var s=PetalDestructionSettings.Load();if(!s.enabledEffect||card==null||card.artworkImage==null)return false;
        var art=card.artworkImage;var source=art.GetComponentInParent<Canvas>();if(source==null)return false;source=source.rootCanvas;
        if(Pages[0]==null)Pages[0]=Resources.Load<Texture2D>(Path(0));if(Pages[0]==null)return false;
        var go=new GameObject("AE | Ivory petal card destruction",typeof(RectTransform),typeof(Canvas));go.layer=source.gameObject.layer;go.transform.SetParent(source.transform,false);
        var root=(RectTransform)go.transform;root.anchorMin=Vector2.zero;root.anchorMax=Vector2.one;root.offsetMin=root.offsetMax=Vector2.zero;
        var canvas=go.GetComponent<Canvas>();canvas.overrideSorting=true;canvas.sortingLayerID=source.sortingLayerID;canvas.sortingOrder=source.sortingOrder+s.sortingOffset;
        var fx=go.AddComponent<PetalDestructionPresentation>();fx.settings=s;
        var visual=new GameObject("Native ivory petals | RGBA 60fps",typeof(RectTransform),typeof(RawImage));visual.layer=go.layer;visual.transform.SetParent(root,false);
        fx.image=visual.GetComponent<RawImage>();fx.image.raycastTarget=false;fx.image.maskable=false;
        var rect=fx.image.rectTransform;rect.anchorMin=rect.anchorMax=rect.pivot=Vector2.one*.5f;
        Rect face=AttackMotionPresentation.ArtworkRect(art);Vector3 right=root.InverseTransformVector(art.transform.TransformVector(Vector3.right));Vector3 up=root.InverseTransformVector(art.transform.TransformVector(Vector3.up));
        Vector2 scale=new Vector2(face.width*right.magnitude/Mathf.Max(1,s.sourceCardSize.x),face.height*up.magnitude/Mathf.Max(1,s.sourceCardSize.y))*s.size;
        rect.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(right.y,right.x)*Mathf.Rad2Deg);
        rect.sizeDelta=Vector2.Scale(new Vector2(1920,2400),scale);
        rect.localPosition=root.InverseTransformPoint(art.transform.TransformPoint(face.center))+rect.localRotation*(Vector3)Vector2.Scale(s.sourceQuadOffset,scale)+(Vector3)s.offset;
        if (LayoutHoldCount == 0)
            foreach (var field in Object.FindObjectsByType<BattleAreaLayout>(FindObjectsSortMode.None)) field.FreezeForDestruction();
        fx.lease=PresentationSequenceLock.Acquire(fx);fx.lease.PauseGame();ActiveCount++;playing.Add(fx);fx.age=CutStart;fx.holdingLayout=true;LayoutHoldCount++;fx.lastSampleAt=Time.realtimeSinceStartup;fx.Sample(Mathf.RoundToInt(CutStart*60));return true;
    }
    void Sample(int frame)
    {
        int page=frame/4;if(Pages[page]==null)Pages[page]=Resources.Load<Texture2D>(Path(page));
        image.texture=Pages[page];int cell=frame%4;
        image.uvRect=new Rect(((cell%2)*580f+2)/1160f,((1-cell/2)*724f+2)/1448f,576f/1160f,720f/1448f);
        image.color=settings.tint;
    }
    void ReleaseLayout(){if(!holdingLayout)return;holdingLayout=false;LayoutHoldCount=Mathf.Max(0,LayoutHoldCount-1);}
    void Update(){float now=Time.realtimeSinceStartup;age+=Mathf.Max(0,now-lastSampleAt)*Mathf.Max(.1f,settings.speed);lastSampleAt=now;if((2f-age)/Mathf.Max(.1f,settings.speed)<=.8f)ReleaseLayout();if(age>=2f){Destroy(gameObject);return;}Sample(Mathf.Min(119,Mathf.FloorToInt(age*60)));}
    void OnDisable(){playing.Remove(this);ReleaseLayout();if(lease!=null){lease.Dispose();lease=null;ActiveCount=Mathf.Max(0,ActiveCount-1);}}
}
public sealed class PetalDestructionPreloader:MonoBehaviour
{
    IEnumerator Start(){yield return PetalDestructionPresentation.LoadPages();Destroy(gameObject);}
}
