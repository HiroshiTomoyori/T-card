using UnityEngine;
using UnityEngine.UI;

// A feathered ivory halo behind the pass action, independent of the glass fill.
[DefaultExecutionOrder(600), DisallowMultipleComponent]
public sealed class PassAttackButtonGlow : MonoBehaviour
{
    RectTransform target, haloRect;
    CardCueGlowGraphic halo;
    float appeared;
    void OnEnable(){appeared=Time.unscaledTime;}
    void LateUpdate()
    {
        if(target==null)target=(RectTransform)transform;
        if(halo==null)
        {
            var go=new GameObject("Pass attack ivory glow",typeof(RectTransform));
            go.layer=gameObject.layer;go.transform.SetParent(transform.parent,false);
            halo=go.AddComponent<CardCueGlowGraphic>();haloRect=halo.rectTransform;
        }
        halo.gameObject.SetActive(true);
        haloRect.anchorMin=target.anchorMin;haloRect.anchorMax=target.anchorMax;haloRect.pivot=target.pivot;
        haloRect.anchoredPosition3D=target.anchoredPosition3D;
        haloRect.localRotation=target.localRotation;haloRect.localScale=target.localScale;
        Vector2 size=target.rect.size;
        float padding=Mathf.Max(12,size.y*.95f);
        haloRect.sizeDelta=target.sizeDelta+Vector2.one*(padding*2);
        if(haloRect.GetSiblingIndex()!=target.GetSiblingIndex()-1)haloRect.SetSiblingIndex(target.GetSiblingIndex());
        float breath=.5f-.5f*Mathf.Cos((Time.unscaledTime-appeared)*Mathf.PI*2/3.2f);
        float fade=Mathf.SmoothStep(0,1,(Time.unscaledTime-appeared)/.24f);
        halo.Configure(size,new Color(1f,.96f,.84f),Mathf.Lerp(.19f,.32f,breath)*fade,Mathf.Max(3,padding*.64f)*118f/Mathf.Max(1,size.x),1,true);
    }
    void OnDisable(){if(halo!=null)halo.gameObject.SetActive(false);}
    void OnDestroy(){if(halo!=null)Destroy(halo.gameObject);}
}
