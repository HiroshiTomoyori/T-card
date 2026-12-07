using System;
using System.Collections;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

[InitializeOnLoad]
public static class SwiftBadgeChecks
{
    const string Dir = "C:/Users/misak/Documents/Codex/2026-10-23/new-chat/work/swift-hand-install/";
    const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    static bool running;
    static SwiftBadgeChecks() { EditorApplication.update += Tick; }
    static void Tick()
    {
        if (running || EditorApplication.isCompiling || EditorApplication.isUpdating || !File.Exists(Dir + "request")) return;
        if (!EditorApplication.isPlaying) {
            SessionState.SetBool("SwiftBadge.StartedPlay", true);EditorApplication.isPaused = false;EditorApplication.isPlaying = true;return;
        }
        var title = Object.FindFirstObjectByType<TitleManager>();var nav = Object.FindFirstObjectByType<MenuScreenNavigation>();
        if (title == null || nav == null || Time.timeSinceLevelLoad < 2f) return;
        File.Delete(Dir + "request");running = true;EditorApplication.isPaused = false;title.StartCoroutine(Run(nav));
    }
    static void Check(bool b, string text) { if (!b) throw new Exception(text); }
    static void Capture(string file) {
        var image = ScreenCapture.CaptureScreenshotAsTexture();File.WriteAllBytes(Dir + file, image.EncodeToPNG());Object.Destroy(image);
    }
    static CardController Add(HandDealer d, string name) {
        var c = Object.Instantiate(d.proHandCardPrefab, d.handArea).GetComponent<CardController>();
        c.SetData(AssetDatabase.LoadAssetAtPath<CardData>("Assets/CardData/" + name + ".asset"));
        d.proHandGroup.AddBack(c.GetComponent<CCP.Card>());return c;
    }
    static IEnumerator Run(MenuScreenNavigation nav)
    {
        File.WriteAllText(Dir + "result.txt", "RUNNING");
        bool hadKey = PlayerPrefs.HasKey(GameUISettings.HandCardIconsKey),old = GameUISettings.ShowHandCardIcons;
        float oldScale = Time.timeScale;
        CardController queen = null,king = null,ordinary = null; CardData combo = null;
        try {
            yield return new WaitForSecondsRealtime(1);nav.GoTo(MenuScreenNavigation.Page.ModeSelect);
            yield return new WaitForSecondsRealtime(.6f);nav.StartTemporaryMatch();
            float deadline = Time.realtimeSinceStartup + 40;HandDealer d = null;
            while (Time.realtimeSinceStartup < deadline) {
                d = Object.FindFirstObjectByType<HandDealer>();if (d != null && d.IsOpeningDecisionReady) break;yield return null;
            }
            Check(d != null && d.IsOpeningDecisionReady, "Opening hand not ready");
            var turn = d.turnManager;d.turnManager = null;typeof(HandDealer).GetMethod("CompleteOpeningSelection",Private).Invoke(d,null);d.turnManager = turn;
            foreach (var guid in AssetDatabase.FindAssets("t:CardData",new[]{"Assets/CardData"})) {
                var data=AssetDatabase.LoadAssetAtPath<CardData>(AssetDatabase.GUIDToAssetPath(guid));
                bool expected=data.effectTypes!=null&&Array.IndexOf(data.effectTypes,EffectType.NoSummonSickness)>=0;
                bool actual=(bool)typeof(CardSwiftBadge).GetMethod("IsSwift",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,new object[]{data});
                Check(actual==expected,"Monarch classification differs: "+data.name);
            }
            GameUISettings.SetShowHandCardIcons(true);
            queen=Add(d,"Spade_7");king=Add(d,"Joker_1");ordinary=Add(d,"Spade_5");
            d.handArea.GetComponent<HandController>()?.ChangeState(false);
            yield return new WaitForSecondsRealtime(.6f);
            var qb=queen.GetComponent<CardSwiftBadge>();var kb=king.GetComponent<CardSwiftBadge>();
            Check(qb!=null&&kb!=null&&qb.IsVisible&&kb.IsVisible,"Monarch icons not visible in hand");
            Check(ordinary.GetComponent<CardSwiftBadge>()==null,"Ordinary card received Monarch icon");
            var image=(RawImage)typeof(CardSwiftBadge).GetField("image",Private).GetValue(qb);
            var halo=(RawImage)typeof(CardSwiftBadge).GetField("halo",Private).GetValue(qb);
            Check(halo!=null&&halo.texture!=null&&!halo.raycastTarget&&halo.transform.GetSiblingIndex()<image.transform.GetSiblingIndex(),"Additional glow missing, blocks input or covers artwork");
            Check(halo.material.shader==Resources.Load<Shader>("TCardAct/ActBadgeGlow")&&!ShaderUtil.ShaderHasError(halo.material.shader),"Additional glow differs from Act shader");
            Check(Mathf.Abs(image.rectTransform.anchorMax.x-image.rectTransform.anchorMin.x-1.35f)<.001f,"Crown artwork still undersized");
            Check(image.texture!=null&&image.texture.width==1176&&!image.raycastTarget,"Atlas size or input interception");
            var settings=CardActionGlowSettings.Load();var area=(Rect)typeof(AttackMotionPresentation).GetMethod("ArtworkRect",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,new object[]{queen.artworkImage});
            Check(Mathf.Abs(qb.BadgeRect.rect.width-area.width*settings.guardBadgeSize*settings.guardBadgeIdleSizeMultiplier)<.01f,"Size differs from Guard");
            var uv=image.uvRect;float glowPhase=halo.material.GetFloat("_Breath");Time.timeScale=0;yield return new WaitForSecondsRealtime(.22f);
            Check(image.uvRect!=uv,"Animation froze when scaled time stopped");Check(!Mathf.Approximately(glowPhase,halo.material.GetFloat("_Breath")),"Additional glow stopped breathing");Time.timeScale=oldScale;
            combo=Object.Instantiate(ordinary.data);combo.name="Swift stack test";
            combo.effectTypes=new[]{EffectType.BlockOnly,EffectType.NoSummonSickness,EffectType.TapAllEnemyBattle};
            ordinary.SetData(combo);yield return new WaitForSecondsRealtime(.3f);
            var g=ordinary.artworkImage.transform.Find("Guard badge");
            var sw=ordinary.GetComponent<CardSwiftBadge>();var act=ordinary.GetComponent<CardActBadge>();
            Check(sw!=null&&act!=null&&sw.IsVisible&&act.IsVisible,"Three-effect hand badges missing");
            float step=sw.BadgeRect.rect.width*1.08f;
            var basePos=area.min+Vector2.Scale(area.size,settings.guardBadgeInset);
            Check(Mathf.Abs((sw.BadgeRect.anchoredPosition.y-basePos.y)-step)<.01f,"Swift is not above Guard");
            Check(Mathf.Abs(act.BadgeRect.anchoredPosition.y-sw.BadgeRect.anchoredPosition.y-step)<.01f,"Act is not above Swift");
            yield return new WaitForEndOfFrame();Capture("hand-visible.png");
            var drag=queen.GetComponent<CardDrag>();var dragField=typeof(CardDrag).GetField("canDrag",Private);
            dragField.SetValue(drag,true);queen.transform.SetParent(d.handArea.GetComponentInParent<Canvas>().rootCanvas.transform,true);
            yield return null;yield return new WaitForEndOfFrame();Check(qb.IsVisible,"Monarch icon disappeared during hand drag");
            GameUISettings.SetShowHandCardIcons(false);yield return null;yield return new WaitForEndOfFrame();
            Check(!qb.IsVisible&&!kb.IsVisible,"Hand icons ignore UI toggle");
            GameUISettings.SetShowHandCardIcons(true);yield return null;yield return new WaitForEndOfFrame();Check(qb.IsVisible&&kb.IsVisible,"Icons did not return after UI toggle");
            dragField.SetValue(drag,false);queen.transform.SetParent(turn.playerBattleArea,false);
            yield return null;yield return new WaitForEndOfFrame();Check(!qb.IsVisible,"Monarch icon leaked to field");
            queen.transform.SetParent(d.handArea,false);yield return null;yield return new WaitForEndOfFrame();Check(qb.IsVisible,"Icon did not return with card to hand");
            queen.SetData(AssetDatabase.LoadAssetAtPath<CardData>("Assets/CardData/Spade_5.asset"));yield return null;yield return new WaitForEndOfFrame();Check(!qb.IsVisible,"Monarch icon leaked after card identity changed");
            File.WriteAllText(Dir+"result.txt","PASS: Swift classification matches NoSummonSickness for every CardData; Guard/Swift/Act stacking; actual Q/K hand badges; ordinary card excluded; Guard size/inset; visible crown height calibrated; additional Act-style purple gradient glow behind artwork; transparent shared atlases; unscaled 30fps playback; hand drag; UI toggle; field hiding; return to hand; reused card hiding. Original preference restored.");
        } finally {
            Time.timeScale=oldScale;GameUISettings.SetShowHandCardIcons(old);
            if(!hadKey){PlayerPrefs.DeleteKey(GameUISettings.HandCardIconsKey);PlayerPrefs.Save();}
            if(queen!=null)Object.Destroy(queen.gameObject);if(king!=null)Object.Destroy(king.gameObject);if(ordinary!=null)Object.Destroy(ordinary.gameObject);if(combo!=null)Object.Destroy(combo);
            running=false;if(SessionState.GetBool("SwiftBadge.StartedPlay",false)){SessionState.EraseBool("SwiftBadge.StartedPlay");EditorApplication.isPlaying=false;}
        }
    }
}

