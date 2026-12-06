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
    Canvas canvas;
    readonly Dictionary<Page,RectTransform> pages=new Dictionary<Page,RectTransform>();
    readonly Dictionary<Page,Button> backButtons=new Dictionary<Page,Button>();
    readonly List<GameObject> mainControls=new List<GameObject>();
    readonly List<bool> mainActive=new List<bool>();
    readonly List<Button> originalButtons=new List<Button>();
    readonly List<Button.ButtonClickedEvent> originalEvents=new List<Button.ButtonClickedEvent>();
    Button temporaryPlay;
    RectTransform transitionRoot;
    Image transitionShade;
    Coroutine transition;
    bool transitioning;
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
    IEnumerator Start(){yield return null;Build();}
    bool MenuAvailable => built&&title!=null&&title.difficultyScreen!=null&&title.difficultyScreen.activeInHierarchy&&
        (title.gameScreen==null||!title.gameScreen.activeSelf)&&(title.loadingScreen==null||!title.loadingScreen.activeSelf);
    void Build()
    {
        title=GetComponent<TitleManager>();if(title==null||title.difficultyScreen==null)return;
        canvas=title.difficultyScreen.GetComponentInParent<Canvas>()?.rootCanvas;if(canvas==null)return;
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
            if(tr.name=="MainMenuText"||tr.name=="Skip Action Confirmations")Remember(tr.gameObject);
        }
        AttachSwipe(title.difficultyScreen);
        // Empty menu areas must receive UI gestures as well as the four buttons.
        if(title.difficultyBackgroundImage!=null)title.difficultyBackgroundImage.raycastTarget=true;
        foreach(Page page in new[]{Page.ModeSelect,Page.Options,Page.Customize,Page.Shop})CreatePage(page);
        CreateTransition();
        built=true;CurrentPage=Page.Main;Layout();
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
        pages.Add(page,rect);AttachSwipe(root);
        backButtons.Add(page,CreateButton(rect,"Back",Back));
        if(page==Page.ModeSelect)
        {
            temporaryPlay=CreateButton(rect,"Play",StartTemporaryMatch);
            temporaryPlay.GetComponent<Image>().color=new Color(.94f,.90f,.82f,.98f);
            var playText=temporaryPlay.GetComponentInChildren<Text>();
            playText.color=new Color(.12f,.09f,.065f,1);playText.fontStyle=FontStyle.Bold;
            playText.resizeTextMinSize=24;playText.resizeTextMaxSize=60;
            var shadow=temporaryPlay.gameObject.AddComponent<Shadow>();
            shadow.effectColor=new Color(0,0,0,.45f);shadow.effectDistance=new Vector2(0,-5);
        }
        if(page==Page.Customize){backButtons[page].gameObject.SetActive(false);CustomizeScreen.Create(rect,Back);}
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
        for(int i=0;i<mainControls.Count;i++)if(mainControls[i]!=null)mainControls[i].SetActive(page==Page.Main&&mainActive[i]);
        foreach(var pair in pages)pair.Value.gameObject.SetActive(pair.Key==page);
        if(EventSystem.current!=null)EventSystem.current.SetSelectedGameObject(null);
        Layout();
    }
    void CreateTransition()
    {
        var go=new GameObject("Menu transition",typeof(RectTransform),typeof(Canvas),typeof(GraphicRaycaster),typeof(CanvasRenderer),typeof(Image));
        go.layer=canvas.gameObject.layer;go.transform.SetParent(canvas.transform,false);
        transitionRoot=go.GetComponent<RectTransform>();transitionRoot.anchorMin=Vector2.zero;transitionRoot.anchorMax=Vector2.one;transitionRoot.offsetMin=transitionRoot.offsetMax=Vector2.zero;
        var layer=go.GetComponent<Canvas>();layer.overrideSorting=true;layer.sortingLayerID=canvas.sortingLayerID;layer.sortingOrder=canvas.sortingOrder+41;
        transitionShade=go.GetComponent<Image>();transitionShade.color=Color.clear;transitionShade.raycastTarget=true;go.SetActive(false);
    }
    IEnumerator ChangePage(Page destination)
    {
        transitioning=true;transitionRoot.gameObject.SetActive(true);
        float duration=Mathf.Max(.01f,settings.transitionDuration)*.5f;
        for(float t=0;t<duration;t+=Time.unscaledDeltaTime)
        {transitionShade.color=new Color(0,0,0,Mathf.SmoothStep(0,1,t/duration));yield return null;}
        transitionShade.color=Color.black;ApplyPage(destination);
        // Render the replacement background before revealing it.
        yield return null;
        for(float t=0;t<duration;t+=Time.unscaledDeltaTime)
        {transitionShade.color=new Color(0,0,0,1-Mathf.SmoothStep(0,1,t/duration));yield return null;}
        transitionRoot.gameObject.SetActive(false);transitioning=false;transition=null;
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
        if(temporaryPlay!=null)Place((RectTransform)temporaryPlay.transform,new Vector2(safe.center.x,safe.yMin+safe.height*.73f),new Vector2(200,70)*scale);
    }
    void Place(RectTransform rect,Vector2 center,Vector2 size)
    {
        var parent=(RectTransform)rect.parent;var camera=canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(parent,center-size*.5f,camera,out var low);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(parent,center+size*.5f,camera,out var high);
        rect.anchorMin=rect.anchorMax=rect.pivot=Vector2.one*.5f;rect.anchoredPosition=(low+high)*.5f;rect.sizeDelta=high-low;
    }
    public void StartTemporaryMatch()
    {
        if(!MenuAvailable||startingMatch||transitioning||CurrentPage!=Page.ModeSelect)return;
        startingMatch=true;foreach(var page in pages.Values)page.gameObject.SetActive(false);
        TitleManager.isAdvancedRule=false;GameSettings.IsAdvancedRule=false;
        foreach(var flow in title.gameScreen.GetComponentsInChildren<GameFlowManager>(true))flow.selectedDifficulty=GameFlowManager.Difficulty.Normal;
        title.SelectDifficulty();
    }
    void OnDestroy()
    {
        for(int i=0;i<originalButtons.Count;i++)if(originalButtons[i]!=null)originalButtons[i].onClick=originalEvents[i];
        foreach(var page in pages.Values)if(page!=null)Destroy(page.gameObject);
        if(transitionRoot!=null)Destroy(transitionRoot.gameObject);
    }
    void OnDisable()
    {
        if(transition!=null)StopCoroutine(transition);
        transition=null;transitioning=false;
        if(transitionRoot!=null)transitionRoot.gameObject.SetActive(false);
    }
}

