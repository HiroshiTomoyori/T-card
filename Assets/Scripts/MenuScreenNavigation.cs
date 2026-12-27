using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Menu-only navigation: never changes match UI, rules or background playback.
[DisallowMultipleComponent]
public sealed class MenuScreenNavigation : MonoBehaviour
{
    public enum Page { Main, ModeSelect, Options, Customize, Shop }
    public Page CurrentPage { get; private set; }
    public MenuNavigationSettings settings;
    TitleManager title;
    MenuBackgroundPlayback menuBackground;
    public MenuBackgroundPlayback BackgroundPlayback=>menuBackground;
    Canvas canvas;
    readonly Dictionary<Page,RectTransform> pages=new Dictionary<Page,RectTransform>();
    readonly Dictionary<Page,Button> backButtons=new Dictionary<Page,Button>();
    readonly List<GameObject> mainControls=new List<GameObject>();
    readonly List<bool> mainActive=new List<bool>();
    readonly List<Button> originalButtons=new List<Button>();
    readonly List<Button.ButtonClickedEvent> originalEvents=new List<Button.ButtonClickedEvent>();

    RectTransform transitionRoot;
    Image transitionShade;
    RectTransform transitionMatte;
    readonly Dictionary<RectTransform,Vector2> transitionOrigins=new Dictionary<RectTransform,Vector2>();
    Coroutine transition;
    bool transitioning;
    public bool IsTransitioning=>transitioning;
    public float TransitionDarkness=>transitionShade!=null&&transitionRoot.gameObject.activeSelf?transitionShade.color.a:0;
    Font font;
    bool built,startingMatch;
    Vector2 lastScreen;
    Rect lastSafeArea;
    static readonly string[] ItemNames={"PlayButtonParent","CustomButtonParent","OptionButtonParent","CreditsButtonParent"};
    static readonly Page[] ItemPages={Page.ModeSelect,Page.Customize,Page.Options,Page.Shop};
    static bool returnToMode;
    public static void ReturnToModeSelect()
    {
        returnToMode=true;Time.timeScale=1f;
        // Reload the match scene so coroutines, input locks, cards and video decoders are released together.
        SceneManager.LoadScene(SceneManager.GetActiveScene().path);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset(){SceneManager.sceneLoaded-=Install;}
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register(){SceneManager.sceneLoaded-=Install;SceneManager.sceneLoaded+=Install;}
    static void Install(Scene scene,LoadSceneMode mode)
    {
        foreach(var owner in Object.FindObjectsByType<TitleManager>(FindObjectsInactive.Include,FindObjectsSortMode.None))
            if(owner.gameObject.scene==scene&&!owner.TryGetComponent<MenuScreenNavigation>(out _))owner.gameObject.AddComponent<MenuScreenNavigation>();
    }
    void Awake(){title=GetComponent<TitleManager>();menuBackground=gameObject.AddComponent<MenuBackgroundPlayback>();menuBackground.PrepareInitial(title!=null?title.difficultyBackgroundImage:null,returnToMode?Page.ModeSelect:Page.Main);}
    IEnumerator Start(){yield return null;Build();if(built&&MenuAvailable)yield return RevealInitialMenu();}
    IEnumerator RevealInitialMenu()
    {
        transitioning=true;SetTransitionForeground();transitionRoot.gameObject.SetActive(true);transitionShade.color=Color.black;
        try
        {
            while(!menuBackground.IsReady)yield return null;
            for(float t=0;t<.18f;t+=Time.unscaledDeltaTime){transitionShade.color=new Color(0,0,0,1-Mathf.SmoothStep(0,1,t/.18f));yield return null;}
        }
        finally{ResetTransition();}
    }
    void SetTransitionForeground()
    {
        var foreground=transitionRoot.GetComponent<Canvas>();int highest=canvas.sortingOrder+40;
        foreach(var layer in canvas.GetComponentsInChildren<Canvas>())if(layer!=foreground&&layer.transform!=transitionMatte)highest=Mathf.Max(highest,layer.sortingOrder);
        foreground.sortingOrder=Mathf.Min(32767,highest+1);
    }
    bool MenuAvailable => built&&title!=null&&title.difficultyScreen!=null&&title.difficultyScreen.activeInHierarchy&&
        (title.gameScreen==null||!title.gameScreen.activeSelf)&&(title.loadingScreen==null||!title.loadingScreen.activeSelf);
    void Build()
    {
        title=GetComponent<TitleManager>();if(title==null||title.difficultyScreen==null)return;
        canvas=title.difficultyScreen.GetComponentInParent<Canvas>()?.rootCanvas;if(canvas==null)return;
        // The legacy menu panel used a translucent white sprite behind the background.
        // Sliding its smaller background image exposed that white stock at the edges.
        var backing=title.difficultyScreen.GetComponent<Image>();
        if(backing!=null&&backing!=title.difficultyBackgroundImage)
        {
            backing.sprite=null;backing.overrideSprite=null;backing.material=null;
            backing.type=Image.Type.Simple;backing.color=Color.black;
        }
        if(settings==null)settings=Resources.Load<MenuNavigationSettings>("TCardMenu/Navigation/MenuNavigationSettings");
        if(settings==null)settings=ScriptableObject.CreateInstance<MenuNavigationSettings>();
        font=Resources.Load<Font>("TCardResource/Lora-Regular")??Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        foreach(var tr in title.difficultyScreen.GetComponentsInChildren<Transform>(true))
        {
            int index=System.Array.IndexOf(ItemNames,tr.name);
            if(index>=0)
            {
                Remember(tr.gameObject);
                var button=tr.GetComponent<Button>();if(button==null)button=tr.GetComponentInChildren<Button>(true);
                if(button!=null)
                {
                    originalButtons.Add(button);originalEvents.Add(button.onClick);
                    button.onClick=new Button.ButtonClickedEvent();Page destination=ItemPages[index];
                    button.onClick.AddListener(()=>GoTo(destination));
                }
            }
            if(tr.name=="MainMenuText")Remember(tr.gameObject);
        }
        AttachSwipe(title.difficultyScreen);
        // Empty menu areas must receive UI gestures as well as the four buttons.
        if(title.difficultyBackgroundImage!=null)title.difficultyBackgroundImage.raycastTarget=true;
        foreach(Page page in new[]{Page.ModeSelect,Page.Options,Page.Customize,Page.Shop})CreatePage(page);
        menuBackground.Initialize(title.difficultyBackgroundImage,pages);
        CreateTransition();
        built=true;CurrentPage=Page.Main;Layout();
        TCardFramePacing.SetMenuActive(true);
        if(returnToMode){returnToMode=false;ApplyPage(Page.ModeSelect);}
    }
    void Remember(GameObject go){if(mainControls.Contains(go))return;mainControls.Add(go);mainActive.Add(go.activeSelf);}
    void AttachSwipe(GameObject go)
    {
        if(!go.TryGetComponent<MenuSwipeRelay>(out var swipe))swipe=go.AddComponent<MenuSwipeRelay>();
        swipe.owner=this;
    }
    void CreatePage(Page page)
    {
        var root=new GameObject(page+" menu screen",typeof(RectTransform),typeof(Canvas),typeof(GraphicRaycaster));
        root.layer=canvas.gameObject.layer;root.transform.SetParent(canvas.transform,false);
        var rect=root.GetComponent<RectTransform>();rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;
        var layer=root.GetComponent<Canvas>();layer.overrideSorting=true;layer.sortingLayerID=canvas.sortingLayerID;layer.sortingOrder=canvas.sortingOrder+40;
        var background=new GameObject("Page background",typeof(RectTransform),typeof(CanvasRenderer),typeof(RawImage));background.layer=root.layer;background.transform.SetParent(rect,false);
        var image=background.GetComponent<RawImage>();image.texture=Resources.Load<Texture2D>("TCardMenu/Navigation/"+page);image.color=image.texture!=null?Color.white:new Color(.08f,.07f,.06f,1);
        var bg=image.rectTransform;bg.anchorMin=Vector2.zero;bg.anchorMax=Vector2.one;bg.offsetMin=bg.offsetMax=Vector2.zero;
        pages.Add(page,rect);AttachSwipe(root);UILocalization.Scope(rect);
        backButtons.Add(page,CreateButton(rect,"Back",Back));
        if(page==Page.ModeSelect)
        {
            var selection=root.AddComponent<CpuModeSelectView>();
            selection.Initialize(font,(cpu,regular)=>StartMatch(cpu,regular));

        }
        if(page==Page.Customize){backButtons[page].gameObject.SetActive(false);CustomizeScreen.Create(rect,Back);}
        if(page==Page.Options){var library=root.AddComponent<OptionsLibraryView>();library.Initialize(font);backButtons[page].onClick.RemoveAllListeners();backButtons[page].onClick.AddListener(()=>{if(!library.ReturnToIndex())Back();});}
        root.SetActive(false);
    }
    Button CreateButton(RectTransform parent,string label,UnityEngine.Events.UnityAction action)
    {
        var go=new GameObject(label,typeof(RectTransform),typeof(CanvasRenderer),typeof(Image),typeof(Button));go.layer=parent.gameObject.layer;go.transform.SetParent(parent,false);
        var image=go.GetComponent<Image>();image.color=new Color(.10f,.095f,.085f,.9f);
        var button=go.GetComponent<Button>();button.targetGraphic=image;button.onClick.AddListener(action);
        var navigation=button.navigation;navigation.mode=Navigation.Mode.None;button.navigation=navigation;
        var caption=new GameObject("Label",typeof(RectTransform),typeof(CanvasRenderer),typeof(Text));caption.layer=go.layer;caption.transform.SetParent(go.transform,false);
        var text=caption.GetComponent<Text>();text.text=label;text.font=font;text.color=new Color(.97f,.95f,.90f);text.alignment=TextAnchor.MiddleCenter;text.raycastTarget=false;
        text.resizeTextForBestFit=true;text.resizeTextMinSize=12;text.resizeTextMaxSize=36;
        var rt=text.rectTransform;rt.anchorMin=Vector2.zero;rt.anchorMax=Vector2.one;rt.offsetMin=new Vector2(6,3);rt.offsetMax=new Vector2(-6,-3);
        if(label=="Back")MenuBackStyle.Apply(button,font);
        return button;
    }
    public void GoTo(Page page)
    {
        if(!MenuAvailable||startingMatch||transitioning||page==CurrentPage||!System.Enum.IsDefined(typeof(Page),page))return;
        transition=StartCoroutine(ChangePage(page));
    }
    void ApplyPage(Page page)
    {
        CurrentPage=page;
        if(menuBackground!=null)menuBackground.Show(page,MenuAvailable&&!startingMatch);
        for(int i=0;i<mainControls.Count;i++)if(mainControls[i]!=null)mainControls[i].SetActive(page==Page.Main&&mainActive[i]);
        foreach(var pair in pages)pair.Value.gameObject.SetActive(pair.Key==page);
        if(EventSystem.current!=null)EventSystem.current.SetSelectedGameObject(null);
        Layout();
    }
    void CreateTransition()
    {
        var matte=new GameObject("Menu transition black margins",typeof(RectTransform),typeof(Canvas),typeof(CanvasRenderer),typeof(Image));
        matte.layer=canvas.gameObject.layer;matte.transform.SetParent(canvas.transform,false);
        transitionMatte=matte.GetComponent<RectTransform>();transitionMatte.anchorMin=Vector2.zero;transitionMatte.anchorMax=Vector2.one;transitionMatte.offsetMin=transitionMatte.offsetMax=Vector2.zero;
        matte.GetComponent<Image>().color=Color.black;matte.GetComponent<Image>().raycastTarget=false;matte.SetActive(false);
        var go=new GameObject("Menu transition",typeof(RectTransform),typeof(Canvas),typeof(GraphicRaycaster),typeof(CanvasRenderer),typeof(Image));
        go.layer=canvas.gameObject.layer;go.transform.SetParent(canvas.transform,false);
        transitionRoot=go.GetComponent<RectTransform>();transitionRoot.anchorMin=Vector2.zero;transitionRoot.anchorMax=Vector2.one;transitionRoot.offsetMin=transitionRoot.offsetMax=Vector2.zero;
        var layer=go.GetComponent<Canvas>();layer.overrideSorting=true;layer.sortingLayerID=canvas.sortingLayerID;layer.sortingOrder=canvas.sortingOrder+41;
        transitionShade=go.GetComponent<Image>();transitionShade.color=Color.clear;transitionShade.raycastTarget=true;go.SetActive(false);
    }
    IEnumerator ChangePage(Page destination)
    {
        transitioning=true;
        var outgoing=PageRect(CurrentPage);var incoming=PageRect(destination);
        Vector2 outgoingHome=outgoing.anchoredPosition,incomingHome=incoming.anchoredPosition;
        transitionOrigins.Clear();transitionOrigins[outgoing]=outgoingHome;transitionOrigins[incoming]=incomingHome;
        Vector2 direction=TransitionDirection(CurrentPage,destination);
        Vector2 shift=Vector2.Scale(direction,((RectTransform)canvas.transform).rect.size)*settings.transitionSlideFraction;
        SetTransitionForeground();
        transitionShade.color=Color.clear;transitionRoot.gameObject.SetActive(true);PlaceTransitionMatte(outgoing);
        float duration=Mathf.Max(.01f,settings.transitionDuration)*.5f;
        try
        {
            for(float t=0;t<duration;t+=Time.unscaledDeltaTime)
            {
                float p=Mathf.Clamp01(t/duration);
                outgoing.anchoredPosition=outgoingHome+shift*(p*p);
                transitionShade.color=new Color(0,0,0,Mathf.SmoothStep(0,1,p));yield return null;
            }
            // Swap only while fully black, and show black for a real rendered frame even at zero hold.
            transitionShade.color=Color.black;outgoing.anchoredPosition=outgoingHome;
            ApplyPage(destination);PlaceTransitionMatte(incoming);incoming.anchoredPosition=incomingHome-shift;
            yield return null;
            if(settings.transitionBlackHold>0)yield return new WaitForSecondsRealtime(settings.transitionBlackHold);
            while(!menuBackground.IsReady)yield return null;
            for(float t=0;t<duration;t+=Time.unscaledDeltaTime)
            {
                float p=Mathf.Clamp01(t/duration),ease=1-Mathf.Pow(1-p,3);
                incoming.anchoredPosition=incomingHome-shift*(1-ease);
                transitionShade.color=new Color(0,0,0,1-Mathf.SmoothStep(0,1,p));yield return null;
            }
        }
        finally { ResetTransition(); }
    }
    RectTransform PageRect(Page page)=>page==Page.Main?(RectTransform)title.difficultyScreen.transform:pages[page];
    internal Vector2 MainTransitionScreenOffset(Transform element)
    {
        if(!transitioning||title==null||title.difficultyScreen==null)return Vector2.zero;
        var main=(RectTransform)title.difficultyScreen.transform;
        if(!element.IsChildOf(main)||!transitionOrigins.TryGetValue(main,out var home))return Vector2.zero;
        Vector3 displacement=main.parent.TransformVector(main.anchoredPosition-home);
        var camera=canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera;
        return RectTransformUtility.WorldToScreenPoint(camera,main.position)-
            RectTransformUtility.WorldToScreenPoint(camera,main.position-displacement);
    }
    static Vector2 PagePosition(Page page)
    {
        switch(page){case Page.ModeSelect:return Vector2.right;case Page.Customize:return Vector2.left;case Page.Options:return Vector2.up;case Page.Shop:return Vector2.down;default:return Vector2.zero;}
    }
    public static Vector2 TransitionDirection(Page from,Page to)=>(PagePosition(from)-PagePosition(to)).normalized;
    void PlaceTransitionMatte(RectTransform page)
    {
        var source=page.GetComponentInParent<Canvas>();var layer=transitionMatte.GetComponent<Canvas>();
        layer.overrideSorting=true;layer.sortingLayerID=source.sortingLayerID;layer.sortingOrder=source.sortingOrder;
        Transform branch=page;while(branch.parent!=canvas.transform&&branch.parent!=null)branch=branch.parent;
        int index=branch.GetSiblingIndex();if(transitionMatte.GetSiblingIndex()<index)index--;
        transitionMatte.SetSiblingIndex(index);transitionMatte.gameObject.SetActive(true);
    }
    void ResetTransition()
    {
        foreach(var origin in transitionOrigins)if(origin.Key!=null)origin.Key.anchoredPosition=origin.Value;
        transitionOrigins.Clear();
        if(transitionRoot!=null)transitionRoot.gameObject.SetActive(false);
        if(transitionMatte!=null)transitionMatte.gameObject.SetActive(false);
        transitioning=false;transition=null;lastScreen=Vector2.zero;if(built&&isActiveAndEnabled&&title!=null&&canvas!=null)Layout();
    }
    public void Back(){GoTo(Page.Main);}
    public Rect SwipeArea
    {
        get
        {
            Rect area=Screen.safeArea;Vector2 inset=settings!=null?settings.swipeInset:new Vector2(.08f,.08f);
            var padding=Vector2.Scale(area.size,inset);return new Rect(area.min+padding,area.size-padding*2);
        }
    }
    public bool TrySwipe(Vector2 start,Vector2 end,float duration)
    {
        if(!MenuAvailable||startingMatch||transitioning)return false;
        if(!ResolveSwipe(CurrentPage,start,end,duration,SwipeArea,Mathf.Min(Screen.width,Screen.height),settings,out var destination))return false;
        GoTo(destination);return true;
    }
    public static bool ResolveSwipe(Page page,Vector2 start,Vector2 end,float duration,Rect zone,float shortSide,MenuNavigationSettings config,out Page destination)
    {
        destination=page;if(config==null||!zone.Contains(start)||!zone.Contains(end)||duration<=0||duration>config.maximumSwipeDuration)return false;
        Vector2 delta=start-end;float distance=delta.magnitude/Mathf.Max(1,shortSide);
        if(distance<config.minimumSwipeDistance||distance/duration<config.minimumSwipeSpeed)return false;
        float x=Mathf.Abs(delta.x),y=Mathf.Abs(delta.y);
        if(Mathf.Max(x,y)<Mathf.Min(x,y)*config.axisDominance)return false;
        if(page==Page.ModeSelect)
        {
            if(x>y&&delta.x<0){destination=Page.Main;return true;}return false;
        }
        if(page!=Page.Main)return false;
        destination=x>y?(delta.x>0?Page.ModeSelect:Page.Customize):(delta.y>0?Page.Options:Page.Shop);return true;
    }
    void Update()
    {
        if(!built)return;
        menuBackground.Show(CurrentPage,MenuAvailable&&!startingMatch);
        TCardFramePacing.SetMenuActive(MenuAvailable&&!startingMatch);
        if(!MenuAvailable){foreach(var page in pages.Values)if(page.gameObject.activeSelf)page.gameObject.SetActive(false);return;}
        if(startingMatch)return;
        Layout();
    }
    void Layout()
    {
        var screen=new Vector2(Screen.width,Screen.height);
        if(lastScreen==screen&&lastSafeArea==Screen.safeArea)return;
        lastScreen=screen;lastSafeArea=Screen.safeArea;
        Rect safe=Screen.safeArea;float scale=Screen.width/400f;Vector2 backSize=new Vector2(104,46)*scale;
        foreach(var pair in pages)
        {
            Place((RectTransform)backButtons[pair.Key].transform,new Vector2(safe.xMax-backSize.x*.5f-18*scale,safe.yMin+backSize.y*.5f+18*scale),backSize);
            var background=pair.Value.GetComponentInChildren<RawImage>(true);
            if(background.texture!=null)
            {
                float imageAspect=(float)background.texture.width/background.texture.height,screenAspect=(float)Screen.width/Screen.height;
                background.uvRect=imageAspect>screenAspect?new Rect((1-screenAspect/imageAspect)*.5f,0,screenAspect/imageAspect,1):new Rect(0,(1-imageAspect/screenAspect)*.5f,1,imageAspect/screenAspect);
            }
        }
    }
    void Place(RectTransform rect,Vector2 center,Vector2 size)
    {
        var parent=(RectTransform)rect.parent;var camera=canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(parent,center-size*.5f,camera,out var low);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(parent,center+size*.5f,camera,out var high);
        rect.anchorMin=rect.anchorMax=rect.pivot=Vector2.one*.5f;rect.anchoredPosition=(low+high)*.5f;rect.sizeDelta=high-low;
    }
    public void StartTemporaryMatch(){StartMatch(false);} public void StartMatch(bool advanced)=>StartMatch(CpuOpponentSettings.Selected,advanced);
    public void StartMatch(CpuDifficulty cpu,bool advanced)
    {
        if(!MenuAvailable||startingMatch||transitioning||CurrentPage!=Page.ModeSelect)return;
        if(!CpuOpponentSettings.Allows(cpu,advanced))return;
        CpuOpponentSettings.Selected=cpu;
        startingMatch=true;menuBackground.Show(CurrentPage,false);TCardFramePacing.SetMenuActive(false);foreach(var page in pages.Values)page.gameObject.SetActive(false);
        TitleManager.isAdvancedRule=advanced;GameSettings.IsAdvancedRule=advanced;
        CpuOpponentSettings.ConfigureMatch(title.gameScreen,cpu);
        title.SelectDifficulty();
    }
    void OnDestroy()
    {
        for(int i=0;i<originalButtons.Count;i++)if(originalButtons[i]!=null)originalButtons[i].onClick=originalEvents[i];
        foreach(var page in pages.Values)if(page!=null)Destroy(page.gameObject);
        if(transitionRoot!=null)Destroy(transitionRoot.gameObject);
        if(transitionMatte!=null)Destroy(transitionMatte.gameObject);
    }
    void OnDisable()
    {
        if(transition!=null)StopCoroutine(transition);
        ResetTransition();
    }
}

