using System;
using UnityEngine;
using UnityEngine.UI;

public sealed class CustomizeScreen : MonoBehaviour
{
 RectTransform content,list,targets; Image preview; Text nameText,description,status,empty,section;
 CustomizePreviewInteraction previewInput;
 MenuBackgroundPreview menuPreview;
 CardFaceSlideshow faceSlideshow;
 bool MenuBackground=>category==2&&target==0;
 Button apply; Font font; int category,target,selected; readonly Button[] categories=new Button[4];
 LiquidResourceView resourcePreview;LiquidResourceSettings resourceSource;Button reverseButton;bool reversed;
 readonly Color ink=new Color(.94f,.89f,.78f),muted=new Color(.64f,.60f,.52f),accent=new Color(.78f,.63f,.36f);
 bool Faces=>category==0&&target==1;
 bool Resource=>category==1&&target==1;
 bool Available=>Faces||MenuBackground||category==0&&target==0||category==1&&(target==0||target==1);
 bool Background=>category==1;
 public static CustomizeScreen Create(RectTransform parent,Action back){var go=new GameObject("Customize cosmetics",typeof(RectTransform));go.layer=parent.gameObject.layer;go.transform.SetParent(parent,false);var r=(RectTransform)go.transform;r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;var ui=go.AddComponent<CustomizeScreen>();ui.Build(back);return ui;}
 RectTransform Rect(string name,Transform p,float x,float y,float w,float h){var go=new GameObject(name,typeof(RectTransform));go.layer=p.gameObject.layer;go.transform.SetParent(p,false);var r=(RectTransform)go.transform;r.anchorMin=r.anchorMax=r.pivot=new Vector2(0,1);r.anchoredPosition=new Vector2(x,-y);r.sizeDelta=new Vector2(w,h);return r;}
 DrawerSurface Surface(string name,Transform p,float x,float y,float w,float h,Color color,float radius=14){var r=Rect(name,p,x,y,w,h);var g=r.gameObject.AddComponent<DrawerSurface>();g.radius=radius;g.color=color;g.raycastTarget=false;return g;}
 Text Label(Transform p,string value,float x,float y,float w,float h,int size,Color? tint=null,TextAnchor align=TextAnchor.MiddleLeft){var r=Rect(value,p,x,y,w,h);var t=r.gameObject.AddComponent<Text>();t.font=font;t.text=value;t.fontSize=size;t.color=tint??ink;t.alignment=align;t.raycastTarget=false;t.horizontalOverflow=HorizontalWrapMode.Wrap;UILocalization.Bind(t);return t;}
 Button Button(Transform p,string title,float x,float y,float w,float h,Action action,int size=29){var g=Surface(title,p,x,y,w,h,new Color(.23f,.21f,.18f,.94f));var r=g.rectTransform;r.pivot=Vector2.one*.5f;r.anchoredPosition+=new Vector2(w*.5f,-h*.5f);g.raycastTarget=true;var b=g.gameObject.AddComponent<Button>();b.targetGraphic=g;b.navigation=new Navigation{mode=Navigation.Mode.None};b.onClick.AddListener(()=>action());Label(r,title,14,0,w-28,h,size,null,TextAnchor.MiddleCenter);r.gameObject.AddComponent<PolishedButtonMotion>();return b;}
 void Build(Action back)
 {
  font=Resources.Load<Font>("TCardResource/Lora-Regular")??Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
  content=Rect("Customize layout",transform,0,0,900,1950);content.anchorMin=content.anchorMax=content.pivot=Vector2.one*.5f;content.anchoredPosition=Vector2.zero;
  var veil=Rect("Quiet background veil",content,0,0,900,1950).gameObject.AddComponent<CustomizeVeilGraphic>();veil.color=new Color(.055f,.05f,.043f,.83f);veil.raycastTarget=false;
  Label(content,"PERSONAL COLLECTION",52,60,796,34,20,accent);
  Label(content,"Customize",49,106,799,100,69);
  string[] names={"Cards","Match","Menu","BGM"};
  for(int i=0;i<4;i++){int index=i;var b=Button(content,"",52+i*202,245,190,152,()=>SelectCategory(index));categories[i]=b;var icon=Rect("Category icon",b.transform,62,18,66,66).gameObject.AddComponent<CustomizeGlyph>();icon.Kind=i;icon.color=ink;icon.raycastTarget=false;Label(b.transform,names[i],4,99,182,42,27,null,TextAnchor.MiddleCenter);}
  Label(content,"CUSTOMIZE",52,435,796,32,20,muted);targets=Rect("Customization targets",content,52,486,796,70);
  section=Label(content,"OWNED DESIGNS",52,590,342,34,21,muted);Label(content,"PREVIEW",424,590,424,34,21,muted);
  var view=Rect("Owned designs scroll",content,52,644,342,980);var hit=view.gameObject.AddComponent<Image>();hit.color=Color.clear;view.gameObject.AddComponent<RectMask2D>();var scroll=view.gameObject.AddComponent<ScrollRect>();scroll.horizontal=false;scroll.movementType=ScrollRect.MovementType.Clamped;scroll.scrollSensitivity=36;scroll.viewport=view;list=Rect("Owned designs",view,0,0,342,980);scroll.content=list;scroll.decelerationRate=.08f;
  var frame=Surface("Black preview scene",content,424,644,424,680,Color.black,12);frame.gameObject.AddComponent<RectMask2D>();frame.raycastTarget=true;previewInput=frame.gameObject.AddComponent<CustomizePreviewInteraction>();
  var pr=Rect("Centered design preview",frame.transform,18,18,388,644);pr.pivot=Vector2.one*.5f;pr.anchoredPosition+=new Vector2(194,-322);preview=pr.gameObject.AddComponent<Image>();preview.color=Color.white;preview.preserveAspect=true;preview.raycastTarget=false;
  menuPreview=MenuBackgroundPreview.Create(frame.transform,font);
  faceSlideshow=CardFaceSlideshow.Create(frame.transform);
  empty=Label(frame.transform,"No design selected",24,240,376,170,28,muted,TextAnchor.MiddleCenter);
  resourceSource=Resources.Load<LiquidResourceSettings>("TCardResource/LiquidResourceSettings");
  var resourceRect=Rect("Resource palette preview",frame.transform,47,230,330,222);resourceRect.pivot=Vector2.one*.5f;resourceRect.anchoredPosition+=new Vector2(165,-111);
  resourcePreview=resourceRect.gameObject.AddComponent<LiquidResourceView>();resourcePreview.Initialize(resourceSource,null);
  resourcePreview.ConfigurePreviewEffects(frame.transform);
  resourcePreview.Settings.panelSize=new Vector2(330,222);resourcePreview.Settings.offset=Vector2.zero;resourcePreview.Settings.fontSize=110;resourcePreview.Settings.numberOffset=new Vector2(76,29);resourcePreview.Settings.cornerRadius=32;resourcePreview.SetAmount(3,5);resourceRect.gameObject.SetActive(false);
  resourcePreview.Settings.beamHeight=resourceSource.beamHeight*1.3f;resourcePreview.Settings.rootGlowWidth=resourceSource.rootGlowWidth*1.25f;resourcePreview.Settings.rootGlowHeight=resourceSource.rootGlowHeight*1.25f;resourcePreview.Settings.beamIntensity=resourceSource.beamIntensity*1.15f;
  reverseButton=Button(content,"Reverse",452,1148,368,66,()=>{if(ResourceColorPalette.CanReverse(selected)){reversed=!reversed;Refresh();}},26);reverseButton.gameObject.SetActive(false);
  nameText=Label(content,"",424,1360,424,90,33);description=Label(content,"",424,1465,424,126,24,muted,TextAnchor.UpperLeft);
  apply=Button(content,"Apply",424,1622,424,82,Apply,30);status=Label(content,"",424,1712,424,42,23,accent,TextAnchor.MiddleCenter);
  Surface("Footer divider",content,52,1780,796,1,new Color(1,1,1,.12f),0);
  var backButton=Button(content,"Back",614,1815,234,86,back,29);MenuBackStyle.Apply(backButton,font);
  SelectCategory(0);
 }
 void OnEnable(){if(content!=null)SelectCategory(category);}
 void Update(){if(content!=null){var p=(RectTransform)transform;content.localScale=Vector3.one*Mathf.Min(p.rect.width/900f,p.rect.height/1950f);}}
 public void SelectCategory(int index){category=Mathf.Clamp(index,0,3);target=0;foreach(var b in categories)if(b!=null)b.targetGraphic.color=new Color(.17f,.16f,.14f,.94f);categories[category].targetGraphic.color=new Color(.40f,.32f,.21f,.97f);RebuildTargets();SelectTarget(0);}
 void RebuildTargets(){for(int i=targets.childCount-1;i>=0;i--){var child=targets.GetChild(i);child.gameObject.SetActive(false);child.SetParent(null);Destroy(child.gameObject);}string[][] names={new[]{"Card back","Card face"},new[]{"Background","Resource","Effects"},new[]{"Background"},new[]{"Music"}};var choices=names[category];float width=(796-(choices.Length-1)*14)/choices.Length;for(int i=0;i<choices.Length;i++){int n=i;Button(targets,choices[i],i*(width+14),0,width,70,()=>SelectTarget(n),27);}}
 public void SelectResource(){SelectCategory(1);SelectTarget(1);}
 void SelectTarget(int index){target=index;reversed=ResourceColorPalette.Reversed;selected=Available?(Faces?CardFaceCosmetics.Selected:MenuBackground?MenuBackgroundSets.Selected:Resource?ResourceColorPalette.Selected:Background?MatchCosmetics.Background:MatchCosmetics.Back):0;for(int i=0;i<targets.childCount;i++)targets.GetChild(i).GetComponent<Button>().targetGraphic.color=i==index?new Color(.39f,.32f,.22f):new Color(.18f,.17f,.15f);list.anchoredPosition=Vector2.zero;Refresh();}
 int DesignCount=>Faces?CardFaceCosmetics.Count:MenuBackground?MenuBackgroundSets.Count:Resource?ResourceColorPalette.Presets.Length:Background?MatchCosmetics.BackgroundCount:MatchCosmetics.BackCount;
 void Refresh(){previewInput.HidePreview();foreach(Transform child in list){child.gameObject.SetActive(false);Destroy(child.gameObject);}preview.enabled=Available&&!Resource&&!MenuBackground&&!Faces;faceSlideshow.gameObject.SetActive(Faces);if(Faces)faceSlideshow.Show(selected);menuPreview.gameObject.SetActive(MenuBackground);resourcePreview.gameObject.SetActive(Resource);reverseButton.gameObject.SetActive(Resource&&ResourceColorPalette.CanReverse(selected));empty.enabled=!Available;apply.gameObject.SetActive(Available);section.text="OWNED DESIGNS  /  "+(Available?DesignCount:0).ToString("00");
  if(!Available){Label(list,"Your collection starts here",16,30,310,110,28);Label(list,"Designs for this category will appear here when available.",16,154,310,160,24,muted,TextAnchor.UpperLeft);nameText.text="Coming soon";description.text="This customization category is being prepared.";status.text="";return;}
  if(MenuBackground){RefreshMenu();return;}
  if(Resource){RefreshResource();previewInput.ShowResource(resourcePreview);return;}
  for(int i=0;i<DesignCount;i++){int n=i;var b=Button(list,"",0,i*218,342,198,()=>{selected=n;Refresh();});b.targetGraphic.color=i==selected?new Color(.36f,.29f,.20f):new Color(.15f,.145f,.13f);var thumb=Rect("Design thumbnail",b.transform,16,18,88,150).gameObject.AddComponent<Image>();thumb.rectTransform.pivot=Vector2.one*.5f;thumb.rectTransform.anchoredPosition+=new Vector2(44,-75);thumb.sprite=Sprite(i);thumb.preserveAspect=true;thumb.raycastTarget=false;Label(b.transform,Name(i),122,20,204,108,Faces?22:27);Label(b.transform,i==Equipped?"Equipped":"Owned",122,139,204,34,21,i==Equipped?accent:muted);}
  list.sizeDelta=new Vector2(342,Mathf.Max(980,DesignCount*218));preview.sprite=Sprite(selected);if(!Background&&!Faces){preview.enabled=false;var dealer=FindFirstObjectByType<HandDealer>(FindObjectsInactive.Include);var ace=dealer!=null?dealer.cardList.Find(c=>c!=null&&c.suit==Suit.Spade&&CardGuideData.Rank(c)=="A"):null;previewInput.ShowCard(Faces?MatchCosmetics.BackSprite(MatchCosmetics.Back):Sprite(selected),Faces?Sprite(selected):ace!=null?ace.artwork:null,Faces);}nameText.text=Name(selected);description.text=Faces?CardFaceCosmetics.Collection(selected).description:Background?MatchCosmetics.BackgroundDescription(selected):(selected==0?"Crimson diamonds framed in antique gold.":"Deep emerald and a geometric gold gemstone.");status.text=selected==Equipped?"Equipped":"Ready to apply";apply.interactable=selected!=Equipped;
 }
 int Equipped=>Faces?CardFaceCosmetics.Selected:MenuBackground?MenuBackgroundSets.Selected:Background?MatchCosmetics.Background:MatchCosmetics.Back;
 Sprite Sprite(int i)=>Faces?CardFaceCosmetics.Preview(i):MenuBackground?MenuBackgroundSets.PosterSprite(i,MenuScreenNavigation.Page.Main):Background?MatchCosmetics.BackgroundSprite(i):MatchCosmetics.BackSprite(i);
 string Name(int i)=>Faces?CardFaceCosmetics.Collection(i).displayName:MenuBackground?MenuBackgroundSets.Name(i):Background?MatchCosmetics.BackgroundName(i):(i==0?"Crimson Diamond":"Emerald Gem");
 void RefreshMenu(){
  for(int i=0;i<DesignCount;i++){int n=i;var b=Button(list,"",0,i*218,342,198,()=>{selected=n;Refresh();});b.targetGraphic.color=i==selected?new Color(.36f,.29f,.20f):new Color(.15f,.145f,.13f);var thumb=Rect("Menu set thumbnail",b.transform,16,18,88,150).gameObject.AddComponent<Image>();thumb.rectTransform.pivot=Vector2.one*.5f;thumb.rectTransform.anchoredPosition+=new Vector2(44,-75);thumb.sprite=Sprite(i);thumb.preserveAspect=true;thumb.raycastTarget=false;Label(b.transform,Name(i),122,20,204,108,Faces?22:27);Label(b.transform,i==Equipped?"Equipped":"Owned",122,139,204,34,21,i==Equipped?accent:muted);}
  list.sizeDelta=new Vector2(342,980);menuPreview.Show(selected);nameText.text=Name(selected);description.text=MenuBackgroundSets.Description(selected);status.text=selected==Equipped?"Equipped":"Ready to apply";apply.interactable=selected!=Equipped;
 }
 void RefreshResource(){
  if(!ResourceColorPalette.CanReverse(selected))reversed=false;
  for(int i=0;i<DesignCount;i++){int n=i;var b=Button(list,"",0,i*142,342,126,()=>{selected=n;Refresh();});b.targetGraphic.color=i==selected?new Color(.36f,.29f,.20f):new Color(.15f,.145f,.13f);ResourceColorPalette.Colors(resourceSource,i,reversed,out var vessel,out var liquid);Surface("Vessel swatch",b.transform,16,23,27,79,vessel,7);Surface("Liquid swatch",b.transform,47,23,27,79,liquid,7);Label(b.transform,ResourceColorPalette.Presets[i].Name,91,13,235,67,25);Label(b.transform,i==ResourceColorPalette.Selected&&(reversed&&ResourceColorPalette.CanReverse(i))==ResourceColorPalette.Reversed?"Equipped":"Owned",91,83,235,30,20,muted);}
  list.sizeDelta=new Vector2(342,Mathf.Max(980,DesignCount*142));ResourceColorPalette.Apply(resourcePreview.Settings,resourceSource,selected,reversed);nameText.text=ResourceColorPalette.Presets[selected].Name;description.text="Vessel / Liquid\nCharge effects follow the liquid color.";bool equipped=selected==ResourceColorPalette.Selected&&reversed==ResourceColorPalette.Reversed;status.text=equipped?"Equipped":"Ready to apply";apply.interactable=!equipped;reverseButton.GetComponentInChildren<Text>().text=reversed?"Reverse: On":"Reverse";
 }
 void Apply(){if(Faces)CardFaceCosmetics.Save(selected);else if(MenuBackground)MenuBackgroundSets.Save(selected);else if(Resource)ResourceColorPalette.Save(selected,reversed);else MatchCosmetics.Save(Background,selected);Refresh();}
}
