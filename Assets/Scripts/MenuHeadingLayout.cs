using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class MenuHeadingLayout:MonoBehaviour
{
    public MenuParchmentSettings settings;
    Image image;
    Material owned;
    void LateUpdate()
    {
        if(settings==null)return;
        if(image==null)image=GetComponent<Image>();
        if(owned==null)
        {
            var shader=Resources.Load<Shader>("TCardMenu/MenuSuit");
            if(shader==null)return;
            owned=new Material(shader);owned.SetFloat("_UseSilhouette",1);image.material=owned;
        }
        image.color=settings.headingColor;
        var oldHeading=transform.Find("Localized Main Menu heading");
        if(oldHeading!=null)oldHeading.gameObject.SetActive(false);
        MenuReferenceGeometry.HeadingPose(image.rectTransform,settings);
    }
    void OnDestroy(){if(owned!=null)Destroy(owned);}
}
