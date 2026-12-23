using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class LiquidResourceView : MonoBehaviour
{
    public LiquidResourceSettings Settings {get;private set;}
    LiquidResourceSettings paletteSource;
    public void ApplySelectedPalette(){if(Settings!=null&&paletteSource!=null)ResourceColorPalette.Apply(Settings,paletteSource,ResourceColorPalette.Selected,ResourceColorPalette.Reversed);}
    LiquidResourceGraphic surface;
    ResourceEffectGraphic chargeFx,targetFx;
    RectTransform foreground;
    Canvas foregroundCanvas,gameCanvas;
    float hoverAge;
    bool targetActive;
    public bool TargetActive=>targetActive;
    public Canvas ForegroundCanvas=>foregroundCanvas;
    TextMeshProUGUI digits,oldDigits,maxDigits,oldMaxDigits;
    struct DigitMeshState { public Material material; public float outline,glow; public bool refracting; }
    readonly System.Collections.Generic.Dictionary<TextMeshProUGUI,DigitMeshState> digitMeshes=new System.Collections.Generic.Dictionary<TextMeshProUGUI,DigitMeshState>(4);
    LiquidResourceSeparator separator;
    TMP_FontAsset runtimeFont;
    Font activeSource;
    RectTransform panel,fallingCard;
    Material digitMaterial,oldMaterial;
    int current=-1,maximum=-1;
    float level,targetLevel,velocity,clock,numberAge=99,rippleAge=99,beamAge=99;
    bool initialized;
    bool previewEffects;
    public void ConfigurePreviewEffects(Transform previewFrame){previewEffects=true;manageLayerHost=false;foreground.SetParent(previewFrame,false);foregroundCanvas.overrideSorting=false;}
    Vector2 initialPosition;

    public void Initialize(LiquidResourceSettings settings,TMP_FontAsset fallbackFont)
    {
        if(initialized)return;
        paletteSource=settings;
        Settings=ResourceColorPalette.Create(settings);
        initialized=true;
        panel=(RectTransform)transform;
        initialPosition=panel.anchoredPosition;
        var body=new GameObject("Ever-moving water",typeof(RectTransform),typeof(CanvasRenderer),typeof(LiquidResourceGraphic));
        body.layer=gameObject.layer;body.transform.SetParent(transform,false);surface=body.GetComponent<LiquidResourceGraphic>();
        var target=new GameObject("Inside target ripple",typeof(RectTransform),typeof(CanvasRenderer),typeof(ResourceEffectGraphic));
        target.layer=gameObject.layer;target.transform.SetParent(transform,false);targetFx=target.GetComponent<ResourceEffectGraphic>();
        CreateForeground();
        oldDigits=MakeDigits("Previous value",fallbackFont,out oldMaterial);
        digits=MakeDigits("Resource value",fallbackFont,out digitMaterial);
        maxDigits=MakeDigits("Capacity",fallbackFont,out _);
        oldMaxDigits=MakeDigits("Previous capacity",fallbackFont,out _);
        var slash=new GameObject("Fixed elegant separator",typeof(RectTransform),typeof(CanvasRenderer),typeof(LiquidResourceSeparator));
        slash.layer=gameObject.layer;slash.transform.SetParent(transform,false);separator=slash.GetComponent<LiquidResourceSeparator>();
        digits.text="0";maxDigits.text="0";oldDigits.text="";oldMaxDigits.text="";
        UpdateVisuals(0);
    }

    TextMeshProUGUI MakeDigits(string name,TMP_FontAsset fallback,out Material owned)
    {
        var go=new GameObject(name,typeof(RectTransform),typeof(CanvasRenderer),typeof(TextMeshProUGUI));
        go.layer=gameObject.layer;go.transform.SetParent(transform,false);
        var text=go.GetComponent<TextMeshProUGUI>();text.font=Settings.numberFont!=null?Settings.numberFont:fallback;
        text.extraPadding=true;text.raycastTarget=false;text.alignment=TextAlignmentOptions.Center;text.textWrappingMode=TextWrappingModes.NoWrap;
        text.overflowMode=TextOverflowModes.Overflow;text.color=Settings.numberColor;text.fontSize=Settings.fontSize;
        owned=text.font!=null?new Material(text.font.material):null;
        if(owned!=null)
        {
            owned.hideFlags=HideFlags.HideAndDontSave;
            if(owned.HasProperty("_OutlineColor"))owned.SetColor("_OutlineColor",Settings.waveColor);
            if(owned.HasProperty("_OutlineWidth"))owned.SetFloat("_OutlineWidth",.11f);
            if(owned.HasProperty("_UnderlayColor"))
            {
                owned.EnableKeyword("UNDERLAY_ON");owned.SetColor("_UnderlayColor",new Color(.52f,.27f,.85f,.8f));
                owned.SetFloat("_UnderlayOffsetY",-.3f);owned.SetFloat("_UnderlayDilate",.25f);owned.SetFloat("_UnderlaySoftness",.7f);
            }
            text.fontSharedMaterial=owned;
        }
        return text;
    }

    public static float ResourceFraction(int available,int capacity)
        => capacity<=0?0f:Mathf.Clamp01((float)Mathf.Max(0,available)/capacity);

    public void SetAmount(int available,int capacity,bool charge=false)
    {
        available=Mathf.Max(0,available);capacity=Mathf.Max(0,capacity);
        if(current!=available || maximum!=capacity)
        {
            bool first=current<0;
            oldDigits.text=digits.text;oldMaxDigits.text=maxDigits.text;digits.text=available.ToString();maxDigits.text=capacity.ToString();
            current=available;maximum=capacity;
            targetLevel=ResourceFraction(available,capacity);
            if(first){level=targetLevel;numberAge=99;}else{numberAge=0;rippleAge=0;}
        }
        if(charge)PlayCharge();
    }
    public void PlayCharge(){beamAge=0;rippleAge=0;SetTargetActive(false);}
    public void SetTargetActive(bool active)
    {
        if(active!=targetActive)hoverAge=0;
        targetActive=active;
        if(targetFx!=null)targetFx.gameObject.SetActive(active);
    }

    void Update(){if(initialized)Advance(Time.unscaledDeltaTime);}
    public void Advance(float dt)
    {
        dt=Mathf.Max(0,dt);if(targetActive)hoverAge+=dt;clock+=dt;numberAge+=dt;rippleAge+=dt;beamAge+=dt;
        level=Mathf.SmoothDamp(level,targetLevel,ref velocity,Mathf.Max(.05f,Settings.levelResponse),Mathf.Infinity,dt);
        UpdateVisuals(dt);
    }
    void UpdateVisuals(float dt)
    {
        if(!initialized || Settings==null)return;
        panel.sizeDelta=Settings.panelSize;
        panel.anchoredPosition=initialPosition+Settings.offset;
        var sr=surface.rectTransform;sr.sizeDelta=Settings.panelSize+Vector2.one*Settings.auraPadding*2;
        float chargeKick=Mathf.Exp(-3.2f*beamAge/Mathf.Max(.1f,Settings.beamDuration));
        float impulse=Mathf.Exp(-4*rippleAge/Mathf.Max(.1f,Settings.rippleDuration))*(1+chargeKick*1.2f);
        surface.Draw(Settings,clock,level,impulse,beamAge,false,rippleAge,1+.35f*chargeKick);
        // A square bounds the full circular ripple, including the panel corners.
        float targetDiameter=Settings.panelSize.magnitude+Mathf.Max(0,Settings.targetRippleSpread)*2+24;
        targetFx.rectTransform.sizeDelta=Vector2.one*targetDiameter;
        targetFx.gameObject.SetActive(targetActive);
        if(targetActive)targetFx.Draw(Settings,clock,beamAge,hoverAge,1);
        UpdateForeground();
        float p=Mathf.Clamp01(numberAge/Mathf.Max(.1f,Settings.numberTransition));
        float newAlpha=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.12f,.85f,p));
        float oldAlpha=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,.6f,p));
        EnsureFont();
        separator.Configure(Settings);
        UpdateDigits(digits,newAlpha,impulse,Mathf.Lerp(-5,0,p));
        UpdateDigits(maxDigits,newAlpha,impulse,Mathf.Lerp(-5,0,p));
        UpdateDigits(oldMaxDigits,oldAlpha,impulse,Mathf.Lerp(0,7,p));
        UpdateDigits(oldDigits,oldAlpha,impulse,Mathf.Lerp(0,7,p));
    }
    void UpdateDigits(TextMeshProUGUI text,float alpha,float impulse,float y)
    {
        bool right=text==maxDigits||text==oldMaxDigits;
        var position=new Vector2((right?1:-1)*Settings.numberOffset.x,(right?-1:1)*Settings.numberOffset.y+y);
        if(text.rectTransform.anchoredPosition!=position)text.rectTransform.anchoredPosition=position;
        if(!text.enableAutoSizing||text.fontSizeMax!=Settings.fontSize)
        {
            text.enableAutoSizing=true;text.fontSizeMin=Settings.fontSize*.42f;text.fontSizeMax=Settings.fontSize;
            text.fontSize=Settings.fontSize;
        }
        var size=new Vector2(Settings.panelSize.x*.47f,Settings.panelSize.y);
        if(text.rectTransform.sizeDelta!=size)text.rectTransform.sizeDelta=size;
        text.color=new Color(Settings.numberColor.r,Settings.numberColor.g,Settings.numberColor.b,alpha*Settings.numberColor.a);
        if(text.fontSharedMaterial!=null && text.fontSharedMaterial.HasProperty("_OutlineColor"))
        {
            text.fontSharedMaterial.DisableKeyword("OUTLINE_ON");
            var shadow=Settings.numberShadowColor;shadow.a*=Settings.numberShadowStrength;
            text.fontSharedMaterial.SetColor("_OutlineColor",shadow);
            text.fontSharedMaterial.SetFloat("_OutlineWidth",Settings.numberShadowWidth);
        }
        var mat=text.fontSharedMaterial;
        if(mat!=null && mat.HasProperty("_UnderlayColor")){mat.EnableKeyword("UNDERLAY_ON");var shade=Settings.numberShadowColor;shade.a=Settings.numberShadowStrength;mat.SetColor("_UnderlayColor",shade);mat.SetFloat("_UnderlayOffsetX",0);mat.SetFloat("_UnderlayOffsetY",0);mat.SetFloat("_UnderlayDilate",.16f);mat.SetFloat("_UnderlaySoftness",.6f);}
        if(mat!=null && mat.HasProperty("_GlowColor")){mat.EnableKeyword("GLOW_ON");mat.SetColor("_GlowColor",Settings.glowColor);mat.SetFloat("_GlowPower",Settings.numberGlow*.25f);mat.SetFloat("_GlowOuter",.1f);}
        digitMeshes.TryGetValue(text,out var meshState);
        bool paddingChanged=meshState.material!=mat||meshState.outline!=Settings.numberShadowWidth||meshState.glow!=Settings.numberGlow;
        bool refracting=impulse>=.002f&&alpha>=.001f;
        if(paddingChanged)text.UpdateMeshPadding();
        // Regenerate the undeformed mesh during refraction, and once when it ends.
        // Stable digits otherwise use TMP's normal dirty-state updates.
        if(refracting||meshState.refracting||paddingChanged||text.havePropertiesChanged)text.ForceMeshUpdate();
        digitMeshes[text]=new DigitMeshState{material=mat,outline=Settings.numberShadowWidth,glow=Settings.numberGlow,refracting=refracting};
        if(!refracting)return;
        var info=text.textInfo;
        for(int c=0;c<info.characterCount;c++)
        {
            var ch=info.characterInfo[c];if(!ch.isVisible)continue;
            var vertices=info.meshInfo[ch.materialReferenceIndex].vertices;
            for(int j=0;j<4;j++)
            {
                int index=ch.vertexIndex+j;Vector3 v=vertices[index];
                v.x+=Mathf.Sin(v.y*.055f+clock*10)*Settings.numberRefraction*.4f*impulse;
                v.y+=Mathf.Sin(v.x*.055f-clock*9)*Settings.numberRefraction*impulse;vertices[index]=v;
            }
        }
        text.UpdateVertexData(TMP_VertexDataUpdateFlags.Vertices);
    }

    public IEnumerator DropCard(GameObject source,bool preserveSourcePose=false,float durationOverride=-1)
    {
        if(source==null)yield break;
        var card=source.GetComponent<CardController>();
        Sprite sprite=card!=null&&card.artworkImage!=null?card.artworkImage.sprite:null;
        if(sprite==null && card!=null && card.data!=null)sprite=card.data.artwork;
        RectTransform sourceArt=card!=null&&card.artworkImage!=null?card.artworkImage.rectTransform:source.transform as RectTransform;
        var corners=new Vector3[4];if(sourceArt!=null)sourceArt.GetWorldCorners(corners);
        var cg=source.GetComponent<CanvasGroup>();if(cg==null)cg=source.AddComponent<CanvasGroup>();
        cg.alpha=0;cg.blocksRaycasts=false;cg.interactable=false;
        UpdateForeground();foreground.gameObject.SetActive(true);
        var root=foreground;
        var go=new GameObject("Resource card falling",typeof(RectTransform),typeof(CanvasRenderer),typeof(Image),typeof(CanvasGroup));
        go.layer=gameObject.layer;go.transform.SetParent(root,false);
        fallingCard=(RectTransform)go.transform;
        var image=go.GetComponent<Image>();image.sprite=sprite;image.preserveAspect=true;image.raycastTarget=false;
        var fade=go.GetComponent<CanvasGroup>();fade.blocksRaycasts=false;
        Vector2 configuredSize=new Vector2(Settings.dropCardWidth,Settings.dropCardWidth*1.46f);
        Vector2 initialSize=configuredSize;
        Quaternion initialRotation=Quaternion.identity;
        Vector3 sourceCenter=source.transform.position;
        if(preserveSourcePose&&sourceArt!=null)
        {
            Vector3 a=root.InverseTransformPoint(corners[0]),b=root.InverseTransformPoint(corners[1]),c=root.InverseTransformPoint(corners[2]);
            initialSize=new Vector2(Vector3.Distance(b,c),Vector3.Distance(a,b));
            sourceCenter=(corners[0]+corners[2])*.5f;
            initialRotation=Quaternion.Inverse(root.rotation)*sourceArt.rotation;
        }
        fallingCard.sizeDelta=initialSize;
        Vector3 end=root.InverseTransformPoint(panel.TransformPoint(new Vector3(0,Settings.panelSize.y*(.06f+.85f*level-.5f),0)));
        Vector2 start=root.InverseTransformPoint(sourceCenter);
        if(!preserveSourcePose&&!Settings.dropFromRelease)start=(Vector2)end+Vector2.up*Settings.dropDistance;
        float duration=durationOverride>0?Mathf.Max(.1f,durationOverride):Settings.dropDuration;
        float elapsed=0;
        try
        {
            while(elapsed<duration && fallingCard!=null)
            {
                float p=Mathf.Clamp01(elapsed/Mathf.Max(.1f,duration));
                Vector4 pose=CardPose(Settings,p);
                float ease=preserveSourcePose?Mathf.SmoothStep(0,1,p):.16f*p+.84f*Mathf.Pow(p,2.3f);
                fallingCard.anchoredPosition=Vector2.Lerp(start,end,ease)+Vector2.up*(Settings.dropArcHeight*4*p*(1-p));
                fallingCard.sizeDelta=Vector2.Lerp(initialSize,configuredSize,Mathf.SmoothStep(0,1,p));
                fallingCard.localRotation=preserveSourcePose?Quaternion.Slerp(initialRotation,Quaternion.identity,ease):Quaternion.Euler(0,0,pose.y);
                fallingCard.localScale=Vector3.one*pose.z;
                fade.alpha=pose.w;
                yield return null;elapsed+=Time.unscaledDeltaTime;
            }
        }
        finally{if(go!=null)ReleaseOwned(go);fallingCard=null;}
    }
    public static Vector4 CardPose(LiquidResourceSettings s,float progress)
    {
        float p=Mathf.Clamp01(progress);
        return new Vector4(s.dropDistance*(p>=1?0:1-(.16f*p+.84f*Mathf.Pow(p,2.3f))),Mathf.Lerp(s.cardStartRoll,0,p),Mathf.Lerp(1,.54f,p*p),
            1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.7f,1,p)));
    }
    public static void PlaceBehindHand(Transform host,Transform hand)
    {
        // Share the hand's parent: this puts the resource above the board background
        // while keeping every resource effect below ordinary hand cards.
        if(host==null || hand==null || host==hand || hand.IsChildOf(host))return;
        var handCanvas=hand.GetComponentInParent<Canvas>();
        foreach(var canvas in host.GetComponentsInChildren<Canvas>(true))
        {
            canvas.overrideSorting=false;
            if(handCanvas!=null){canvas.sortingLayerID=handCanvas.sortingLayerID;canvas.sortingOrder=handCanvas.sortingOrder;}
        }
        if(host.parent!=hand.parent)host.SetParent(hand.parent,true);
        int index=hand.GetSiblingIndex();if(host.GetSiblingIndex()<index)index--;
        if(host.GetSiblingIndex()!=index)host.SetSiblingIndex(index);
    }
    Transform layerHand;
    bool manageLayerHost=true;
    public void ConfigureLayerHand(Transform hand,bool manageHost=true){layerHand=hand;manageLayerHost=manageHost;}
    void LateUpdate()
    {
        if(!initialized || Settings==null || transform.parent==null)return;
        if(previewEffects)return;
        if(layerHand==null)
        {
            var dealer=FindFirstObjectByType<HandDealer>();
            if(dealer!=null)layerHand=dealer.handArea;
        }
        if(manageLayerHost && layerHand!=null && Settings.behindHand)PlaceBehindHand(transform.parent,layerHand);
        SyncForegroundSorting(layerHand);
    }
    public void PlaceEffectBehindHand(Transform effect)
    {
        if(effect==null)return;
        effect.SetParent(transform.parent,true);
        effect.SetSiblingIndex(transform.GetSiblingIndex());
        var parentCanvas=transform.parent.GetComponentInParent<Canvas>();
        foreach(var c in effect.GetComponentsInChildren<Canvas>(true))
        {
            c.overrideSorting=false;
            if(parentCanvas!=null){c.sortingLayerID=parentCanvas.sortingLayerID;c.sortingOrder=parentCanvas.sortingOrder;}
        }
    }
    void CreateForeground()
    {
        var rootCanvas=GetComponentInParent<Canvas>().rootCanvas;gameCanvas=rootCanvas;
        var go=new GameObject("Resource Charge Foreground",typeof(RectTransform),typeof(Canvas));go.layer=gameObject.layer;go.transform.SetParent(rootCanvas.transform,false);
        foreground=(RectTransform)go.transform;foregroundCanvas=go.GetComponent<Canvas>();foregroundCanvas.overrideSorting=true;
        foregroundCanvas.sortingLayerID=rootCanvas.sortingLayerID;foregroundCanvas.sortingOrder=rootCanvas.sortingOrder+Mathf.Max(1,Settings.chargeSortingOffset);
        var fx=new GameObject("Column and root glow",typeof(RectTransform),typeof(CanvasRenderer),typeof(ResourceEffectGraphic));fx.layer=gameObject.layer;fx.transform.SetParent(foreground,false);chargeFx=fx.GetComponent<ResourceEffectGraphic>();
    }
    public void SyncForegroundSorting(Transform hand)
    {
        if(foregroundCanvas==null)return;
        if(previewEffects){foregroundCanvas.overrideSorting=false;return;}
        var root=gameCanvas;int order=root.sortingOrder;int layer=root.sortingLayerID;
        if(hand!=null)
        {
            var parent=hand.GetComponentInParent<Canvas>();if(parent!=null){order=Mathf.Max(order,parent.sortingOrder);layer=parent.sortingLayerID;}
            foreach(var c in hand.GetComponentsInChildren<Canvas>(true))if(c.overrideSorting)order=Mathf.Max(order,c.sortingOrder);
        }
        foregroundCanvas.overrideSorting=true;foregroundCanvas.sortingLayerID=layer;foregroundCanvas.sortingOrder=Mathf.Min(32767,order+Mathf.Max(1,Settings.chargeSortingOffset));
    }
    void UpdateForeground()
    {
        if(foreground==null)return;
        foreground.position=panel.position;foreground.rotation=panel.rotation;
        Vector3 parentScale=foreground.parent.lossyScale,worldScale=panel.lossyScale;
        foreground.localScale=new Vector3(worldScale.x/Mathf.Max(.0001f,Mathf.Abs(parentScale.x)),worldScale.y/Mathf.Max(.0001f,Mathf.Abs(parentScale.y)),1);
        foreground.sizeDelta=Settings.panelSize;
        SyncForegroundSorting(layerHand);
        bool visible=beamAge<Settings.beamDuration+Settings.rootGlowTail || fallingCard!=null;
        foreground.gameObject.SetActive(visible && isActiveAndEnabled);
        var r=chargeFx.rectTransform;r.pivot=new Vector2(.5f,0);
        float lowerPadding=ResourceEffectGraphic.LowerPadding(Settings);
        r.anchoredPosition=new Vector2(0,Settings.panelSize.y*(.06f+.85f*level-.5f)-lowerPadding);
        r.sizeDelta=new Vector2(Mathf.Max(Settings.beamWidth*1.4f,Settings.rootGlowWidth*1.4f)+16,Settings.beamHeight+lowerPadding+32);
        chargeFx.gameObject.SetActive(beamAge<Settings.beamDuration+Settings.rootGlowTail);
        if(chargeFx.gameObject.activeSelf)chargeFx.Draw(Settings,clock,beamAge,hoverAge,0);
    }
    static void ReleaseOwned(UnityEngine.Object item){if(item==null)return;if(Application.isPlaying)Destroy(item);else DestroyImmediate(item);}
    void EnsureFont()
    {
        if(Settings.sourceFont!=null && activeSource!=Settings.sourceFont)
        {
            activeSource=Settings.sourceFont;
            if(runtimeFont!=null)ReleaseOwned(runtimeFont);
            runtimeFont=TMP_FontAsset.CreateFontAsset(activeSource,180,24,UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA,2048,2048);
            runtimeFont.hideFlags=HideFlags.HideAndDontSave;
        }
        var font=Settings.numberFont!=null?Settings.numberFont:runtimeFont;
        if(font==null)return;
        EnsureDigitFont(digits,font);EnsureDigitFont(oldDigits,font);EnsureDigitFont(maxDigits,font);EnsureDigitFont(oldMaxDigits,font);
    }
    void EnsureDigitFont(TextMeshProUGUI text,TMP_FontAsset font)
    {
        if(text.font==font)return;
        var previous=text.fontSharedMaterial;
        text.font=font;text.fontSharedMaterial=new Material(font.material){hideFlags=HideFlags.HideAndDontSave};
        if(previous!=digitMaterial && previous!=oldMaterial && previous!=null && previous.hideFlags==HideFlags.HideAndDontSave)ReleaseOwned(previous);
        var m=text.fontSharedMaterial;m.EnableKeyword("UNDERLAY_ON");m.SetFloat("_OutlineWidth",.025f);
    }
    void OnDisable(){SetTargetActive(false);if(fallingCard!=null)ReleaseOwned(fallingCard.gameObject);fallingCard=null;if(foreground!=null)foreground.gameObject.SetActive(false);}
    void OnDestroy()
    {
        if(Settings!=null){if(Application.isPlaying)Destroy(Settings);else DestroyImmediate(Settings);}
        if(foreground!=null){if(Application.isPlaying)Destroy(foreground.gameObject);else DestroyImmediate(foreground.gameObject);}
        foreach(var text in new[]{digits,oldDigits,maxDigits,oldMaxDigits})
            if(text!=null && text.fontSharedMaterial!=null && text.fontSharedMaterial!=digitMaterial && text.fontSharedMaterial!=oldMaterial && text.fontSharedMaterial.hideFlags==HideFlags.HideAndDontSave) {if(Application.isPlaying)Destroy(text.fontSharedMaterial);else DestroyImmediate(text.fontSharedMaterial);}
        if(runtimeFont!=null){if(Application.isPlaying)Destroy(runtimeFont);else DestroyImmediate(runtimeFont);}
        if(digitMaterial!=null){if(Application.isPlaying)Destroy(digitMaterial);else DestroyImmediate(digitMaterial);}
        if(oldMaterial!=null){if(Application.isPlaying)Destroy(oldMaterial);else DestroyImmediate(oldMaterial);}
    }
}
