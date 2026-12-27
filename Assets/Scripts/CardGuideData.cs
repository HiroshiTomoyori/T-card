using System;
using System.Collections.Generic;
using UnityEngine;

// Stable IDs and structure live in catalog.json. All reader-facing copy lives in a language file.
[Serializable] public sealed class CardGuideEntry {public string id,rank;public int cost,power;public string[] icons;}
[Serializable] public sealed class CardGuideKeyword {public string id,texture,color;public int grid,pitch,tile,frame;}
[Serializable] public sealed class CardGuideCatalog {public CardGuideEntry[] cards;public CardGuideKeyword[] keywords;}
[Serializable] public sealed class CardGuideTranslation {public string key,value;}
[Serializable] public sealed class CardGuideLanguage {public string language;public CardGuideTranslation[] entries;}
public sealed class CardGuideData
{
 public CardGuideCatalog Catalog {get;private set;}
 public string Language {get;private set;}
 readonly Dictionary<string,string> english=new Dictionary<string,string>(),localized=new Dictionary<string,string>();
 public CardGuideData(){Catalog=JsonUtility.FromJson<CardGuideCatalog>(Resources.Load<TextAsset>("TCardRulebook/catalog").text);Read("en",english);SetLanguage(UILocalization.Code);}
 static bool Read(string code,Dictionary<string,string> target){target.Clear();var asset=Resources.Load<TextAsset>("TCardRulebook/"+code);if(asset==null)return false;foreach(var entry in JsonUtility.FromJson<CardGuideLanguage>(asset.text).entries)target[entry.key]=entry.value;return true;}
 public void SetLanguage(string code){Language=Read(code,localized)?code:"en";}
 public string Text(string key)=>localized.TryGetValue(key,out var value)?value:english.TryGetValue(key,out value)?value:key;
 public string Format(string key,params object[] values)=>string.Format(System.Globalization.CultureInfo.InvariantCulture,Text(key),values);
 public string Description(CardGuideEntry card,bool regular){string key="card."+card.id+"."+(regular&&(card.id=="jack"||card.id=="joker")?"regular":"body");return card.id=="joker"?Text("card.joker.power")+"\n"+Text(key):Text(key);}
 public string Stats(CardGuideEntry card,int cost){string value=card.id=="raisedKing"?Text("guide.raiseCost"):Format("guide.cost",cost);return card.power>0?value+"   "+Format("guide.power",card.power):value;}
 public CardGuideKeyword Keyword(string id)=>Array.Find(Catalog.keywords,k=>k.id==id);
 public static string Rank(CardData data){if(data.suit==Suit.Joker)return "Joker";var name=string.IsNullOrEmpty(data.cardName)?data.name:data.cardName;var parts=name.Split('_');string rank=parts[parts.Length-1];switch(rank.ToLowerInvariant()){case "ace":return "A";case "jack":return "J";case "queen":return "Q";case "king":return "K";default:return rank;}}
}
