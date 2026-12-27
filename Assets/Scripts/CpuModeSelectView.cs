using System;
using UnityEngine;
using UnityEngine.UI;

public sealed class CpuModeSelectView : MonoBehaviour
{
    public CpuDifficulty Selected=>CpuOpponentSettings.Selected;
    public bool Regular=>rules[(int)Selected];
    public Button PlayButton {get;private set;}
    public Button CasualButton=>Selected==CpuDifficulty.King?null:casual[(int)Selected];
    public Button RegularButton=>Selected==CpuDifficulty.King?null:regular[(int)Selected];
    public Button RuleButton(CpuDifficulty cpu,bool advanced)=>cpu==CpuDifficulty.King?null:(advanced?regular:casual)[(int)cpu];
    readonly bool[] rules={false,false,true};
    readonly Button[] opponents=new Button[3],casual=new Button[2],regular=new Button[2];
    readonly DrawerSurface[] surfaces=new DrawerSurface[3];
    readonly RawImage[] icons=new RawImage[3];
    RectTransform layout;Font font;Action<CpuDifficulty,bool> start;
    readonly Color ink=new Color(.22f,.15f,.085f),ivory=new Color(.98f,.94f,.82f);
    public void Initialize(Font value,Action<CpuDifficulty,bool> callback)
    {
        font=value;start=callback;layout=Rect("Opponent selection",transform,0,0,900,1950);
        layout.anchorMin=layout.anchorMax=layout.pivot=Vector2.one*.5f;layout.anchoredPosition=Vector2.zero;
        var heading=Text(layout,"Mode Select",65,125,770,150,76,ivory);
        heading.verticalOverflow=VerticalWrapMode.Overflow;
        heading.horizontalOverflow=HorizontalWrapMode.Overflow;
        string[] names={"Jack","Queen","King"};
        for(int i=0;i<3;i++)
        {
            int index=i;var root=Rect(names[i],layout,75,405+i*278,750,190);
            var hit=root.gameObject.AddComponent<Image>();hit.color=Color.clear;
            var button=root.gameObject.AddComponent<Button>();button.targetGraphic=hit;button.transition=Selectable.Transition.None;
            button.navigation=new Navigation{mode=Navigation.Mode.None};button.onClick.AddListener(()=>SelectCpu((CpuDifficulty)index));opponents[i]=button;
            var shadow=Rect("Soft shadow",root,0,6,750,190).gameObject.AddComponent<DrawerSurface>();shadow.radius=10;shadow.color=new Color(0,0,0,.28f);shadow.raycastTarget=false;
            var visual=Rect("Tile and silhouette",root,0,0,750,190);
            var panel=visual.gameObject.AddComponent<DrawerSurface>();panel.radius=8;panel.raycastTarget=false;surfaces[i]=panel;
            visual.gameObject.AddComponent<RectMask2D>();
            var icon=Rect(names[i]+" silhouette",visual,515,-13,215,215).gameObject.AddComponent<RawImage>();icon.texture=Resources.Load<Texture2D>("TCardMenu/Opponents/"+names[i]);icon.raycastTarget=false;icons[i]=icon;
            Text(visual,names[i],42,0,400,110,60,ink,TextAnchor.MiddleLeft);
            if(i<2)
            {
                casual[i]=Rule(visual,"Casual",42,112,()=>SetRules((CpuDifficulty)index,false));
                regular[i]=Rule(visual,"Regular",218,112,()=>SetRules((CpuDifficulty)index,true));
            }
            else Text(visual,"Regular",45,119,300,44,26,new Color(.32f,.23f,.14f),TextAnchor.MiddleLeft);
            root.gameObject.AddComponent<OpponentTileMotion>().Initialize(visual,shadow.rectTransform,icon);
        }
        var play=Rect("Play",layout,225,1320,450,110);var face=play.gameObject.AddComponent<DrawerSurface>();face.radius=10;face.color=new Color(.95f,.88f,.68f,.96f);
        PlayButton=play.gameObject.AddComponent<Button>();PlayButton.targetGraphic=face;PlayButton.transition=Selectable.Transition.None;PlayButton.onClick.AddListener(Play);
        Text(play,"Play",0,0,450,110,46,ink);play.gameObject.AddComponent<PolishedButtonMotion>();
        SelectCpu(Selected);Fit();
    }
    public void SelectCpu(CpuDifficulty value){CpuOpponentSettings.Selected=(CpuDifficulty)Mathf.Clamp((int)value,0,2);Refresh();}
    public void SetRules(CpuDifficulty cpu,bool advanced)
    {if(!CpuOpponentSettings.Allows(cpu,advanced))return;rules[(int)cpu]=advanced;SelectCpu(cpu);}
    void Play(){if(CpuOpponentSettings.Allows(Selected,Regular))start?.Invoke(Selected,Regular);}
    void Refresh()
    {
        for(int i=0;i<3;i++)
        {
            bool selected=i==(int)Selected;surfaces[i].color=selected?new Color(1,.92f,.71f,.96f):new Color(.96f,.93f,.85f,.84f);
            icons[i].color=new Color(.43f,.31f,.17f,selected?.27f:.18f);
            if(i<2){Style(casual[i],!rules[i]);Style(regular[i],rules[i]);}
        }
    }
    void Style(Button button,bool active)
    {button.targetGraphic.color=active?new Color(.29f,.20f,.105f,.94f):new Color(.44f,.33f,.19f,.10f);button.GetComponentInChildren<Text>().color=active?ivory:ink;}
    Button Rule(Transform parent,string name,float x,float y,Action action)
    {var rt=Rect(name,parent,x,y,164,54);var face=rt.gameObject.AddComponent<DrawerSurface>();face.radius=27;var b=rt.gameObject.AddComponent<Button>();b.targetGraphic=face;b.transition=Selectable.Transition.None;b.navigation=new Navigation{mode=Navigation.Mode.None};b.onClick.AddListener(()=>action());Text(rt,name,0,0,164,54,25,ink);rt.gameObject.AddComponent<PolishedButtonMotion>();return b;}
    void Update()=>Fit();
    void Fit(){if(layout==null)return;var parent=(RectTransform)transform;layout.localScale=Vector3.one*Mathf.Min(parent.rect.width/900f,parent.rect.height/1950f);}
    RectTransform Rect(string name,Transform parent,float x,float y,float w,float h)
    {var go=new GameObject(name,typeof(RectTransform));go.layer=gameObject.layer;go.transform.SetParent(parent,false);var rt=(RectTransform)go.transform;rt.anchorMin=rt.anchorMax=rt.pivot=new Vector2(0,1);rt.anchoredPosition=new Vector2(x,-y);rt.sizeDelta=new Vector2(w,h);return rt;}
    Text Text(Transform parent,string value,float x,float y,float w,float h,int size,Color color,TextAnchor alignment=TextAnchor.MiddleCenter)
    {var rt=Rect(value,parent,x,y,w,h);var text=rt.gameObject.AddComponent<Text>();text.font=font;text.text=value;text.fontSize=size;text.color=color;text.alignment=alignment;text.raycastTarget=false;UILocalization.Bind(text);return text;}
}
