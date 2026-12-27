using System;
using UnityEngine;
using UnityEngine.UI;

[Serializable] public sealed class RulebookSection { public string id,title,body; }
[Serializable] public sealed class RulebookDocument { public string language,title; public RulebookSection[] sections; }

// Menu references are independent of the in-match drawer and never change the selected rules.
public sealed class OptionsLibraryView : MonoBehaviour
{
    public Slider BgmSlider {get;private set;}
    public Slider SeSlider {get;private set;}
    public ScrollRect RuleScroll {get;private set;}
    public string CurrentView {get;private set;}="Index";
    public RulebookDocument Document {get;private set;}
    public CardGuideView CardList {get;private set;}
    public bool Regular {get;private set;}
    public Button CasualTab {get;private set;}
    public Button RegularTab {get;private set;}
    RectTransform panel,header;Text windowTitle;GameObject index,reader,cards,modeBar,audioPage,languagePage;Font font;Button englishLanguage,japaneseLanguage;
    readonly Color ink=new Color(.95f,.92f,.85f),gold=new Color(.80f,.71f,.52f);
    public void Initialize(Font typeface)
    {
        font=Resources.Load<Font>("TCardResource/Lora-Regular")??typeface;LoadDocument();UILocalization.Scope(transform);UILocalization.Changed+=RefreshLanguage;
        header=Rect("Options page heading",transform,0,0,900,1950);header.anchorMin=header.anchorMax=header.pivot=Vector2.one*.5f;
        Label(header,"GAME REFERENCE",52,60,796,34,20,new Color(.78f,.63f,.36f));
        var pageTitle=Label(header,"Options",49,106,799,100,69,new Color(.94f,.89f,.78f));pageTitle.alignment=TextAnchor.MiddleLeft;
        panel=Rect("Options reference panel",transform,0,0,600,1180);panel.anchorMin=panel.anchorMax=panel.pivot=Vector2.one*.5f;
        var surface=panel.gameObject.AddComponent<DrawerSurface>();surface.radius=22;surface.color=new Color(.055f,.052f,.047f,.97f);surface.raycastTarget=true;
        index=Rect("Options reference index",panel,0,0,600,1180).gameObject;
        windowTitle=Label(panel,"",34,-108,532,88,56,ink);windowTitle.gameObject.name="Reference window heading";
        Entry("Rulebook","Complete rules for Casual and Regular",28,OpenRulebook);
        Entry("Card List","Cards, effects and icons",168,OpenCardList);
        Entry("Audio","Music and sound effect levels",308,OpenAudio);
        Entry("Language","Choose your language",448,()=>Show("Language"));
        BuildAudio();
        languagePage=Rect("Language controls",panel,0,0,600,1180).gameObject;
        englishLanguage=LanguageButton("English",72,"en");japaneseLanguage=LanguageButton("日本語",204,"ja");
        modeBar=Rect("Reference mode selector",panel,0,24,600,56).gameObject;CasualTab=ModeButton(36,"Casual",false);RegularTab=ModeButton(306,"Regular",true);
        cards=Rect("Separate card list",panel,0,82,300,600).gameObject;cards.transform.localScale=Vector3.one*2;
        CardList=cards.AddComponent<CardGuideView>();CardList.Initialize(FindFirstObjectByType<HandDealer>(FindObjectsInactive.Include),true);CardList.SetReferenceMode(false);CardList.SetTitleVisible(false);
        BuildRulebook();PaintModes();
        Show("Index");Fit();
    }
    void LoadDocument(){Document=JsonUtility.FromJson<RulebookDocument>(Resources.Load<TextAsset>("TCardRulebook/rules-"+UILocalization.Code).text);}
    Button LanguageButton(string caption,float y,string code){var rt=Rect(caption,languagePage.transform,36,y,528,100);var face=rt.gameObject.AddComponent<DrawerSurface>();face.radius=12;face.color=new Color(.24f,.21f,.16f);var button=rt.gameObject.AddComponent<Button>();button.targetGraphic=face;button.onClick.AddListener(()=>UILocalization.SetLanguage(code));var label=Label(rt,caption,20,0,488,100,32,ink);label.alignment=TextAnchor.MiddleCenter;return button;}
    void RefreshLanguage(){if(CardList==null)return;LoadDocument();CardList.SetLanguage(UILocalization.Code);BuildRulebook();Show(CurrentView);}
    void OnDestroy(){UILocalization.Changed-=RefreshLanguage;}
    RectTransform Rect(string name,Transform parent,float x,float y,float w,float h)
    {
        var go=new GameObject(name,typeof(RectTransform));go.layer=gameObject.layer;go.transform.SetParent(parent,false);
        var r=(RectTransform)go.transform;r.anchorMin=r.anchorMax=r.pivot=new Vector2(0,1);r.anchoredPosition=new Vector2(x,-y);r.sizeDelta=new Vector2(w,h);return r;
    }
    Text Label(Transform parent,string text,float x,float y,float width,float height,int size,Color color)
    {
        var r=Rect(text.Length>40?"Rulebook text":text,parent,x,y,width,height);var t=r.gameObject.AddComponent<Text>();t.font=font;t.fontSize=size;t.text=text;t.color=color;
        t.lineSpacing=1.22f;t.alignment=TextAnchor.UpperLeft;t.horizontalOverflow=HorizontalWrapMode.Wrap;t.verticalOverflow=VerticalWrapMode.Truncate;t.raycastTarget=false;UILocalization.Bind(t);return t;
    }
    void Entry(string title,string description,float y,UnityEngine.Events.UnityAction action)
    {
        var r=Rect(title,index.transform,36,y,528,110);var surface=r.gameObject.AddComponent<DrawerSurface>();surface.radius=12;surface.color=new Color(.20f,.18f,.14f,.95f);
        var b=r.gameObject.AddComponent<Button>();b.targetGraphic=surface;b.onClick.AddListener(action);var nav=b.navigation;nav.mode=Navigation.Mode.None;b.navigation=nav;
        Label(r,title,24,16,480,42,30,ink);Label(r,description,24,65,480,31,18,gold);r.gameObject.AddComponent<PolishedButtonMotion>();
    }
    void BuildAudio()
    {
        audioPage=Rect("Audio controls",panel,0,0,600,1180).gameObject;
        BgmSlider=Volume("BGM",72,GameAudioSettings.BGM,GameAudioSettings.SetBGM);
        SeSlider=Volume("SE",250,GameAudioSettings.SE,GameAudioSettings.SetSE);
    }
    Slider Volume(string caption,float y,float value,UnityEngine.Events.UnityAction<float> change)
    {
        Label(audioPage.transform,caption,40,y,400,48,30,ink);
        var number=Label(audioPage.transform,"",448,y,112,48,24,gold);number.alignment=TextAnchor.MiddleRight;
        var rt=Rect(caption+" volume",audioPage.transform,48,y+64,504,64);
        var touch=rt.gameObject.AddComponent<Image>();touch.color=Color.clear;
        var slider=rt.gameObject.AddComponent<Slider>();slider.minValue=0;slider.maxValue=1;
        var track=Rect("Track",rt,0,29,504,6).gameObject.AddComponent<DrawerSurface>();track.radius=3;track.color=new Color(1,1,1,.14f);track.raycastTarget=false;
        var fill=Rect("Fill",track.transform,0,0,504,6).gameObject.AddComponent<DrawerSurface>();fill.radius=3;fill.color=gold;fill.raycastTarget=false;
        fill.rectTransform.anchorMin=Vector2.zero;fill.rectTransform.anchorMax=Vector2.one;fill.rectTransform.offsetMin=fill.rectTransform.offsetMax=Vector2.zero;
        var area=Rect("Handle area",rt,0,16,504,32);
        var handle=Rect("Volume thumb",area,0,0,32,32).gameObject.AddComponent<DrawerSurface>();handle.radius=16;handle.color=ink;
        handle.rectTransform.pivot=Vector2.one*.5f;handle.rectTransform.sizeDelta=new Vector2(32,0);handle.rectTransform.anchoredPosition=Vector2.zero;
        slider.fillRect=fill.rectTransform;slider.handleRect=handle.rectTransform;slider.targetGraphic=handle;
        var navigation=slider.navigation;navigation.mode=Navigation.Mode.None;slider.navigation=navigation;
        slider.SetValueWithoutNotify(value);number.text=Mathf.RoundToInt(value*100)+"%";
        slider.onValueChanged.AddListener(v=>{change(v);number.text=Mathf.RoundToInt(v*100)+"%";});return slider;
    }
    public void OpenAudio(){Show("Audio");BgmSlider.value=GameAudioSettings.BGM;SeSlider.value=GameAudioSettings.SE;}
    void OnDisable(){if(audioPage!=null)GameAudioSettings.Save();}
    void BuildRulebook()
    {
        if(reader!=null){reader.SetActive(false);Destroy(reader);}
        reader=Rect("Independent rulebook reader",panel,0,0,600,1180).gameObject;
        var viewport=Rect("Rulebook scroll viewport",reader.transform,34,112,532,1016);viewport.gameObject.AddComponent<RectMask2D>();var touch=viewport.gameObject.AddComponent<Image>();touch.color=Color.clear;
        var content=Rect("English rulebook content",viewport,0,0,506,0);
        RuleScroll=viewport.gameObject.AddComponent<ScrollRect>();RuleScroll.viewport=viewport;RuleScroll.content=content;RuleScroll.horizontal=false;RuleScroll.vertical=true;
        RuleScroll.movementType=ScrollRect.MovementType.Clamped;RuleScroll.inertia=true;RuleScroll.decelerationRate=.12f;RuleScroll.scrollSensitivity=36;
        float y=0;
        foreach(var section in Document.sections)
        {
            var heading=Label(content,section.title,0,y,506,50,28,gold);heading.gameObject.name="Section / "+section.id;
            y+=Mathf.Ceil(heading.preferredHeight)+18;
            if(section.id=="cards")y+=CardList.AppendReferenceCards(content,y,506f/248f,Regular)+44;
            else if(section.id=="keywords")y+=CardList.AppendReferenceIcons(content,y,506f/248f)+44;
            else{
                var body=Label(content,section.body,0,y,506,10,26,ink);float height=Mathf.Ceil(body.preferredHeight)+6;body.rectTransform.sizeDelta=new Vector2(506,height);y+=height+44;
                if(section.id=="raise")y+=CardList.AppendReferenceCards(content,y,506f/248f,Regular,true)+44;
                if(section.id=="modes"){Label(content,"Regular suit advantage",0,y,506,48,26,gold);y+=64;y+=CardList.AppendSuitDiagram(content,y,506f/248f)+44;}
            }
        }
        content.sizeDelta=new Vector2(506,y);
        var track=Rect("Rulebook scroll track",viewport,524,0,6,1016);var bg=track.gameObject.AddComponent<Image>();bg.color=new Color(1,1,1,.08f);
        var thumb=Rect("Rulebook scroll thumb",track,0,0,6,1016);thumb.anchorMin=Vector2.zero;thumb.anchorMax=Vector2.one;thumb.offsetMin=thumb.offsetMax=Vector2.zero;
        var face=thumb.gameObject.AddComponent<Image>();face.color=new Color(gold.r,gold.g,gold.b,.8f);
        var bar=track.gameObject.AddComponent<Scrollbar>();bar.handleRect=thumb;bar.targetGraphic=face;bar.direction=Scrollbar.Direction.BottomToTop;
        RuleScroll.verticalScrollbar=bar;RuleScroll.verticalScrollbarVisibility=ScrollRect.ScrollbarVisibility.AutoHide;
    }
    public void OpenRulebook(){Show("Rulebook");RuleScroll.StopMovement();Canvas.ForceUpdateCanvases();RuleScroll.verticalNormalizedPosition=1;}
    public void OpenCardList(){Show("Card List");}
    Button ModeButton(float x,string caption,bool regular)
    {
        var r=Rect(caption+" reference tab",modeBar.transform,x,0,258,56);var surface=r.gameObject.AddComponent<DrawerSurface>();surface.radius=10;
        var b=r.gameObject.AddComponent<Button>();b.targetGraphic=surface;b.onClick.AddListener(()=>SetReferenceMode(regular));var nav=b.navigation;nav.mode=Navigation.Mode.None;b.navigation=nav;
        var label=Label(r,caption,0,0,258,56,23,ink);label.alignment=TextAnchor.MiddleCenter;return b;
    }
    void PaintModes(){((DrawerSurface)CasualTab.targetGraphic).color=!Regular?new Color(.44f,.35f,.22f):new Color(.16f,.15f,.13f);((DrawerSurface)RegularTab.targetGraphic).color=Regular?new Color(.44f,.35f,.22f):new Color(.16f,.15f,.13f);}
    public void SetReferenceMode(bool regular){Regular=regular;CardList.SetReferenceMode(regular);BuildRulebook();PaintModes();Show(CurrentView);if(CurrentView=="Rulebook")OpenRulebook();}
    public bool ReturnToIndex(){if(CurrentView=="Index")return false;Show("Index");return true;}
    void Show(string view){if(CurrentView=="Audio")GameAudioSettings.Save();CurrentView=view;languagePage.SetActive(view=="Language");englishLanguage.targetGraphic.color=UILocalization.Japanese?new Color(.20f,.18f,.14f):new Color(.44f,.35f,.22f);japaneseLanguage.targetGraphic.color=UILocalization.Japanese?new Color(.44f,.35f,.22f):new Color(.20f,.18f,.14f);audioPage.SetActive(view=="Audio");header.gameObject.SetActive(view=="Index");index.SetActive(view=="Index");reader.SetActive(view=="Rulebook");cards.SetActive(view=="Card List");modeBar.SetActive(view=="Rulebook"||view=="Card List");windowTitle.text=view=="Rulebook"?Document.title:view=="Card List"?CardList.Data.Text("guide.title"):view=="Audio"?"Audio":view=="Language"?"Language":"";windowTitle.gameObject.SetActive(view!="Index");modeBar.transform.SetAsLastSibling();}
    void OnEnable(){if(panel!=null)Show("Index");}
    void LateUpdate(){Fit();}
    void Fit()
    {
        if(panel==null)return;var area=((RectTransform)transform).rect;
        float scale=Mathf.Min(area.width*.95f/600f,area.height*.74f/1180f);panel.localScale=Vector3.one*scale;
        header.localScale=Vector3.one*Mathf.Min(area.width/900f,area.height/1950f);
        panel.anchoredPosition=new Vector2(0,-area.height*.05f);
    }
}
