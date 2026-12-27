using System;
using System.Collections;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

[InitializeOnLoad]
public static class AceSelectionIntegrationChecks
{
    const string Dir = "C:/Users/misak/Documents/Codex/2026-10-23/new-chat/work/ace-integration/";
    const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    static bool running;
    static bool afterglowOnly;
    static AceSelectionIntegrationChecks() { EditorApplication.update += Tick; }
    static void Tick()
    {
        if(running && !EditorApplication.isPlaying) running=false;
        if(running || EditorApplication.isCompiling || EditorApplication.isUpdating || !File.Exists(Dir+"request")) return;
        if(!EditorApplication.isPlaying) { SessionState.SetBool("ACE.Check.StartedPlay", true);EditorApplication.isPaused=false;EditorApplication.isPlaying=true;return; }
        var title=Object.FindFirstObjectByType<TitleManager>();var nav=Object.FindFirstObjectByType<MenuScreenNavigation>();
        if(title==null||nav==null||Time.timeSinceLevelLoad<2f)return;
        afterglowOnly=File.ReadAllText(Dir+"request").Trim()=="afterglow";File.Delete(Dir+"request");running=true;title.StartCoroutine(Guard(Run(nav)));
    }
    static void Check(bool valid,string message){if(!valid)throw new Exception(message);}
    static void Capture(string name){var image=ScreenCapture.CaptureScreenshotAsTexture();File.WriteAllBytes(Dir+name,image.EncodeToPNG());Object.Destroy(image);}
    static IEnumerator Guard(IEnumerator work)
    {
        File.WriteAllText(Dir+"result.txt","RUNNING");
        while(true){bool more;object current=null;try{more=work.MoveNext();if(more)current=work.Current;}catch(Exception e){File.WriteAllText(Dir+"result.txt","FAIL "+e);break;}if(!more)break;yield return current;}
        (work as IDisposable)?.Dispose();Time.timeScale=1f;running=false;
        if(SessionState.GetBool("ACE.Check.StartedPlay",false)){SessionState.EraseBool("ACE.Check.StartedPlay");EditorApplication.isPlaying=false;}
    }
    static CardController Add(HandDealer d,Transform area,string name)
    {
        var card=Object.Instantiate(d.cardPrefab,area).GetComponent<CardController>();
        card.SetData(AssetDatabase.LoadAssetAtPath<CardData>("Assets/CardData/"+name+".asset"));
        ((RectTransform)card.transform).sizeDelta=new Vector2(100f,153.5766f);
        card.artworkImage.preserveAspect=true; card.SetAttackable(false);return card;
    }
    static IEnumerator Run(MenuScreenNavigation nav)
    {
        var skip=typeof(TitleManager).GetField("<SkipActionConfirmations>k__BackingField",BindingFlags.Static|BindingFlags.NonPublic);
        bool oldSkip=(bool)skip.GetValue(null);
        try{
            yield return new WaitForSecondsRealtime(1f);nav.GoTo(MenuScreenNavigation.Page.ModeSelect);
            while(nav.IsTransitioning)yield return null;
            nav.StartMatch(CpuDifficulty.King,true);
            float deadline=Time.realtimeSinceStartup+40;HandDealer d=null;
            while(Time.realtimeSinceStartup<deadline){d=Object.FindFirstObjectByType<HandDealer>();if(d!=null&&d.IsOpeningDecisionReady)break;yield return null;}
            Check(d!=null&&d.IsOpeningDecisionReady,"Opening hand not ready");
            var turn=d.turnManager;d.turnManager=null;typeof(HandDealer).GetMethod("CompleteOpeningSelection",Private).Invoke(d,null);d.turnManager=turn;
            var source=Add(d,turn.playerBattleArea,"Spade_A");
            var left=Add(d,turn.enemyBattleArea,"Club_J");var target=Add(d,turn.enemyBattleArea,"Spade_7");var right=Add(d,turn.enemyBattleArea,"Heart_K");
            yield return new WaitForSecondsRealtime(.6f);Canvas.ForceUpdateCanvases();
            var fieldLayout=turn.enemyBattleArea.GetComponent<BattleAreaLayout>();
            fieldLayout.Refresh();yield return new WaitForSecondsRealtime(.3f);
            var fieldCard=left.GetComponent<CCP.Card>();var originalDestination=fieldCard.destinationPosition;
            var incoming=AssetDatabase.LoadAssetAtPath<CardData>("Assets/CardData/Heart_3.asset");
            turn.StartCoroutine(CardPlayPresentation.Play(incoming,turn.enemyBattleArea,isEnemy:true));
            yield return new WaitForSecondsRealtime(.77f);
            Check(CardPlayPresentation.IsPlaying&&Vector3.Distance(originalDestination,fieldCard.destinationPosition)>1f,"Field did not make space before play completed");
            yield return new WaitForSecondsRealtime(.45f);
            Check(Vector3.Distance(originalDestination,fieldCard.destinationPosition)<1f,"Preview-only incoming space was not released");
            turn.StartSelectEnemyBattleToDestroy(source);
            yield return new WaitForSecondsRealtime(1f);yield return new WaitForEndOfFrame();
            var focus=Object.FindFirstObjectByType<AceSelectionEffect>();
            Check(focus!=null&&turn.IsSelectingDestroyTarget(),"Selection focus did not start");
            Check(target.artworkImage.rectTransform.rect.height>target.artworkImage.rectTransform.rect.width*1.3f,"Fixture must render a full card, not a flat prefab");
            var rims=focus.GetComponentsInChildren<AceSpellRing>(true);Check(rims.Length==9,"Incorrect contour count");
            foreach(var rim in rims)Check(!rim.raycastTarget&&rim.mainTexture.width==800&&rim.mainTexture.height==1160,"Missing native transparent AE texture or input blocking");
            foreach(var rim in rims)Check(!rim.isActiveAndEnabled,"Selection still renders a contour line");
            Check(focus.GetComponentsInChildren<CardCueGlowGraphic>().Length==3,"Selection glows missing");
            Check(focus.GetComponentsInChildren<Image>(true).Length==0,"Unexpected icons or card overlays while waiting");
            Check(!PresentationSequenceLock.IsLocked,"Selection waiting incorrectly locked input");
            Check(!turn.TrySelectDestroyTarget(source),"Own source accepted as opponent");
            Check(right.GetComponent<CardMonarchBadge>() != null && right.GetComponent<CardMonarchBadge>().IsVisible,"Enemy field Monarch badge missing");
            Capture("selecting.png");
            float alpha=rims[0].color.a;Time.timeScale=0f;yield return new WaitForSecondsRealtime(.6f);
            Check(Mathf.Abs(alpha-rims[0].color.a)>.01f,"Breath stopped on unscaled time");Time.timeScale=1f;
            skip.SetValue(null,false);
            Check(turn.TrySelectDestroyTarget(target)&&turn.IsPlayerDecisionOpen,"Confirmation did not open");
            yield return new WaitForSecondsRealtime(.35f);
            Check(!target.artworkImage.enabled && focus.GetComponentInChildren<CardFaceFit>()!=null,"No lifted preview while confirmation is open");
            var body=(RectTransform)typeof(TurnManager).GetField("playerDecisionBody",Private).GetValue(turn);
            var uiCanvas=body.GetComponentInParent<Canvas>().rootCanvas;
            Vector2 expected=new Vector2(Screen.width,Screen.height)*.5f+(AttackSelectionSettings.Load().confirmationOffset+ConfirmationTheme.Load().fieldAttackOffset)*(Screen.width/720f);
            Vector2 actual=RectTransformUtility.WorldToScreenPoint(null,body.TransformPoint(body.rect.center));
            Check(Vector2.Distance(actual,expected)<2f,"ACE confirmation differs from normal attack position");
            Check(target.GetComponent<CanvasGroup>().alpha==0f,"Original card visuals still visible");
            Check(focus.FocusArtwork(target)!=target.artworkImage.rectTransform,"Confirmation focus still follows old card");
            yield return new WaitForEndOfFrame();Capture("preview-window.png");
            typeof(TurnManager).GetMethod("RejectPlayerDecision",Private).Invoke(turn,null);yield return null;
            Check(target.artworkImage.enabled,"Cancel did not restore artwork");
            Check(turn.IsSelectingDestroyTarget()&&!focus.IsConfirming&&target.transform.IsChildOf(turn.enemyBattleArea),"Cancel lost target selection or destroyed card");
            Check(turn.TrySelectDestroyTarget(target)&&turn.IsPlayerDecisionOpen,"Second confirmation failed");
            typeof(TurnManager).GetMethod("AcceptPlayerDecision",Private).Invoke(turn,null);
            Check(!turn.IsSelectingDestroyTarget()&&focus.IsConfirming&&PresentationSequenceLock.IsLocked,"Confirmation did not lock or close selection");
            Check(!turn.TrySelectDestroyTarget(right),"Double selection accepted");
            Check(target.transform.IsChildOf(turn.enemyBattleArea),"Target destroyed before convergence");
            yield return new WaitForSecondsRealtime(.25f);yield return new WaitForEndOfFrame();Capture("confirmed.png");
            var dissolveArt=focus.FocusArtwork(target).GetComponent<Image>();var dissolvePosition=dissolveArt.transform.position;
            Check(!target.artworkImage.enabled,"Lift proxy did not hide duplicate real artwork");
            Check(focus.GetComponentInChildren<CardFaceFit>()!=null,"Lift proxy must preserve rounded-card mesh channels");
            yield return new WaitForSecondsRealtime(.95f);
            Check(dissolveArt!=null&&dissolveArt.color.r<.6f&&dissolveArt.color.a>.99f,"Card did not darken before fading");
            yield return new WaitForEndOfFrame();Capture("afterglow-roses.png");
            Check(target.transform.IsChildOf(turn.enemyBattleArea),"Target moved before AE clip ended");
            Check(Vector3.Distance(dissolvePosition,dissolveArt.transform.position)<1f&&target.transform.IsChildOf(turn.enemyBattleArea),"Card moved during dissolve");
            var lateTint=AceAfterglowClip.CardTint(Color.white,.94f);Check(lateTint.r<.02f&&lateTint.a<.65f,"Card did not fade to black with the clip");
            var petalsTint=AceAfterglowClip.CardTint(Color.white,65f/90f);Check(petalsTint.a==0,"Card visible during petal drift");
            yield return new WaitForSecondsRealtime(1.05f);yield return new WaitForEndOfFrame();
            Check(dissolveArt.color.a==0f,"Card remains visible during petal drift");
            var dim=focus.GetComponentInChildren<AttackSelectionGraphic>();
            Check(dim!=null&&dim.material.GetInt("_Count")==0,"Card-shaped lowlight opening remains after dissolve");
            Capture("afterglow-petals-no-card-highlight.png");
            yield return new WaitForSecondsRealtime(1.3f);yield return new WaitForEndOfFrame();
            Check(target.transform.IsChildOf(turn.enemyGraveyard)&&source.transform.IsChildOf(turn.playerGraveyard),"Target/source did not reach correct graveyards");
            Check(target.artworkImage.enabled,"Target artwork left hidden");
            Check(PetalDestructionPresentation.ActiveCount==0,"ACE duplicated generic destruction over native rose clip");
            yield return new WaitForSecondsRealtime(1.7f);
            Check(focus==null&&!PresentationSequenceLock.IsLocked&&Mathf.Approximately(Time.timeScale,1f),"Focus or presentation lock leaked");
            Check(left.transform.IsChildOf(turn.enemyBattleArea)&&right.transform.IsChildOf(turn.enemyBattleArea),"Unselected cards moved");
            // CPU uses exactly the same focus and release path.
            var enemy=Add(d,turn.enemyBattleArea,"Heart_A");var victim=Add(d,turn.playerBattleArea,"Club_7");
            turn.enemyAceSelectionDuration=.95f;turn.StartSelectEnemyBattleToDestroy(enemy);
            yield return new WaitForSecondsRealtime(.7f);yield return new WaitForEndOfFrame();Capture("enemy-selecting.png");
            yield return new WaitForSecondsRealtime(4.2f);
            Check(enemy.transform.IsChildOf(turn.enemyGraveyard)&&victim.transform.IsChildOf(turn.playerGraveyard),"CPU focus did not resolve correctly");
            Check(!PresentationSequenceLock.IsLocked&&Object.FindFirstObjectByType<AceSelectionEffect>()==null,"CPU focus lock leaked");
            if(afterglowOnly){File.WriteAllText(Dir+"result.txt","PASS: real card progressively darkens then fades in place with AE roses; no discard flight; target and Ace logically enter correct discards after completion; CPU uses same sequence; no duplicated destruction; artwork restored; input and time locks released.");yield break;}
            var attack=Object.FindFirstObjectByType<AttackSelectionPresentation>();
            Check(attack!=null,"Attack presentation missing");
            attack.enabled=false;
            typeof(AttackSelectionPresentation).GetField("opacity",Private).SetValue(attack,1f);
            var walls=turn.LiveAttackWalls();Check(walls.Count>1,"Wall fixtures missing");
            var points=new Vector3[4];Vector2 lo=Vector2.positiveInfinity,hi=Vector2.negativeInfinity;
            foreach(var w in walls){w.GetComponent<CardController>().artworkImage.rectTransform.GetWorldCorners(points);foreach(var point in points){var screen=RectTransformUtility.WorldToScreenPoint(null,point);lo=Vector2.Min(lo,screen);hi=Vector2.Max(hi,screen);}}
            var tune=AttackSelectionSettings.Load();float pad=(tune.wallZonePadding+tune.wallZoneHighlightPadding)*Screen.width/720f;
            var bounds=new Rect(lo-Vector2.one*pad,hi-lo+Vector2.one*pad*2);
            typeof(AttackSelectionPresentation).GetMethod("ShowWallZoneBehind",Private).Invoke(attack,new object[]{walls[0].transform.parent,bounds,tune.monarchTargetColor,1f,tune});
            Canvas.ForceUpdateCanvases();yield return new WaitForEndOfFrame();
            var layer=(RectTransform)typeof(AttackSelectionPresentation).GetField("wallZoneLayer",Private).GetValue(attack);
            var glow=layer.GetComponent<AttackSelectionGraphic>();
            Check(layer.parent==walls[0].transform.parent&&layer.GetSiblingIndex()==0&&!glow.raycastTarget,"Wall glow not behind cards or blocks input");
            foreach(var w in walls)Check(glow.depth<w.GetComponent<CardController>().artworkImage.depth,"Wall light renders over card artwork");
            Check(glow.material.GetColor("_DimColor").a==0f,"Wall light still adds black lowlight");
            var zoneTint=glow.material.GetVectorArray("_Colors")[0];
            Color.RGBToHSV(new Color(zoneTint.x,zoneTint.y,zoneTint.z),out var zh,out var zs,out var zv);
            Check(zs>=.95f,"Wall zone violet is desaturated");
            var saved=glow.material.GetVectorArray("_Entries")[0];Check(Mathf.Abs(saved.z-bounds.width)<.1f&&Mathf.Abs(saved.w-bounds.height)<.1f,"Wall zone bounds changed");
            Capture("wall-zone-behind.png");layer.gameObject.SetActive(false);attack.enabled=true;
            var monarch=Add(d,turn.playerBattleArea,"Spade_Q");
            yield return new WaitForSecondsRealtime(.5f);
            Check(monarch.GetComponent<CardMonarchBadge>().IsVisible,"Player field Monarch badge missing");
            Object.Destroy(monarch.gameObject);
            // Removing an active cue must also restore the selected artwork and input.
            var a=Add(d,turn.playerBattleArea,"Diamond_A");var b=Add(d,turn.enemyBattleArea,"Diamond_7");
            turn.StartSelectEnemyBattleToDestroy(a);yield return null;
            focus=Object.FindFirstObjectByType<AceSelectionEffect>();focus.Confirm(b);Object.Destroy(focus.gameObject);yield return null;
            Check(b.artworkImage.enabled&&!PresentationSequenceLock.IsLocked,"Interrupted cue leaked hidden artwork or input lock");
            var survivor=Add(d,turn.playerBattleArea,"Spade_5");var weak=Add(d,turn.playerBattleArea,"Spade_2");var strong=Add(d,turn.enemyBattleArea,"Heart_7");
            yield return new WaitForSecondsRealtime(.4f);
            Vector3 heldPosition=survivor.transform.localPosition,heldScale=survivor.transform.localScale;
            Quaternion heldRotation=survivor.transform.localRotation;
            Vector3 enemyPosition=strong.transform.localPosition;
            typeof(TurnManager).GetMethod("ResolveCardBattle",Private).Invoke(turn,new object[]{weak,strong});
            Check(PetalDestructionPresentation.ActiveCount==1&&weak.transform.IsChildOf(turn.playerGraveyard)&&strong.transform.IsChildOf(turn.enemyBattleArea),"Battle destruction not mapped to losing card");
            yield return new WaitForSecondsRealtime(.42f);yield return new WaitForEndOfFrame();Capture("petal-battle.png");
            var playerLayout=turn.playerBattleArea.GetComponent<BattleAreaLayout>();
            playerLayout.Refresh();playerLayout.PlaceImmediately(survivor);
            Check(playerLayout.IsDestructionLayoutHeld&&Vector3.Distance(heldPosition,survivor.transform.localPosition)<.001f&&Vector3.Distance(heldScale,survivor.transform.localScale)<.001f&&Quaternion.Angle(heldRotation,survivor.transform.localRotation)<.01f,"Surviving card moved during destruction");
            Check(Vector3.Distance(enemyPosition,strong.transform.localPosition)<.001f,"Opposing field moved during destruction");
            float staggerStarted=Time.realtimeSinceStartup;
            Check(PetalDestructionPresentation.Play(strong),"Staggered effect failed");
            while(Time.realtimeSinceStartup<staggerStarted+.95f)yield return null;
            Check(PetalDestructionPresentation.ActiveCount>0&&playerLayout.IsDestructionLayoutHeld&&Vector3.Distance(heldPosition,survivor.transform.localPosition)<.001f,"Field released before final destruction finished");
            while(Time.realtimeSinceStartup<staggerStarted+1.35f)yield return null;
            yield return new WaitForEndOfFrame();
            Check(PetalDestructionPresentation.ActiveCount>0&&PetalDestructionPresentation.LayoutHoldCount==0&&!playerLayout.IsDestructionLayoutHeld,"Layout did not release 0.8 seconds before clip end");
            yield return new WaitForSecondsRealtime(.9f);
            Check(!PresentationSequenceLock.IsLocked&&PetalDestructionPresentation.ActiveCount==0&&!playerLayout.IsDestructionLayoutHeld,"Petal/layout lease leaked");
            Check(Vector3.Distance(heldPosition,survivor.transform.localPosition)>1f,"Field did not reflow after destruction");
            var tieA=Add(d,turn.playerBattleArea,"Club_8");var tieB=Add(d,turn.enemyBattleArea,"Diamond_8");yield return new WaitForSecondsRealtime(.4f);
            typeof(TurnManager).GetMethod("ResolveCardBattle",Private).Invoke(turn,new object[]{tieA,tieB});
            Check(PetalDestructionPresentation.ActiveCount==2,"Tie must emit two independent petal clips");
            yield return new WaitForSecondsRealtime(2.2f);Check(!PresentationSequenceLock.IsLocked&&Mathf.Approximately(Time.timeScale,1f),"Concurrent petal leases failed");
            foreach(bool enemyJoker in new[]{false,true})
            {
                var jokerData=AssetDatabase.LoadAssetAtPath<CardData>("Assets/CardData/Joker_1.asset");
                var area=enemyJoker?turn.enemyBattleArea:turn.playerBattleArea;
                var reveal=CardPlayPresentation.Play(jokerData,area,isEnemy:enemyJoker);
                // Observe the actual presentation through its arrival phase.
                var routine=Object.FindFirstObjectByType<TitleManager>().StartCoroutine(reveal);
                yield return new WaitForSecondsRealtime(CardPlaySettings.Load().RotateTime+CardPlaySettings.Load().HoldTime+.05f);
                var shown=Object.FindFirstObjectByType<CardPlayPresentation>();
                Check(shown!=null&&Vector2.Distance(shown.Artwork.rectTransform.parent.localPosition, (CardPlaySettings.Load().centerOffset + (enemyJoker ? Vector2.up*CardPlaySettings.Load().enemyCenterYOffset : Vector2.zero)) * Mathf.Min(((RectTransform)shown.transform).rect.width/720f,((RectTransform)shown.transform).rect.height/760f))<.1f,"Joker reveal travelled to the field before destruction");
                yield return routine;
                var joker=Add(d,area,"Joker_1");Add(d,enemyJoker?turn.playerBattleArea:turn.enemyBattleArea,"Spade_7");
                yield return new WaitForSecondsRealtime(.4f);
                turn.JokerClearBattleArea(joker);
                Check(joker.GetComponent<JokerArrivalPresentation>()!=null&&joker.GetComponent<CanvasGroup>().alpha==0,"Joker visible before board destruction");
                yield return new WaitForSecondsRealtime(1.82f);
                Check(PetalDestructionPresentation.ActiveCount>0&&joker.GetComponent<CanvasGroup>().alpha==0,"Joker arrived before petals ended");
                yield return new WaitForSecondsRealtime(.5f);
                Check(joker.transform.parent==area&&joker.GetComponent<CanvasGroup>().alpha>.99f&&joker.GetComponent<JokerArrivalPresentation>()==null,"Joker failed to arrive after destruction");
                Check(!PresentationSequenceLock.IsLocked,"Joker arrival leaked input lock");
            }
            File.WriteAllText(Dir+"result.txt","PASS: Layout releases 0.8 real seconds before final destruction ends; overlapping effects retain hold until final clip threshold; player/enemy Joker reveal stays centered and field appearance waits for completed destruction; Petal native AE transparent clip; battle losing card, tie both cards, ACE victim only, logical graveyards immediate; two-second unscaled animation and concurrent input leases release correctly;  native AE 800x1160 RGBA contours; player and enemy targeting; no Act icons or orbit lines; nonblocking selection; unscaled 2s breath; opponent validation; reject and reselect; confirmation convergence and lift; duplicate tap blocked; delayed target/source graveyard resolution; other cards preserved; artwork restored; interruption cleanup; no leaked input or time-scale locks.");
        }finally{skip.SetValue(null,oldSkip);}
    }
}





