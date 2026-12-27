using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.UI;

// Only explicitly registered UI is localized. Movie/coin/turn-title artwork is untouched.
public static class UILocalization
{
 const string Key="TCard.Language.v1";
 static string code;
 public static int Version{get;private set;}
 public static string Code=>code??(code=PlayerPrefs.GetString(Key,"en")=="ja"?"ja":"en");
 public static bool Japanese=>Code=="ja";
 public static event Action Changed;
 static Dictionary<string,string> japanese,english;
 static Font japaneseFont;
 public static Font JapaneseFont=>japaneseFont!=null?japaneseFont:(japaneseFont=Resources.Load<Font>("TCardLocalization/KaiseiOpti-Regular")??Resources.Load<Font>("TCardLocalization/NotoSansCJKjp-Regular"));
 static void Load(){if(japanese!=null)return;japanese=new Dictionary<string,string>();english=new Dictionary<string,string>();var asset=Resources.Load<TextAsset>("TCardLocalization/ja");foreach(var e in JsonUtility.FromJson<CardGuideLanguage>(asset.text).entries){japanese[e.key]=e.value;if(!english.ContainsKey(e.value))english[e.value]=e.key;}}
 public static string Source(string value){Load();return value!=null&&english.TryGetValue(value,out var source)?source:value;}
 public static string Text(string source){if(!Japanese||string.IsNullOrEmpty(source))return source;if(source!="Play another match?"&&Regex.IsMatch(source,@"^Play (.+)\?$"))return "カードをプレイしますか？";Load();if(japanese.TryGetValue(source,out var result))return result;
  if(source.StartsWith("OWNED DESIGNS  /  "))return "所持デザイン  /  "+source.Substring("OWNED DESIGNS  /  ".Length);
  var zone=Regex.Match(source,@"^(YOUR|OPPONENT) (RESOURCE|DISCARD)\s+\((\d+)\)$");if(zone.Success)return (zone.Groups[1].Value=="YOUR"?"自分の":"相手の")+(zone.Groups[2].Value=="RESOURCE"?"リソース":"ディスカード")+"（"+zone.Groups[3].Value+"枚）";
  var match=Regex.Match(source,@"^(\d+) / (\d+) selected$");if(match.Success)return match.Groups[1]+" / "+match.Groups[2]+" 選択中";
  match=Regex.Match(source,@"^Select (\d+) cards? to keep your hand at (\d+)\.$");if(match.Success)return "手札を"+match.Groups[2]+"枚にするため、"+match.Groups[1]+"枚選んでください。";
  match=Regex.Match(source,@"^(Play|Destroy) (.+)\?$");if(match.Success)return CardName(match.Groups[2].Value)+(match.Groups[1].Value=="Play"?"をプレイしますか？":"を破壊しますか？");
  match=Regex.Match(source,@"^Raise onto (.+)\?$");if(match.Success)return CardName(match.Groups[1].Value)+"にレイズしますか？";
  match=Regex.Match(source,@"^Block with (.+)\?$");if(match.Success)return CardName(match.Groups[1].Value)+"でガードしますか？";
  return source;
 }
 static string CardName(string name){foreach(var pair in new[]{new[]{"Spade","スペード"},new[]{"Heart","ハート"},new[]{"Club","クラブ"},new[]{"Diamond","ダイヤ"},new[]{"Joker","ジョーカー"},new[]{"this card","このカード"}})name=name.Replace(pair[0],pair[1]);return name;}
 public static Font Font(Font original)=>Japanese?JapaneseFont:original;
 public static bool HasJapanese(string text){if(text!=null)foreach(char c in text)if(c>='\u3000'&&c<='\u9fff')return true;return false;}
 public static void SetLanguage(string value){value=value=="ja"?"ja":"en";if(Code==value)return;code=value;Version++;PlayerPrefs.SetString(Key,value);PlayerPrefs.Save();Changed?.Invoke();foreach(var label in UnityEngine.Object.FindObjectsByType<LocalizedUILabel>(FindObjectsInactive.Include,FindObjectsSortMode.None))label.Apply();}
 public static void Bind(Text text){if(text==null)return;if(!text.TryGetComponent<LocalizedUILabel>(out var binding))binding=text.gameObject.AddComponent<LocalizedUILabel>();if(!text.TryGetComponent<JapaneseUITextFit>(out _))text.gameObject.AddComponent<JapaneseUITextFit>();binding.Apply();}
 public static void Scope(Transform root){if(root!=null&&!root.TryGetComponent<UILocalizationScope>(out _))root.gameObject.AddComponent<UILocalizationScope>();}
}

[DefaultExecutionOrder(10000)] public sealed class LocalizedUILabel:MonoBehaviour
{
 Text label;Font original;string source,last;bool wasJapanese;int version=-1;
 public bool ConfirmationChoice;
 void Initialize(){if(label!=null)return;label=GetComponent<Text>();if(label!=null){original=label.font==UILocalization.JapaneseFont?Resources.Load<Font>("TCardResource/Lora-Regular"):label.font;source=UILocalization.Source(label.text);}}
 void Awake(){Initialize();}
 public void MarkConfirmation(){ConfirmationChoice=true;version=-1;Apply();}
 public void Apply(){Initialize();if(label==null)return;if(last!=null&&label.text==last&&version==UILocalization.Version){if(wasJapanese&&label.font!=UILocalization.JapaneseFont)label.font=UILocalization.JapaneseFont;return;}if(last==null||label.text!=last)source=UILocalization.Source(label.text);string translated=UILocalization.Japanese&&ConfirmationChoice?"OK":UILocalization.Text(source);bool ja=UILocalization.Japanese||UILocalization.HasJapanese(translated);if(label.text!=translated)label.text=translated;if(ja!=wasJapanese||last==null){label.font=ja?UILocalization.JapaneseFont:original;wasJapanese=ja;}last=translated;version=UILocalization.Version;}
 void LateUpdate()=>Apply();
}

[DefaultExecutionOrder(9000)] public sealed class UILocalizationScope:MonoBehaviour
{
 int count=-1;
 void OnEnable(){count=-1;}
 void LateUpdate(){if(count==transform.hierarchyCount)return;count=transform.hierarchyCount;foreach(var text in GetComponentsInChildren<Text>(true))UILocalization.Bind(text);}
}
