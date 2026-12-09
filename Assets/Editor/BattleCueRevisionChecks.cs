using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object=UnityEngine.Object;

[InitializeOnLoad]
public static class BattleCueRevisionChecks
{
    public const string Root="C:/Users/misak/Documents/Codex/2026-10-23/new-chat/work/battle-cues-v2/";
    static bool running;
    static BattleCueRevisionChecks(){EditorApplication.update+=Tick;EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredEditMode)running=false;};}
    static void Tick()
    {
        if(running||EditorApplication.isCompiling||EditorApplication.isUpdating||!File.Exists(Root+"request"))return;
        if(!EditorApplication.isPlaying){EditorApplication.isPaused=false;EditorApplication.isPlaying=true;return;}
        EditorApplication.isPaused=false;File.Delete(Root+"request");File.WriteAllText(Root+"result.txt","RUNNING");running=true;new GameObject("Battle cue validation").AddComponent<BattleCueRevisionCheckHost>();
    }
    static void Check(bool value,string message){if(!value)throw new Exception(message);}
    static CardController Card(Transform parent,CardData data,string name,Vector2 position)
    {
        var go=new GameObject(name,typeof(RectTransform));go.transform.SetParent(parent,false);var r=(RectTransform)go.transform;r.sizeDelta=new Vector2(160,245);r.anchoredPosition=position;
        var c=go.AddComponent<CardController>();c.data=data;var art=new GameObject("Artwork",typeof(RectTransform),typeof(Image));art.transform.SetParent(go.transform,false);((RectTransform)art.transform).sizeDelta=r.sizeDelta;c.artworkImage=art.GetComponent<Image>();c.artworkImage.sprite=data.artwork;return c;
    }
    static IEnumerator Capture(string file)
    {
        Canvas.ForceUpdateCanvases();yield return new WaitForEndOfFrame();var shot=ScreenCapture.CaptureScreenshotAsTexture();if(shot!=null){File.WriteAllBytes(Root+file,shot.EncodeToPNG());Object.Destroy(shot);}
    }
    public static IEnumerator Run()
    {
        GameObject root=null;CardData guardData=null,attackData=null;
        try
        {
            yield return GuardInterceptPresentation.LoadPages();
            root=new GameObject("Cue QA canvas",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler));var canvas=root.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=900;
            var scaler=root.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(900,1950);scaler.matchWidthOrHeight=.5f;
            var bg=new GameObject("Backdrop",typeof(RectTransform),typeof(Image));bg.transform.SetParent(root.transform,false);var br=(RectTransform)bg.transform;br.anchorMin=Vector2.zero;br.anchorMax=Vector2.one;br.offsetMin=br.offsetMax=Vector2.zero;bg.GetComponent<Image>().color=new Color(.14f,.10f,.17f);
            guardData=ScriptableObject.CreateInstance<CardData>();guardData.cardName="4";guardData.effectTypes=new[]{EffectType.BlockOnly};guardData.artwork=Resources.Load<Sprite>("TCardCustomize/CrimsonBack");
            attackData=Object.Instantiate(guardData);attackData.effectTypes=new EffectType[0];attackData.cardName="7";
            var guard=Card(root.transform,guardData,"Guard",new Vector2(0,240));var attacker=Card(root.transform,attackData,"Attacker",new Vector2(0,-260));
            var host=root.AddComponent<BattleCueRevisionCheckRunner>();var turn=root.AddComponent<TurnManager>();turn.enabled=false;
            var motion=root.AddComponent<AttackMotionPresentation>();
            bool completed=false;
            host.StartCoroutine(RunGuard(guard,attacker,host,turn,motion,()=>completed=true));
            yield return new WaitForSecondsRealtime(.70f);
            Check(GuardInterceptPresentation.ActiveCount==1&&AttackMotionPresentation.IsPlaying,"Guard and battle do not overlap");
            Check(motion.FocusGraphic!=null&&motion.FocusGraphic.Opacity>.99f,"Battle lowlight restarted from zero");
            var cue=motion.DefendingCard.GetComponentInChildren<RawImage>();Check(cue!=null,"Shield did not follow defending battle proxy");
            Check(PresentationSequenceLock.IsLocked&&Time.timeScale==0,"Handoff released game progression");
            yield return Capture("guard-battle-handoff.png");
            yield return new WaitForSecondsRealtime(2.6f);
            Check(completed&&!AttackMotionPresentation.IsPlaying&&GuardInterceptPresentation.ActiveCount==0&&!PresentationSequenceLock.IsLocked&&Time.timeScale>0,"Handoff did not clean up");
            attacker.gameObject.SetActive(false);guard.GetComponent<RectTransform>().anchoredPosition=Vector2.zero;
            var raise=new GameObject("New raise destination",typeof(RectTransform),typeof(RaiseTargetGraphic));raise.layer=root.layer;var marker=raise.GetComponent<RaiseTargetGraphic>();marker.Show(guard,(RectTransform)root.transform,1);
            Check(!marker.raycastTarget&&marker.Target==guard,"Raise indicator intercepts input");
            Check(!ShaderUtil.ShaderHasError(marker.material.shader),"Raise shader error");
            File.WriteAllText(Root+"raise-geometry.txt","marker="+marker.rectTransform.rect+" pos="+marker.rectTransform.localPosition+" scale="+marker.rectTransform.lossyScale+" canvas="+marker.canvas+" alpha="+marker.canvasRenderer.GetAlpha()+" culled="+marker.canvasRenderer.cull+" face="+typeof(RaiseTargetGraphic).GetField("face",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(marker)+" active="+marker.gameObject.activeInHierarchy+" vertices="+marker.canvasRenderer.materialCount);
            yield return Capture("raise-destination.png");
            var checkImage=new Texture2D(2,2);checkImage.LoadImage(File.ReadAllBytes(Root+"raise-destination.png"));
            var artRect=guard.artworkImage.rectTransform;var artCorners=new Vector3[4];artRect.GetWorldCorners(artCorners);
            Vector2 lower=RectTransformUtility.WorldToScreenPoint(null,artCorners[0]),upper=RectTransformUtility.WorldToScreenPoint(null,artCorners[2]);int markerPixels=0;
            for(int y=Mathf.Max(0,(int)lower.y-50);y<Mathf.Min(checkImage.height,(int)upper.y+70);y++)for(int x=Mathf.Max(0,(int)lower.x-50);x<Mathf.Min(checkImage.width,(int)upper.x+50);x++)
                if(x<lower.x-2||x>upper.x+2||y<lower.y-2||y>upper.y+2){var p=checkImage.GetPixel(x,y);if(p.r>.45f&&p.b>.2f)markerPixels++;}
            Object.Destroy(checkImage);Check(markerPixels>15,"Raise destination was not visible in rendered pixels: "+markerPixels);
            raise.SetActive(false);
            turn.playerBattleArea=(RectTransform)root.transform;
            var selection=root.AddComponent<AttackSelectionPresentation>();selection.Initialize(turn);
            var flags=BindingFlags.NonPublic|BindingFlags.Instance;
            typeof(AttackSelectionPresentation).GetMethod("EnsureRoot",flags).Invoke(selection,null);
            typeof(AttackSelectionPresentation).GetField("opacity",flags).SetValue(selection,1f);
            var show=typeof(AttackSelectionPresentation).GetMethod("ShowWallOrnament",flags);var settings=AttackSelectionSettings.Load();
            var center=RectTransformUtility.WorldToScreenPoint(null,guard.transform.position);float unit=Screen.width/900f;
            var bounds=new Rect(center-new Vector2(160,245)*unit*.5f,new Vector2(160,245)*unit);
            show.Invoke(selection,new object[]{0,bounds,settings,.5f});
            var ornaments=(List<RawImage>)typeof(AttackSelectionPresentation).GetField("wallOrnaments",flags).GetValue(selection);
            Check(settings.monarchWallOrnamentScale>1.4f,"Monarch ornament not enlarged");var first=ornaments[0].rectTransform.position;var firstLower=ornaments[1].rectTransform.position;
            selection.enabled=false;ornaments[0].transform.parent.parent.gameObject.SetActive(true);
            selection.Graphic.enabled=false;
            var ornamentRoot=ornaments[0].transform.parent;
            foreach(Transform child in ornamentRoot.parent)if(child!=ornamentRoot)child.gameObject.SetActive(false);
            yield return new WaitForSecondsRealtime(.85f);typeof(AttackSelectionPresentation).GetField("opacity",flags).SetValue(selection,1f);show.Invoke(selection,new object[]{0,bounds,settings,.6f});
            Check(Vector3.Distance(first,ornaments[0].rectTransform.position)>.05f,"Monarch ornament did not drift");
            var upperDelta=ornaments[0].rectTransform.position-first;var lowerDelta=ornaments[1].rectTransform.position-firstLower;
            Check(Mathf.Abs(upperDelta.x)<.01f&&Mathf.Abs(lowerDelta.x)<.01f&&upperDelta.y*lowerDelta.y<0&&Mathf.Abs(upperDelta.y+lowerDelta.y)<.05f,"Monarch halves do not approach/recede symmetrically");
            Check(ornaments[0].uvRect==new Rect(0,.5f,1,.5f)&&ornaments[1].uvRect==new Rect(0,0,1,.5f),"Monarch image halves changed");
            yield return Capture("monarch-ornament.png");
            ornaments[0].transform.parent.parent.gameObject.SetActive(false);
            var field=new GameObject("Enemy Swift QA field",typeof(RectTransform),typeof(BattleAreaLayout));field.transform.SetParent(root.transform,false);field.GetComponent<BattleAreaLayout>().enabled=false;field.GetComponent<CCP.CardGroup>().enabled=false;
            guard.transform.SetParent(field.transform,false);guard.GetComponent<RectTransform>().anchoredPosition=Vector2.zero;guardData.effectTypes=new[]{EffectType.NoSummonSickness};guard.SetAttackable(true);
            yield return SwiftPlayPresentation.LoadPages();SwiftPlayPresentation.Begin(guard,true);
            yield return new WaitForSecondsRealtime(.13f);
            Check(SwiftPlayPresentation.IsPending(guard)&&guard.GetComponentInChildren<RawImage>()==null&&!CardActionIcon.CanAttack(guard),"Enemy Swift skipped anticipation or allowed attack during beat");
            yield return new WaitForSecondsRealtime(.30f);
            Check(guard.GetComponentInChildren<RawImage>()!=null,"Enemy Swift cue did not appear after anticipation");
            yield return Capture("enemy-swift-after-beat.png");
            yield return new WaitForSecondsRealtime(1f);Check(!SwiftPlayPresentation.IsPending(guard)&&CardActionIcon.CanAttack(guard),"Enemy Swift did not finish after delayed cue");
            SwiftPlayPresentation.Begin(guard,true);yield return new WaitForSecondsRealtime(.08f);guard.gameObject.SetActive(false);yield return null;
            Check(SwiftPlayPresentation.ActiveCount==0&&!PresentationSequenceLock.IsLocked&&Time.timeScale>0,"Cancelled anticipation leaked lock");
            File.WriteAllText(Root+"result.txt","PASS: opposing upper/lower Monarch motion with stable midpoint and original image halves; enemy Swift has a silent anticipation beat before cue; no action availability during delay; delayed cue completion and cancellation cleanup; guard/battle handoff; raise destination rendered pixels.");
        }
        finally{if(root!=null)Object.Destroy(root);if(guardData!=null)Object.Destroy(guardData);if(attackData!=null)Object.Destroy(attackData);}
    }
    static IEnumerator RunGuard(CardController guard,CardController attacker,MonoBehaviour host,TurnManager turn,AttackMotionPresentation motion,Action completed)
    {
        yield return GuardInterceptPresentation.Play(guard,host,()=>motion.Play(turn,attacker,new[]{guard},new CardController[0],null,false,false,null,focusAlreadyVisible:true));completed();
    }
}
public sealed class BattleCueRevisionCheckRunner:MonoBehaviour{}
public sealed class BattleCueRevisionCheckHost:MonoBehaviour
{
    IEnumerator Start(){var job=BattleCueRevisionChecks.Run();while(true){bool next;try{next=job.MoveNext();}catch(Exception e){File.WriteAllText(BattleCueRevisionChecks.Root+"result.txt","FAIL: "+e);break;}if(!next)break;yield return job.Current;}(job as IDisposable)?.Dispose();Destroy(gameObject);}
}
