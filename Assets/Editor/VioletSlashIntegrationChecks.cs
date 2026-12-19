using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object=UnityEngine.Object;

[InitializeOnLoad]
public static class VioletSlashIntegrationChecks
{
    public const string Root="C:/Users/misak/Documents/Codex/after-effects-work/violet-slash-20261217/";
    static bool running,started;
    static VioletSlashIntegrationChecks(){EditorApplication.update+=Tick;}
    static void Tick()
    {
        if(running||EditorApplication.isCompiling||EditorApplication.isUpdating||!File.Exists(Root+"unity-request"))return;
        if(!EditorApplication.isPlaying){try{VioletSlashAssetSetup.Bind();}catch(Exception e){File.Delete(Root+"unity-request");File.WriteAllText(Root+"unity-result.txt","FAIL: "+e);return;}SessionState.SetBool("VioletSlashStartedPlay",true);EditorApplication.isPlaying=true;return;}
        File.Delete(Root+"unity-request");started=SessionState.GetBool("VioletSlashStartedPlay",false);running=true;
        new GameObject("Violet slash verification").AddComponent<VioletSlashCheckRunner>().StartCoroutine(Run());
    }
    static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
    static RectTransform Rect(Transform parent,string name,Vector2 center,Vector2 size)
    {
        var go=new GameObject(name,typeof(RectTransform));go.layer=30;go.transform.SetParent(parent,false);
        var rt=(RectTransform)go.transform;rt.anchorMin=rt.anchorMax=rt.pivot=Vector2.one*.5f;rt.anchoredPosition=center;rt.sizeDelta=size;return rt;
    }
    static Texture2D Capture(Camera camera,RenderTexture target)
    {
        Canvas.ForceUpdateCanvases();camera.Render();var previous=RenderTexture.active;RenderTexture.active=target;
        var image=new Texture2D(target.width,target.height,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,target.width,target.height),0,0);image.Apply();RenderTexture.active=previous;return image;
    }
    static CardController Card(Transform parent,string name,Vector2 position)
    {
        var rt=Rect(parent,name,position,new Vector2(94,144));var image=rt.gameObject.AddComponent<Image>();image.sprite=MatchCosmetics.BackSprite(0);
        var card=rt.gameObject.AddComponent<CardController>();card.enabled=false;card.artworkImage=image;return card;
    }
    static IEnumerator Run()
    {
        GameObject host=null,cameraHost=null,galleryHost=null;RenderTexture target=null;Texture2D baseline=null,shot=null;
        string result=null;
        try
        {
            yield return null;
            var s=AEAttackSettings.Load();Check(s!=null,"Missing attack settings");
            var clips=new[]{s.Clip(false,false),s.Clip(true,false),s.Clip(true,true)};
            Check(clips.Distinct().Count()==3,"Normal, Monarch and cross clips are not independent");
            Check(!ShaderUtil.ShaderHasError(Resources.Load<Shader>("TCardAttackEffects/AEAttackColor")),"Emission shader failed");
            long bytes=0;
            foreach(var clip in clips)
            {
                Check(clip!=null&&clip.IsValid&&clip.fullColor&&clip.frameCount==36&&clip.frameRate==60&&Mathf.Approximately(clip.Duration,.8f),"Invalid native clip timing");
                Check(clip.passes[0].frames[12]!=null,"Missing peak-frame reference: "+clip.name);
                foreach(var pass in clip.passes){Check(pass.frames.Length==36&&pass.rectangles.Length==36,"Frame/crop count mismatch");
                    for(int i=0;i<36;i++){var tex=pass.frames[i];if(tex==null)continue;var crop=pass.rectangles[i];
                        Check(Mathf.Abs(tex.width-crop.width*1920)<.05f&&Mathf.Abs(tex.height-crop.height*1080)<.05f,"A native frame was resized");
                        Check(!tex.isReadable&&tex.format==TextureFormat.BC7,"Desktop format/CPU copy incorrect: "+tex.name+" "+tex.format+" readable="+tex.isReadable+" target="+EditorUserBuildSettings.activeBuildTarget);
                        var importer=(TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(tex));
                        Check(!importer.mipmapEnabled&&importer.GetPlatformTextureSettings("Android").format==TextureImporterFormat.ASTC_6x6,"Mobile texture settings incorrect");bytes+=UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(tex);
                    }}
            }
            host=new GameObject("Isolated attack preview",typeof(RectTransform),typeof(Canvas));host.layer=30;
            target=new RenderTexture(1536,960,24,RenderTextureFormat.ARGB32);target.Create();
            cameraHost=new GameObject("Attack preview camera",typeof(Camera));var camera=cameraHost.GetComponent<Camera>();camera.targetTexture=target;camera.cullingMask=1<<30;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.black;
            var canvas=host.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=10;canvas.scaleFactor=1;
            var visuals=new AEAttackVisual[6];
            for(int row=0;row<3;row++)for(int col=0;col<2;col++)
            {
                var center=new Vector2(col==0?-384:384,320-row*320);
                var background=Rect(host.transform,"Preview background",center,new Vector2(768,320)).gameObject.AddComponent<Image>();background.color=col==0?new Color(.06f,.065f,.08f):new Color(.86f,.82f,.74f);
                Card(host.transform,"Preview card",center);
                var visual=visuals[row*2+col]=new AEAttackVisual(host.transform,clips[row],row==2);
                foreach(Transform child in visual.root)child.gameObject.layer=30;visual.root.gameObject.layer=30;
                visual.Sample(center,new Vector2(640,360),-1,s.Colors(row!=0,row==2),s,1);
                var label=Rect(host.transform,"Caption",center+new Vector2(-10,137),new Vector2(650,30)).gameObject.AddComponent<Text>();label.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");label.fontSize=18;label.alignment=TextAnchor.MiddleLeft;label.text=new[]{"Normal / White Gold","Monarch / Violet Slash","Monarch / Violet Cross"}[row];label.color=col==0?Color.white:Color.black;
            }
            yield return null;baseline=Capture(camera,target);
            foreach(var v in visuals)v.Sample(v.Center,new Vector2(640,360),.8f/3f,s.Colors(v.clip!=clips[0],v.Cross),s,1);
            yield return null;shot=Capture(camera,target);File.WriteAllBytes(Root+"Unity-Attack-Preview.png",shot.EncodeToPNG());
            var before=baseline.GetPixels32();var after=shot.GetPixels32();int changed=0,darkened=0;
            for(int i=0;i<before.Length;i++){if(after[i].r>before[i].r+3||after[i].g>before[i].g+3||after[i].b>before[i].b+3)changed++;if(after[i].r+2<before[i].r||after[i].g+2<before[i].g||after[i].b+2<before[i].b)darkened++;}
            File.WriteAllText(Root+"raster-diagnostics.txt",string.Join("\\n",visuals.Select(v=>{var g=v.Graphics[0];var mesh=g.canvasRenderer.GetMesh();var line=v.clip.name+" frame="+g.FrameIndex+" tex="+g.mainTexture+" color="+g.color+" rect="+g.rectTransform.rect+" vertices="+(mesh!=null?mesh.vertexCount:0)+" culled="+g.canvasRenderer.cull+" material="+g.material.shader.name;return line;})));
            Check(changed>2000&&darkened>500&&darkened<before.Length/3,"Emission or localized contrast missing: "+changed+" / "+darkened);
            Directory.CreateDirectory(Root+"unity-frames");
            for(int frame=0;frame<=36;frame++){foreach(var v in visuals){v.Sample(v.Center,new Vector2(640,360),frame*.8f/36f,s.Colors(v.clip!=clips[0],v.Cross),s,1);Check(v.Graphics[0].FrameIndex==(frame<36?Mathf.FloorToInt(frame*.8f/36f*36/.8f):-1),"Playback frame/ending mismatch");}yield return null;var picture=Capture(camera,target);File.WriteAllBytes(Root+"unity-frames/Frame"+frame.ToString("00")+".png",picture.EncodeToPNG());Object.Destroy(picture);}
            // The gallery must resolve the same three native clips.
            galleryHost=new GameObject("Isolated gallery verification");var stage=galleryHost.AddComponent<EffectGalleryStage>();stage.Paused=true;
            for(int id=11;id<=13;id++){stage.Select(id);stage.Seek(.8f/3f);Check(stage.Error==null,"Gallery error: "+stage.Error);Check(stage.GetComponentsInChildren<AEAttackMaskGraphic>().Any(g=>g.FrameIndex==12),"Gallery did not sample the attack");stage.Seek(stage.Duration);}
            galleryHost.SetActive(false);
            // Run all three routes through the real battle presentation and check cleanup.
            foreach(var v in visuals)v.root.gameObject.SetActive(false);
            var attacker=Card(host.transform,"Attack actor",new Vector2(0,-200));var defender=Card(host.transform,"Defend actor",new Vector2(0,90));
            var wall=Rect(host.transform,"Wall zone",new Vector2(0,100),new Vector2(600,160));
            var ownerHost=new GameObject("Isolated battle owner");ownerHost.SetActive(false);ownerHost.transform.SetParent(host.transform,false);var owner=ownerHost.AddComponent<TurnManager>();owner.enabled=false;ownerHost.SetActive(true);
            var motion=host.AddComponent<AttackMotionPresentation>();
            for(int mode=0;mode<6;mode++)
            {
                attacker.Tap();Check(attacker.artworkImage.color.r<.99f,"Rest test fixture is not dimmed");
                bool completed=false;var related=new[]{defender};var runner=host.AddComponent<VioletSlashCheckRunner>();
                runner.StartCoroutine(Play(motion,owner,attacker,related,mode%3==2?wall:null,mode%3!=0,mode>=3,()=>completed=true));
                bool inspected=false;double until=EditorApplication.timeSinceStartup+8;
                while(!completed&&EditorApplication.timeSinceStartup<until){if(motion.ImpactEmitted&&motion.EffectVisuals.Count>0){Check(motion.MovingCard.GetComponent<Image>().color.r>.99f&&attacker.AttackPresentationActive,"Attacking artwork was lowlit");Check(motion.EffectVisuals.All(v=>v.clip==clips[mode%3]),"Wrong clip selected in battle");Check(motion.UsesWallCross==(mode%3==2),"Cross route mismatch");inspected=true;}yield return null;}
                Check(completed&&inspected&&!AttackMotionPresentation.IsPlaying&&attacker.GetComponent<CanvasGroup>().alpha==1,"Battle effect failed to complete or restore card");Check(!attacker.AttackPresentationActive&&attacker.artworkImage.color.r<.99f,"Rest tint was not restored after attack");Object.Destroy(runner);
            }
            // Audio controls use the same persistent values as the match drawer.
            float bgm=GameAudioSettings.BGM,se=GameAudioSettings.SE;
            var optionsHost=Rect(host.transform,"Options audio verification",Vector2.zero,new Vector2(900,1950));
            var options=optionsHost.gameObject.AddComponent<OptionsLibraryView>();options.Initialize(Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));
            try{
                options.OpenAudio();Check(options.CurrentView=="Audio"&&options.BgmSlider.gameObject.activeInHierarchy&&options.SeSlider.gameObject.activeInHierarchy,"Options audio not visible");
                options.BgmSlider.value=.37f;options.SeSlider.value=.64f;
                Check(Mathf.Abs(GameAudioSettings.BGM-.37f)<.001f&&Mathf.Abs(GameAudioSettings.SE-.64f)<.001f,"Audio settings did not reach the mixer settings");
                Check(options.ReturnToIndex()&&options.CurrentView=="Index"&&!options.BgmSlider.gameObject.activeInHierarchy,"Audio Back did not return to Options");
            }finally{GameAudioSettings.SetBGM(bgm);GameAudioSettings.SetSE(se);GameAudioSettings.Save();}
            optionsHost.gameObject.SetActive(false);
            result="PASS: 3 independent native-color clips; 0.8-second clips with temporal frame interpolation; native pixel crops; BC7 desktop / ASTC6x6 Android / no CPU copy; localized soft contour and original emission on light backgrounds; gallery IDs 11-13; player/enemy normal, Monarch field and Monarch wall battle routing, bright attacker/rest restoration, Options Audio and Back. GPU texture bytes: "+bytes;
        }
        finally
        {
            if(host!=null)Object.Destroy(host);if(cameraHost!=null)Object.Destroy(cameraHost);if(galleryHost!=null)Object.Destroy(galleryHost);
            if(target!=null){target.Release();Object.Destroy(target);}if(shot!=null)Object.Destroy(shot);if(baseline!=null)Object.Destroy(baseline);
            File.WriteAllText(Root+"unity-result.txt",result??"FAIL: see Unity console for exception");running=false;SessionState.EraseBool("VioletSlashStartedPlay");if(started)EditorApplication.isPlaying=false;
        }
    }
    static IEnumerator Play(AttackMotionPresentation motion,TurnManager owner,CardController attacker,CardController[] related,Transform wall,bool monarch,bool enemy,Action completed)
    {yield return motion.Play(owner,attacker,related,related,wall,enemy,monarch,null);completed();}
}
public sealed class VioletSlashCheckRunner:MonoBehaviour{}
