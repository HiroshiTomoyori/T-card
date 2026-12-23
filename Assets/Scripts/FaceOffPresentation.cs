using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Live SDF lettering stays sharp at every resolution; veil and rules have analytic falloffs.
public sealed class FaceOffPresentation:MonoBehaviour
{
    GameStartLogoAnimator owner;
    Canvas canvas;
    RectTransform composition;
    RawImage atmosphere;
    Material atmosphereMaterial;
    TMP_FontAsset font;
    static TMP_FontAsset sharedFont;
    public static void PrewarmFont(){
        if(sharedFont!=null)return;
        sharedFont=TMP_FontAsset.CreateFontAsset(Resources.Load<Font>("TCardResource/Lora-Regular"),160,24,UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA,2048,2048);
        sharedFont.hideFlags=HideFlags.HideAndDontSave;sharedFont.TryAddCharacters("FACE OFF EXTRA TURN VICTORY DEFEAT");
    }
    TextMeshProUGUI face,off;
    Material faceMaterial,offMaterial;
    float opticalBalance;
    public static FaceOffPresentation Create(GameStartLogoAnimator owner)
    {
        var parent=owner.GetComponentInParent<Canvas>(true)?.rootCanvas;
        if(parent==null)return null;
        var go=new GameObject("FACE OFF / match opening",typeof(RectTransform),typeof(Canvas));
        go.layer=parent.gameObject.layer;go.transform.SetParent(parent.transform,false);
        var root=(RectTransform)go.transform;root.anchorMin=Vector2.zero;root.anchorMax=Vector2.one;root.offsetMin=root.offsetMax=Vector2.zero;
        var fx=go.AddComponent<FaceOffPresentation>();fx.owner=owner;fx.canvas=parent;
        var layer=go.GetComponent<Canvas>();layer.overrideSorting=true;layer.sortingLayerID=parent.sortingLayerID;
        int highest=parent.sortingOrder;foreach(var child in parent.GetComponentsInChildren<Canvas>(true))if(child!=layer)highest=Mathf.Max(highest,child.sortingOrder);
        layer.sortingOrder=Mathf.Min(32760,highest+100);
        var backdrop=new GameObject("Feathered black veil and silver rules",typeof(RectTransform),typeof(CanvasRenderer),typeof(RawImage));
        backdrop.layer=go.layer;backdrop.transform.SetParent(root,false);
        fx.atmosphere=backdrop.GetComponent<RawImage>();fx.atmosphere.raycastTarget=false;fx.atmosphere.maskable=false;
        var br=fx.atmosphere.rectTransform;br.anchorMin=Vector2.zero;br.anchorMax=Vector2.one;br.offsetMin=br.offsetMax=Vector2.zero;
        var shader=Resources.Load<Shader>("TCardFaceOff/FaceOffAtmosphere");
        if(shader!=null){fx.atmosphereMaterial=new Material(shader);fx.atmosphere.material=fx.atmosphereMaterial;}
        else fx.atmosphere.enabled=false;
        var comp=new GameObject("Split arrival / optical expansion",typeof(RectTransform));comp.layer=go.layer;comp.transform.SetParent(root,false);
        fx.composition=(RectTransform)comp.transform;fx.composition.sizeDelta=new Vector2(1800,500);
        PrewarmFont();fx.font=sharedFont;
        fx.face=fx.Word(!string.IsNullOrEmpty(owner.headline)?owner.headline:owner.isExtraTurn?"EXTRA":"FACE",true,out fx.faceMaterial);fx.off=fx.Word(owner.isExtraTurn?"TURN":"OFF",false,out fx.offMaterial);
        fx.opticalBalance=(fx.face.preferredWidth-fx.off.preferredWidth)*.5f;
        fx.Show(0,owner.Duration);return fx;
    }
    TextMeshProUGUI Word(string word,bool left,out Material material)
    {
        var go=new GameObject(word,typeof(RectTransform),typeof(CanvasRenderer),typeof(TextMeshProUGUI));go.layer=gameObject.layer;go.transform.SetParent(composition,false);
        var label=go.GetComponent<TextMeshProUGUI>();label.font=font;label.text=word;label.fontSize=190;label.characterSpacing=10;
        label.alignment=left?TextAlignmentOptions.MidlineRight:TextAlignmentOptions.MidlineLeft;
        label.textWrappingMode=TextWrappingModes.NoWrap;label.overflowMode=TextOverflowModes.Overflow;label.raycastTarget=false;label.maskable=false;label.extraPadding=true;
        var rect=label.rectTransform;rect.anchorMin=rect.anchorMax=rect.pivot=Vector2.one*.5f;rect.sizeDelta=new Vector2(760,320);
        material=new Material(font.material);material.EnableKeyword("GLOW_ON");
        material.SetColor("_GlowColor",new Color(.97f,.93f,.82f,.30f));material.SetFloat("_GlowOuter",.38f);material.SetFloat("_GlowInner",.02f);material.SetFloat("_GlowPower",.65f);
        label.fontSharedMaterial=material;label.ForceMeshUpdate();return label;
    }
    static float Smooth(float a,float b,float t)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));
    public void Show(float elapsed,float duration)
    {
        if(owner==null||canvas==null)return;
        // Preserve arrival/hold, then compress only the outgoing motion and light.
        float hold=Mathf.Max(.01f,duration-Mathf.Max(.05f,owner.exitDuration));
        float t=elapsed<=hold?.70f*elapsed/hold:.70f+.30f*Mathf.Clamp01((elapsed-hold)/Mathf.Max(.05f,owner.exitDuration));
        float arrival=1-Mathf.Pow(1-Mathf.Clamp01(t/.22f),4),exit=Smooth(.70f,1,t);
        float alpha=Smooth(.035f,.19f,t)*(1-exit);
        float width=((RectTransform)canvas.transform).rect.width*owner.widthRatio;
        composition.anchoredPosition=owner.centerOffset;
        composition.localScale=Vector3.one*(width/1800)*Mathf.Lerp(.96f,1.045f,Smooth(0,1,t));
        float separation=(1-arrival)*105+Mathf.Pow(exit,2)*105;
        face.rectTransform.anchoredPosition=new Vector2(-407-separation+opticalBalance,0);
        off.rectTransform.anchoredPosition=new Vector2(407+separation+opticalBalance,0);
        if(!string.IsNullOrEmpty(owner.headline)){face.alignment=TextAlignmentOptions.Midline;face.rectTransform.sizeDelta=new Vector2(1700,320);face.rectTransform.anchoredPosition=Vector2.zero;off.gameObject.SetActive(false);}
        var color=owner.lettering;color.a*=alpha;face.color=off.color=color;
        float glow=(owner.isExtraTurn?.45f:.20f)+.23f*Mathf.Exp(-Mathf.Pow((t-.23f)/.12f,2));
        faceMaterial.SetColor("_GlowColor",new Color(.97f,.93f,.82f,glow));offMaterial.SetColor("_GlowColor",new Color(.97f,.93f,.82f,glow));
        if(atmosphereMaterial!=null)
        {
            float height=((RectTransform)canvas.transform).rect.height;
            atmosphereMaterial.SetFloat("_Center",.5f+owner.centerOffset.y/height);
            atmosphereMaterial.SetFloat("_Climax",owner.isExtraTurn?1:0);
            atmosphereMaterial.SetFloat("_BandHeight",width/height*.125f);
            atmosphereMaterial.SetFloat("_Progress",t);atmosphereMaterial.SetFloat("_Opacity",Smooth(0,.14f,t)*(1-Smooth(.73f,1,t)));
        }
    }
    void OnDestroy()
    {
        if(faceMaterial!=null)Destroy(faceMaterial);if(offMaterial!=null)Destroy(offMaterial);if(atmosphereMaterial!=null)Destroy(atmosphereMaterial);
        // Shared lettering atlas is retained for subsequent turn and result titles.
    }
}
