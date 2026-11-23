using UnityEngine;
using UnityEngine.UI;
using TMPro;

[RequireComponent(typeof(CanvasRenderer))]
public sealed class CoinTossGraphic : MaskableGraphic
{
    private Material ownedMaterial;
    private Texture activeTexture;
    public override Texture mainTexture => activeTexture != null ? activeTexture : Texture2D.whiteTexture;

    public void ShowFrame(CoinTossSettings settings, CoinTossPose pose)
    {
        if (ownedMaterial == null || ownedMaterial.shader != settings.coinShader)
        {
            ReleaseMaterial();
            ownedMaterial = new Material(settings.coinShader) { hideFlags = HideFlags.HideAndDontSave };
            material = ownedMaterial;
        }
        bool front = pose.cosine >= 0f;
        Texture texture = front ? settings.butterflyTexture : settings.moonTexture;
        if (texture != activeTexture) { activeTexture = texture; SetMaterialDirty(); }
        ownedMaterial.SetTexture("_MainTex", mainTexture);
        ownedMaterial.SetVector("_FaceRect", front ? settings.butterflyUV : settings.moonUV);
        ownedMaterial.SetVector("_PanelSize", rectTransform.rect.size);
        ownedMaterial.SetVector("_Pose", new Vector4(pose.center.x, pose.center.y, pose.diameter, pose.cosine));
        ownedMaterial.SetVector("_Spin", new Vector4(pose.sine, pose.rollDegrees * Mathf.Deg2Rad, pose.arc, pose.time));
        ownedMaterial.SetColor("_CoinTint", settings.coinTint);
        ownedMaterial.SetVector("_Appearance", new Vector4(settings.brightness, settings.saturation, settings.sheen, settings.backgroundDim));
        ownedMaterial.SetVector("_Edge", new Vector4(settings.thicknessRatio, settings.reedingSpacing, settings.reedingStrength, settings.shadowOpacity));
        var shadow=CoinTossMotion.EvaluateShadow(settings,pose);
        ownedMaterial.SetVector("_ShadowPose",new Vector4(shadow.center.x,shadow.center.y,shadow.radii.x,shadow.radii.y));
        ownedMaterial.SetVector("_ShadowAppearance",new Vector4(shadow.opacity,Mathf.Max(.2f,settings.shadowSoftness),settings.contactShadowStrength,shadow.elevation));
        ownedMaterial.SetColor("_ShadowColor",settings.shadowColor);
        ownedMaterial.SetColor("_EdgeDark", settings.edgeDark);
        ownedMaterial.SetColor("_EdgeLight", settings.edgeLight);
        ownedMaterial.SetColor("_EdgeHighlight", settings.edgeHighlight);
        ownedMaterial.SetFloat("_Tarot",settings.useTarotMotion?1:0);
        ownedMaterial.SetVector("_TarotFlight",new Vector4(pose.depth,pose.angleDegrees*Mathf.Deg2Rad,pose.exitProgress,settings.cameraDistance));
        ownedMaterial.SetVector("_Reflection",new Vector4(settings.reflectionStrength,settings.reflectionWidth,settings.reflectionEdgeStrength,settings.reflectionFill));
        ownedMaterial.SetColor("_ReflectionColor",settings.reflectionColor);
        ownedMaterial.SetVector("_ExitLight",new Vector4(settings.exitLightWidth,settings.exitLightStrength,settings.collapsePortion,Mathf.Clamp01(pose.time/Mathf.Max(.1f,settings.duration))));
        ownedMaterial.SetColor("_ExitLightColor",settings.exitLightColor);
        ownedMaterial.SetVector("_ResultHighlight",new Vector4(settings.ResultHighlightAt(pose.time)*settings.resultCoinHighlightStrength,settings.resultCoinRimStrength,settings.resultCoinHaloStrength,settings.resultCoinHaloSpread));
        ownedMaterial.SetColor("_ResultHighlightColor",settings.resultCoinHighlightColor);
        raycastTarget = false;
    }

    // Shared by the actual toss and the stopped-mode preview. Each label owns
    // its material, so the font asset and unrelated UI text are never changed.
    public static void StyleResult(TextMeshProUGUI label,CoinTossSettings settings,ref Material owned)
    {
        if(label==null||label.font==null||label.font.material==null)return;
        if(owned==null||owned.shader!=label.font.material.shader||owned.GetTexture("_MainTex")!=label.font.material.GetTexture("_MainTex"))
        {
            if(owned!=null){if(Application.isPlaying)Destroy(owned);else DestroyImmediate(owned);}
            owned=new Material(label.font.material){hideFlags=HideFlags.HideAndDontSave};
            label.fontSharedMaterial=owned;
        }
        if(label.fontSharedMaterial!=owned)label.fontSharedMaterial=owned;
        if(owned.HasProperty("_FaceDilate"))owned.SetFloat("_FaceDilate",settings.resultTextFaceDilate);
        if(settings.resultOutlineWidth>0)owned.EnableKeyword("OUTLINE_ON");else owned.DisableKeyword("OUTLINE_ON");
        if(owned.HasProperty("_OutlineColor"))owned.SetColor("_OutlineColor",settings.resultOutlineColor);
        if(owned.HasProperty("_OutlineWidth"))owned.SetFloat("_OutlineWidth",settings.resultOutlineWidth);
        if(owned.HasProperty("_OutlineSoftness"))owned.SetFloat("_OutlineSoftness",settings.resultOutlineSoftness);
        if(owned.HasProperty("_UnderlayColor"))
        {
            owned.EnableKeyword("UNDERLAY_ON");owned.SetColor("_UnderlayColor",settings.resultTextShadowColor);
            owned.SetFloat("_UnderlayOffsetX",0);owned.SetFloat("_UnderlayOffsetY",-.15f);
            owned.SetFloat("_UnderlayDilate",.1f);owned.SetFloat("_UnderlaySoftness",settings.resultTextShadowSoftness);
        }
        if(owned.HasProperty("_GlowColor"))
        {
            owned.DisableKeyword("GLOW_ON");owned.SetColor("_GlowColor",settings.resultOutlineColor);
            owned.SetFloat("_GlowPower",0);owned.SetFloat("_GlowOuter",.12f);
        }
        label.UpdateMeshPadding();
        var halo=label.GetComponent<CoinResultTextHalo>();
        if(halo==null)halo=label.gameObject.AddComponent<CoinResultTextHalo>();
        halo.Configure(label,settings);
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        Rect r = rectTransform.rect;
        vh.AddVert(new Vector3(r.xMin, r.yMin), color, new Vector2(0, 0));
        vh.AddVert(new Vector3(r.xMin, r.yMax), color, new Vector2(0, 1));
        vh.AddVert(new Vector3(r.xMax, r.yMax), color, new Vector2(1, 1));
        vh.AddVert(new Vector3(r.xMax, r.yMin), color, new Vector2(1, 0));
        vh.AddTriangle(0, 1, 2); vh.AddTriangle(2, 3, 0);
    }

    protected override void OnDestroy() { ReleaseMaterial(); base.OnDestroy(); }
    private void ReleaseMaterial()
    {
        if (ownedMaterial == null) return;
        if (Application.isPlaying) Destroy(ownedMaterial); else DestroyImmediate(ownedMaterial);
        ownedMaterial = null;
    }
}

// The soft light is a separate text layer behind the crisp dark lettering.
// Feathering this material cannot erode or whiten the foreground glyphs.
[ExecuteAlways, DisallowMultipleComponent]
public sealed class CoinResultTextHalo : MonoBehaviour
{
    TextMeshProUGUI source,halo;
    CoinTossSettings settings;
    Material owned;
    public void Configure(TextMeshProUGUI label,CoinTossSettings value){source=label;settings=value;Sync();}
    void OnEnable(){Canvas.willRenderCanvases+=Sync;}
    void OnDisable(){Canvas.willRenderCanvases-=Sync;if(halo!=null)halo.gameObject.SetActive(false);}
    void Sync()
    {
        if(source==null||settings==null||source.font==null)return;
        if(halo==null)
        {
            var go=new GameObject("Result text / soft gradient light",typeof(RectTransform),typeof(TextMeshProUGUI));
            go.hideFlags=source.gameObject.hideFlags;go.layer=source.gameObject.layer;go.transform.SetParent(source.transform.parent,false);
            halo=go.GetComponent<TextMeshProUGUI>();halo.raycastTarget=false;halo.extraPadding=true;halo.OnPreRenderText+=GlyphBounds;
        }
        bool visible=source.isActiveAndEnabled&&settings.resultTextGlow>0;
        if(halo.gameObject.activeSelf!=visible)halo.gameObject.SetActive(visible);
        if(!visible)return;
        if(halo.font!=source.font)halo.font=source.font;
        var shader=Resources.Load<Shader>("TCardCoin/ResultTextHalo");
        if(shader==null)return;
        if(owned==null||owned.shader!=shader||owned.GetTexture("_MainTex")!=source.font.material.GetTexture("_MainTex"))
        {
            ReleaseMaterial();owned=new Material(shader){hideFlags=HideFlags.HideAndDontSave};
            owned.SetTexture("_MainTex",source.font.material.GetTexture("_MainTex"));
            if(source.font.material.HasProperty("_GradientScale"))owned.SetFloat("_GradientScale",source.font.material.GetFloat("_GradientScale"));
        }
        if(halo.fontSharedMaterial!=owned)halo.fontSharedMaterial=owned;
        var a=source.rectTransform;var b=halo.rectTransform;
        if(b.parent!=a.parent)b.SetParent(a.parent,false);
        if(b.GetSiblingIndex()!=a.GetSiblingIndex()-1)b.SetSiblingIndex(Mathf.Max(0,a.GetSiblingIndex()-1));
        b.anchorMin=a.anchorMin;b.anchorMax=a.anchorMax;b.pivot=a.pivot;b.sizeDelta=a.sizeDelta;b.anchoredPosition3D=a.anchoredPosition3D;b.localScale=a.localScale;b.localRotation=a.localRotation;
        halo.text=source.text;halo.fontSize=source.fontSize;halo.alignment=source.alignment;halo.textWrappingMode=source.textWrappingMode;halo.overflowMode=source.overflowMode;
        var color=settings.resultOutlineColor;color.a*=source.color.a*settings.resultTextGlow;halo.color=color;
        owned.EnableKeyword("OUTLINE_ON");owned.DisableKeyword("UNDERLAY_ON");owned.DisableKeyword("GLOW_ON");
        if(owned.HasProperty("_FaceColor"))owned.SetColor("_FaceColor",Color.white);
        if(owned.HasProperty("_FaceDilate"))owned.SetFloat("_FaceDilate",settings.resultTextFaceDilate);
        if(owned.HasProperty("_OutlineColor"))owned.SetColor("_OutlineColor",Color.white);
        if(owned.HasProperty("_OutlineWidth"))owned.SetFloat("_OutlineWidth",.6f);
        if(owned.HasProperty("_OutlineSoftness"))owned.SetFloat("_OutlineSoftness",settings.resultTextHaloSoftness);
        if(halo.canvas!=null)halo.canvas.additionalShaderChannels|=AdditionalCanvasShaderChannels.TexCoord1;
        float pixels=source.fontSize*(source.canvas!=null?source.canvas.scaleFactor:1);
        owned.SetFloat("_HaloBlurPixels",Mathf.Max(1,pixels*settings.resultTextHaloSpread));
        owned.SetFloat("_HaloSoftness",settings.resultTextHaloSoftness);
        halo.UpdateMeshPadding();halo.ForceMeshUpdate();
    }
    // Reserve the halo copy's otherwise-unused UV channels for glyph bounds.
    // Blurring must not sample a neighbouring character in the shared atlas.
    void GlyphBounds(TMP_TextInfo info)
    {
        for(int c=0;c<info.characterCount;c++)
        {
            var ch=info.characterInfo[c];if(!ch.isVisible)continue;
            var mesh=info.meshInfo[ch.materialReferenceIndex];int first=ch.vertexIndex;
            Vector2 lo=mesh.uvs0[first],hi=lo;
            for(int j=1;j<4;j++){Vector2 uv=mesh.uvs0[first+j];lo=Vector2.Min(lo,uv);hi=Vector2.Max(hi,uv);}
            for(int j=0;j<4;j++){var uv=mesh.uvs0[first+j];uv.z=lo.x;uv.w=lo.y;mesh.uvs0[first+j]=uv;mesh.uvs2[first+j]=hi;}
        }
    }
    void ReleaseMaterial(){if(owned==null)return;if(Application.isPlaying)Destroy(owned);else DestroyImmediate(owned);owned=null;}
    void OnDestroy()
    {
        Canvas.willRenderCanvases-=Sync;ReleaseMaterial();
        if(halo==null)return;var go=halo.gameObject;
        if(Application.isPlaying)Destroy(go);
        #if UNITY_EDITOR
        else UnityEditor.EditorApplication.delayCall+=()=>{if(go!=null)DestroyImmediate(go);};
        #endif
    }
}
