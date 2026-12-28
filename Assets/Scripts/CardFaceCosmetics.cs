using System;
using UnityEngine;

// Each collection keeps its own complete artwork map; card rules stay on CardData.
public static class CardFaceCosmetics
{
    public const string Key="TCard.Cosmetics.CardFaceCollection.v1";
    static CardFaceCollection[] collections;
    static CardFaceCollection[] Collections{get{if(collections==null){collections=Resources.LoadAll<CardFaceCollection>("TCardFaces");Array.Sort(collections,(a,b)=>string.CompareOrdinal(a.name,b.name));}return collections;}}
    public static int Count=>Collections.Length;
    public static int Selected=>Mathf.Clamp(PlayerPrefs.GetInt(Key,0),0,Mathf.Max(0,Count-1));
    public static CardFaceCollection Collection(int index)=>Collections[Mathf.Clamp(index,0,Count-1)];
    public static Sprite Preview(int index){var set=Collection(index);foreach(var e in set.entries)if(e.card!=null&&e.card.suit==Suit.Joker)return e.artwork;return set.entries.Length>0?set.entries[0].artwork:null;}
    public static void Save(int index){PlayerPrefs.SetInt(Key,Mathf.Clamp(index,0,Count-1));PlayerPrefs.Save();Apply();}
    public static void Apply(){if(Count==0)return;foreach(var entry in Collection(Selected).entries)if(entry.card!=null&&entry.artwork!=null)entry.card.artwork=entry.artwork;}
}
