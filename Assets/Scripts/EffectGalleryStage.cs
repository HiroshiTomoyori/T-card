using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

// An isolated visual stage. It never creates a match or changes cosmetic preferences.
public sealed class EffectGalleryStage:MonoBehaviour
{
 public static readonly string[] Effects={"Match / FACE OFF","Turn / Your Turn","Turn / Opponent Turn","Turn / Extra Turn","Turn / Opponent Extra Turn","Coin / First","Coin / Second","Card / Swift Play","Card / Guard Intercept","Card / Petal Destruction","Wall / Destruction","Attack / Slash","Attack / Monarch Slash","Attack / Monarch Cross","Wall / King Landing","Input / Tap Ripple","Ace / Target Selection","Ace / Crimson Afterglow Dissolve","Icon / Reverse","Icon / Monarch","Icon / Swift","Icon / Act","Icon / Guard","Timer / Countdown and Warning","Resource / Liquid","Resource / Charge","Resource / Target","Card / Action Glow","Card / Guard Glow","Card / Draw Highlight","Field / Drop Highlight","Field / Raise Target","Opening / Deck Shuffle","Nine / Player Siren Mist","Nine / Opponent Siren Mist","Summon / Ability Ripple","Card / Play Atmosphere","Monarch / Wall Target Ornament","Battle / Impact Flash","Result / Victory","Result / Defeat","Card / Reverse Play","Card / Royal Raise Play","Input / Ivory Violet Shared Ripple","Nine / Rest Shadow"};
 public int Selection {get;private set;}=-1;
 public float Clock {get;private set;}
 public float Duration {get;private set;}=3;
 public float Speed=1;
 public bool Paused,Loop=true;
 public string Error {get;private set;}
 Canvas canvas;RectTransform stage;RawImage backdrop;AspectRatioFitter bgFit;VideoPlayer video;RenderTexture videoTarget;
 Action<float> sample;
 Material ownedMaterial;GameObject sampleRoot;
 Sprite cardSprite;
 Texture backgroundTexture;
 void Awake()
 {
  var cam=new GameObject("Preview camera",typeof(Camera),typeof(AudioListener));cam.transform.SetParent(transform);cam.GetComponent<Camera>().clearFlags=CameraClearFlags.SolidColor;cam.GetComponent<Camera>().backgroundColor=Color.black;
  var go=new GameObject("Preview Canvas",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler));go.transform.SetParent(transform,false);canvas=go.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;
  var scaler=go.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(900,1950);scaler.matchWidthOrHeight=.5f;
  backdrop=Rect("Background",go.transform,new Vector2(900,1950)).gameObject.AddComponent<RawImage>();bgFit=backdrop.gameObject.AddComponent<AspectRatioFitter>();
  stage=Rect("Effect Stage",go.transform,Vector2.zero);stage.anchorMin=Vector2.zero;stage.anchorMax=Vector2.one;stage.offsetMin=stage.offsetMax=Vector2.zero;
  cardSprite=MatchCosmetics.BackSprite(MatchCosmetics.Back);SetBackground(MatchCosmetics.BackgroundSprite(MatchCosmetics.Background)?.texture,null,Color.black,true);Select(3);
 }
 public void SetBackground(Texture texture,VideoClip clip,Color color,bool fill)
 {
  if(video!=null){video.Stop();Destroy(video);video=null;}if(videoTarget!=null){videoTarget.Release();Destroy(videoTarget);videoTarget=null;}
  backgroundTexture=texture;backdrop.color=texture!=null||clip!=null?Color.white:color;backdrop.texture=texture;
  if(clip!=null){video=gameObject.AddComponent<VideoPlayer>();video.playOnAwake=false;video.isLooping=true;video.audioOutputMode=VideoAudioOutputMode.None;video.timeUpdateMode=VideoTimeUpdateMode.UnscaledGameTime;video.clip=clip;video.playbackSpeed=1f;videoTarget=new RenderTexture(Mathf.Max(16,(int)clip.width),Mathf.Max(16,(int)clip.height),0);videoTarget.Create();video.targetTexture=videoTarget;video.renderMode=VideoRenderMode.RenderTexture;backdrop.texture=videoTarget;video.Play();}
  var tex=backdrop.texture;bgFit.aspectMode=tex==null?AspectRatioFitter.AspectMode.None:fill?AspectRatioFitter.AspectMode.EnvelopeParent:AspectRatioFitter.AspectMode.FitInParent;bgFit.aspectRatio=tex!=null?(float)tex.width/tex.height:900f/1950;
  if(tex==null){var br=backdrop.rectTransform;br.anchorMin=Vector2.zero;br.anchorMax=Vector2.one;br.offsetMin=br.offsetMax=Vector2.zero;}
 }
 public void Select(int index)
 {
  if(stage==null)return;Selection=Mathf.Clamp(index,0,Effects.Length-1);Clock=0;Error=null;sample=null;
  foreach(Transform child in canvas.transform)if(child!=stage&&child!=backdrop.transform){child.gameObject.SetActive(false);Destroy(child.gameObject);}
  foreach(Transform child in stage){child.gameObject.SetActive(false);Destroy(child.gameObject);}if(ownedMaterial!=null){Destroy(ownedMaterial);ownedMaterial=null;}
  sampleRoot=new GameObject("Current preview",typeof(RectTransform));sampleRoot.transform.SetParent(stage,false);var root=(RectTransform)sampleRoot.transform;root.anchorMin=Vector2.zero;root.anchorMax=Vector2.one;root.offsetMin=root.offsetMax=Vector2.zero;
  try{Build(root);sample?.Invoke(0);}catch(Exception e){Error=e.Message;Debug.LogException(e,this);}
 }
 public void Seek(float t){Clock=Mathf.Clamp(t,0,Duration);try{sample?.Invoke(Clock);}catch(Exception e){Error=e.Message;}}
 void Update(){if(sample==null||Error!=null||Paused)return;Clock+=Time.unscaledDeltaTime*Speed;if(Clock>Duration){if(Loop)Clock=Mathf.Repeat(Clock,Duration+.5f);else Clock=Duration;}try{sample(Mathf.Min(Clock,Duration));}catch(Exception e){Error=e.Message;Debug.LogException(e,this);}}
 static RectTransform Rect(string name,Transform parent,Vector2 size){var go=new GameObject(name,typeof(RectTransform));go.transform.SetParent(parent,false);var r=(RectTransform)go.transform;r.anchorMin=r.anchorMax=r.pivot=Vector2.one*.5f;r.sizeDelta=size;return r;}
 T Graphic<T>(Transform parent,Vector2 size)where T:Graphic{var go=Rect(typeof(T).Name,parent,size).gameObject;go.AddComponent<CanvasRenderer>();return go.AddComponent<T>();}
 Image Card(Transform parent){var i=Graphic<Image>(parent,new Vector2(230,352));i.sprite=cardSprite;i.raycastTarget=false;CardFaceFit.Ensure(i);return i;}
 RawImage Raw(Transform parent,Vector2 size)=>Graphic<RawImage>(parent,size);
 void Atlas(RawImage image,string prefix,int frame,int cols,int rows,int tileX,int tileY,int pitchX,int pitchY)
 {int cells=cols*rows,cell=frame%cells;var tex=Resources.Load<Texture2D>(prefix+(frame/cells).ToString("00"));if(tex==null)tex=Resources.Load<Texture2D>(prefix+(frame/cells));if(tex==null)throw new InvalidOperationException("Missing atlas: "+prefix+(frame/cells));image.texture=tex;image.uvRect=new Rect(((cell%cols)*pitchX+2f)/tex.width,((rows-1-cell/cols)*pitchY+2f)/tex.height,(float)tileX/tex.width,(float)tileY/tex.height);}
 void Build(RectTransform root)
 {
  int id=Selection;Duration=4;
  if(id==43){var wave=SharedIvoryRipple.Create(root);Duration=.85f;sample=t=>wave.Sample(t/Duration,Vector2.one*550);return;}
  if(id==42){var view=root.gameObject.AddComponent<RoyalRaiseGalleryView>();view.Initialize(cardSprite);Duration=RoyalRaiseVisual.Duration;sample=t=>view.Sample(t);return;}
  if(id==41){var view=root.gameObject.AddComponent<ReversePlayGalleryView>();view.Initialize(cardSprite);Duration=ReversePlaySettings.Load().Duration;sample=view.Sample;return;}
  if(id==0||id==3||id==4||id==39||id==40){var host=Rect("Typography owner",root,Vector2.zero).gameObject.AddComponent<GameStartLogoAnimator>();host.isExtraTurn=id!=0;if(id!=0){host.holdReduction=0;host.showTime=1.8f;host.lettering=id==4?new Color(1,.79f,.84f):new Color(1,.89f,.59f);host.widthRatio=1.06f;}
   if(id==3||id==4)ExtraTurnPresentation.Configure(host,id==4);if(id==39||id==40)ResultTitlePresentation.Configure(host,id==39);var fx=FaceOffPresentation.Create(host);Duration=host.Duration;sample=t=>fx.Show(t,Duration);return;}
  if(id==1||id==2){var s=TurnSignalSettings.Load();var frames=s.Frames(id==2);Duration=frames.Length/s.frameRate;var raw=Raw(root,new Vector2(900*s.widthRatio,200*s.heightScale*s.widthRatio));raw.rectTransform.anchoredPosition=s.centerOffset;ownedMaterial=new Material(Resources.Load<Shader>("TCardTurnSignals/TurnSignalTagReplacement"));raw.material=ownedMaterial;
   var label=Graphic<Text>(raw.transform,new Vector2(150,40));label.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");label.text="TURN 1";label.fontSize=14;label.alignment=TextAnchor.MiddleRight;label.rectTransform.anchoredPosition=new Vector2(310,65);
   sample=t=>{int n=Mathf.Min(frames.Length-1,Mathf.FloorToInt(t*s.frameRate));raw.texture=frames[n];raw.enabled=frames[n]!=null;label.enabled=raw.enabled;raw.color=id==2?s.opponentTint:s.playerTint;label.color=new Color(.52f,.52f,.52f,s.TagOpacity(id==2,n));};return;}
  if(id==5||id==6){var s=Resources.Load<CoinTossSettings>("TCardCoin/CoinTossSettings");var c=Graphic<CoinTossGraphic>(root,new Vector2(432,924));c.rectTransform.localScale=Vector3.one*(900f/432);Duration=s.TotalSeconds;sample=t=>c.ShowFrame(s,CoinTossMotion.EvaluateTime(s,t,id==5));return;}
  if(id==7||id==8){Card(root);var aura=Graphic<CardCueGlowGraphic>(root,new Vector2(400,520));var raw=Raw(root,new Vector2(900,1124)*(230f/280));raw.rectTransform.anchoredPosition=Vector2.up*(178f/280*230);Duration=1;sample=t=>{Atlas(raw,id==7?"TCardSwiftPlay/Page":"TCardGuardIntercept/Page",Mathf.Min(59,(int)(t*60)),4,2,450,562,454,566);aura.Configure(new Vector2(230,352),id==7?new Color(.37f,1,.7f):new Color(.22f,.85f,1),Mathf.Sin(Mathf.PI*t),13);};return;}
  if(id==9){var s=PetalDestructionSettings.Load();var raw=Raw(root,new Vector2(1920,2400)*(230/s.sourceCardSize.x)*s.size);raw.rectTransform.anchoredPosition=s.sourceQuadOffset*(230/s.sourceCardSize.x)*s.size+s.offset;raw.color=s.tint;Duration=2;sample=t=>Atlas(raw,"TCardPetalDestruction/Page",Mathf.Min(119,(int)(t*60)),2,2,576,720,580,724);return;}
  if(id==10){var s=WallDestructionSettings.Load();var shadow=Graphic<WallDestructionGraphic>(root,s.sourceSize*(300f/s.sourceCardHeight));shadow.ConfigureShadow();var g=Graphic<WallDestructionGraphic>(root,s.sourceSize*(300f/s.sourceCardHeight));Duration=(s.frames.Length-s.impactFrame)/s.frameRate;sample=t=>{shadow.Sample(s,t);g.Sample(s,t);};return;}
  if(id>=11&&id<=13){Card(root);var s=AEAttackSettings.Load();var clip=s.Clip(id!=11,id==13);var passes=new AEAttackMaskGraphic[3];for(int i=0;i<3;i++)passes[i]=Graphic<AEAttackMaskGraphic>(root,clip.sourceSize*.5f*(id==13?s.wallWidthMultiplier/1.35f:s.cardHeightMultiplier/2.2f));Duration=clip.Duration;sample=t=>{for(int p=0;p<3;p++)passes[p].Sample(clip,p,t,s.Colors(id!=11,id==13).At(p));};return;}
  if(id==14){Card(root);var s=KingWallAdditionSettings.Load();var raw=Raw(root,(Vector2)s.frameSize*(230/130f)*s.effectScale);var wave=SharedIvoryRipple.Create(root);Duration=s.frameCount/s.frameRate;sample=t=>{wave.Sample(t/SharedIvoryRipple.Duration,Vector2.one*(310f*230/130f)*s.effectScale,1,new Color(1,.98f,.86f));int frame=Mathf.Min(s.frameCount-1,(int)(t*s.frameRate));var tex=Resources.Load<Texture2D>(s.atlasPrefix+(frame/16).ToString("00"));raw.texture=tex;int cell=frame%16;raw.uvRect=new Rect((cell%4*s.tileSize.x+s.frameInset.x)/(float)tex.width,1f-(cell/4*s.tileSize.y+s.frameInset.y+s.frameSize.y)/(float)tex.height,s.frameSize.x/(float)tex.width,s.frameSize.y/(float)tex.height);raw.color=new Color(s.tint.r*s.brightness,s.tint.g*s.brightness,s.tint.b*s.brightness,s.tint.a);};return;}
  if(id==15){var s=Resources.Load<TapRippleSettings>("TCardTap/TapRippleSettings");var frames=Resources.LoadAll<Texture2D>("TCardTap/Frames");Array.Sort(frames,(a,b)=>StringComparer.Ordinal.Compare(a.name,b.name));var raw=Raw(root,Vector2.one*(900*s.screenWidthFraction));ownedMaterial=new Material(Resources.Load<Shader>("TCardTap/TapRipple"));raw.material=ownedMaterial;Duration=frames.Length/s.frameRate;sample=t=>{raw.texture=frames[Mathf.Min(frames.Length-1,(int)(t*s.frameRate))];var c=s.tint;c.a*=s.opacity;raw.color=c;};return;}
  if(id==17&&AceSelectionSettings.Load().useAfterglow&&AceAfterglowClip.Available){
   var settings=AceSelectionSettings.Load();var card=Card(root);card.name="ACE Afterglow card";
   var clip=AceAfterglowClip.Create(card.transform,card.rectTransform.sizeDelta,settings);AceAfterglowClip.Preload();
   Duration=settings.afterglowDuration/Mathf.Max(.1f,settings.speed);var tint=card.color;
   sample=t=>{float progress=Mathf.Clamp01(t/Duration);card.color=AceAfterglowClip.CardTint(tint,progress);
    clip.gameObject.SetActive(progress<1);clip.Sample(progress);};return;
  }
  if(id==16){var card=Card(root);var size=card.rectTransform.sizeDelta;var glow=Graphic<CardCueGlowGraphic>(root,size+Vector2.one*(size.x/118f*80f));Duration=3;sample=t=>{float intro=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.08f,AceSelectionSettings.Load().introDuration,t));float breath=.5f-.5f*Mathf.Cos(t*2*Mathf.PI/2.2f);glow.Configure(size,new Color(.95f,.012f,.065f),intro*Mathf.Lerp(.24f,.60f,breath),8,softOnly:true);};return;}
  if(id==17){Card(root);var shadow=Graphic<AceSpellRing>(root,new Vector2(800,1160)*(230/600f));shadow.Configure(Resources.Load<Texture2D>("TCardAceSelection/shadow"));shadow.color=new Color(0,0,0,.92f);var ring=Graphic<AceSpellRing>(root,shadow.rectTransform.sizeDelta);ring.Configure(Resources.Load<Texture2D>("TCardAceSelection/confirm"));Duration=.85f;sample=t=>ring.SetReveal(Mathf.Clamp01(t/.3f));return;}
  if(id>=18&&id<=22){var raw=Raw(root,new Vector2(300,300));Duration=id==18?6:4;sample=t=>{if(id==18){int n=Mathf.Min(359,(int)(t*60));int cell=n%36;var tex=Resources.Load<Texture2D>("TCardReverseInset/Loop"+(n/36));raw.texture=tex;raw.uvRect=new Rect((cell%6*260+2f)/tex.width,((5-cell/6)*260+2f)/tex.height,256f/tex.width,256f/tex.height);}else if(id==19||id==20)Atlas(raw,id==19?"TCardMonarch/Loop":"TCardSwift/Loop",Mathf.Min(119,(int)(t*30)),6,6,192,192,196,196);else{raw.texture=Resources.Load<Texture2D>(id==21?"TCardAct/ActBadge-Rose":"TCardField/GuardBadge-Shield");raw.color=new Color(1,1,1,.75f+.25f*Mathf.Sin(t*2));}};return;}
  if(id==23){var timer=root.gameObject.AddComponent<HourglassTimerView>();Duration=10;sample=t=>{timer.RenderState(.5f*(1-t/Duration),t);root.anchorMin=root.anchorMax=Vector2.one*.5f;root.anchoredPosition=new Vector2(-145,-227);root.Find("Transparent timer artwork").localScale=Vector3.one*(300f/396);};return;}
  if(id>=24&&id<=26){var r=Rect("Resource",root,new Vector2(280,210));var view=r.gameObject.AddComponent<LiquidResourceView>();view.Initialize(Resources.Load<LiquidResourceSettings>("TCardResource/LiquidResourceSettings"),Resources.Load<TMPro.TMP_FontAsset>("Fonts & Materials/LiberationSans SDF"));r.localScale=Vector3.one*2.4f;view.enabled=false;view.SetAmount(4,8);if(id==25)view.PlayCharge();if(id==26)view.SetTargetActive(true);float previous=0;sample=t=>{if(t<previous){view.SetAmount(4,8);if(id==25)view.PlayCharge();}view.Advance(Mathf.Max(0,t-previous));previous=t;};return;}
  if(id==27||id==28){Card(root);var g=Graphic<CardActionGlowGraphic>(root,new Vector2(400,520));sample=t=>g.Configure(CardActionGlowSettings.Load(),new Vector2(230,352),.55f+.45f*Mathf.Sin(t*2),id==28);return;}
  if(id==29){Card(root);var g=Graphic<TurnDrawHighlightGraphic>(root,new Vector2(300,420));sample=t=>g.Configure(.55f+.45f*Mathf.Sin(t*2),18,t,Color.white);return;}
  if(id==30){var g=Graphic<FieldHighlightGraphic>(root,new Vector2(840,460));sample=t=>g.Show(Resources.Load<FieldHighlightSettings>("TCardField/FieldHighlightSettings"),new Vector2(730,330),1,1,t);return;}
  if(id==31){var art=Card(root);var card=art.gameObject.AddComponent<CardController>();card.enabled=false;card.artworkImage=art;var g=Graphic<RaiseTargetGraphic>(root,new Vector2(400,520));sample=t=>g.Show(card,root,t,Mathf.SmoothStep(0,1,Mathf.Min(t/RaiseTargetGraphic.FadeInDuration,(Duration-t)/RaiseTargetGraphic.FadeOutDuration)));return;}
  if(id==32){var deck=Card(root);deck.enabled=false;var view=deck.gameObject.AddComponent<OpeningShuffleView>();view.AspectReference=deck.rectTransform;var s=Resources.Load<OpeningShuffleSettings>("TCardOpening/OpeningShuffleSettings");view.Initialize(deck.rectTransform,cardSprite,s);Duration=s.ShuffleDuration;sample=t=>view.Sample(s,t);return;}
  if(id==44){var art=Card(root);Duration=1.2f;sample=t=>{float rest=Mathf.SmoothStep(0,1,t/Mathf.Max(.01f,CardReadinessSettings.Load().restFadeDuration));float brightness=(1-CardReadinessSettings.Load().restDarkness*rest)*(1-CardController.NineRestShadow(t));art.color=new Color(brightness,brightness,brightness,1);};return;}
  if(id==33||id==34){for(int n=0;n<3;n++){var card=Card(root);card.rectTransform.sizeDelta=new Vector2(130,199);card.rectTransform.anchoredPosition=new Vector2((n-1)*220,id==34?-140:140);}var fx=NineSirenEffect.Create(root,null,id==34,true);Duration=fx.Duration;sample=t=>fx.Sample(t);return;}
  if(id==35){Card(root);var s=SummonEffectSettings.Load();var g=Graphic<SummonAbilityPulseGraphic>(root,new Vector2(700,700));g.Circular=true;Duration=s.pulseDuration;sample=t=>g.Configure(new Vector2(230,352),s.pulseColor,t/Mathf.Max(.01f,s.pulseDuration),s.pulseStrength,s.pulseExpansion);return;}
  if(id==36){Card(root);var s=CardPlaySettings.Load();var g=Graphic<CardPlayAtmosphereGraphic>(root,new Vector2(900,1100));Duration=2;sample=t=>g.Configure(s,new Vector2(230,352),t,1);return;}
  if(id==37){Card(root);var upper=Raw(root,new Vector2(330,260));var lower=Raw(root,new Vector2(330,260));upper.texture=lower.texture=Resources.Load<Texture2D>("TCardField/MonarchWallOrnament");upper.uvRect=new Rect(0,.5f,1,.5f);lower.uvRect=new Rect(0,0,1,.5f);ownedMaterial=new Material(Resources.Load<Shader>("TCardField/MonarchWallOrnamentGlow"));upper.material=lower.material=ownedMaterial;sample=t=>{float distance=Mathf.Sin(t*Mathf.PI*2/3.6f)*3;upper.rectTransform.anchoredPosition=Vector2.up*(130+distance);lower.rectTransform.anchoredPosition=Vector2.down*(130+distance);};return;}
  if(id==38){Card(root);var g=Graphic<AttackImpactGraphic>(root,new Vector2(900,1000));var s=Resources.Load<AttackMotionSettings>("TCardField/AttackMotionSettings");Duration=s.hitDuration;sample=t=>g.Configure(s,new[]{Vector2.zero},t,s.hitColor,1);return;}
 }
 void OnDestroy(){if(ownedMaterial!=null)Destroy(ownedMaterial);if(videoTarget!=null){videoTarget.Release();Destroy(videoTarget);}}
}
