using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class TableDrawer : MonoBehaviour,IBeginDragHandler,IDragHandler,IEndDragHandler,IPointerClickHandler,IPointerDownHandler,IPointerUpHandler
{
 public RectTransform tablePanel;
 public float closedX=420,openedX=0,threshold=120,slideSpeed=12;
 public bool IsOpen {get;private set;}
 public Slider BgmSlider {get;private set;}
 public Slider SeSlider {get;private set;}
 public GameObject SurrenderConfirmation {get;private set;}
 public GameObject CardListPage {get;private set;}
 public GameObject UIPage {get;private set;}
 public Toggle HandCardIconsToggle {get;private set;}
 public Toggle DeckCountToggle {get;private set;}
 readonly System.Collections.Generic.List<System.Action> refreshChecks=new System.Collections.Generic.List<System.Action>();
 RectTransform parent;GameObject scrim,audioPage,home;Font font;
 Texture2D scrimTexture;Sprite scrimSprite;CanvasGroup scrimFade;float scrimFadeVelocity;
 DrawerPullGraphic pull;CanvasGroup pullOpacity;bool pullPressed;RectTransform playerField,enemyField;
 static readonly Color TableColor=new Color(.085f,.095f,.10f,.985f);
 bool dragging,dragged,built;float startX,releaseSpeed,lastX,lastTime,settleVelocity,unit,centerY;Vector2 pointerStart,lastSize;
 readonly Color ivory=new Color(.89f,.87f,.82f),muted=new Color(.56f,.57f,.56f),accent=new Color(.70f,.64f,.49f);
 CanvasGroup panelVisibility;TurnManager promptOwner;HandDealer promptDealer;
 public bool IsPromptSuspended {get;private set;}
 void Start(){Build();}
 void Build()
 {
  if(built||tablePanel==null)return;built=true;parent=(RectTransform)tablePanel.parent;
  UILocalization.Scope(tablePanel);
  panelVisibility=tablePanel.GetComponent<CanvasGroup>();if(panelVisibility==null)panelVisibility=tablePanel.gameObject.AddComponent<CanvasGroup>();
  promptOwner=FindFirstObjectByType<TurnManager>();promptDealer=FindFirstObjectByType<HandDealer>();
  playerField=parent.Find("PlayerBattleArea") as RectTransform;enemyField=parent.Find("EnemyArea/EnemyBattleArea") as RectTransform;
  font=Resources.Load<Font>("TCardResource/Lora-Regular")??Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
  foreach(Transform child in tablePanel)if(child!=transform)child.gameObject.SetActive(false);
  var old=tablePanel.GetComponent<Image>();if(old!=null){old.sprite=null;old.color=Color.clear;old.raycastTarget=false;}
  var handleImage=GetComponent<Image>();if(handleImage!=null){handleImage.sprite=null;handleImage.color=Color.clear;handleImage.raycastTarget=true;}
  var root=tablePanel.GetComponentInParent<Canvas>().rootCanvas;Layer(tablePanel.gameObject,root.sortingOrder+70);
  scrim=new GameObject("Table outside dismiss",typeof(RectTransform),typeof(CanvasRenderer),typeof(Image),typeof(Button));scrim.layer=tablePanel.gameObject.layer;scrim.transform.SetParent(parent,false);var sr=(RectTransform)scrim.transform;sr.anchorMin=Vector2.zero;sr.anchorMax=Vector2.one;sr.offsetMin=sr.offsetMax=Vector2.zero;BuildScrimGradient(scrim.GetComponent<Image>());scrim.GetComponent<Button>().onClick.AddListener(Close);Layer(scrim,root.sortingOrder+69);scrimFade=scrim.AddComponent<CanvasGroup>();scrimFade.alpha=0;scrim.SetActive(false);
  Surface("Charcoal table",tablePanel,0,0,300,600,TableColor,14).raycastTarget=true;
  home=Rect("Table home",tablePanel,0,0,300,600).gameObject;
  Label(home.transform,"Match menu",27,38,245,36,25,ivory);Rule(home.transform,27,91,246);
  Choice(home.transform,"Card List",27,110,246,50,()=>Show(CardListPage));Choice(home.transform,"Audio",27,174,246,50,()=>Show(audioPage));
  Choice(home.transform,"UI",27,238,246,50,()=>Show(UIPage));Rule(home.transform,27,433,246);
  Choice(home.transform,"Surrender",27,466,246,50,RequestSurrender).GetComponentInChildren<Text>().color=new Color(.80f,.58f,.53f);
  Choice(home.transform,"Close",27,531,246,43,Close);

  CardListPage=Page("Card list","");CardListPage.AddComponent<CardGuideView>().Initialize(FindFirstObjectByType<HandDealer>());
  audioPage=Page("Audio","Audio");BgmSlider=Volume(audioPage.transform,"BGM",135,GameAudioSettings.BGM,GameAudioSettings.SetBGM);SeSlider=Volume(audioPage.transform,"SE",242,GameAudioSettings.SE,GameAudioSettings.SetSE);
  UIPage=Page("UI settings","UI");
  HandCardIconsToggle=Setting(UIPage.transform,"Hand card icons",135,GameUISettings.ShowHandCardIcons,GameUISettings.SetShowHandCardIcons);
  DeckCountToggle=Setting(UIPage.transform,"Deck count",199,GameUISettings.ShowDeckCount,GameUISettings.SetShowDeckCount);
  SurrenderConfirmation=Page("Surrender confirmation","Surrender this match?");Label(SurrenderConfirmation.transform,"End this match and return\nto Mode Select.",27,130,246,65,16,muted);Choice(SurrenderConfirmation.transform,"Confirm surrender",27,260,246,53,ConfirmSurrender).GetComponentInChildren<Text>().color=new Color(.80f,.58f,.53f);
  var hit=(RectTransform)transform;hit.SetParent(tablePanel,false);hit.anchorMin=hit.anchorMax=new Vector2(0,.5f);hit.pivot=Vector2.one*.5f;hit.sizeDelta=new Vector2(44,56);hit.anchoredPosition=new Vector2(-16,0);
  pull=Rect("Ornamented half-circle pull",hit,16,10,18,36).gameObject.AddComponent<DrawerPullGraphic>();pull.color=TableColor;pull.raycastTarget=false;pullOpacity=pull.gameObject.AddComponent<CanvasGroup>();UpdatePullOpacity();
  Layout();tablePanel.anchoredPosition=new Vector2(closedX,centerY);
 }
 void BuildScrimGradient(Image target)
 {
  // Keep the field readable; deepen the shade smoothly toward the right drawer.
  const int width=128;scrimTexture=new Texture2D(width,1,TextureFormat.RGBA32,false);
  scrimTexture.name="Table lowlight gradient";scrimTexture.wrapMode=TextureWrapMode.Clamp;scrimTexture.filterMode=FilterMode.Bilinear;
  var pixels=new Color[width];for(int i=0;i<width;i++){float t=i/(float)(width-1);pixels[i]=new Color(0,0,0,Mathf.Lerp(.04f,.34f,Mathf.SmoothStep(0,1,t)));}
  scrimTexture.SetPixels(pixels);scrimTexture.Apply(false,true);
  scrimSprite=Sprite.Create(scrimTexture,new UnityEngine.Rect(0,0,width,1),Vector2.one*.5f,100);target.sprite=scrimSprite;target.color=Color.white;
 }
 void Layer(GameObject go,int order){var c=go.GetComponent<Canvas>();if(c==null)c=go.AddComponent<Canvas>();c.overrideSorting=true;c.sortingOrder=order;if(go.GetComponent<GraphicRaycaster>()==null)go.AddComponent<GraphicRaycaster>();}
 RectTransform Rect(string name,Transform p,float x,float y,float w,float h){var go=new GameObject(name,typeof(RectTransform));go.layer=tablePanel.gameObject.layer;go.transform.SetParent(p,false);var rt=(RectTransform)go.transform;rt.anchorMin=rt.anchorMax=rt.pivot=new Vector2(0,1);rt.anchoredPosition=new Vector2(x,-y);rt.sizeDelta=new Vector2(w,h);return rt;}
 DrawerSurface Surface(string name,Transform p,float x,float y,float w,float h,Color color,float radius){var rt=Rect(name,p,x,y,w,h);var s=rt.gameObject.AddComponent<DrawerSurface>();s.color=color;s.radius=radius;s.raycastTarget=false;return s;}
 Text Label(Transform p,string value,float x,float y,float w,float h,int size,Color color){var rt=Rect(value,p,x,y,w,h);var t=rt.gameObject.AddComponent<Text>();t.font=font;t.text=value;t.fontSize=size;t.color=color;t.alignment=TextAnchor.MiddleLeft;t.raycastTarget=false;CrispTableText.Prepare(t);UILocalization.Bind(t);if(value=="Confirm surrender")t.GetComponent<LocalizedUILabel>().MarkConfirmation();return t;}
 void Rule(Transform p,float x,float y,float w){Surface("Hairline",p,x,y,w,1,new Color(1,1,1,.09f),0);}
 Button Choice(Transform p,string text,float x,float y,float w,float h,UnityEngine.Events.UnityAction action){var s=Surface(text,p,x,y,w,h,new Color(1,1,1,.045f),7);s.raycastTarget=true;var b=s.gameObject.AddComponent<Button>();b.targetGraphic=s;b.onClick.AddListener(action);Label(s.transform,text,16,0,w-32,h,17,ivory);return b;}
 GameObject Page(string name,string caption){var page=Rect(name,tablePanel,0,0,300,600).gameObject;Choice(page.transform,"Back",27,531,246,43,()=>{Show(home);GameAudioSettings.Save();});if(!string.IsNullOrEmpty(caption))Label(page.transform,caption,27,38,246,48,24,ivory);page.SetActive(false);return page;}
 Toggle Setting(Transform p,string title,float y,bool value,UnityEngine.Events.UnityAction<bool> change)
 {
  var row=Surface(title,p,27,y,246,50,new Color(1,1,1,.045f),7);row.raycastTarget=true;
  Label(row.transform,title,16,0,176,50,16,ivory);
  var frame=Surface("Checkbox outline",row.transform,205,13,24,24,new Color(.40f,.43f,.44f),5);
  var fill=Surface("Checkbox fill",frame.transform,1.3f,1.3f,21.4f,21.4f,new Color(.10f,.12f,.13f),3.7f);
  // Lora contains the slim radical glyph, but no U+2713 check glyph.
  var check=Label(frame.transform,"\u221A",0,0,24,24,18,Color.white);check.name="Lora check";check.alignment=TextAnchor.MiddleCenter;
  check.horizontalOverflow=HorizontalWrapMode.Overflow;check.verticalOverflow=VerticalWrapMode.Overflow;
  var toggle=row.gameObject.AddComponent<Toggle>();toggle.targetGraphic=row;toggle.graphic=check;toggle.SetIsOnWithoutNotify(value);
  System.Action<bool> paint=on=>{
   frame.color=on?new Color(.48f,.86f,.68f):new Color(.40f,.43f,.44f);
   fill.color=on?new Color(.13f,.35f,.26f):new Color(.10f,.12f,.13f);
   row.color=on?new Color(.44f,.78f,.61f,.10f):new Color(1,1,1,.045f);
  };
  paint(value);refreshChecks.Add(()=>paint(toggle.isOn));
  toggle.onValueChanged.AddListener(on=>{paint(on);change(on);});
  var colors=toggle.colors;colors.highlightedColor=new Color(1.12f,1.12f,1.12f,1);colors.pressedColor=new Color(.8f,.8f,.8f,1);colors.fadeDuration=.12f;toggle.colors=colors;
  return toggle;
 }
 Slider Volume(Transform p,string name,float y,float value,UnityEngine.Events.UnityAction<float> change)
 {
  Label(p,name,27,y,120,26,16,ivory);var number=Label(p,"",219,y,54,26,13,muted);var rt=Rect(name+" volume",p,27,y+36,246,35);var slider=rt.gameObject.AddComponent<Slider>();
  Surface("Track",rt,0,15,246,3,new Color(1,1,1,.12f),1.5f);var fillArea=Rect("Fill area",rt,0,15,246,3);var fill=Surface("Fill",fillArea,0,0,246,3,accent,1.5f);fill.rectTransform.anchorMin=Vector2.zero;fill.rectTransform.anchorMax=Vector2.one;fill.rectTransform.offsetMin=fill.rectTransform.offsetMax=Vector2.zero;
  var handleArea=Rect("Handle area",rt,0,9,246,16);var handle=Surface("Volume thumb",handleArea,0,0,16,16,ivory,8);handle.rectTransform.pivot=new Vector2(.5f,.5f);handle.rectTransform.sizeDelta=new Vector2(16,0);handle.rectTransform.anchoredPosition=Vector2.zero;handle.raycastTarget=true;
  slider.fillRect=fill.rectTransform;slider.handleRect=handle.rectTransform;slider.targetGraphic=handle;slider.minValue=0;slider.maxValue=1;slider.SetValueWithoutNotify(value);number.text=Mathf.RoundToInt(value*100)+"%";slider.onValueChanged.AddListener(v=>{change(v);number.text=Mathf.RoundToInt(v*100)+"%";});var touch=rt.gameObject.AddComponent<Image>();touch.color=Color.clear;touch.raycastTarget=true;return slider;
 }
 void Show(GameObject page){foreach(var p in new[]{home,CardListPage,audioPage,UIPage,SurrenderConfirmation})if(p!=null)p.SetActive(p==page);}
 void UpdatePullOpacity(){if(pullOpacity!=null)pullOpacity.alpha=IsOpen||dragging||pullPressed?1f:.75f;}
 public void Open(){if(!built)Build();IsOpen=true;UpdatePullOpacity();Show(home);if(HandCardIconsToggle!=null)HandCardIconsToggle.SetIsOnWithoutNotify(GameUISettings.ShowHandCardIcons);if(DeckCountToggle!=null)DeckCountToggle.SetIsOnWithoutNotify(GameUISettings.ShowDeckCount);foreach(var refresh in refreshChecks)refresh();if(BgmSlider!=null)BgmSlider.SetValueWithoutNotify(GameAudioSettings.BGM);if(SeSlider!=null)SeSlider.SetValueWithoutNotify(GameAudioSettings.SE);scrim.SetActive(true);}
 public void Close(){IsOpen=false;UpdatePullOpacity();GameAudioSettings.Save();}
 public void RequestSurrender(){Show(SurrenderConfirmation);}
 public void CancelSurrender(){Show(home);}
 public void ConfirmSurrender(){if(!IsOpen||SurrenderConfirmation==null||!SurrenderConfirmation.activeSelf)return;GameAudioSettings.Save();MenuScreenNavigation.ReturnToModeSelect();}
 void Layout(){var canvas=parent.GetComponentInParent<Canvas>().rootCanvas;var camera=canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera;RectTransformUtility.ScreenPointToLocalPointInRectangle(parent,Vector2.zero,camera,out var low);RectTransformUtility.ScreenPointToLocalPointInRectangle(parent,new Vector2(Screen.width,Screen.height),camera,out var high);var size=high-low;if(lastSize==size)return;lastSize=size;unit=Mathf.Max(.1f,1.12f*Mathf.Min(size.x/400f,size.y/760f));float right=high.x-parent.rect.xMax;centerY=(low.y+high.y)*.5f-parent.rect.center.y;if(playerField!=null&&enemyField!=null){var playerEdge=playerField.TransformPoint(new Vector3(playerField.rect.center.x,playerField.rect.yMax,0));var enemyEdge=enemyField.TransformPoint(new Vector3(enemyField.rect.center.x,enemyField.rect.yMin,0));centerY=parent.InverseTransformPoint((playerEdge+enemyEdge)*.5f).y-parent.rect.center.y;}tablePanel.anchorMin=tablePanel.anchorMax=new Vector2(1,.5f);tablePanel.pivot=new Vector2(1,.5f);tablePanel.sizeDelta=new Vector2(300,600);tablePanel.localScale=Vector3.one*unit;closedX=right+300*unit;openedX=right-18*unit;tablePanel.anchoredPosition=new Vector2(IsOpen?openedX:closedX,centerY);}
 void UpdateScrimFade()
 {
  if(scrimFade==null)return;
  float target=dragging?Mathf.InverseLerp(closedX,openedX,tablePanel.anchoredPosition.x):(IsOpen?1f:0f);
  if(target>0&&!scrim.activeSelf)scrim.SetActive(true);
  scrimFade.alpha=Mathf.SmoothDamp(scrimFade.alpha,target,ref scrimFadeVelocity,.1f,Mathf.Infinity,Time.unscaledDeltaTime);
  scrimFade.blocksRaycasts=IsOpen||dragging;
  if(Mathf.Abs(scrimFade.alpha-target)<.001f){scrimFade.alpha=target;if(target==0)scrim.SetActive(false);}
 }
 void UpdatePromptVisibility()
 {
  bool suspended=promptOwner!=null&&!promptOwner.IsBattleEnded&&(promptOwner.IsPlayerDecisionOpen||promptOwner.DefenseSelectionActive||promptOwner.IncomingSwordVisible||promptOwner.IsChoosingEnemyHand||promptOwner.IsSelectingDestroyTarget()||promptOwner.IsSelectingTarget()||(ReverseChoiceManager.I!=null&&ReverseChoiceManager.I.IsChoosing)||(promptDealer!=null&&(promptDealer.IsHandLimitSelecting||promptDealer.IsOpeningDecisionReady)));
  IsPromptSuspended=suspended;
  if(panelVisibility!=null){panelVisibility.alpha=suspended?0:1;panelVisibility.interactable=!suspended;panelVisibility.blocksRaycasts=!suspended;}
  if(suspended){dragging=false;if(scrimFade!=null){scrimFade.alpha=0;scrimFade.blocksRaycasts=false;}if(scrim!=null)scrim.SetActive(false);}
 }
 void Update(){if(!built)return;UpdatePromptVisibility();Layout();if(!IsPromptSuspended)UpdateScrimFade();if(dragging)return;float target=IsOpen?openedX:closedX;var pos=tablePanel.anchoredPosition;pos.x=Mathf.SmoothDamp(pos.x,target,ref settleVelocity,.19f,Mathf.Infinity,Time.unscaledDeltaTime);if(Mathf.Abs(pos.x-target)<.1f){pos.x=target;}tablePanel.anchoredPosition=pos;}
 public static bool ResolveOpen(float position,float speed,float open,float closed)=>Mathf.Abs(speed)>220?speed<0:position<(open+closed)*.5f;
 public void OnBeginDrag(PointerEventData e){if(!built)return;dragging=true;dragged=true;UpdatePullOpacity();RectTransformUtility.ScreenPointToLocalPointInRectangle(parent,e.position,e.pressEventCamera,out pointerStart);startX=lastX=tablePanel.anchoredPosition.x;lastTime=Time.unscaledTime;releaseSpeed=settleVelocity=0;scrim.SetActive(true);}
 public void OnDrag(PointerEventData e){if(!dragging)return;RectTransformUtility.ScreenPointToLocalPointInRectangle(parent,e.position,e.pressEventCamera,out var p);float x=Mathf.Clamp(startX+p.x-pointerStart.x,openedX,closedX);float dt=Time.unscaledTime-lastTime;if(dt>.001f)releaseSpeed=Mathf.Lerp(releaseSpeed,(x-lastX)/dt,.6f);lastX=x;lastTime=Time.unscaledTime;tablePanel.anchoredPosition=new Vector2(x,centerY);}
 public void OnEndDrag(PointerEventData e){if(!dragging)return;dragging=false;if(Time.unscaledTime-lastTime>.1f)releaseSpeed=0;IsOpen=ResolveOpen(tablePanel.anchoredPosition.x,releaseSpeed/unit,openedX,closedX);UpdatePullOpacity();GameAudioSettings.Save();}
 public void OnPointerClick(PointerEventData e){if(dragged){dragged=false;return;}if(IsOpen)Close();else Open();}
 public void OnPointerDown(PointerEventData e){dragged=false;pullPressed=true;UpdatePullOpacity();if(pull!=null)pull.color=TableColor*1.12f;}
 public void OnPointerUp(PointerEventData e){pullPressed=false;UpdatePullOpacity();if(pull!=null)pull.color=TableColor;}
 void OnDisable(){dragging=false;pullPressed=false;IsOpen=false;UpdatePullOpacity();settleVelocity=0;scrimFadeVelocity=0;if(scrimFade!=null){scrimFade.alpha=0;scrimFade.blocksRaycasts=false;}if(scrim!=null)scrim.SetActive(false);if(built)tablePanel.anchoredPosition=new Vector2(closedX,centerY);GameAudioSettings.Save();}
 void OnDestroy(){if(scrim!=null)Destroy(scrim);if(scrimSprite!=null)Destroy(scrimSprite);if(scrimTexture!=null)Destroy(scrimTexture);}
}

