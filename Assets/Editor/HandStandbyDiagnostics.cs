using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

[InitializeOnLoad]
public static class HandStandbyDiagnostics
{
    const string Key = "TCardHandStandbyProbe";
    const string Folder = "C:/Users/misak/Documents/Codex/2026-10-23/new-chat/work/hand-standby-integration";
    static bool started, launched;
    static HandStandbyDiagnostics() { EditorApplication.update += Tick; }
    [MenuItem("Tools/T-card/Validate Standby Hand Bounds %#F2", false, -20)]
    public static void Begin()
    {
        started = launched = false;
        Directory.CreateDirectory(Folder);
        File.WriteAllText(Folder + "/result.txt", "RUNNING");
        SessionState.SetBool(Key, true);
        EditorApplication.isPaused = false;
        EditorApplication.isPlaying = true;
    }
    static void Tick()
    {
        if (!SessionState.GetBool(Key, false) || !EditorApplication.isPlaying || EditorApplication.isCompiling || started) return;
        var title = UnityEngine.Object.FindFirstObjectByType<TitleManager>();
        if (!launched && title != null && title.difficultyScreen != null && title.difficultyScreen.activeInHierarchy)
        { launched = true; title.SelectDifficulty(); return; }
        var dealer = UnityEngine.Object.FindFirstObjectByType<HandDealer>();
        if (dealer == null || dealer.handArea == null || dealer.handArea.childCount == 0 || !dealer.IsOpeningDecisionReady) return;
        started = true;
        dealer.StartCoroutine(Run(dealer));
    }
    static void Check(bool condition, string message) { if (!condition) throw new Exception(message); }
    static Rect ScreenBounds(RectTransform rect)
    {
        var canvas = rect.GetComponentInParent<Canvas>().rootCanvas;
        var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        var points = new Vector3[4]; rect.GetWorldCorners(points);
        var min = Vector2.positiveInfinity; var max = Vector2.negativeInfinity;
        foreach (var p in points) { var v = RectTransformUtility.WorldToScreenPoint(camera,p); min=Vector2.Min(min,v); max=Vector2.Max(max,v); }
        return Rect.MinMaxRect(min.x,min.y,max.x,max.y);
    }
    static Rect HandBounds(Transform hand)
    {
        float min=float.PositiveInfinity,max=float.NegativeInfinity;
        foreach(Transform child in hand)
        {
            if(!child.gameObject.activeSelf || child.GetComponent<CardController>()==null)continue;
            var card=child.GetComponent<CardController>(); Rect r=ScreenBounds(card.artworkImage!=null ? card.artworkImage.rectTransform : (RectTransform)child); min=Mathf.Min(min,r.xMin);max=Mathf.Max(max,r.xMax);
        }
        return Rect.MinMaxRect(min,0,max,1);
    }
    static IEnumerator Run(HandDealer dealer)
    {
        Directory.CreateDirectory(Folder);
        string report=""; string failure=null;
        var turn=dealer.turnManager;dealer.turnManager=null;
        typeof(HandDealer).GetMethod("CompleteOpeningSelection", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(dealer,null);
        dealer.turnManager=turn;turn.enabled=false;
        var hand=dealer.handArea.GetComponent<HandController>();
        var data=AssetDatabase.FindAssets("t:CardData",new[]{"Assets/CardData"}).Select(g=>AssetDatabase.LoadAssetAtPath<CardData>(AssetDatabase.GUIDToAssetPath(g))).First(d=>d!=null);
        foreach(int count in new[]{1,5,6,7,8,9,10})
        {
            foreach(Transform child in dealer.handArea) UnityEngine.Object.Destroy(child.gameObject);
            yield return null;
            for(int i=0;i<count;i++) { var go=UnityEngine.Object.Instantiate(dealer.proHandCardPrefab,dealer.handArea);
                typeof(HandDealer).GetMethod("SetupCardSize",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Invoke(dealer,new object[]{go,dealer.handCardSize});
                go.GetComponent<CardController>().SetData(data);dealer.proHandGroup.AddBack(go.GetComponent<CCP.Card>()); }
            dealer.enemyHandCards.Clear();for(int i=0;i<count;i++)dealer.enemyHandCards.Add(data);
            dealer.RefreshEnemyHandVisual();
            yield return null;
            dealer.SortPlayerHand();hand.ChangeState(true);
            yield return new WaitForSecondsRealtime(.65f);
            Canvas.ForceUpdateCanvases();
            try
            {
                var own=HandBounds(dealer.handArea);var enemy=HandBounds(dealer.enemyHandArea);
                var rm=UnityEngine.Object.FindFirstObjectByType<ResourceManager>();
                var er=UnityEngine.Object.FindFirstObjectByType<EnemyResourceManager>();
                var ownResource=ScreenBounds((RectTransform)rm.EnsureLiquidView().transform);
                var enemyResource=ScreenBounds((RectTransform)er.EnsureLiquidView().transform);
                var button=ScreenBounds(turn.endTurnButton.targetGraphic.rectTransform);
                float middle=Screen.safeArea.center.x;
                report+=$"count={count}: own={own.xMin:F1}..{own.xMax:F1}, enemy={enemy.xMin:F1}..{enemy.xMax:F1}, resourceRight={ownResource.xMax:F1}, buttonLeft={button.xMin:F1}, enemyResourceLeft={enemyResource.xMin:F1}\n";
                Check(Mathf.Abs(own.center.x-middle)<2,"Player hand is off center");
                Check(Mathf.Abs(enemy.center.x-middle)<2,"Enemy hand is off center");
                foreach(Transform child in dealer.handArea)
                    if(child.GetComponent<CardController>()!=null)
                        Check(Mathf.Abs(child.localScale.x-hand.idleScale)<.001f,"Idle card size changes with hand count");
                Check(enemy.xMax<enemyResource.xMin-1,"Enemy hand overlaps Resource");
                Check(own.width>40 && enemy.width>20,"Unexpected collapsed card size");
                var ordered=dealer.handArea.GetComponentsInChildren<CardController>().Where(c=>c.transform.parent==dealer.handArea).OrderBy(c=>c.transform.position.x).ToArray();
                if(count>1)
                {
                    float pitch=ScreenBounds(ordered[1].artworkImage.rectTransform).center.x-ScreenBounds(ordered[0].artworkImage.rectTransform).center.x;
                    float cardWidth=ScreenBounds(ordered[0].artworkImage.rectTransform).width;
                    report+=$"visible corner fraction={pitch/cardWidth:F3}\n";
                    float visible = count>=hand.idleCompactStartCount?hand.idleCompactIndexFraction:hand.idleVisibleIndexFraction;
                    Check(pitch/cardWidth>=visible-.01f,"Rank/suit strip is hidden");
                    if(count>=hand.idleCompactStartCount)Check(pitch/cardWidth<=visible+.025f,"Seven-plus standby hand not compact");
                }
                var zone=hand.transform.parent.GetComponentsInChildren<HandExpandTouchZone>().First(z=>z.name=="Hand expand tap and swipe area");
                var point=ScreenBounds(ordered[0].artworkImage.rectTransform).center;
                var canvas=hand.GetComponentInParent<Canvas>().rootCanvas;
                var camera=canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera;
                Check(zone.IsRaycastLocationValid(point,camera),"Idle card is outside gesture hit area");
                Check(zone.transform.GetSiblingIndex()>hand.transform.GetSiblingIndex(),"Idle gesture zone behind cards");
                if(count==7||count==10) ScreenCapture.CaptureScreenshot(Folder+"/Standby-"+count+".png");
                if(count==10)
                {
                    var events=UnityEngine.EventSystems.EventSystem.current;
                    var hits=new System.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult>();
                    var pointer=new UnityEngine.EventSystems.PointerEventData(events){position=point,button=UnityEngine.EventSystems.PointerEventData.InputButton.Left};
                    events.RaycastAll(pointer,hits);
                    Check(hits.Count>0 && hits[0].gameObject==zone.gameObject,"Swipe is intercepted above the hand");
                    zone.OnPointerDown(pointer);pointer.position+=Vector2.up*Screen.safeArea.height*.08f;
                    zone.OnBeginDrag(pointer);zone.OnDrag(pointer);zone.OnEndDrag(pointer);
                    Check(!hand.IsIdle,"Up swipe on idle card did not expand hand");
                }
            }
            catch(Exception e){failure=e.ToString();break;}
        }
        Directory.CreateDirectory(Folder);
        File.WriteAllText(Folder+"/result.txt",DateTime.Now.ToString("o")+"\n"+report+(failure??"PASS: centered hands at 1, 5, 6, 7, 8, 9 and 10 cards; compact corner pitch from 7 cards; visible corner indices; fixed card size across hand counts; real idle-card raycast and up-swipe expansion."));
        SessionState.SetBool(Key,false); EditorApplication.isPlaying=false;
    }
}
