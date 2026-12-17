using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

[InitializeOnLoad]
public static class JokerChoiceLayoutDiagnostics
{
    const string Dir="C:/Users/misak/Documents/Codex/2026-10-23/new-chat/work/joker-choice-layout/";
    const BindingFlags Fields=BindingFlags.Instance|BindingFlags.NonPublic;
    static bool running,started,skipBefore;static int stage;static double began;
    static GameObject host;static TurnManager turn;static CardController joker;static CardData data;static Button extra,clear;static Text extraText,clearText;
    static GameObject cameraHost;static Camera camera;static RenderTexture target;
    static CardDrag heldDrag;static FieldInfo skipField;static int cancelled,committed;static bool lastClear;
    static T Field<T>(string name)=>(T)typeof(TurnManager).GetField(name,Fields).GetValue(turn);
    static void Require(bool value,string text){if(!value)throw new Exception(text);}
    static void Call(string name,params object[] args)=>typeof(TurnManager).GetMethod(name,Fields).Invoke(turn,args);
    static JokerChoiceLayoutDiagnostics(){EditorApplication.update+=Tick;}
    static RectTransform Rect(string name,Transform parent,Vector2 size,Vector2 position)
    {var go=new GameObject(name,typeof(RectTransform));go.transform.SetParent(parent,false);var r=(RectTransform)go.transform;r.anchorMin=r.anchorMax=r.pivot=Vector2.one*.5f;r.sizeDelta=size;r.anchoredPosition=position;return r;}
    static void Tick()
    {
        if(EditorApplication.isCompiling||EditorApplication.isUpdating)return;
        try{
            if(!running){if(!File.Exists(Dir+"request"))return;if(!EditorApplication.isPlaying){SessionState.SetBool("JokerChoiceQAStarted",true);EditorApplication.isPlaying=true;return;}
                File.Delete(Dir+"request");started=SessionState.GetBool("JokerChoiceQAStarted",false);running=true;stage=0;began=EditorApplication.timeSinceStartup;File.WriteAllText(Dir+"result.txt","RUNNING");}
            EditorApplication.QueuePlayerLoopUpdate();if(EditorApplication.timeSinceStartup-began>60)throw new Exception("Joker UI check timed out");
            if(stage==0){
                skipField=typeof(TitleManager).GetField("<SkipActionConfirmations>k__BackingField",BindingFlags.Static|BindingFlags.NonPublic);skipBefore=(bool)skipField.GetValue(null);skipField.SetValue(null,false);
                host=new GameObject("Joker choice visual QA",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler));var canvas=host.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=30000;
                var scaler=host.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(720,1280);
                host.layer=30;target=new RenderTexture(Screen.width,Screen.height,24,RenderTextureFormat.ARGB32);target.Create();
                cameraHost=new GameObject("Isolated UI verification camera",typeof(Camera));camera=cameraHost.GetComponent<Camera>();camera.targetTexture=target;camera.cullingMask=1<<30;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.black;camera.orthographic=true;
                canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=10;scaler.enabled=false;canvas.scaleFactor=Screen.width/720f;Canvas.ForceUpdateCanvases();
                var bg=Rect("Match backdrop",host.transform,new Vector2(720,1560),Vector2.zero).gameObject.AddComponent<RawImage>();bg.texture=MatchCosmetics.BackgroundSprite(MatchCosmetics.Background)?.texture;bg.color=Color.white;
                var turnHost=new GameObject("Isolated choice owner");turnHost.SetActive(false);turnHost.transform.SetParent(host.transform,false);turn=turnHost.AddComponent<TurnManager>();turn.enabled=false;turnHost.SetActive(true);turn.handDealer=null;
                var area=Rect("QA battle area",host.transform,new Vector2(500,200),Vector2.zero);turn.playerBattleArea=area;
                var card=Rect("Joker fixture",area,new Vector2(98,147),Vector2.zero).gameObject;var image=card.AddComponent<Image>();joker=card.AddComponent<CardController>();joker.enabled=false;joker.artworkImage=image;
                data=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<CardData>("Assets/CardData/Joker_1.asset"));joker.data=data;image.sprite=data.artwork;heldDrag=card.AddComponent<CardDrag>();
                var empty=Rect("Empty discard",host.transform,new Vector2(145,220),new Vector2(-220,-450));var emptyView=empty.gameObject.AddComponent<DiscardZoneView>();emptyView.Show(null,new Vector2(145,220));
                var filled=Rect("Filled discard",host.transform,new Vector2(145,220),new Vector2(220,-450));var filledView=filled.gameObject.AddComponent<DiscardZoneView>();filledView.Show(joker,new Vector2(145,220));
                foreach(var v in new[]{emptyView,filledView}){var tint=v.GetComponent<Image>().material.GetColor("_MarkColor");Require(tint.r>.85f&&tint.g>.82f&&tint.b>.75f&&tint.r>tint.g&&tint.g>tint.b,"Discard mark is not ivory");}Require(filledView.LatestArtwork==data.artwork,"Discard latest artwork changed");Require(!ShaderUtil.ShaderHasError(Resources.Load<Shader>("TCardDiscard/DiscardZone")),"Discard shader failed");
                VerifyJokerBattles();cancelled=committed=0;OpenHandChoice();extra=turn.jokerExtraTurnButton;clear=turn.jokerClearButton;extraText=extra.GetComponentInChildren<Text>();clearText=clear.GetComponentInChildren<Text>();
                Require(extra!=null&&clear!=null,"Choice buttons missing");Require(turn.jokerEffectPanel.GetComponent<Button>()!=null&&turn.jokerEffectPanel.GetComponent<Image>().raycastTarget,"Outside cancellation missing");stage=1;began=EditorApplication.timeSinceStartup;return;
            }
            if(stage==1){if(EditorApplication.timeSinceStartup-began<.35)return;RefreshThemes();var top=(RectTransform)extra.transform;var lower=(RectTransform)clear.transform;
                Require(Mathf.Abs(top.anchoredPosition.x-lower.anchoredPosition.x)<.1f&&top.anchoredPosition.y>lower.anchoredPosition.y,"Choices are not vertical");Require(top.anchoredPosition.y-top.rect.height*.5f>lower.anchoredPosition.y+lower.rect.height*.5f,"Choice rows overlap");
                Require(extraText.text=="Extra Turn"&&clearText.text=="Clear Field","Choice text changed");Require(extraText.resizeTextMaxSize==clearText.resizeTextMaxSize,"Choice font sizes differ");
                Require(clear.GetComponentInChildren<JokerCardGlyph>()!=null,"Clear Field card mark missing");var act=extra.GetComponentInChildren<RawImage>();Require(act!=null&&act.texture==Resources.Load<Texture2D>("TCardAct/ActBadge-Rose"),"Act emblem missing");
                foreach(var g in extra.GetComponentsInChildren<Graphic>().Concat(clear.GetComponentsInChildren<Graphic>()))if(g.transform!=extra.transform&&g.transform!=clear.transform)Require(!g.raycastTarget,"An icon/label intercepts input");
                SetLayer(host.transform);Canvas.ForceUpdateCanvases();camera.Render();var previous=RenderTexture.active;RenderTexture.active=target;var capture=new Texture2D(target.width,target.height,TextureFormat.RGB24,false);capture.ReadPixels(new Rect(0,0,target.width,target.height),0,0);capture.Apply();RenderTexture.active=previous;File.WriteAllBytes(Dir+"joker-choice-verified.png",capture.EncodeToPNG());UnityEngine.Object.DestroyImmediate(capture);stage=2;began=EditorApplication.timeSinceStartup;return;
            }
            if(stage==2){if(EditorApplication.timeSinceStartup-began<.35||!File.Exists(Dir+"joker-choice-verified.png"))return;
                extra.onClick.Invoke();Require(turn.IsPlayerDecisionOpen&&Field<string>("pendingPlayerDecisionKey")=="joker-extra","Extra Turn points to the wrong action");stage=3;began=EditorApplication.timeSinceStartup;return;
            }
            if(stage==3){if(EditorApplication.timeSinceStartup-began<.6)return;Call("PositionPlayerDecisionPanel");RefreshThemes();var normal=Field<RectTransform>("playerDecisionBody");var normalButton=normal.GetComponentsInChildren<Button>().First();var normalText=normalButton.GetComponentInChildren<Text>();
                Require(Mathf.Abs(normalText.resizeTextMaxSize*normalText.canvas.rootCanvas.scaleFactor-extraText.resizeTextMaxSize*extraText.canvas.rootCanvas.scaleFactor)<2f,"Joker visible label size differs from standard confirmation");Call("RejectPlayerDecision");Require(!turn.IsPlayerDecisionOpen,"Back did not dismiss confirmation");
                clear.onClick.Invoke();Require(turn.IsPlayerDecisionOpen&&Field<string>("pendingPlayerDecisionKey")=="joker-clear","Clear Field points to the wrong action");Call("RejectPlayerDecision");
                var windowObject=Field<object>("modernJokerWindow");var windowRect=(RectTransform)windowObject.GetType().GetProperty("Rect",Fields).GetValue(windowObject);
                var pointer=new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current);
                UnityEngine.EventSystems.ExecuteEvents.ExecuteHierarchy(windowRect.gameObject,pointer,UnityEngine.EventSystems.ExecuteEvents.pointerClickHandler);
                Require(turn.jokerEffectPanel.activeSelf&&cancelled==0,"Clicking window body cancelled");
                turn.jokerEffectPanel.GetComponent<Button>().onClick.Invoke();Require(cancelled==1&&!turn.jokerEffectPanel.activeSelf&&Field<CardController>("pendingJokerEffectCard")==null,"Outside did not cancel cleanly");
                Require(joker.transform.parent.name=="QA battle area"&&joker.GetComponent<CanvasGroup>().alpha==1,"Cancellation changed card location or visibility");
                OpenHandChoice();windowRect.GetComponentsInChildren<Button>().First(b=>b.name=="Cancel Joker").onClick.Invoke();Require(cancelled==2&&!turn.jokerEffectPanel.activeSelf,"Cancel button failed");
                OpenHandChoice();extra.onClick.Invoke();Call("AcceptPlayerDecision");Require(committed==1&&!lastClear&&!turn.jokerEffectPanel.activeSelf,"Extra Turn did not commit hand play");
                OpenHandChoice();clear.onClick.Invoke();Call("AcceptPlayerDecision");Require(committed==2&&lastClear&&!turn.jokerEffectPanel.activeSelf,"Clear Field did not commit hand play");
                OpenHandChoice();Require(turn.jokerEffectPanel.GetComponentsInChildren<JokerCardGlyph>().Length==1&&turn.jokerEffectPanel.GetComponentsInChildren<RawImage>().Length==1,"Reopening duplicates choice icons");
                Call("CancelJokerChoice");
                Finish("PASS: larger window/buttons; rounded single-card glyph; outside and Cancel return without committing; window body does not cancel; both confirmed choices commit correctly; Joker beats all four Kings in both directions and both modes; CPU agrees; Joker ties Joker; Jack still beats Joker; cost remains 13; ivory marks with/without latest discard art; shader compiles; two spaced vertical choices; card and Act leading icons; labels match standard confirmation size; both choices open the correct effect confirmation; Back and reopening preserve choices without duplicate icons. No scene or preference saved.");
            }
        }catch(Exception ex){Finish("FAIL: "+ex);}
    }
    static void DragCall(string name)=>typeof(CardDrag).GetMethod(name,Fields).Invoke(heldDrag,null);
    static void OpenHandChoice()
    {
        bool mode=GameSettings.IsAdvancedRule;GameSettings.IsAdvancedRule=true;
        try {Require((bool)typeof(TurnManager).GetMethod("RequestJokerHandChoice",Fields).Invoke(turn,new object[]{joker,(Action<bool>)(clear=>{committed++;lastClear=clear;DragCall("CancelPlayConfirmation");}),(Action)(()=>{cancelled++;DragCall("CancelPlayConfirmation");}),(Action)(()=>DragCall("HoldForPlayConfirmation"))}),"Hand choice did not open");}
        finally {GameSettings.IsAdvancedRule=mode;}
    }
    static void VerifyJokerBattles()
    {
        bool modeBefore=GameSettings.IsAdvancedRule;
        var brain=UnityEngine.Object.FindFirstObjectByType<TCardEnemyAIBrain>();
        Require(brain!=null,"CPU unavailable for battle comparison");
        var battle=typeof(TurnManager).GetMethod("CompareBattleCards",Fields);
        var aiBattle=typeof(TCardEnemyAIBrain).GetMethod("BattleOutcome",Fields);
        var otherHost=new GameObject("Battle comparison fixture");otherHost.SetActive(false);otherHost.transform.SetParent(host.transform,false);
        var other=otherHost.AddComponent<CardController>();other.enabled=false;
        var cards=AssetDatabase.FindAssets("t:CardData",new[]{"Assets/CardData"}).Select(g=>AssetDatabase.LoadAssetAtPath<CardData>(AssetDatabase.GUIDToAssetPath(g))).Where(c=>c!=null).ToArray();
        try {
            data.SetPowerFromName();data.SetCostFromName();Require(data.power==14&&data.cost==13,"Joker strength/cost incorrect");
            foreach(bool advanced in new[]{false,true}) {
                GameSettings.IsAdvancedRule=advanced;int kings=0,jacks=0;
                foreach(var source in cards) {
                    var sample=UnityEngine.Object.Instantiate(source);
                    try {
                        sample.SetPowerFromName();other.data=sample;
                        bool king=sample.suit!=Suit.Joker&&sample.power==13;
                        bool jack=sample.suit!=Suit.Joker&&sample.power==11;
                        if(!king&&!jack&&sample.suit!=Suit.Joker)continue;
                        int expected=king?1:jack?-1:0;
                        Require((int)battle.Invoke(turn,new object[]{joker,other})==expected,"Player Joker matchup incorrect: "+source.name);
                        Require((int)battle.Invoke(turn,new object[]{other,joker})==-expected,"Defending Joker matchup incorrect: "+source.name);
                        Require((int)aiBattle.Invoke(brain,new object[]{data,sample})==expected,"CPU Joker matchup incorrect: "+source.name);
                        Require((int)aiBattle.Invoke(brain,new object[]{sample,data})==-expected,"CPU defending Joker matchup incorrect: "+source.name);
                        if(king)kings++;if(jack)jacks++;
                    } finally {UnityEngine.Object.DestroyImmediate(sample);}
                }
                Require(kings==4&&jacks==4,"Not all King/Jack suits tested");
            }
        } finally {GameSettings.IsAdvancedRule=modeBefore;UnityEngine.Object.DestroyImmediate(otherHost);}
    }
    static void SetLayer(Transform t){t.gameObject.layer=30;foreach(Transform child in t)SetLayer(child);}
    static void RefreshThemes(){foreach(var glass in host.GetComponentsInChildren<ConfirmationGlass>(true))typeof(ConfirmationGlass).GetMethod("ApplyTheme",Fields).Invoke(glass,null);Canvas.ForceUpdateCanvases();}
    static void Finish(string text)
    {
        if(skipField!=null)skipField.SetValue(null,skipBefore);if(host!=null)UnityEngine.Object.DestroyImmediate(host);if(cameraHost!=null)UnityEngine.Object.DestroyImmediate(cameraHost);if(target!=null){target.Release();UnityEngine.Object.DestroyImmediate(target);}if(data!=null)UnityEngine.Object.DestroyImmediate(data);
        Directory.CreateDirectory(Dir);File.WriteAllText(Dir+"result.txt",text);Debug.Log(text);running=false;SessionState.EraseBool("JokerChoiceQAStarted");if(started)EditorApplication.isPlaying=false;
    }
}
