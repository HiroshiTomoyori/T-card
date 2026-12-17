using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

// Preview only: use the real play coroutine, without replacing game behaviour.
[InitializeOnLoad]
public static class ReversePlayPreviewDiagnostics
{
    const string Dir="C:/Users/misak/Documents/Codex/after-effects-work/reverse-play-installed-hd/";
    static bool running,startedPlay; static int frame,pass; static double began;
    static GameObject host,cameraHost; static Canvas canvas; static Camera camera;
    static RenderTexture target,resolved; static Texture2D pixels,flashTexture,starTexture; static Sprite flashSprite,starSprite;
    static CardData data; static CardPlaySettings settings; static string saved;
    static IEnumerator routine; static FieldInfo elapsedField; static CardPlayPresentation effect;
    static RectTransform landing; static Image landed,flash; static RawImage icon;
    static Texture2D[] pages; static Texture2D fullIcon; 
    static Image radiance; static Image[] glints; static bool reverseOnly,runtimePreview;
    static RawImage iconGlow,iconBloom;static Texture2D iconGlowTexture;static Material iconEmission;
    static ReversePreviewOrnamentGraphic[] gears,butterflies;
    static Image revealFlash;static TurnDrawHighlightGraphic revealRim;
    static Texture2D mattePixels;
    static ReversePlayPreviewDiagnostics(){EditorApplication.update+=Tick;}
    static RectTransform Rect(string name,Transform parent,Vector2 size,Vector2 position)
    {
        var go=new GameObject(name,typeof(RectTransform));go.transform.SetParent(parent,false);
        var r=(RectTransform)go.transform;r.anchorMin=r.anchorMax=r.pivot=Vector2.one*.5f;r.sizeDelta=size;r.anchoredPosition=position;return r;
    }
    static Image Image(string name,Transform parent,Vector2 size,Vector2 pos,Sprite sprite)
    {var g=Rect(name,parent,size,pos).gameObject.AddComponent<Image>();g.sprite=sprite;g.raycastTarget=false;return g;}
    static void Tick()
    {
        if(EditorApplication.isCompiling||EditorApplication.isUpdating)return;
        try
        {
            if(!running)
            {
                if(!File.Exists(Dir+"request"))return;
                if(!EditorApplication.isPlaying){SessionState.SetBool("ReversePlayPreviewStarted",true);EditorApplication.isPlaying=true;return;}
                runtimePreview=File.ReadAllText(Dir+"request").Contains("runtime");reverseOnly=File.ReadAllText(Dir+"request").Contains("reverse-only");File.Delete(Dir+"request");startedPlay=SessionState.GetBool("ReversePlayPreviewStarted",false);
                running=true;began=EditorApplication.timeSinceStartup;Setup();return;
            }
            if(!EditorApplication.isPlaying){Finish("STOPPED");return;}
            if(EditorApplication.timeSinceStartup-began>180)throw new Exception("Preview timed out");
            EditorApplication.QueuePlayerLoopUpdate();
            Sample();
        }
        catch(Exception ex){Finish("FAIL: "+ex);}
    }
    static void Setup()
    {
        settings=CardPlaySettings.Load();saved=EditorJsonUtility.ToJson(settings);
        data=AssetDatabase.LoadAssetAtPath<CardData>("Assets/CardData/Spade_2.asset");
        pages=Enumerable.Range(0,10).Select(n=>Resources.Load<Texture2D>("TCardReverseInset/Loop"+n)).ToArray();
        if(data==null||pages.Any(p=>p==null))throw new Exception("Preview art missing");
        target=new RenderTexture(900,1200,24,RenderTextureFormat.ARGB32);target.antiAliasing=4;target.Create();
        resolved=new RenderTexture(900,1200,0,RenderTextureFormat.ARGB32);resolved.Create();
        pixels=new Texture2D(900,1200,TextureFormat.RGB24,false);
        mattePixels=new Texture2D(900,1200,TextureFormat.RGB24,false);
        foreach(var layer in new[]{"back-black","back-white","front-black","front-white"})Directory.CreateDirectory(Dir+layer);
        cameraHost=new GameObject("Reverse preview camera",typeof(Camera));camera=cameraHost.GetComponent<Camera>();
        camera.targetTexture=target;camera.cullingMask=1<<30;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.black;camera.orthographic=true;
        host=new GameObject("Reverse play preview ONLY",typeof(RectTransform),typeof(Canvas));canvas=host.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=10;canvas.sortingOrder=30000;
        if(UnityEngine.Object.FindFirstObjectByType<HandDealer>()==null)
        {
            var backHost=new GameObject("Preview card back provider");backHost.SetActive(false);backHost.transform.SetParent(host.transform,false);
            var provider=backHost.AddComponent<HandDealer>();provider.enabled=false;provider.cardBackSprite=MatchCosmetics.BackSprite(MatchCosmetics.Back);backHost.SetActive(true);
        }
        var bg=Image("Match background",host.transform,new Vector2(900,2000),Vector2.zero,MatchCosmetics.BackgroundSprite(MatchCosmetics.Background));
        if(bg.sprite!=null){float scale=Mathf.Max(900f/bg.sprite.rect.width,1200f/bg.sprite.rect.height);bg.rectTransform.sizeDelta=bg.sprite.rect.size*scale;}
        var divider=Image("Field boundary",host.transform,new Vector2(800,1),Vector2.zero,null);divider.color=new Color(1,1,1,.18f);
        landing=Rect("Native field destination",host.transform,new Vector2(98,147),new Vector2(160,-350));
        landed=Image("Landed card",landing,new Vector2(98,147),Vector2.zero,data.artwork);landed.enabled=false;
        flashTexture=new Texture2D(128,128,TextureFormat.RGBA32,false);var colors=new Color[128*128];
        for(int y=0;y<128;y++)for(int x=0;x<128;x++){float d=Vector2.Distance(new Vector2(x,y),new Vector2(63.5f,63.5f))/63.5f;colors[y*128+x]=new Color(1,.91f,.72f,Mathf.Exp(-d*d*6)*Mathf.Clamp01((1-d)*8));}
        flashTexture.SetPixels(colors);flashTexture.Apply();flashSprite=Sprite.Create(flashTexture,new UnityEngine.Rect(0,0,128,128),Vector2.one*.5f);
        starTexture=new Texture2D(128,128,TextureFormat.RGBA32,false);
        for(int y=0;y<128;y++)for(int x=0;x<128;x++){
            float sx=(x-63.5f)/63.5f,sy=(y-63.5f)/63.5f;
            float core=Mathf.Exp(-(sx*sx+sy*sy)*85);
            float rays=Mathf.Exp(-sx*sx*900-Mathf.Abs(sy)*6)+Mathf.Exp(-sy*sy*900-Mathf.Abs(sx)*6);
            float soft=Mathf.Exp(-(sx*sx+sy*sy)*10)*.16f;
            colors[y*128+x]=new Color(1,.96f,.81f,Mathf.Clamp01(core+rays*.9f+soft)*Mathf.Clamp01((1-Mathf.Max(Mathf.Abs(sx),Mathf.Abs(sy)))*8));
        }
        starTexture.SetPixels(colors);starTexture.Apply();starSprite=Sprite.Create(starTexture,new UnityEngine.Rect(0,0,128,128),Vector2.one*.5f);
        pass=reverseOnly?1:0;BeginPass();File.WriteAllText(Dir+"result.txt","RUNNING: actual CardPlayPresentation.Play, eased time remapping, 60 fps deterministic samples");
    }
    static void BeginPass()
    {
        EditorJsonUtility.FromJsonOverwrite(saved,settings);
        if(pass==1&&!runtimePreview){settings.revealHoldDuration+=.30f;settings.highlightColor=new Color(1,.89f,.67f,1);settings.highlightStrength=1.25f;settings.outerGlowStrength=1.4f;settings.glowSpread=52;settings.auraStrength=.95f;settings.particleStrength=.85f;settings.particleCount=44;settings.rippleStrength=.72f;settings.rippleExpansion=70;settings.backdropOpacity=.60f;}
        frame=0;landed.enabled=false;Canvas.ForceUpdateCanvases();routine=CardPlayPresentation.Play(data,landing,isReverse:runtimePreview);if(!routine.MoveNext())throw new Exception("Native play did not start");
        elapsedField=routine.GetType().GetFields(BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic).First(f=>f.Name.StartsWith("<elapsed>"));
        effect=host.GetComponentInChildren<CardPlayPresentation>();if(effect==null)throw new Exception("Native play root missing");
        if(pass==1&&!runtimePreview)
        {
            var holder=effect.Artwork.transform.parent;
            radiance=Image("Champagne radiance behind the card",effect.transform,new Vector2(1000,1080),Vector2.up*15,flashSprite);radiance.transform.SetSiblingIndex(holder.GetSiblingIndex());
            flash=Image("Short reverse icon flash",effect.transform,new Vector2(820,900),Vector2.up*45,flashSprite);flash.transform.SetAsLastSibling();
            iconGlowTexture=new Texture2D(128,128,TextureFormat.RGBA32,false);iconGlowTexture.wrapMode=TextureWrapMode.Clamp;
            iconBloom=Rect("Reverse silhouette / broad gold bloom",effect.transform,new Vector2(1040,1040),Vector2.up*45).gameObject.AddComponent<RawImage>();iconBloom.texture=iconGlowTexture;iconBloom.raycastTarget=false;
            iconGlow=Rect("Reverse silhouette / bright optical glow",effect.transform,new Vector2(1040,1040),Vector2.up*45).gameObject.AddComponent<RawImage>();iconGlow.texture=iconGlowTexture;iconGlow.raycastTarget=false;
            icon=Rect("Approved AE Reverse icon / foreground",effect.transform,new Vector2(1040,1040),Vector2.up*45).gameObject.AddComponent<RawImage>();icon.raycastTarget=false;icon.transform.SetAsLastSibling();
            glints=new Image[18];for(int j=0;j<glints.Length;j++)glints[j]=Image("Gold star glint "+j,effect.transform,Vector2.one*38,Vector2.zero,starSprite);
            gears=new ReversePreviewOrnamentGraphic[3];butterflies=new ReversePreviewOrnamentGraphic[3];
            float[] gearSizes={280,200,145},butterflySizes={78,124,60};
            for(int j=0;j<3;j++){
                gears[j]=Rect("Simple rotating gear behind card "+j,effect.transform,Vector2.one*gearSizes[j],Vector2.zero).gameObject.AddComponent<ReversePreviewOrnamentGraphic>();gears[j].raycastTarget=false;gears[j].transform.SetSiblingIndex(holder.GetSiblingIndex());
                butterflies[j]=Rect("Luminous patterned butterfly "+j,effect.transform,Vector2.one*butterflySizes[j],Vector2.zero).gameObject.AddComponent<ReversePreviewOrnamentGraphic>();butterflies[j].butterfly=true;butterflies[j].raycastTarget=false;
                if(j==2)butterflies[j].transform.SetSiblingIndex(holder.GetSiblingIndex());
            }
            revealFlash=Image("First face reveal / strong brief white-gold flash",effect.transform,new Vector2(1000,1100),Vector2.zero,flashSprite);revealFlash.transform.SetSiblingIndex(holder.GetSiblingIndex());
            var rimRect=Rect("First face reveal / sharp luminous card edge",holder,Vector2.zero,Vector2.zero);rimRect.anchorMin=Vector2.zero;rimRect.anchorMax=Vector2.one;rimRect.offsetMin=rimRect.offsetMax=Vector2.zero;
            revealRim=rimRect.gameObject.AddComponent<TurnDrawHighlightGraphic>();revealRim.surface=false;revealRim.raycastTarget=false;revealRim.maskable=false;revealRim.transform.SetAsFirstSibling();
        }
        Directory.CreateDirectory(Dir+(pass==0?"normal":"reverse"));
    }
    static void Sample()
    {
        // Advance the original compiler-generated coroutine to the exact requested time.
        float t=frame/60f,native=t;
        // Keep the native path/flip intact. Only stretch and ease the clock.
        if(pass==1){if(t<.72f)native=.30f*Mathf.SmoothStep(0,1,t/.72f);else if(t<1.44f)native=.30f+(t-.72f)/.72f*.50f;else native=.80f+Mathf.SmoothStep(0,1,(t-1.44f)/.28f)*.23f;if(t>=1.72f)native=1.03f+(t-1.72f);}
        if(frame>0&&effect!=null){elapsedField.SetValue(routine,(runtimePreview?t:native)-Time.unscaledDeltaTime*Mathf.Max(.05f,settings.speed));if(!routine.MoveNext()){effect=null;landed.enabled=true;}}
        if(effect!=null&&Mathf.Abs(effect.Elapsed-native)>.0001f)throw new Exception("Native sample time mismatch: "+effect.Elapsed+" != "+native);
        if(pass==1&&!runtimePreview&&effect!=null)
        {
            float age=t-.34f;
            float waveProgress=Mathf.Clamp01(age/.30f),wave=1-Mathf.Pow(1-waveProgress,2);
            float alpha=Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,.025f,age))*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.045f,.30f,age)));
            float scale=Mathf.Lerp(.78f,1.10f,wave);
            icon.rectTransform.localScale=Vector3.one*scale;
            icon.color=new Color(1,1,1,alpha);
            iconGlow.rectTransform.localScale=Vector3.one*scale;
            iconBloom.rectTransform.localScale=Vector3.one*scale;
            iconGlow.color=new Color(1,1,1,alpha*.60f);
            iconBloom.color=new Color(1,.97f,.91f,alpha*.30f);
            if(fullIcon!=null)UnityEngine.Object.DestroyImmediate(fullIcon);
            fullIcon=new Texture2D(2,2,TextureFormat.RGBA32,false);
            fullIcon.LoadImage(File.ReadAllBytes("C:/Users/misak/Documents/Codex/after-effects-work/reverse-astral-regalia-20261216/inset-v7-transparent/frame_"+Mathf.Min(359,frame).ToString("D6")+".png"));
            icon.texture=fullIcon;icon.uvRect=new UnityEngine.Rect(0,0,1,1);
            if(age>=0&&age<.30f)UpdateIconGlow();
            float burst=Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,.025f,age))*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.025f,.19f,age)));
            flash.color=new Color(1,.96f,.86f,burst*.60f);
            float bed=Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,.1f,t))*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.02f,1.59f,t)));
            radiance.color=new Color(1,.84f,.57f,bed*(.28f+burst*.48f));
            float faceAge=t-.36f;
            float faceBurst=Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,.017f,faceAge))*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.025f,.14f,faceAge)));
            revealFlash.color=new Color(1,.98f,.89f,faceBurst*.98f);
            revealRim.Configure(faceBurst*2.2f,84,0,new Color(1,.97f,.82f,1));
            for(int j=0;j<glints.Length;j++){
                float a=j*2.399963f,g=t-(.36f+(j%6)*.027f),p=Mathf.Clamp01(g/.63f);
                float r=230+(j%4)*28+46*(1-Mathf.Pow(1-p,2));
                glints[j].rectTransform.anchoredPosition=new Vector2(Mathf.Cos(a)*r,Mathf.Sin(a)*r*1.07f+35+p*20);
                float pulse=Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,.055f,g))*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.12f,.63f,g)));
                glints[j].color=new Color(1,1,1,pulse*(j%3==0?1:.68f));
                glints[j].rectTransform.sizeDelta=Vector2.one*((j%3==0?72:38)*(.75f+.25f*pulse));
            }
            for(int j=0;j<gears.Length;j++){
                float side=j%2==0?-1:1,g=t-(.34f+(j%3)*.018f),life=Mathf.Clamp01(g/1.05f);
                float visibility=Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,.085f,g))*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.55f,1.05f,g)));
                float radius=gears[j].rectTransform.sizeDelta.x*.43f;
                // At full reveal, the opaque card covers one-third of each circle's area.
                gears[j].rectTransform.anchoredPosition=j==0?new Vector2(-172.5f-.265f*radius,110):j==1?new Vector2(172.5f+.265f*radius,-115):new Vector2(-32,-258.75f-.265f*radius);
                gears[j].rectTransform.localRotation=Quaternion.Euler(0,0,j*26+side*life*28);
                gears[j].color=new Color(1,.96f,.83f,visibility*.94f);
                float flightSpeed=j==0?1.05f:j==1?.85f:1.30f;
                float fly=Mathf.Clamp01(g*flightSpeed/1.10f),wing=.28f+.72f*Mathf.Abs(Mathf.Cos((g*(j==0?4.7f:j==1?3.8f:5.2f)+j*.17f)*Mathf.PI));
                Vector2 launch=j==0?new Vector2(-250,-110):j==1?new Vector2(258,150):new Vector2(-200,295);
                float bx=launch.x+side*((j==1?66:j==2?22:40)*fly+14*Mathf.Sin(fly*Mathf.PI*1.7f+j));
                float by=launch.y+fly*(j==1?140:j==2?92:115)+10*Mathf.Sin(fly*5+j);
                butterflies[j].rectTransform.anchoredPosition=new Vector2(bx,by);
                butterflies[j].rectTransform.localRotation=Quaternion.Euler(0,0,-side*18+Mathf.Sin(fly*4+j)*14);
                float depthEase=Mathf.SmoothStep(0,1,fly);
                float depthScale=j==0?Mathf.Lerp(.82f,1.22f,depthEase):j==1?Mathf.Lerp(.96f,1.17f,depthEase):Mathf.Lerp(1.05f,.76f,depthEase);
                butterflies[j].rectTransform.localScale=Vector3.one*depthScale;
                butterflies[j].flap=wing;butterflies[j].color=new Color(1,.97f,.88f,visibility*(j==2?.59f:.86f));butterflies[j].SetVerticesDirty();
            }
        }
        SetLayer(host.transform);Canvas.ForceUpdateCanvases();camera.Render();
        Graphics.Blit(target,resolved);var previous=RenderTexture.active;RenderTexture.active=resolved;pixels.ReadPixels(new UnityEngine.Rect(0,0,900,1200),0,0);pixels.Apply();RenderTexture.active=previous;
        File.WriteAllBytes(Dir+(pass==0?"normal":"reverse")+"/frame_"+frame.ToString("D4")+".png",pixels.EncodeToPNG());
        if(pass==1&&!runtimePreview&&effect!=null&&frame<96)CaptureLayers();
        frame++;if(frame<150)return;
        if(routine is IDisposable d)d.Dispose();routine=null;
        if(pass==0){pass=1;BeginPass();}else Finish(runtimePreview?"PASS: installed native reverse presentation with real AE behind/front clips, plain butterfly wings, precision gears, live artwork and 1.72s pacing; 150 frames/60fps; original settings restored.":"PASS: plain-wing authoring source rendered, 150 frames/60fps; original settings restored.");
    }
    static void CaptureLayers()
    {
        var all=host.GetComponentsInChildren<Graphic>(true);var active=all.Select(g=>g.enabled).ToArray();Color background=camera.backgroundColor;
        try{
            foreach(var g in all)g.enabled=false;
            for(int layer=0;layer<2;layer++){
                foreach(var g in all)g.enabled=false;
                if(layer==0){radiance.enabled=true;revealFlash.enabled=true;foreach(var g in gears)g.enabled=true;}
                else{flash.enabled=icon.enabled=iconGlow.enabled=iconBloom.enabled=true;foreach(var g in glints)g.enabled=true;foreach(var b in butterflies)b.enabled=true;}
                for(int white=0;white<2;white++){
                    camera.backgroundColor=white==0?Color.black:Color.white;Canvas.ForceUpdateCanvases();camera.Render();Graphics.Blit(target,resolved);
                    var previous=RenderTexture.active;RenderTexture.active=resolved;mattePixels.ReadPixels(new UnityEngine.Rect(0,0,900,1200),0,0);mattePixels.Apply();RenderTexture.active=previous;
                    File.WriteAllBytes(Dir+(layer==0?"back":"front")+(white==0?"-black":"-white")+"/frame_"+frame.ToString("D4")+".png",mattePixels.EncodeToPNG());
                }
            }
        }finally{for(int i=0;i<all.Length;i++)if(all[i]!=null)all[i].enabled=active[i];camera.backgroundColor=background;}
    }
    static float[] Gaussian(float[] input,float sigma)
    {
        const int n=128;int radius=Mathf.CeilToInt(sigma*3);var weights=new float[radius*2+1];float sum=0;
        for(int k=-radius;k<=radius;k++){float w=Mathf.Exp(-k*k/(2*sigma*sigma));weights[k+radius]=w;sum+=w;}
        for(int k=0;k<weights.Length;k++)weights[k]/=sum;
        var horizontal=new float[n*n];var output=new float[n*n];
        for(int y=0;y<n;y++)for(int x=0;x<n;x++){float v=0;for(int k=-radius;k<=radius;k++)v+=input[y*n+Mathf.Clamp(x+k,0,n-1)]*weights[k+radius];horizontal[y*n+x]=v;}
        for(int y=0;y<n;y++)for(int x=0;x<n;x++){float v=0;for(int k=-radius;k<=radius;k++)v+=horizontal[Mathf.Clamp(y+k,0,n-1)*n+x]*weights[k+radius];output[y*n+x]=v;}
        return output;
    }
    static void UpdateIconGlow()
    {
        const int n=128;var source=fullIcon.GetPixels32();var mask=new float[n*n];
        for(int y=0;y<n;y++)for(int x=0;x<n;x++){
            int sx=Mathf.Clamp(Mathf.RoundToInt((x+.5f)*fullIcon.width/n),0,fullIcon.width-1),sy=Mathf.Clamp(Mathf.RoundToInt((y+.5f)*fullIcon.height/n),0,fullIcon.height-1);
            var c=source[sy*fullIcon.width+sx];float bright=Mathf.Max(c.r,Mathf.Max(c.g,c.b))/255f;
            mask[y*n+x]=c.a/255f*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.22f,.80f,bright));
        }
        var near=Gaussian(mask,3.0f);var far=Gaussian(mask,7.5f);var pixels=new Color[n*n];
        for(int i=0;i<pixels.Length;i++)pixels[i]=new Color(1,.94f,.79f,Mathf.Clamp01(near[i]*.25f+far[i]*.60f));
        iconGlowTexture.SetPixels(pixels);iconGlowTexture.Apply();
    }
    static void SetLayer(Transform tr){tr.gameObject.layer=30;foreach(Transform child in tr)SetLayer(child);}
    static void Finish(string text)
    {
        try{if(routine is IDisposable d)d.Dispose();if(settings!=null&&saved!=null)EditorJsonUtility.FromJsonOverwrite(saved,settings);
            if(host!=null)UnityEngine.Object.DestroyImmediate(host);if(cameraHost!=null)UnityEngine.Object.DestroyImmediate(cameraHost);
            if(target!=null){target.Release();UnityEngine.Object.DestroyImmediate(target);}if(resolved!=null){resolved.Release();UnityEngine.Object.DestroyImmediate(resolved);}if(pixels!=null)UnityEngine.Object.DestroyImmediate(pixels);if(mattePixels!=null)UnityEngine.Object.DestroyImmediate(mattePixels);if(fullIcon!=null)UnityEngine.Object.DestroyImmediate(fullIcon);if(flashSprite!=null)UnityEngine.Object.DestroyImmediate(flashSprite);if(flashTexture!=null)UnityEngine.Object.DestroyImmediate(flashTexture);if(starSprite!=null)UnityEngine.Object.DestroyImmediate(starSprite);if(starTexture!=null)UnityEngine.Object.DestroyImmediate(starTexture);if(iconGlowTexture!=null)UnityEngine.Object.DestroyImmediate(iconGlowTexture);if(iconEmission!=null)UnityEngine.Object.DestroyImmediate(iconEmission);
        }finally{routine=null;running=false;File.WriteAllText(Dir+"result.txt",text);Debug.Log(text);SessionState.EraseBool("ReversePlayPreviewStarted");if(startedPlay)EditorApplication.isPlaying=false;}
    }
}

// Fine vector ornaments stay crisp at any preview resolution.
[RequireComponent(typeof(CanvasRenderer))]
public sealed class ReversePreviewOrnamentGraphic:MaskableGraphic
{
    public bool butterfly;public float flap=1;
    void Vertex(VertexHelper vh,Vector2 p,float opacity){var v=UIVertex.simpleVert;v.position=p;v.color=new Color(color.r,color.g,color.b,color.a*opacity);vh.AddVert(v);}
    void Line(VertexHelper vh,Vector2 a,Vector2 b,float width,float opacity)
    {
        Vector2 d=b-a;if(d.sqrMagnitude<.00001f)return;Vector2 n=new Vector2(-d.y,d.x).normalized*width*.5f;int k=vh.currentVertCount;
        Vertex(vh,a-n,opacity);Vertex(vh,a+n,opacity);Vertex(vh,b+n,opacity);Vertex(vh,b-n,opacity);vh.AddTriangle(k,k+1,k+2);vh.AddTriangle(k,k+2,k+3);
    }
    void Stroke(VertexHelper vh,Vector2[] points,float width,float opacity,bool close=true)
    {
        int count=close?points.Length:points.Length-1;
        for(int j=0;j<count;j++){var a=points[j];var b=points[(j+1)%points.Length];Line(vh,a,b,width+2.4f,opacity*.06f);Line(vh,a,b,width,opacity);}
    }
    Vector2[] Circle(float radius){var p=new Vector2[64];for(int j=0;j<p.Length;j++){float a=j*Mathf.PI*2/p.Length;p[j]=new Vector2(Mathf.Cos(a),Mathf.Sin(a))*radius;}return p;}
    Vector2 Bezier(Vector2 a,Vector2 b,Vector2 c,Vector2 d,float t){float q=1-t;return q*q*q*a+3*q*q*t*b+3*q*t*t*c+t*t*t*d;}
    Vector2 W(Vector2 p,float side,float size)=>new Vector2(p.x*side*flap,p.y)*size;
    void Vine(VertexHelper vh,float side,float size,Vector2 a,Vector2 b,Vector2 c,Vector2 d,float opacity)
    {var p=new Vector2[24];for(int j=0;j<p.Length;j++)p[j]=W(Bezier(a,b,c,d,j/23f),side,size);Stroke(vh,p,.60f,opacity,false);}
    void Leaf(VertexHelper vh,float side,float size,Vector2 root,Vector2 tip,float breadth)
    {
        Vector2 d=tip-root,n=new Vector2(-d.y,d.x).normalized*breadth;var p=new Vector2[24];
        for(int j=0;j<12;j++){float t=j/12f;p[j]=W(Bezier(root,root+d*.28f+n,root+d*.70f+n,tip,t),side,size);p[j+12]=W(Bezier(tip,root+d*.70f-n,root+d*.28f-n,root,t),side,size);}
        int k=vh.currentVertCount;Vertex(vh,W((root+tip)*.5f,side,size),.12f);for(int j=0;j<p.Length;j++)Vertex(vh,p[j],.12f);for(int j=0;j<p.Length;j++)vh.AddTriangle(k,k+1+j,k+1+(j+1)%p.Length);
        Stroke(vh,p,.55f,.76f);Line(vh,W(root,side,size),W(tip,side,size),.40f,.50f);
        for(int j=0;j<2;j++){float t=.38f+j*.23f;Vector2 at=root+d*t;Line(vh,W(at,side,size),W(at+d*.14f+n*.55f,side,size),.30f,.30f);Line(vh,W(at,side,size),W(at+d*.14f-n*.55f,side,size),.30f,.30f);}
    }
    void Wing(VertexHelper vh,float side,float size,bool lower)
    {
        var p=new Vector2[32];Vector2 a,b,c,d,e,f;
        if(!lower){a=new Vector2(0,.03f);b=new Vector2(.18f,.48f);c=new Vector2(.56f,.46f);d=new Vector2(.40f,.12f);e=new Vector2(.40f,-.01f);f=new Vector2(.15f,-.10f);}
        else{a=new Vector2(0,-.02f);b=new Vector2(.28f,.05f);c=new Vector2(.47f,-.28f);d=new Vector2(.22f,-.35f);e=new Vector2(.07f,-.37f);f=new Vector2(.01f,-.18f);}
        for(int j=0;j<16;j++){p[j]=W(Bezier(a,b,c,d,j/16f),side,size);p[j+16]=W(Bezier(d,e,f,a,j/16f),side,size);}
        int start=vh.currentVertCount;Vector2 center=W(lower?new Vector2(.15f,-.15f):new Vector2(.22f,.16f),side,size);Vertex(vh,center,.15f);
        for(int j=0;j<p.Length;j++)Vertex(vh,p[j],.15f);
        for(int j=0;j<p.Length;j++)vh.AddTriangle(start,start+1+j,start+1+(j+1)%p.Length);
        Stroke(vh,p,.65f,.85f);

    }
    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();float s=Mathf.Min(rectTransform.rect.width,rectTransform.rect.height);if(color.a<.001f)return;
        if(!butterfly){
            var teeth=new Vector2[96];for(int j=0;j<teeth.Length;j++){float a=(j+.5f)*Mathf.PI*2/teeth.Length;float r=(j%8>=2&&j%8<=5)?.43f:.383f;teeth[j]=new Vector2(Mathf.Cos(a),Mathf.Sin(a))*r*s;}Stroke(vh,teeth,1.15f,1);
            Stroke(vh,Circle(s*.348f),.95f,.92f);Stroke(vh,Circle(s*.318f),.70f,.74f);
            Stroke(vh,Circle(s*.145f),.90f,.90f);Stroke(vh,Circle(s*.105f),.65f,.80f);Stroke(vh,Circle(s*.048f),.85f,.94f);
            for(int j=0;j<6;j++){
                float a=j*Mathf.PI/3;var radial=new Vector2(Mathf.Cos(a),Mathf.Sin(a));var tangent=new Vector2(-radial.y,radial.x);
                for(int edge=-1;edge<=1;edge+=2)Line(vh,(radial*.145f+tangent*.014f*edge)*s,(radial*.318f+tangent*.027f*edge)*s,.75f,.86f);
                var bolt=Circle(s*.012f);for(int k=0;k<bolt.Length;k++)bolt[k]+=radial*s*.225f;Stroke(vh,bolt,.65f,.78f);
                Line(vh,radial*s*.225f-tangent*s*.007f,radial*s*.225f+tangent*s*.007f,.55f,.76f);
            }
            for(int j=0;j<36;j++){float a=j*Mathf.PI*2/36;var radial=new Vector2(Mathf.Cos(a),Mathf.Sin(a));Line(vh,radial*s*(j%3==0?.353f:.359f),radial*s*.373f,j%3==0?.75f:.45f,j%3==0?.82f:.54f);}
            for(int j=0;j<3;j++){float a=j*Mathf.PI*2/3+.35f;var radial=new Vector2(Mathf.Cos(a),Mathf.Sin(a));var bolt=Circle(s*.009f);for(int k=0;k<bolt.Length;k++)bolt[k]+=radial*s*.125f;Stroke(vh,bolt,.55f,.8f);}return;
        }
        Wing(vh,-1,s,false);Wing(vh,1,s,false);Wing(vh,-1,s,true);Wing(vh,1,s,true);
        Line(vh,new Vector2(0,-s*.25f),new Vector2(0,s*.17f),.9f,.9f);
        for(int side=-1;side<=1;side+=2){var p=new Vector2[12];for(int j=0;j<p.Length;j++)p[j]=Bezier(new Vector2(0,.15f),new Vector2(.025f*side,.26f),new Vector2(.11f*side,.31f),new Vector2(.13f*side,.25f),j/11f)*s;Stroke(vh,p,.55f,.7f,false);}
    }
}
