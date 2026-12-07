using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

// Isolated proposal: never reads or mutates the live hand or TurnManager.
public sealed class HandLimitLayoutPreview : EditorWindow
{
    const string Output="C:/Users/misak/Documents/Codex/2026-10-23/new-chat/outputs/hand-limit-preview-spaced";
    const int W=720,H=1280;
    static readonly int[] Counts={10,10,9};
    static readonly int[] Added={2,1,2};
    readonly List<RectTransform> cards=new List<RectTransform>();
    readonly List<Vector2> origins=new List<Vector2>();
    readonly List<Outline> rings=new List<Outline>();
    readonly HashSet<int> selected=new HashSet<int>();
    GameObject stage;Camera camera;RenderTexture texture;RectTransform canvas,body;
    Text heading,instruction,status,caption,discardLabel;Button discard;
    int scenario;bool running,executed;double started;float elapsed;
    Font font;Rect imageRect;
    int Existing=>Counts[scenario];int Incoming=>Added[scenario];int Required=>Existing+Incoming-10;
    [MenuItem("Tools/T-card/Hand Limit Layout Preview %#F4",false,-18)]
    public static void Open(){var window=GetWindow<HandLimitLayoutPreview>("Hand Limit Preview");window.minSize=new Vector2(400,700);window.Show();window.Build();window.ExportAll();}
    void OnEnable(){EditorApplication.update+=Tick;AssemblyReloadEvents.beforeAssemblyReload+=Clear;}
    void OnDisable(){EditorApplication.update-=Tick;AssemblyReloadEvents.beforeAssemblyReload-=Clear;Clear();}
    void Clear(){if(stage!=null){foreach(var glass in stage.GetComponentsInChildren<ConfirmationGlass>()){var field=typeof(ConfirmationGlass).GetField("ownedMaterial",BindingFlags.NonPublic|BindingFlags.Instance);var owned=(Material)field.GetValue(glass);field.SetValue(glass,null);glass.material=null;if(owned!=null)DestroyImmediate(owned);}DestroyImmediate(stage);}if(texture!=null){texture.Release();DestroyImmediate(texture);}stage=null;cards.Clear();origins.Clear();rings.Clear();}
    RectTransform Rect(string name,Transform parent,Vector2 pos,Vector2 size){var go=new GameObject(name,typeof(RectTransform));go.layer=31;var r=(RectTransform)go.transform;r.SetParent(parent,false);r.anchorMin=r.anchorMax=Vector2.zero;r.anchoredPosition=pos;r.sizeDelta=size;return r;}
    Image Image(string name,Transform parent,Vector2 pos,Vector2 size,Color color){var image=Rect(name,parent,pos,size).gameObject.AddComponent<Image>();image.color=color;image.raycastTarget=false;return image;}
    Text Label(string name,string text,Transform parent,Vector2 pos,Vector2 size,int height,Color color){var label=Rect(name,parent,pos,size).gameObject.AddComponent<Text>();label.font=font;label.text=text;label.fontSize=height;label.alignment=TextAnchor.MiddleCenter;label.color=color;label.raycastTarget=false;return label;}
    Button Choice(string name,string text,Vector2 pos,bool primary){
        // Use the game's exact confirmation surface and button materials.
        var type=typeof(ConfirmationGlass).Assembly.GetType("ConfirmationWindow");
        var method=type.GetMethod("CreateChoice",BindingFlags.NonPublic|BindingFlags.Static);
        var button=(Button)method.Invoke(null,new object[]{canvas,name,text,primary,(UnityEngine.Events.UnityAction)(()=>{})});
        button.gameObject.layer=31;foreach(Transform t in button.GetComponentsInChildren<Transform>())t.gameObject.layer=31;
        var r=(RectTransform)button.transform;r.anchorMin=r.anchorMax=Vector2.zero;r.anchoredPosition=pos;r.sizeDelta=new Vector2(238,54);return button;
    }
    void Build(){
        Clear();selected.Clear();executed=false;elapsed=0;running=false;
        stage=new GameObject("[Preview only] Hand limit layout");stage.hideFlags=HideFlags.HideAndDontSave;
        var cam=new GameObject("Preview camera",typeof(Camera));cam.transform.SetParent(stage.transform);camera=cam.GetComponent<Camera>();camera.orthographic=true;camera.orthographicSize=H*.5f;camera.transform.position=new Vector3(0,0,-100);camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.68f,.62f,.48f);camera.cullingMask=1<<31;
        texture=new RenderTexture(W,H,24);camera.targetTexture=texture;
        var cv=new GameObject("Preview canvas",typeof(RectTransform),typeof(Canvas));cv.layer=31;cv.transform.SetParent(stage.transform);var c=cv.GetComponent<Canvas>();c.renderMode=RenderMode.ScreenSpaceCamera;c.worldCamera=camera;c.planeDistance=10;canvas=(RectTransform)cv.transform;
        font=Resources.Load<Font>("TCardResource/Lora-Regular");if(font==null)font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        var background=Rect("Existing board artwork",canvas,new Vector2(360,640),new Vector2(W,H)).gameObject.AddComponent<RawImage>();background.texture=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Image/Field Original 1.png");background.color=Color.white;
        // Dim the board, keeping the proposed selection layout dominant.
        Image("Lowlight",canvas,new Vector2(360,640),new Vector2(W,H),new Color(0,0,0,.57f));
        body=Rect("Existing hand window",canvas,new Vector2(360,785),new Vector2(660,670));body.gameObject.AddComponent<ConfirmationGlass>();
        heading=Label("Title","Hand Limit",canvas,new Vector2(360,1080),new Vector2(600,44),32,Color.white);
        instruction=Label("Instruction","",canvas,new Vector2(360,1020),new Vector2(620,34),21,new Color(.87f,.89f,.94f));
        string[] names={"heart4","club5","spead6","diamond6","spead8","club9","heart10","speadJ","diamondQ","clubK","heartA","diamond9"};
        for(int i=0;i<Existing+Incoming;i++){
            Vector2 pos;if(i<Existing){int row=i/5,count=Mathf.Min(5,Existing-row*5);pos=new Vector2(360+(i%5-(count-1)*.5f)*118,880-row*180);}
            else pos=new Vector2(360+(i-Existing-(Incoming-1)*.5f)*130,298);
            var image=Image("Card "+(i+1),canvas,pos,new Vector2(98,150),Color.white);image.sprite=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Card/"+names[i]+".png");image.preserveAspect=true;
            var ring=image.gameObject.AddComponent<Outline>();ring.effectColor=new Color(1,.88f,.52f,1);ring.effectDistance=new Vector2(3,-3);ring.enabled=false;
            cards.Add(image.rectTransform);origins.Add(pos);rings.Add(ring);
        }
        status=Label("Selection count","",canvas,new Vector2(360,574),new Vector2(600,30),20,new Color(.95f,.88f,.69f));
        Choice("Clear Selection","Clear Selection",new Vector2(220,503),false);
        discard=Choice("Discard","Discard",new Vector2(500,503),true);discardLabel=discard.GetComponentInChildren<Text>();
        caption=Label("Incoming label","Incoming cards",canvas,new Vector2(360,410),new Vector2(500,35),23,Color.white);
        Label("Discard zone label","DISCARD",canvas,new Vector2(80,142),new Vector2(140,30),16,new Color(.8f,.78f,.72f));
        Image("Discard destination",canvas,new Vector2(80,220),new Vector2(62,95),new Color(.14f,.13f,.16f,.6f));
        Refresh(0);Render();
    }
    void Toggle(int index){if(executed)return;if(!selected.Remove(index)&&selected.Count<Required)selected.Add(index);Refresh(elapsed);Render();}
    void Refresh(float time){
        instruction.text=executed?"Your hand is now at the limit.":"Select "+Required+" card"+(Required==1?"":"s")+" to keep your hand at 10.";
        status.text=executed?"10 cards remaining":selected.Count+" / "+Required+" selected";
        discard.interactable=!executed&&selected.Count==Required;
        caption.text=executed?"Remaining cards join your hand":"Incoming cards";
        for(int i=0;i<cards.Count;i++){
            bool pick=selected.Contains(i);rings[i].enabled=pick&&!executed;
            rings[i].effectColor=new Color(1,.88f,.52f,.8f+.2f*Mathf.Sin(time*4));
            cards[i].anchoredPosition=origins[i]+(pick&&!executed?new Vector2(0,7):Vector2.zero);
            cards[i].localScale=Vector3.one;cards[i].GetComponent<Image>().color=Color.white;
        }
    }
    void Execute(){if(selected.Count!=Required)return;executed=true;elapsed=0;started=EditorApplication.timeSinceStartup;running=true;Refresh(0);}
    void AnimateExecution(float t){
        float travel=Mathf.SmoothStep(0,1,Mathf.Clamp01(t/.42f));
        foreach(int i in selected){cards[i].anchoredPosition=Vector2.Lerp(origins[i],new Vector2(80,220),travel);cards[i].localScale=Vector3.one*Mathf.Lerp(1,.25f,travel);cards[i].GetComponent<Image>().color=new Color(1,1,1,1-Mathf.Clamp01((t-.32f)/.16f));}
        float join=Mathf.SmoothStep(0,1,Mathf.Clamp01((t-.55f)/.4f));int slot=0;
        for(int i=0;i<cards.Count;i++)if(!selected.Contains(i)){
            int row=slot/5;Vector2 target=new Vector2(360+(slot%5-2)*118,880-row*180);
            cards[i].anchoredPosition=Vector2.Lerp(origins[i],target,join);slot++;
        }
    }
    void Render(){if(camera==null)return;Canvas.ForceUpdateCanvases();foreach(var glass in stage.GetComponentsInChildren<ConfirmationGlass>()){typeof(ConfirmationGlass).GetMethod("ApplyTheme",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(glass,null);glass.SetMaterialDirty();}Canvas.ForceUpdateCanvases();camera.Render();}
    void Tick(){if(stage==null)return;if(running){elapsed=(float)(EditorApplication.timeSinceStartup-started);if(executed){Refresh(elapsed);AnimateExecution(elapsed);if(elapsed>1.1f)running=false;}Render();Repaint();}}
    void OnGUI(){
        EditorGUILayout.HelpBox("Preview only — select cards, then choose Discard. The live hand is unchanged.",MessageType.Info);
        EditorGUI.BeginChangeCheck();scenario=EditorGUILayout.Popup("Cards",scenario,new[]{"10 in hand + 2 incoming","10 in hand + 1 incoming","9 in hand + 2 incoming"});if(EditorGUI.EndChangeCheck())Build();
        using(new EditorGUILayout.HorizontalScope()){if(GUILayout.Button("Reset"))Build();if(GUILayout.Button("Export Demo"))Export();}
        if(stage==null)Build();float h=Mathf.Max(100,position.height-100),w=h*W/H;if(w>position.width){w=position.width;h=w*H/W;}imageRect=GUILayoutUtility.GetRect(w,h,GUILayout.ExpandWidth(false));GUI.DrawTexture(imageRect,texture,ScaleMode.ScaleToFit,false);
        if(Event.current.type==EventType.MouseDown&&imageRect.Contains(Event.current.mousePosition)){
            Vector2 p=new Vector2((Event.current.mousePosition.x-imageRect.x)/imageRect.width*W,(1-(Event.current.mousePosition.y-imageRect.y)/imageRect.height)*H);
            if(!executed){bool hit=false;for(int i=0;i<cards.Count;i++)if(new Rect(origins[i]-new Vector2(57,85),new Vector2(114,170)).Contains(p)){Toggle(i);hit=true;break;}
                if(!hit&&new Rect(381,476,238,54).Contains(p))Execute();else if(!hit&&new Rect(101,476,238,54).Contains(p)){selected.Clear();Refresh(0);Render();}}
            Event.current.Use();
        }
    }
    void Save(string path){Render();var previous=RenderTexture.active;RenderTexture.active=texture;var image=new Texture2D(W,H,TextureFormat.RGBA32,false);image.ReadPixels(new Rect(0,0,W,H),0,0);image.Apply();File.WriteAllBytes(path,image.EncodeToPNG());DestroyImmediate(image);RenderTexture.active=previous;}
    void ExportAll(){for(int i=0;i<Counts.Length;i++){scenario=i;Build();Export();}scenario=0;Build();}
    void Export(){
        Directory.CreateDirectory(Output);string name="Preview-"+Existing+"-plus-"+Incoming;var frames=Output+"/"+name;Directory.CreateDirectory(frames);
        if(cards.Count!=Existing+Incoming||Required<1||Required>2)throw new Exception("Invalid preview scenario");
        selected.Clear();executed=false;Refresh(0);Save(Output+"/"+name+"-initial.png");
        for(int frame=0;frame<108;frame++){
            float time=frame/18f;selected.Clear();if(time>=1.1f)selected.Add(2);if(Required==2&&time>=2f)selected.Add(Existing+Incoming-1);
            executed=time>=3.2f;Refresh(time);if(executed)AnimateExecution(time-3.2f);Save(frames+"/frame-"+frame.ToString("000")+".png");
            if(frame==48){if(selected.Count!=Required||!discard.interactable)throw new Exception("Invalid discard enablement");Save(Output+"/"+name+"-selected.png");}
        }
        File.WriteAllText(Output+"/verification.txt","Native Unity preview: "+Existing+" existing cards inside the window, "+Incoming+" incoming below; "+Required+" selectable discards, selection highlights, Discard enabled only for exact required count. Live hand untouched.");
        selected.Clear();executed=false;Refresh(0);Render();Repaint();
    }
}
