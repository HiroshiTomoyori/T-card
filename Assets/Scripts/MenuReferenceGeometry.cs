using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Sprites;

internal static class MenuReferenceGeometry
{
    static Image backdrop;
    static int backdropFrame=-1;
    static Texture backdropTexture;
    static Vector4 backdropScreen,backdropUV;
    static Color backdropTint;
    static MenuScreenNavigation navigation;

    internal static Camera CameraFor(RectTransform rect)
    {
        var canvas=rect.GetComponentInParent<Canvas>();
        return canvas!=null&&canvas.rootCanvas.renderMode!=RenderMode.ScreenSpaceOverlay?canvas.rootCanvas.worldCamera:null;
    }
    static void ScreenBox(RectTransform parent,Vector2 center,Vector2 size,out Vector3 position,out Vector2 localSize)
    {
        Vector2 pixels=new Vector2(Screen.width/400f,Screen.height/887f);
        center=Vector2.Scale(new Vector2(center.x,887-center.y),pixels);
        // Reference coordinates stay responsive, but must travel with the menu page.
        // Otherwise converting fixed screen coordinates back into the moving parent
        // cancels the transition for the items and heading.
        if(navigation==null)navigation=Object.FindFirstObjectByType<MenuScreenNavigation>();
        if(navigation!=null)center+=navigation.MainTransitionScreenOffset(parent);
        size=Vector2.Scale(size,pixels);
        var camera=CameraFor(parent);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(parent,center-size*.5f,camera,out var low);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(parent,center+size*.5f,camera,out var high);
        position=(low+high)*.5f;localSize=high-low;
    }
    internal static void ItemPose(RectTransform root,Image panel,int index,MenuParchmentSettings settings,out Vector3 position,out Vector3 scale)
    {
        var parent=(RectTransform)root.parent;
        ScreenBox(parent,settings.itemCenters[index],settings.itemSizes[index],out position,out var size);
        // The artwork includes transparent padding; fit its visible paper silhouette.
        Vector2 visible=index==0?new Vector2(636f/675,260f/297):index==1?new Vector2(636f/675,214f/243):new Vector2(559f/594,214f/243);
        Vector2 center=index==0?new Vector2(324f/675,1-136f/297):index==1?new Vector2(324f/675,1-111f/243):new Vector2(285.5f/594,1-111f/243);
        var rect=panel.rectTransform.rect;
        scale=new Vector3(size.x/(rect.width*visible.x),size.y/(rect.height*visible.y),1);
        Vector3 offset=root.InverseTransformPoint(panel.rectTransform.TransformPoint(rect.center));
        offset+=(Vector3)Vector2.Scale(center-Vector2.one*.5f,rect.size);
        position-=Vector3.Scale(offset,scale);
    }
    internal static void HeadingPose(RectTransform rect,MenuParchmentSettings settings)
    {
        var image=rect.GetComponent<Image>();
        if(image.sprite==null||rect.parent is not RectTransform parent)return;
        ScreenBox(parent,settings.headingCenter,settings.headingSize,out var center,out var size);
        var source=image.sprite.rect.size;
        rect.sizeDelta=source;rect.localRotation=Quaternion.identity;
        // Visible calligraphy bounds in the original 600 x 400 image.
        Vector2 inkSize=new Vector2(source.x*506f/600,source.y*83f/400);
        rect.localScale=new Vector3(size.x/inkSize.x,size.y/inkSize.y,1);
        Vector3 offset=new Vector3(source.x*(303f/600-.5f),source.y*(.5f-189.5f/400),0);
        rect.localPosition=center-Vector3.Scale(offset,rect.localScale);
    }
    internal static void BindBackdrop(Material material)
    {
        if(backdropFrame!=Time.frameCount)
        {
            backdropFrame=Time.frameCount;
            if(backdrop==null)
            {
                var title=Object.FindFirstObjectByType<TitleManager>(FindObjectsInactive.Include);
                backdrop=title!=null?title.difficultyBackgroundImage:null;
            }
            if(backdrop==null||backdrop.sprite==null)return;
            var sprite=backdrop.sprite;backdropTexture=sprite.texture;backdropUV=DataUtility.GetOuterUV(sprite);backdropTint=backdrop.color;
            if(navigation==null)navigation=Object.FindFirstObjectByType<MenuScreenNavigation>();
            var movie=navigation!=null?navigation.BackgroundPlayback?.MainSurface:null;
            bool useMovie=movie!=null&&movie.enabled&&movie.texture!=null;
            if(useMovie){backdropTexture=movie.texture;var uv=movie.uvRect;backdropUV=new Vector4(uv.xMin,uv.yMin,uv.xMax,uv.yMax);backdropTint=movie.color;}
            var tr=useMovie?movie.rectTransform:backdrop.rectTransform;var rect=tr.rect;
            if(!useMovie&&backdrop.preserveAspect)
            {
                float ratio=sprite.rect.width/sprite.rect.height;
                Vector2 size=rect.size;
                if(size.x>size.y*ratio)size.x=size.y*ratio;else size.y=size.x/ratio;
                rect=new Rect(rect.center-size*.5f,size);
            }
            var camera=CameraFor(tr);
            Vector2 low=RectTransformUtility.WorldToScreenPoint(camera,tr.TransformPoint(rect.min));
            Vector2 high=RectTransformUtility.WorldToScreenPoint(camera,tr.TransformPoint(rect.max));
            backdropScreen=new Vector4(low.x/Screen.width,low.y/Screen.height,(high.x-low.x)/Screen.width,(high.y-low.y)/Screen.height);
        }
        if(backdropTexture==null)return;
        material.SetTexture("_BackdropTex",backdropTexture);
        material.SetVector("_BackdropUV",backdropUV);
        material.SetVector("_BackdropScreen",backdropScreen);
        material.SetColor("_BackdropTint",backdropTint);
    }
}
