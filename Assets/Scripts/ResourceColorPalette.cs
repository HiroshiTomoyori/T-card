using UnityEngine;

// Saved separately from background/card cosmetics; source assets are never modified.
public static class ResourceColorPalette
{
 public sealed class Preset
 {
  public readonly string Name;public readonly Color Vessel,Liquid;
  public Preset(string name,string vessel,string liquid){Name=name;ColorUtility.TryParseHtmlString(vessel,out Vessel);ColorUtility.TryParseHtmlString(liquid,out Liquid);}
 }
 public static readonly Preset[] Presets={
  new Preset("Lemon Custard","#1A123C","#FFF16A"),
  new Preset("Mint Macaron","#900593","#9CF9D7"),
  new Preset("Raspberry Sorbet","#F20D59","#F3FDB5"),
  new Preset("Blueberry Mint","#5142DF","#06D7A7"),
  new Preset("Blackberry Bonbon","#102C5D","#EB32D1"),
  new Preset("Cherry Truffle","#172F3B","#FC233A"),
  new Preset("Sea Salt Gelato","#293353","#AAE6D9"),
  new Preset("Matcha Ganache","#272021","#50C29A"),
  new Preset("Strawberry Cacao","#20211E","#FF6E73"),
  new Preset("Cotton Candy","#FF91CC","#39D9FA"),
  new Preset("Cookies & Cream","#101014","#FFFFFF")
 };
 const string Key="TCard.Cosmetics.ResourcePalette.v1",ReverseKey="TCard.Cosmetics.ResourceReverse.v1";
 public static int Selected=>Mathf.Clamp(PlayerPrefs.GetInt(Key,0),0,Presets.Length-1);
 public static bool CanReverse(int index)=>index==9;
 public static bool Reversed=>CanReverse(Selected)&&PlayerPrefs.GetInt(ReverseKey,0)!=0;
 public static void Save(int index,bool reverse){reverse=reverse&&CanReverse(index);PlayerPrefs.SetInt(Key,Mathf.Clamp(index,0,Presets.Length-1));PlayerPrefs.SetInt(ReverseKey,reverse?1:0);PlayerPrefs.Save();}
 public static void Colors(LiquidResourceSettings source,int index,bool reverse,out Color vessel,out Color liquid){var p=Presets[Mathf.Clamp(index,0,Presets.Length-1)];vessel=index==0?source.dryColor:p.Vessel;liquid=index==0?source.liquidColor:p.Liquid;if(reverse&&CanReverse(index)){var swap=vessel;vessel=liquid;liquid=swap;}}
 public static void Apply(LiquidResourceSettings target,LiquidResourceSettings source,int index,bool reverse)
 {
  reverse=reverse&&CanReverse(index);
  Colors(source,index,reverse,out var vessel,out var liquid);
  target.dryColor=vessel;target.liquidColor=liquid;
  target.paletteGradient=index==9;
  target.bottomGradient=index==0;
  target.bottomColor=source.bottomColor;
  // Keep the original Default water appearance, while effects always follow the liquid.
  target.depthColor=index==0&&!reverse?source.depthColor:Color.Lerp(liquid,Color.black,.16f);
  target.waveColor=index==0&&!reverse?source.waveColor:Color.Lerp(liquid,Color.white,.22f);
  target.wave2Color=index==0&&!reverse?source.wave2Color:Color.Lerp(liquid,Color.white,.38f);
  target.glowColor=liquid;target.beamColor=liquid;target.rootGlowColor=liquid;target.targetHighlightColor=liquid;
  target.numberColor=Color.white;
  Color.RGBToHSV(vessel,out var hue,out var saturation,out var value);
  target.numberShadowColor=Color.HSVToRGB(hue,saturation*.4f,Mathf.Clamp(value*.22f,.025f,.18f));
  target.numberShadowStrength=.88f;target.numberShadowWidth=source.numberShadowWidth;
  target.numberGlow=source.numberGlow;
 }
 public static LiquidResourceSettings Create(LiquidResourceSettings source){var result=Object.Instantiate(source);result.hideFlags=HideFlags.HideAndDontSave;Apply(result,source,Selected,Reversed);return result;}
}
