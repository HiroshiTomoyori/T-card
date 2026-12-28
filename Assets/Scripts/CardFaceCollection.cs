using System;
using UnityEngine;

[CreateAssetMenu(menuName="T-card/Card Face Collection")]
public sealed class CardFaceCollection:ScriptableObject
{
    [Serializable] public struct Entry {public CardData card;public Sprite artwork;}
    public string displayName,description;
    public Entry[] entries;
}
