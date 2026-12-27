using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// A portrait drawer page. It reads the catalog and language independently of gameplay state.
public sealed class CardGuideView : MonoBehaviour
{
 public CardGuideData Data {get;private set;}
 public ScrollRect Scroll {get;private set;}
 public bool ShowingIcons {get;private set;}
 public bool Regular {get;private set;}
 public int VisibleEntryCount {get;private set;}
 public Button CardsTab {get;private set;}
 public Button IconsTab {get;private set;}
 public Button SuitsTab {get;private set;}
 public bool ShowingSuits {get;private set;}
 bool expanded,externalTitle;bool? referenceMode;
 Font font;RectTransform content;Text title;HandDealer dealer;Material suitMaterial;
 readonly Dictionary<string,RectTransform> keywordRows=new Dictionary<string,RectTransform>();
 readonly Color ink=new Color(.92f,.90f,.85f),muted=new Color(.65f,.67f,.66f),gold=new Color(.80f,.73f,.55f);
 public void Initialize(HandDealer owner=null,bool expandedLayout=false)
 {
  if(Data!=null)return;expanded=expandedLayout;dealer=owner;Data=new CardGuideData();Regular=GameSettings.IsAdvancedRule;
  font=UILocalization.Font(Resources.Load<Font>("TCardResource/Lora-Regular")??Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));UILocalization.Changed+=RefreshLanguage;
  title=Label(transform,"",22,23,256,32,25,ink);
  CardsTab=Button(transform,22,70,125,29,()=>SetTab(false));IconsTab=Button(transform,153,70,125,29,()=>SetTab(true));
  SuitsTab=Button(transform,196,70,82,29,()=>{ShowingSuits=true;ShowingIcons=false;Rebuild();});
  var viewport=Rect("Card guide viewport",transform,22,112,256,403);viewport.gameObject.AddComponent<RectMask2D>();var touch=viewport.gameObject.AddComponent<Image>();touch.color=Color.clear;touch.raycastTarget=true;
  content=Rect("Localized guide entries",viewport,0,0,248,0);content.anchorMin=new Vector2(0,1);content.anchorMax=new Vector2(1,1);content.sizeDelta=new Vector2(-8,0);
  Scroll=viewport.gameObject.AddComponent<ScrollRect>();Scroll.viewport=viewport;Scroll.content=content;Scroll.horizontal=false;Scroll.vertical=true;Scroll.movementType=ScrollRect.MovementType.Clamped;Scroll.inertia=true;Scroll.decelerationRate=.12f;Scroll.scrollSensitivity=24;
  var track=Rect("Scroll track",viewport,252,0,3,403);var background=track.gameObject.AddComponent<Image>();background.color=new Color(1,1,1,.06f);
  var handle=Rect("Scroll thumb",track,0,0,3,403);handle.anchorMin=Vector2.zero;handle.anchorMax=Vector2.one;handle.offsetMin=handle.offsetMax=Vector2.zero;var thumb=handle.gameObject.AddComponent<Image>();thumb.color=new Color(.80f,.73f,.55f,.65f);
  var bar=track.gameObject.AddComponent<Scrollbar>();bar.targetGraphic=thumb;bar.handleRect=handle;bar.direction=Scrollbar.Direction.BottomToTop;Scroll.verticalScrollbar=bar;Scroll.verticalScrollbarVisibility=ScrollRect.ScrollbarVisibility.AutoHide;
  Rebuild();
 }
 RectTransform Rect(string name,Transform parent,float x,float y,float w,float h){var go=new GameObject(name,typeof(RectTransform));go.layer=gameObject.layer;go.transform.SetParent(parent,false);var r=(RectTransform)go.transform;r.anchorMin=r.anchorMax=r.pivot=new Vector2(0,1);r.anchoredPosition=new Vector2(x,-y);r.sizeDelta=new Vector2(w,h);return r;}
 Text Label(Transform parent,string text,float x,float y,float w,float h,int size,Color color){var r=Rect(text,parent,x,y,w,h);var t=r.gameObject.AddComponent<Text>();t.font=font;t.fontSize=size;t.color=color;t.text=text;t.alignment=TextAnchor.UpperLeft;t.horizontalOverflow=HorizontalWrapMode.Wrap;t.verticalOverflow=VerticalWrapMode.Truncate;t.raycastTarget=false;t.supportRichText=false;CrispTableText.Prepare(t);UILocalization.Bind(t);return t;}
 DrawerSurface Surface(Transform parent,float x,float y,float w,float h,Color color,float radius=7){var r=Rect("Guide surface",parent,x,y,w,h);var g=r.gameObject.AddComponent<DrawerSurface>();g.radius=radius;g.color=color;g.raycastTarget=false;return g;}
 Button Button(Transform parent,float x,float y,float w,float h,UnityEngine.Events.UnityAction action){var g=Surface(parent,x,y,w,h,new Color(1,1,1,.04f));g.raycastTarget=true;var b=g.gameObject.AddComponent<Button>();b.targetGraphic=g;b.onClick.AddListener(action);var t=Label(g.transform,"",0,0,w,h,12,muted);t.alignment=TextAnchor.MiddleCenter;var c=b.colors;c.highlightedColor=new Color(1.12f,1.12f,1.12f);c.pressedColor=new Color(.70f,.70f,.70f);c.fadeDuration=.1f;b.colors=c;return b;}
 void Paint(Button button,string key,bool selected){button.GetComponentInChildren<Text>().text=Data.Text(key);button.GetComponentInChildren<Text>().color=selected?ink:muted;((DrawerSurface)button.targetGraphic).color=selected?new Color(.70f,.64f,.49f,.24f):new Color(1,1,1,.04f);}
 public void SetTab(bool icons){ShowingIcons=icons;ShowingSuits=false;Rebuild();}
 void RefreshLanguage(){SetLanguage(UILocalization.Code);}

 public void SetLanguage(string language){Data.SetLanguage(language);font=UILocalization.Font(Resources.Load<Font>("TCardResource/Lora-Regular"));Rebuild();}
 public void SetTitleVisible(bool visible){externalTitle=!visible;if(title!=null)title.gameObject.SetActive(visible);Rebuild();}
 public void SetReferenceMode(bool regular){referenceMode=regular;Rebuild();}
 void OnEnable(){if(Data!=null){Regular=GameSettings.IsAdvancedRule;Rebuild();}}
 float BadgeWidth(string value,int size,float padding){font.RequestCharactersInTexture(value,size,FontStyle.Normal);float width=0;foreach(char c in value)if(font.GetCharacterInfo(c,out var info,size,FontStyle.Normal))width+=info.advance;return Mathf.Ceil(width)+padding;}
 float Body(Transform parent,string text,float x,float y,float width,int size,Color color){var t=Label(parent,text,x,y,width,20,size,color);float h=Mathf.Ceil(CrispTableText.PreferredDesignHeight(t))+4;CrispTableText.SetDesignSize(t,width,h);return h;}
 void Rebuild()
 {
  if(content==null)return;Scroll.StopMovement();foreach(Transform child in content){child.gameObject.SetActive(false);Destroy(child.gameObject);}keywordRows.Clear();
  Regular=referenceMode??GameSettings.IsAdvancedRule;if(!Regular)ShowingSuits=false;title.text=Data.Text("guide.title");Paint(CardsTab,"guide.cards",!ShowingIcons&&!ShowingSuits);Paint(IconsTab,"guide.icons",ShowingIcons);Paint(SuitsTab,"guide.suits",ShowingSuits);SuitsTab.gameObject.SetActive(Regular);float tabWidth=Regular?81:125;CardsTab.GetComponent<RectTransform>().sizeDelta=new Vector2(tabWidth,29);IconsTab.GetComponent<RectTransform>().sizeDelta=new Vector2(tabWidth,29);IconsTab.GetComponent<RectTransform>().anchoredPosition=new Vector2(Regular?109:153,-70);foreach(var tab in new[]{CardsTab,IconsTab,SuitsTab})CrispTableText.SetDesignSize(tab.GetComponentInChildren<Text>(),tab==SuitsTab?82:tabWidth,29);
  float tabTop=externalTitle?12:70, viewTop=externalTitle?54:112, viewHeight=externalTitle?461:403;
  foreach(var tab in new[]{CardsTab,IconsTab,SuitsTab}){var rect=tab.GetComponent<RectTransform>();rect.anchoredPosition=new Vector2(rect.anchoredPosition.x,-tabTop);}
  Scroll.viewport.anchoredPosition=new Vector2(22,-viewTop);Scroll.viewport.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,viewHeight);
  var scrollTrack=(RectTransform)Scroll.verticalScrollbar.transform;scrollTrack.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,viewHeight);
  float y=0;VisibleEntryCount=0;
  if(ShowingSuits){y=SuitDiagram();}
  else if(ShowingIcons){foreach(var keyword in Data.Catalog.keywords){y+=Keyword(keyword,y)+9;VisibleEntryCount++;}}
  else{
   foreach(var card in Data.Catalog.cards){y+=Card(card,y)+9;VisibleEntryCount++;}
  }
  content.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,y);Canvas.ForceUpdateCanvases();Scroll.verticalNormalizedPosition=1;
 }
 float Card(CardGuideEntry entry,float y,Transform parent=null,bool? mode=null)
 {
  if(expanded)return ExpandedCard(entry,y,parent??content,mode??Regular);
  var panel=Surface(content,0,y,248,100,new Color(1,1,1,.045f));panel.name="Card reference / "+entry.id;
  var artwork=FindCard(entry.rank);if(artwork!=null){var image=Rect("Rank artwork",panel.transform,10,10,27,40).gameObject.AddComponent<Image>();image.sprite=artwork.artwork;image.raycastTarget=false;image.preserveAspect=true;}else Label(panel.transform,entry.rank,10,14,38,38,20,gold);
  Label(panel.transform,Data.Text("card."+entry.id+".title"),48,9,188,23,16,ink);Label(panel.transform,Data.Stats(entry,artwork!=null?artwork.cost:entry.cost),48,33,188,19,11,gold);
  float top=58,x=10;
  foreach(var icon in entry.icons){var k=Data.Keyword(icon);var text=Data.Text("keyword."+icon+".title");float width=BadgeWidth(text,9,29);var b=Button(panel.transform,x,top,width,20,()=>OpenKeyword(icon));b.GetComponentInChildren<Text>().text="";Icon(k,b.transform,1,0,20);Label(b.transform,text,22,3,width-23,15,9,muted);x+=width+4;}
  if(entry.icons.Length>0)top+=25;
  float body=Body(panel.transform,Data.Description(entry,Regular),10,top,228,12,ink);float height=top+body+12;panel.rectTransform.sizeDelta=new Vector2(248,height);return height;
 }
 float ExpandedCard(CardGuideEntry entry,float y,Transform parent,bool regular)
 {
  var panel=Surface(parent,0,y,248,160,new Color(1,1,1,.055f));panel.name="Card reference / "+entry.id;
  var artwork=FindCard(entry.rank);if(artwork!=null){var image=Rect("Rank artwork",panel.transform,12,12,42,62).gameObject.AddComponent<Image>();image.sprite=artwork.artwork;image.raycastTarget=false;image.preserveAspect=true;}else Label(panel.transform,entry.rank,12,15,42,42,24,gold);
  Label(panel.transform,Data.Text("card."+entry.id+".title"),68,14,168,28,19,ink);
  Label(panel.transform,Data.Stats(entry,artwork!=null?artwork.cost:entry.cost),68,47,168,23,12,gold);
  float top=86,x=12;
  foreach(var icon in entry.icons){var k=Data.Keyword(icon);var text=Data.Text("keyword."+icon+".title");float width=BadgeWidth(text,10,36);if(x+width>236){x=12;top+=30;}var chip=Button(panel.transform,x,top,width,28,()=>OpenKeyword(icon));chip.GetComponentInChildren<Text>().text="";Icon(k,chip.transform,2,2,24);Label(chip.transform,text,29,6,width-30,18,10,muted);x+=width+5;}
  if(entry.icons.Length>0)top+=32;
  float body=Body(panel.transform,Data.Description(entry,regular),12,top,224,15,ink);float h=top+body+12;panel.rectTransform.sizeDelta=new Vector2(248,h);return h;
 }
 public float AppendReferenceCards(Transform parent,float y,float scale,bool regular,bool raisedOnly=false)
 {
  var host=Rect(raisedOnly?"Illustrated Raise King":"Illustrated card rules",parent,0,y,248,0);host.localScale=Vector3.one*scale;float height=0;
  foreach(var entry in Data.Catalog.cards)if((entry.id=="raisedKing")==raisedOnly)height+=ExpandedCard(entry,height,host,regular)+14;
  host.sizeDelta=new Vector2(248,height);
  foreach(var button in host.GetComponentsInChildren<Button>()){button.interactable=false;var colors=button.colors;colors.disabledColor=Color.white;button.colors=colors;}
  return height*scale;
 }
 public float AppendReferenceIcons(Transform parent,float y,float scale)
 {
  var host=Rect("Illustrated icon rules",parent,0,y,248,0);host.localScale=Vector3.one*scale;float height=0;
  foreach(var keyword in Data.Catalog.keywords)height+=Keyword(keyword,height,host)+14;
  host.sizeDelta=new Vector2(248,height);return height*scale;
 }
 float Keyword(CardGuideKeyword keyword,float y,Transform parent=null)
 {
  var panel=Surface(parent??content,0,y,248,100,new Color(1,1,1,.045f));panel.name="Keyword / "+keyword.id;if(parent==null)keywordRows[keyword.id]=panel.rectTransform;
  ColorUtility.TryParseHtmlString(keyword.color,out var tint);Icon(keyword,panel.transform,8,9,expanded?48:37,true);Label(panel.transform,Data.Text("keyword."+keyword.id+".title"),expanded?66:53,17,expanded?172:185,30,expanded?20:17,tint);
  float top=expanded?70:57;float bottom=top+Body(panel.transform,Data.Text("keyword."+keyword.id+".body"),10,top,228,expanded?15:12,ink)+8;
  var ranks=new List<string>();foreach(var card in Data.Catalog.cards)if(card.id!="raisedKing"&&Array.IndexOf(card.icons,keyword.id)>=0)ranks.Add(card.rank);
  bottom+=Body(panel.transform,Data.Format("guide.onCards",string.Join(", ",ranks)),10,bottom,228,expanded?12:10,muted);
  if(keyword.id=="swift")bottom+=Body(panel.transform,Data.Text("guide.raisedKing"),10,bottom,228,10,muted);
  bottom+=12;panel.rectTransform.sizeDelta=new Vector2(248,bottom);return bottom;
 }
 public float AppendSuitDiagram(Transform parent,float y,float scale){return SuitDiagram(parent,y,scale);}
 float SuitDiagram(Transform parent=null,float y=0,float scale=1)
 {
  var panel=Surface(parent??content,0,y,248,100,new Color(.945f,.93f,.89f,1));panel.name="Suit advantage diagram";panel.transform.localScale=Vector3.one*scale;
  Label(panel.transform,Data.Text("guide.suitTitle"),12,13,224,26,17,new Color(.12f,.11f,.10f));
  var chart=Rect("Spade Heart Club Diamond cycle",panel.transform,10,48,228,228).gameObject.AddComponent<SuitAffinityGraphic>();chart.raycastTarget=false;
  // Use the same artwork as the four menu items, without its padded margins.
  var bounds=new[]{new Rect(442,77,137,157),new Rect(46,35,205,203),new Rect(337,2,191,197),new Rect(81,0,162,206)};
  var centers=new[]{new Vector2(114,33),new Vector2(195,114),new Vector2(114,195),new Vector2(33,114)};
  if(suitMaterial==null){suitMaterial=new Material(Resources.Load<Shader>("TCardMenu/MenuSuit"));suitMaterial.SetFloat("_UseSilhouette",1);suitMaterial.SetFloat("_AlphaGain",255f/69f);}
  for(int i=0;i<4;i++){
   var texture=Resources.Load<Texture2D>("TCardMenu/Row"+i+"-Suit");var crop=bounds[i];float fit=43/Mathf.Max(crop.width,crop.height);var size=new Vector2(crop.width,crop.height)*fit;
   var suit=Rect("Menu suit / "+i,chart.transform,centers[i].x-size.x*.5f,centers[i].y-size.y*.5f,size.x,size.y).gameObject.AddComponent<RawImage>();suit.texture=texture;suit.material=suitMaterial;suit.color=i%2==0?new Color(.035f,.045f,.065f):new Color(.56f,.025f,.045f);suit.raycastTarget=false;
   suit.uvRect=new Rect(crop.x/texture.width,1-(crop.y+crop.height)/texture.height,crop.width/texture.width,crop.height/texture.height);
  }
  for(int i=0;i<4;i++){var pos=SuitAffinityGraphic.BonusCenter(i);var bonus=Label(chart.transform,"+2",pos.x-14,pos.y-10,28,20,14,new Color(.13f,.12f,.10f));bonus.alignment=TextAnchor.MiddleCenter;}
  float bottom=288+Body(panel.transform,Data.Text("guide.suitBody"),12,288,224,12,new Color(.16f,.14f,.12f))+10;
  bottom+=Body(panel.transform,Data.Text("guide.suitTie"),12,bottom,224,11,new Color(.35f,.31f,.26f))+15;
  panel.rectTransform.sizeDelta=new Vector2(248,bottom);return bottom*scale;
 }
 void OnDestroy(){UILocalization.Changed-=RefreshLanguage;if(suitMaterial!=null)Destroy(suitMaterial);}
 void Icon(CardGuideKeyword keyword,Transform parent,float x,float y,float size,bool normalize=false){var box=Rect(keyword.id+" icon box",parent,x,y,size,size);box.gameObject.AddComponent<RectMask2D>();float fit=normalize&&keyword.tile==192?1.42f:1f;var raw=Rect(keyword.id+" icon",box,-size*(fit-1)*.5f,-size*(fit-1)*.5f,size*fit,size*fit).gameObject.AddComponent<RawImage>();var texture=Resources.Load<Texture2D>(keyword.texture);raw.texture=texture;raw.raycastTarget=false;if(texture!=null&&keyword.grid>0){int frame=keyword.frame;raw.uvRect=new Rect((frame%keyword.grid*keyword.pitch+2f)/texture.width,((keyword.grid-1-frame/keyword.grid)*keyword.pitch+2f)/texture.height,keyword.tile/(float)texture.width,keyword.tile/(float)texture.height);}}
 CardData FindCard(string rank){if(dealer==null)dealer=FindFirstObjectByType<HandDealer>();if(dealer==null)return null;return dealer.cardList.Find(c=>c!=null&&CardGuideData.Rank(c)==rank&&(rank=="Joker"||c.suit==Suit.Spade));}
 public void OpenKeyword(string id){SetTab(true);if(keywordRows.TryGetValue(id,out var row)){Canvas.ForceUpdateCanvases();float range=content.rect.height-Scroll.viewport.rect.height;Scroll.verticalNormalizedPosition=range>0?1-Mathf.Clamp01(-row.anchoredPosition.y/range):1;}}
}
