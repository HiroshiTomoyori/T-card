using System;
using System.Collections.Generic;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object=UnityEngine.Object;

// Editor-only visual stage. No TurnManager, card effects, timers, input or game
// coroutines are run. Every sampled Graphic uses the game's rendering code.
public sealed class TCardVisualPreview : EditorWindow
{
    const string RootName="[T-card] Edit Mode Visual Preview";
    Object subject;
    GameObject stage;
    RectTransform canvasRect,content;
    readonly Dictionary<string,Component> items=new Dictionary<string,Component>();
    readonly List<Material> materials=new List<Material>();
    readonly List<Object> temporary=new List<Object>();
    Editor inspector;
    Vector2 scroll;
    bool visible,animate,follow=true,enemy,alternate;
    float time=.45f,duration=4,level=.6f;
    double lastTick;
    string error;
    Sprite face,back;
    TMP_FontAsset font;
    Material coinResultMaterial;
    Font sourceFont;
    float buildWidth,buildHeight;
    OpeningShuffleView shuffle;
    LiquidResourceView liquid;
    Type builtType;
    int extra,builtExtra;
    const BindingFlags Any=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static;

    [MenuItem("Tools/T-card/Live Visual Preview %#F6",false,-20)]
    public static void Open()
    {
        var w=GetWindow<TCardVisualPreview>("Live Visual Preview");w.minSize=new Vector2(390,410);
        w.visible=true;w.TrySelection();w.Refresh();w.Show();
    }
    [MenuItem("T-card/Preview/Raise Diamonds")]
    public static void OpenRaiseDiamonds()
    {
        var w=GetWindow<TCardVisualPreview>("Live Visual Preview");
        w.extra=4;w.visible=true;w.follow=false;w.animate=true;w.alternate=false;
        w.SetSubject((Object)Object.FindFirstObjectByType<RaiseCounterPresentation>(FindObjectsInactive.Include)??AttackSelectionSettings.Load());
        w.Refresh();w.Show();
    }
    void OnEnable()
    {
        EditorApplication.update+=Tick;Selection.selectionChanged+=TrySelection;
        EditorApplication.playModeStateChanged+=PlayChanged;
        AssemblyReloadEvents.beforeAssemblyReload+=Clear;
        Undo.undoRedoPerformed+=Refresh;
        lastTick=EditorApplication.timeSinceStartup;
    }
    void OnDisable()
    {
        EditorApplication.update-=Tick;Selection.selectionChanged-=TrySelection;
        EditorApplication.playModeStateChanged-=PlayChanged;
        AssemblyReloadEvents.beforeAssemblyReload-=Clear;Undo.undoRedoPerformed-=Refresh;
        Clear();if(inspector!=null)DestroyImmediate(inspector);
    }
    void PlayChanged(PlayModeStateChange state){if(state==PlayModeStateChange.ExitingEditMode){visible=animate=false;Clear();Repaint();}}
    void TrySelection()
    {
        if(!follow)return;
        var selected=Selection.activeObject;
        if(selected is GameObject go)
        {
            var coin=go.GetComponent<CoinTossManager>();var resource=go.GetComponent<ResourceManager>();
            if(coin!=null)selected=coin.settings!=null?coin.settings:Resources.Load<CoinTossSettings>("TCardCoin/CoinTossSettings");
            else if(resource!=null)selected=resource.liquidSettings;
            else selected=go.GetComponent<HandDealer>() as Object??go.GetComponent<RaiseCounterPresentation>() as Object??go.GetComponent<ReverseChoiceManager>() as Object??go.GetComponent<RectTransform>();
        }
        if(selected is ScriptableObject||selected is Component)SetSubject(selected);
        if(subject==null)SetSubject(Resources.Load<CoinTossSettings>("TCardCoin/CoinTossSettings"));
    }
    void SetSubject(Object value)
    {
        if(value==subject)return;
        Clear();subject=value;error=null;
        if(inspector!=null)DestroyImmediate(inspector);
        if(value!=null)inspector=Editor.CreateEditor(value);
        time=value is CoinTossSettings c?c.ResultStart+.25f:.45f;
        Refresh();Repaint();
    }
    void Tick()
    {
        double now=EditorApplication.timeSinceStartup;float dt=(float)(now-lastTick);if(dt<1f/30)return;lastTick=now;
        if(!visible||EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling)return;
        if(animate)time=Mathf.Repeat(time+Mathf.Min(dt,.1f),Mathf.Max(.1f,duration));
        // Also refresh while paused: asset editors and scene Inspector edits
        // do not all emit Undo.postprocessModifications in the same way.
        Refresh();if(animate)Repaint();
    }
    void OnGUI()
    {
        EditorGUILayout.HelpBox("Edit Mode / Gameビューに表示。数値は即時反映。ゲーム進行は停止したままです。閉じるかShowをオフにすると表示を消します。",MessageType.Info);
        using(new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
        {
            EditorGUI.BeginChangeCheck();
            follow=EditorGUILayout.Toggle("Follow Inspector selection",follow);
            if(GUILayout.Button("Choose visual settings..."))
            {
                var menu=new GenericMenu();
                foreach(var guid in AssetDatabase.FindAssets("t:ScriptableObject",new[]{"Assets/Resources"}))
                {
                    var path=AssetDatabase.GUIDToAssetPath(guid);
                    if(!path.EndsWith("Settings.asset")&&!path.EndsWith("Theme.asset"))continue;
                    if(path.Contains("DOTween"))continue;
                    string captured=path;
                    menu.AddItem(new GUIContent(path.Replace("Assets/Resources/","")),false,()=>{follow=false;SetSubject(AssetDatabase.LoadMainAssetAtPath(captured));});
                }
                menu.ShowAsContext();
            }
            var next=EditorGUILayout.ObjectField("Settings / UI object",subject,typeof(Object),true);if(next!=subject)SetSubject(next);
            using(new EditorGUILayout.HorizontalScope())
            {
                visible=GUILayout.Toggle(visible,"Show in Game View","Button");
                animate=GUILayout.Toggle(animate,"Animate","Button");
                enemy=GUILayout.Toggle(enemy,"Opponent","Button");alternate=GUILayout.Toggle(alternate,"Variant / Focus","Button");
            }
            int variant=EditorGUILayout.Popup("Additional visual",extra,new[]{"Auto / selected settings","Confirmation sword","Monarch wall ornament","Discard arrival","Raise diamonds","Reverse card check","End Turn button"});
            if(variant!=extra)
            {
                extra=variant;Clear();
                if(extra==1||extra==2)SetSubject(AttackSelectionSettings.Load());
                if(extra==4)SetSubject((Object)Object.FindFirstObjectByType<RaiseCounterPresentation>(FindObjectsInactive.Include)??AttackSelectionSettings.Load());
                if(extra==5)SetSubject(Object.FindFirstObjectByType<ReverseChoiceManager>(FindObjectsInactive.Include));
                if(extra==6)SetSubject(ConfirmationTheme.Load());
            }
            time=EditorGUILayout.Slider("Time (seconds)",time,0,Mathf.Max(.1f,duration));
            level=EditorGUILayout.Slider("Resource / progress",level,0,1);
            using(new EditorGUILayout.HorizontalScope())
            {
                if(GUILayout.Button("Start"))time=0;
                if(GUILayout.Button("Middle"))time=duration*.5f;
                if(GUILayout.Button("End"))time=Mathf.Max(0,duration-.1f);
                if(GUILayout.Button("Game View")){var t=typeof(Editor).Assembly.GetType("UnityEditor.GameView");if(t!=null)GetWindow(t).Show();}
            }
            if(EditorGUI.EndChangeCheck())Refresh();
        }
        if(!visible&&stage!=null)Clear();
        if(!string.IsNullOrEmpty(error))EditorGUILayout.HelpBox(error,MessageType.Warning);
        if(inspector!=null){scroll=EditorGUILayout.BeginScrollView(scroll);EditorGUI.BeginChangeCheck();inspector.OnInspectorGUI();if(EditorGUI.EndChangeCheck())Refresh();EditorGUILayout.EndScrollView();}
    }
    RectTransform Rect(string key,Vector2 size,Vector2 pos=default,Transform parent=null)
    {
        if(items.TryGetValue(key,out var found)&&found!=null){var rr=(RectTransform)found.transform;rr.sizeDelta=size;rr.anchoredPosition=pos;return rr;}
        var go=new GameObject(key,typeof(RectTransform)){hideFlags=HideFlags.HideAndDontSave};var r=(RectTransform)go.transform;
        r.SetParent(parent!=null?parent:content,false);r.anchorMin=r.anchorMax=Vector2.one*.5f;r.sizeDelta=size;r.anchoredPosition=pos;items[key]=r;return r;
    }
    T Graphic<T>(string key,Vector2 size,Vector2 pos=default) where T:Graphic
    {var r=Rect(key,size,pos);var g=r.GetComponent<T>();if(g==null)g=r.gameObject.AddComponent<T>();g.raycastTarget=false;return g;}
    Image Card(string key,Vector2 pos,Vector2 size,bool hidden=false)
    {var im=Graphic<Image>(key,size,pos);im.sprite=hidden?back:face;im.preserveAspect=false;im.color=Color.white;return im;}
    TextMeshProUGUI Label(string key,string text,Vector2 pos,Vector2 size,float points,Color color)
    {var t=Graphic<TextMeshProUGUI>(key,size,pos);t.font=font;t.text=text;t.fontSize=points;t.color=color;t.alignment=TextAlignmentOptions.Center;t.textWrappingMode=TextWrappingModes.NoWrap;return t;}
    void Ensure()
    {
        if(stage!=null)return;
        stage=new GameObject(RootName,typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler)){hideFlags=HideFlags.HideAndDontSave};
        var c=stage.GetComponent<Canvas>();c.renderMode=RenderMode.ScreenSpaceOverlay;c.sortingOrder=32760;
        var scaler=stage.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(720,1540);scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
        canvasRect=(RectTransform)stage.transform;
        var go=new GameObject("Visual stage",typeof(RectTransform)){hideFlags=HideFlags.HideAndDontSave};content=(RectTransform)go.transform;content.SetParent(stage.transform,false);
        content.anchorMin=Vector2.zero;content.anchorMax=Vector2.one;content.offsetMin=content.offsetMax=Vector2.zero;
        var dealer=Object.FindFirstObjectByType<HandDealer>(FindObjectsInactive.Include);
        if(dealer!=null){back=dealer.cardBackSprite;foreach(var card in dealer.cardList)if(card!=null&&card.artwork!=null){face=card.artwork;break;}}
        if(face==null)face=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Card/heartK.png");
        if(sourceFont==null){var ids=AssetDatabase.FindAssets("Lora t:Font");if(ids.Length>0)sourceFont=AssetDatabase.LoadAssetAtPath<Font>(AssetDatabase.GUIDToAssetPath(ids[0]));}
        if(sourceFont!=null){font=TMP_FontAsset.CreateFontAsset(sourceFont);font.hideFlags=HideFlags.HideAndDontSave;temporary.Add(font);foreach(var a in font.atlasTextures)if(a!=null)temporary.Add(a);if(font.material!=null)temporary.Add(font.material);}
        else font=TMP_Settings.defaultFontAsset;
        Canvas.ForceUpdateCanvases();buildWidth=content.rect.width;buildHeight=content.rect.height;
    }
    void Refresh()
    {
        if(!visible||subject==null||EditorApplication.isPlayingOrWillChangePlaymode)return;
        try
        {
            if(builtType!=subject.GetType()||(subject is OpeningShuffleSettings os&&shuffle!=null&&shuffle.GetComponentsInParent<Canvas>().Length>0&&stage.GetComponentsInChildren<Shadow>(true).Length!=Mathf.Clamp(os.visualCardCount,1,60))){Clear();builtType=subject.GetType();}
            if(builtExtra!=extra){Clear();builtExtra=extra;}
            Ensure();error=null;
            Sample();
            foreach(var r in stage.GetComponentsInChildren<Transform>(true))r.gameObject.hideFlags=HideFlags.HideAndDontSave;
            Canvas.ForceUpdateCanvases();EditorApplication.QueuePlayerLoopUpdate();SceneView.RepaintAll();
        }
        catch(Exception ex){error=ex.GetBaseException().Message;animate=false;}
    }
    void Sample()
    {
        var size=new Vector2(118,184);duration=4;
        if(extra!=0){Extra();return;}
        if(subject is RaiseCounterPresentation){Raise(subject);return;}
        if(subject is ReverseChoiceManager){ReverseCheck(subject);return;}
        if(subject is CoinTossSettings coin)
        {
            duration=coin.TotalSeconds;var g=Graphic<CoinTossGraphic>("Coin",content.rect.size);
            g.ShowFrame(coin,CoinTossMotion.EvaluateTime(coin,time,!enemy));
            float fit=Mathf.Min(content.rect.width/432,content.rect.height/924);
            var center=new Vector2(216,924*coin.restingHeightFromTop)+coin.positionOffset+coin.resultOffset*coin.overallScale;
            float alpha=Mathf.SmoothStep(0,1,Mathf.Clamp01((time-coin.ResultStart)/Mathf.Max(.01f,coin.resultFadeSeconds)))*(1-Mathf.SmoothStep(0,1,Mathf.Clamp01((time-coin.ExitStart)/Mathf.Max(.01f,coin.exitSeconds*coin.collapsePortion))));
            var col=coin.resultColor;col.a*=alpha;var label=Label("Result",(!enemy==coin.justiceMeansFirst)?"FIRST":"SECOND",new Vector2(center.x-216,462-center.y)*fit,new Vector2(content.rect.width,80*fit),coin.resultFontSize*coin.overallScale*fit,col);if(coin.resultFont!=null)label.font=coin.resultFont;
            CoinTossGraphic.StyleResult(label,coin,ref coinResultMaterial);
        }
        else if(subject is LiquidResourceSettings water)
        {
            if(liquid==null){var r=Rect("Resource UI",water.panelSize);liquid=r.gameObject.AddComponent<LiquidResourceView>();liquid.Initialize(water,font);}
            Set(liquid,"clock",time);Set(liquid,"beamAge",alternate?time:99f);Set(liquid,"rippleAge",alternate?time:99f);Set(liquid,"hoverAge",time);liquid.SetAmount(Mathf.RoundToInt(level*13),13);Set(liquid,"level",level);liquid.SetTargetActive(enemy);liquid.Advance(0);
            duration=Mathf.Max(4,water.beamDuration);
            var chargeCard=Card("Charge card",Vector2.zero,new Vector2(water.dropCardWidth,water.dropCardWidth*1.5f));
            chargeCard.enabled=alternate&&time<water.dropDuration;
            if(chargeCard.enabled){var pose=LiquidResourceView.CardPose(water,Mathf.Clamp01(time/Mathf.Max(.01f,water.dropDuration)));chargeCard.rectTransform.anchoredPosition=water.offset+new Vector2(0,pose.x);chargeCard.rectTransform.localScale=Vector3.one*pose.z;chargeCard.rectTransform.localRotation=Quaternion.Euler(0,0,pose.y);}

        }
        else if(subject is OpeningShuffleSettings opening)
        {
            var anchor=Rect("Deck anchor",size,new Vector2(-content.rect.width*.38f,-content.rect.height*.28f));
            if(shuffle==null){shuffle=anchor.gameObject.AddComponent<OpeningShuffleView>();shuffle.Initialize(anchor,back,opening);}
            shuffle.Sample(opening,time*opening.globalSpeed);duration=opening.ShuffleDuration/Mathf.Max(.05f,opening.globalSpeed)+.5f;
        }
        else if(subject is CardShadowSettings shadow)
        {
            for(int i=0;i<3;i++){var pos=new Vector2((i-1)*114,0);var g=Graphic<CardShadowGraphic>("Shadow "+i,size+Vector2.one*100,pos);g.Configure(shadow,size);g.enabled=shadow.shadowsEnabled;Card("Card "+i,pos,size);}
        }
        else if(subject is FieldHighlightSettings field)
        {
            Vector2 area=new Vector2(content.rect.width-2*field.screenSideMargin,420)+field.sizeAdjustment;
            var g=Graphic<FieldHighlightGraphic>("Field target",area+Vector2.one*300,field.positionOffset);g.Show(field,area,1,field.highlightEnabled?1:0,time);
            for(int i=0;i<3;i++)Card("Field card "+i,new Vector2((i-1)*145,0),size);
        }
        else if(subject is CardActionGlowSettings glow)
        {
            var g=Graphic<CardActionGlowGraphic>("Action glow",size+Vector2.one*250,glow.positionOffset);g.Configure(glow,size,glow.enabledEffect?1:0,enemy);
            var tune=g.material.GetVector("_Light");tune.x=(glow.enabledEffect?1:0)*glow.brightness*glow.EvaluatePulse(time);g.material.SetVector("_Light",tune);Card("Guard card",Vector2.zero,size);Guard(glow,size);
        }
        else if(subject is AttackMotionSettings attack)
        {
            duration=attack.Duration/Mathf.Max(.05f,attack.speed)+.2f;float age=time*attack.speed,dir=enemy?-1:1;
            var a=AttackMotionPresentation.Pose(attack,age,dir);var d=AttackMotionPresentation.DefenderPose(attack,age,dir);
            var sh=Graphic<TurnDrawFieldShadowGraphic>("Battle shadow",size+Vector2.one*200,new Vector2(0,-170)+attack.shadowOffset);sh.Configure(size,attack.shadowBlur,attack.fieldShadow*a.z,attack.lowlightColor);
            var first=Card("Attacker",new Vector2(0,-170+a.x),size);first.rectTransform.localScale=Vector3.one*a.y;
            var second=Card("Defender",new Vector2(0,170+d.x),size,true);second.rectTransform.localScale=Vector3.one*d.y;
            var effect=Graphic<AttackImpactGraphic>("Impact",content.rect.size);effect.Configure(attack,new[]{new Vector2(0,170)},age-attack.ImpactTime,alternate?attack.monarchColor:attack.hitColor,1);
        }
        else if(subject is CardPlaySettings play)
        {
            duration=play.TotalTime/Mathf.Max(.05f,play.speed)+.3f;float age=time*play.speed;float u=Mathf.Clamp01(age/play.RotateTime),travel=Mathf.SmoothStep(0,1,Mathf.Clamp01((age-play.RotateTime-play.HoldTime)/play.TravelTime));
            Vector2 target=play.centerOffset+new Vector2(0,enemy?play.enemyCenterYOffset:0),sz=Vector2.Lerp(play.revealSize,size,travel);float zoom=Mathf.Lerp(play.initialSizeRatio,1,Mathf.SmoothStep(0,1,u));
            var atmosphere=Graphic<CardPlayAtmosphereGraphic>("Play atmosphere",content.rect.size,target);atmosphere.Configure(play,sz,age,1,enemy);
            var im=Card("Played card",Vector2.Lerp(target,new Vector2(0,enemy?220:-220),travel),sz,u<.5f);im.rectTransform.localScale=new Vector3(Mathf.Max(.015f,Mathf.Abs(Mathf.Cos(Mathf.PI*u)))*zoom,zoom,1);im.rectTransform.localRotation=Quaternion.Euler(0,0,Mathf.Lerp(play.initialTilt,0,u));
            var light=Graphic<TurnDrawHighlightGraphic>("Play outline",sz+Vector2.one*play.glowSpread*2,im.rectTransform.anchoredPosition);light.Configure(play.outerGlowStrength,play.glowSpread,u,play.Highlight(enemy));
        }
        else if(subject is AEAttackSettings ae)
        {
            Card("Victim",Vector2.zero,size,true);var clip=ae.Clip(enemy,alternate);if(clip==null||!clip.IsValid){error="AE clip is missing on this asset.";return;}
            duration=clip.Duration/Mathf.Max(.05f,ae.effectSpeed)+.2f;var palette=ae.Colors(enemy,alternate);
            float unit=alternate?size.x*5*ae.wallWidthMultiplier/clip.sourceSize.x:size.y*ae.cardHeightMultiplier/clip.sourceSize.y;
            Vector2 extent=Vector2.Scale(clip.sourceSize*unit,alternate?ae.wallSizeMultiplier:ae.cardSizeMultiplier),offset=alternate?ae.wallOffset:ae.cardOffset;
            for(int i=0;i<3;i++){var g=Graphic<AEAttackMaskGraphic>("Slash pass "+i,extent,offset);g.Sample(clip,i,time*ae.effectSpeed,palette.At(i)*new Color(1,1,1,ae.opacity*(i==0?ae.glowOpacity:1)));g.rectTransform.localRotation=Quaternion.Euler(0,0,alternate?ae.wallAngle:ae.cardAngle);}
        }
        else if(subject is WallDestructionSettings wall)
        {
            if(!wall.IsValid){error="Wall destruction frames are missing.";return;}
            duration=(wall.frames.Length-wall.impactFrame)/Mathf.Max(1,wall.frameRate)/Mathf.Max(.05f,wall.speed)+wall.endHold;
            Vector2 extent=Vector2.Scale(wall.sourceSize*(size.y/wall.sourceCardHeight*wall.size),wall.sizeMultiplier),pos=enemy?wall.enemyOffset:wall.playerOffset;
            var bg=Graphic<WallDestructionBackdropGraphic>("Destruction gradient",extent,pos+wall.backdropOffset*size.y);bg.Configure(wall);bg.enabled=wall.backdropEnabled;
            var g=Graphic<WallDestructionGraphic>("Destruction",extent,pos);g.Sample(wall,time*wall.speed);g.enabled=wall.enabledEffect;g.rectTransform.localRotation=Quaternion.Euler(0,0,wall.angle);
        }
        else if(subject is TurnSignalSettings signal)
        {
            var frames=signal.Frames(enemy);if(frames==null||frames.Length==0){error="Turn signal frames are missing.";return;}
            duration=frames.Length/Mathf.Max(1,signal.frameRate)/Mathf.Max(.05f,signal.speed)+.2f;
            float width=content.rect.width*signal.widthRatio;var g=Graphic<RawImage>("Turn signal",new Vector2(width,width*signal.frameSize.y/signal.frameSize.x*signal.heightScale),signal.centerOffset);g.texture=frames[Mathf.Clamp((int)(time*signal.speed*signal.frameRate),0,frames.Length-1)];g.color=(enemy?signal.opponentTint:signal.playerTint)*new Color(1,1,1,signal.opacity);
        }
        else if(subject is SummonEffectSettings summon)
        {
            duration=(summon.landingDelay+summon.pulseDuration+summon.drawTravel+summon.drawFlip+summon.drawHold+summon.handTravel)/Mathf.Max(.05f,summon.speed)+.2f;
            float age=time*summon.speed;Card("Effect card",new Vector2(0,-170),size);
            var g=Graphic<SummonAbilityPulseGraphic>("Summon pulse",size+Vector2.one*300,new Vector2(0,-170));g.Circular=true;g.Configure(size,summon.pulseColor,Mathf.Clamp01((age-summon.landingDelay)/summon.pulseDuration),summon.pulseStrength,summon.pulseExpansion);
            var display=enemy?summon.enemyRevealSize:summon.playerRevealSize;Card("Drawn card",enemy?summon.enemyRevealOffset:summon.playerRevealOffset,display,age<summon.landingDelay+summon.drawTravel);
        }
        else if(subject is CardReadinessSettings ready)
        {
            duration=Mathf.Max(2,ready.preparationTransitionDuration+1);float p=Mathf.SmoothStep(0,1,Mathf.Clamp01(time/Mathf.Max(.01f,ready.preparationTransitionDuration)));
            var c=Card("Preparing card",new Vector2(0,ready.rearOffset*p),size);c.rectTransform.localScale=Vector3.one*Mathf.Lerp(1,ready.preparingScale,p);if(alternate)c.color=Color.Lerp(Color.white,Color.black,ready.restDarkness);
            var bg=Graphic<Image>("Ready badge",Vector2.one*ready.iconSize,new Vector2(size.x*.4f,size.y*.4f)+ready.iconOffset);bg.color=ready.iconBackground;
            Label("Ready mark","↑",bg.rectTransform.anchoredPosition,bg.rectTransform.sizeDelta,ready.iconSize*.7f,ready.iconColor);
        }
        else if(subject is EnemyPresentationSettings draw){DrawCard(draw.drawSize,draw.drawOffset,draw.drawTravel,draw.drawSettle,draw.drawHold,draw.drawToHand,draw.highlightColor,draw.outerGlow,draw.glowSpread,draw.shadowColor,draw.shadowStrength,draw.shadowBlur,draw.shadowOffset,true);}
        else if(subject is HandDealer dealer){DrawCard(dealer.turnDrawRevealSize*dealer.turnDrawRevealScale,dealer.turnDrawRevealOffset+Vector2.up*dealer.turnDrawRevealLift,dealer.turnDrawTravelTime,dealer.turnDrawFlipTime,dealer.turnDrawRevealHoldTime,dealer.turnDrawHandTime,dealer.turnDrawHighlightColor,dealer.turnDrawOuterGlowStrength,dealer.turnDrawGlowSpread,dealer.turnDrawFieldShadowColor,dealer.turnDrawFieldShadowStrength,dealer.turnDrawFieldShadowBlur,dealer.turnDrawFieldShadowOffset,false);}
        else if(subject is ConfirmationTheme theme){Window(theme);}
        else if(subject is AttackSelectionSettings selection){SelectionStage(selection,null);}
        else if(subject is DefenseSelectionSettings defense){SelectionStage(AttackSelectionSettings.Load(),defense);}
        else if(subject is Component component){SceneUI(component);}
        else error="This object contains no registered visual sampler. Select its visual Settings asset or UI RectTransform.";
    }
    void DrawCard(Vector2 size,Vector2 offset,float travel,float flip,float hold,float hand,Color tint,float power,float spread,Color shadow,float strength,float blur,Vector2 shadowOffset,bool hidden)
    {
        duration=travel+flip+hold+hand+.2f;float enter=Mathf.SmoothStep(0,1,Mathf.Clamp01(time/Mathf.Max(.01f,travel))),leave=Mathf.SmoothStep(0,1,Mathf.Clamp01((time-travel-flip-hold)/Mathf.Max(.01f,hand)));
        Vector2 pos=Vector2.Lerp(Vector2.Lerp(new Vector2(-content.rect.width*.38f,0),offset,enter),new Vector2(0,hidden?content.rect.height*.4f:-content.rect.height*.4f),leave);
        var sh=Graphic<TurnDrawFieldShadowGraphic>("Draw shadow",size+Vector2.one*150,pos+shadowOffset);sh.Configure(size,blur,strength,shadow);
        var card=Card("Draw",pos,size,hidden||time<travel+flip*.5f);
        var outline=Graphic<TurnDrawHighlightGraphic>("Draw glow",size+Vector2.one*spread*2,pos);outline.Configure(power,spread,time,tint);
    }
    void Guard(CardActionGlowSettings s,Vector2 cardSize)
    {
        float width=cardSize.x*s.guardBadgeSize*(alternate?1:s.guardBadgeIdleSizeMultiplier);
        Vector2 pos=-cardSize*.5f+Vector2.Scale(cardSize,s.guardBadgeInset)+Vector2.one*width*.5f;
        var ambient=Graphic<RawImage>("Badge glow",Vector2.one*width*4,pos);var shield=Graphic<RawImage>("Guard badge",Vector2.one*width,pos);shield.texture=Resources.Load<Texture2D>("TCardField/GuardBadge-Shield");
        if(ambient.material==null||ambient.material.shader.name=="UI/Default"){var shader=Resources.Load<Shader>("TCardField/GuardBadgeRipple");if(shader!=null){var m=new Material(shader){hideFlags=HideFlags.HideAndDontSave};materials.Add(m);ambient.material=m;}}
        var mat=ambient.material;if(mat==null)return;mat.SetVector("_Ripple",new Vector4(time/Mathf.Max(.2f,s.guardRipplePeriod),alternate?0:2,s.guardRippleSize,0));
        mat.SetFloat("_Strength",alternate?s.guardRippleStrength:s.guardIdleGlowStrength*Mathf.Lerp(s.guardIdleMinimum,1,(1-Mathf.Cos(time/Mathf.Max(.2f,s.guardBreathPeriod)*Mathf.PI*2))*.5f));
        mat.SetColor("_RippleColor",alternate?s.guardRippleColor:s.guardIdleGlowColor);
    }
    void SelectionStage(AttackSelectionSettings s,DefenseSelectionSettings defense)
    {
        Card("Attacker",new Vector2(0,-200),new Vector2(118,184));Card("Target",new Vector2(0,200),new Vector2(118,184),true);
        var g=Graphic<AttackSelectionGraphic>("Selection overlay",content.rect.size);var boxes=new Vector4[32];var colors=new Vector4[32];var flags=new Vector4[32];
        float sx=Screen.width/content.rect.width,sy=Screen.height/content.rect.height;
        boxes[0]=new Vector4(Screen.width*.5f,Screen.height*.5f-200*sy,118*sx,184*sy);boxes[1]=new Vector4(Screen.width*.5f,Screen.height*.5f+200*sy,118*sx,184*sy);
        colors[0]=s.attackerColor;colors[1]=alternate?s.monarchTargetColor:s.normalTargetColor;flags[0]=new Vector4(1,0,0,0);flags[1]=new Vector4(1,0,0,0);
        g.Configure(null,s,boxes,colors,flags,2,1,false);
        if(defense!=null){var col=defense.incomingRippleColor;var m=g.material;m.SetVector("_IncomingCard",boxes[0]);m.SetVector("_IncomingRipple",new Vector4(time,defense.incomingRippleStrength,defense.incomingRippleSpread,0));m.SetColor("_IncomingRippleColor",col);}
    }
    void Window(ConfirmationTheme theme)
    {
        var r=Rect("Confirmation window",theme.windowSize,theme.fieldAttackOffset);var surface=r.GetComponent<ConfirmationGlass>();if(surface==null)surface=r.gameObject.AddComponent<ConfirmationGlass>();Call(surface,"ApplyTheme");
        Label("Window title","CONFIRM",theme.fieldAttackOffset+Vector2.up*theme.windowSize.y*.28f,new Vector2(theme.windowSize.x,40),22,theme.textColor);
        Label("Window copy","Attack this card?",theme.fieldAttackOffset,new Vector2(theme.windowSize.x,60),30,theme.textColor);
        for(int i=0;i<2;i++){var pos=theme.fieldAttackOffset+new Vector2((i==0?-1:1)*(theme.buttonSize.x*.5f+6),-theme.windowSize.y*.3f);var b=Rect("Choice "+i,theme.buttonSize,pos);var image=b.GetComponent<ConfirmationGlass>();if(image==null)image=b.gameObject.AddComponent<ConfirmationGlass>();Set(image,"isButton",true);Set(image,"primary",i==1);Call(image,"ApplyTheme");Label("Choice copy "+i,i==0?"Cancel":"Confirm",pos,theme.buttonSize,20,theme.buttonTextColor);}
    }
    void SceneUI(Component component)
    {
        var original=component is RectTransform rt?rt:component.GetComponent<RectTransform>();
        if(original==null){error="Select a visual Settings asset or UI RectTransform. Gameplay controllers are not executed in edit mode.";return;}
        var corners=new Vector3[4];original.GetWorldCorners(corners);
        var originalCanvas=original.GetComponentInParent<Canvas>();
        Camera camera=originalCanvas!=null&&originalCanvas.renderMode!=RenderMode.ScreenSpaceOverlay?originalCanvas.worldCamera:null;
        Vector2 lo=RectTransformUtility.WorldToScreenPoint(camera,corners[0]),hi=lo;
        foreach(var c in corners){var point=RectTransformUtility.WorldToScreenPoint(camera,c);lo=Vector2.Min(lo,point);hi=Vector2.Max(hi,point);}
        RectTransformUtility.ScreenPointToLocalPointInRectangle(content,lo,null,out var a);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(content,hi,null,out var b);
        var root=Rect("UI object",b-a,(a+b)*.5f);CopyUI(original,root,"UI");
    }
    void CopyUI(RectTransform original,RectTransform copy,string path)
    {
        foreach(var image in original.GetComponents<Graphic>())
        {
            if(!(image is Image)&&!(image is RawImage)&&!(image is Text)&&!(image is TextMeshProUGUI))continue;
            var g=copy.GetComponent(image.GetType()) as Graphic;if(g==null)g=copy.gameObject.AddComponent(image.GetType()) as Graphic;
            EditorUtility.CopySerialized(image,g);g.raycastTarget=false;
        }
        for(int i=0;i<original.childCount;i++)if(original.GetChild(i) is RectTransform child)
        {
            var r=Rect(path+"/"+i,child.sizeDelta,child.anchoredPosition,copy);r.anchorMin=child.anchorMin;r.anchorMax=child.anchorMax;r.pivot=child.pivot;r.localRotation=child.localRotation;r.localScale=child.localScale;CopyUI(child,r,path+"/"+i);
        }
    }
    T Value<T>(object owner,string name,T fallback)
    {if(owner==null)return fallback;var f=owner.GetType().GetField(name,Any);return f!=null&&f.GetValue(owner) is T v?v:fallback;}
    void Extra()
    {
        duration=4;
        if(extra==1)
        {
            var settings=subject as AttackSelectionSettings??AttackSelectionSettings.Load();Card("Sword target",Vector2.zero,new Vector2(118,184));
            int frame=(int)(Mathf.Repeat(time*settings.confirmationSwordSpeed,4.8f)*25);var tex=Resources.Load<Texture2D>("TCardSwordConfirmation/Sword"+(frame/40));
            float scale=184*settings.confirmationSwordScale*settings.confirmationFieldSwordScale/247;Vector2 insertion=new Vector2(84.8f,65.6f),sz=new Vector2(256,352);
            var g=Graphic<RawImage>("Sword",sz*scale,(sz*.5f-insertion)*scale+Vector2.Scale(new Vector2(118,184),settings.confirmationSwordPoint-Vector2.one*.5f));g.texture=tex;int tile=frame%40;g.uvRect=new Rect(tile%8/8f,(4-tile/8)/5f,1/8f,1/5f);
        }
        else if(extra==2)
        {
            var settings=subject as AttackSelectionSettings??AttackSelectionSettings.Load();Card("Monarch target",Vector2.zero,new Vector2(118,184),true);
            var image=Graphic<RawImage>("Monarch corners",new Vector2(118,184)*settings.monarchWallOrnamentScale+Vector2.one*settings.monarchWallOrnamentGap*2);image.texture=Resources.Load<Texture2D>("TCardField/MonarchWallOrnament");image.color=settings.monarchWallOrnamentTint;
        }
        else if(extra==3)
        {
            duration=49f/60+.3f;Card("Discard pile",Vector2.zero,new Vector2(118,184));
            var g=Graphic<RawImage>("Discard arrival",new Vector2(640,780)*(118*.76f/164));g.texture=Resources.Load<Texture2D>("TCardField/DiscardArrival");int frame=Mathf.Clamp((int)(time*60),0,48);g.uvRect=new Rect(frame%7/7f,(6-frame/7)/7f,1/7f,1/7f);
        }
        else if(extra==4)Raise(subject);
        else if(extra==5)ReverseCheck(subject);
        else if(extra==6)
        {
            var theme=subject as ConfirmationTheme??ConfirmationTheme.Load();var rect=Rect("End Turn surface",new Vector2(134,44));var surface=rect.GetComponent<ConfirmationGlass>();if(surface==null)surface=rect.gameObject.AddComponent<ConfirmationGlass>();Call(surface,"ApplyTheme");Label("End Turn text","End Turn",Vector2.zero,rect.sizeDelta,14,theme.textColor);
        }
    }
    void Raise(object source)
    {
        float size=Value(source,"diamondSize",40f),gap=Value(source,"rightGap",10f),hgap=Value(source,"horizontalGap",10f),seconds=Value(source,"extinguishDuration",1.6f);
        duration=8;Card("Raise deck",Vector2.zero,new Vector2(118,184),true);
        float raw=size/.60f,step=size+hgap,center=(59+gap+(raw+step)*.5f)*(enemy?-1:1);
        for(int i=0;i<2;i++)
        {
            var g=Graphic<RawImage>("Raise mark "+i,Vector2.one*raw,new Vector2(center+(i-.5f)*step,0));
            bool spent=alternate&&i==1;
            g.texture=Resources.Load<Texture2D>("TCardRaiseCounter/"+(spent?"Pulse":"Rim"));
            g.uvRect=RaiseCounterPresentation.FrameUV(spent?RaiseCounterPresentation.SpentFrame(time,seconds):RaiseCounterPresentation.IdleFrame(time),!spent);
        }
    }
    void ReverseCheck(object source)
    {
        var size=Value(source,"windowSize",new Vector2(575,456));var pos=Value(source,"windowOffset",Vector2.zero);float speed=Value(source,"glowSpeed",1f);var tint=Value(source,"glowTint",Color.white);
        var r=Rect("Card check window",size,pos);var surface=r.GetComponent<ConfirmationGlass>();if(surface==null)surface=r.gameObject.AddComponent<ConfirmationGlass>();Call(surface,"ApplyTheme");
        Label("Card check title","CARD CHECK",pos+Vector2.up*size.y*.4f,new Vector2(size.x,50),28,ConfirmationTheme.Load().textColor);
        for(int i=0;i<2;i++){var cp=pos+Vector2.right*((i-.5f)*170);int f=(int)(Mathf.Repeat(time*speed,78f/30)*30);var g=Graphic<RawImage>("Reverse glow "+i,new Vector2(210,310),cp);g.texture=Resources.Load<Texture2D>("TCardReverseCheck/Glow"+(f/40));int tile=f%40;g.uvRect=new Rect(tile%5/5f,(7-tile/5)/8f,1/5f,1/8f);g.color=tint;Card("Check card "+i,cp,new Vector2(130,200));Label("Reverse tag "+i,"REVERSE",cp+Vector2.down*125,new Vector2(170,40),26,Value(source,"cueTint",new Color(1,.86f,.55f)));}
    }
    static void Set(object target,string name,object value){target.GetType().GetField(name,Any)?.SetValue(target,value);}
    static object Call(object target,string name,params object[] args)=>target.GetType().GetMethod(name,Any)?.Invoke(target,args);
    void Clear()
    {
        // Some runtime Graphics use Destroy in OnDestroy. Release their private
        // owned materials first so this editor stage never uses deferred Destroy.
        if(stage!=null)
        {
            foreach(var c in stage.GetComponentsInChildren<Component>(true))if(c!=null)
            for(Type type=c.GetType();type!=null&&type.Assembly==typeof(CoinTossGraphic).Assembly;type=type.BaseType)
            foreach(var field in type.GetFields(Any))if(!field.IsStatic&&typeof(Material).IsAssignableFrom(field.FieldType))
            {var m=field.GetValue(c) as Material;if(m!=null&&!EditorUtility.IsPersistent(m)){field.SetValue(c,null);DestroyImmediate(m);}}
            foreach(var v in stage.GetComponentsInChildren<LiquidResourceView>(true))
            {
                var f=v.GetType().GetField("runtimeFont",Any)?.GetValue(v) as TMP_FontAsset;
                if(f!=null){foreach(var a in f.atlasTextures)if(a!=null&&!EditorUtility.IsPersistent(a))temporary.Add(a);if(f.material!=null&&!EditorUtility.IsPersistent(f.material))temporary.Add(f.material);}
            }
            DestroyImmediate(stage);
        }
        if(coinResultMaterial!=null){DestroyImmediate(coinResultMaterial);coinResultMaterial=null;}
        foreach(var m in materials)if(m!=null)DestroyImmediate(m);materials.Clear();
        foreach(var obj in temporary)if(obj!=null&&!EditorUtility.IsPersistent(obj))DestroyImmediate(obj);temporary.Clear();
        stage=null;content=null;canvasRect=null;items.Clear();liquid=null;shuffle=null;font=null;
    }
    [MenuItem("Tools/T-card/Validate Live Visual Preview %#F5",false,0)]
    static void ValidatePreview()
    {
        string folder="C:/Users/misak/Documents/Codex/2026-10-23/new-chat/work/coin-edit-mode-preview";
        System.IO.Directory.CreateDirectory(folder);
        var reports=new List<string>();var w=CreateInstance<TCardVisualPreview>();w.follow=false;w.visible=true;
        bool dirty=UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene().isDirty;
        int matched=0;var assets=new List<string>();
        foreach(var guid in AssetDatabase.FindAssets("t:ScriptableObject",new[]{"Assets/Resources"}))
        {
            var path=AssetDatabase.GUIDToAssetPath(guid);
            if((path.EndsWith("Settings.asset")||path.EndsWith("Theme.asset"))&&!path.Contains("DOTween"))assets.Add(path);
        }
        try
        {
            foreach(var path in assets)
            {
                var value=AssetDatabase.LoadMainAssetAtPath(path);w.SetSubject(value);w.time=.45f;w.Refresh();
                if(w.error!=null)throw new Exception(path+": "+w.error);
                if(w.stage==null||w.stage.GetComponentsInChildren<Graphic>(true).Length==0)throw new Exception(path+": no graphics created");
                w.enemy=true;w.alternate=true;w.time=.8f;w.Refresh();
                if(w.error!=null)throw new Exception(path+" alternate: "+w.error);
                w.enemy=w.alternate=false;reports.Add("PASS "+path);matched++;
            }
            w.SetSubject(AttackSelectionSettings.Load());
            for(int mode=1;mode<=6;mode++){w.extra=mode;w.time=.3f;w.Refresh();if(w.error!=null)throw new Exception("Additional visual "+mode+": "+w.error);reports.Add("PASS additional visual "+mode);}
            w.extra=0;
            var asset=Resources.Load<CoinTossSettings>("TCardCoin/CoinTossSettings");var clone=Instantiate(asset);clone.hideFlags=HideFlags.HideAndDontSave;
            try
            {
                w.SetSubject(clone);w.time=.2f;w.Refresh();var graphic=w.items["Coin"].GetComponent<CoinTossGraphic>();float initial=graphic.material.GetVector("_Pose").z;
                clone.overallScale*=1.2f;clone.reflectionStrength=.37f;w.Refresh();
                if(Mathf.Abs(graphic.material.GetVector("_Pose").z/initial-1.2f)>.001f)throw new Exception("Stopped size edit not reflected");
                if(Mathf.Abs(graphic.material.GetVector("_Reflection").x-.37f)>.001f)throw new Exception("Stopped reflection edit not reflected");
                reports.Add("PASS paused Inspector edits update actual coin material without entering Play Mode");
            }
            finally{w.Clear();DestroyImmediate(clone);}
            if(Application.isPlaying)throw new Exception("Validation entered Play Mode");
            if(UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene().isDirty!=dirty)throw new Exception("Preview changed scene dirty state");
            reports.Add("PASS cleanup, no Play Mode, no scene dirty changes; "+matched+" settings assets sampled");
            System.IO.File.WriteAllLines(folder+"/result.txt",reports);Debug.Log("[T-card] Live Visual Preview PASS: "+matched+" assets.");
        }
        catch(Exception e){reports.Add("FAIL "+e);System.IO.File.WriteAllLines(folder+"/result.txt",reports);Debug.LogException(e);}
        finally{w.Clear();DestroyImmediate(w);}
    }

}
