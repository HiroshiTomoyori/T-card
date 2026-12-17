using UnityEngine;
using UnityEngine.UI;

// Only applied before entering a match. Menu backgrounds remain independent.
public static class MatchCosmetics
{
    public const string BackgroundKey="TCard.Cosmetics.Background.v1", BackKey="TCard.Cosmetics.Back.v1";
    public const int BackgroundCount=4, BackCount=2;
    public static int Background => Mathf.Clamp(PlayerPrefs.GetInt(BackgroundKey,0),0,BackgroundCount-1);
    public static int Back => Mathf.Clamp(PlayerPrefs.GetInt(BackKey,0),0,1);
    public static Sprite BackgroundSprite(int index)=>Resources.Load<Sprite>("TCardCustomize/"+(index==3?"PastelBeach":index==2?"FieldOriginal":index==1?"MistLabyrinth":"CrimsonCity"));
    public static Sprite BackSprite(int index)=>Resources.Load<Sprite>("TCardCustomize/"+(index==1?"EmeraldGem":"CrimsonBack"));
    public static void Save(bool background,int index){PlayerPrefs.SetInt(background?BackgroundKey:BackKey,Mathf.Clamp(index,0,(background?BackgroundCount:BackCount)-1));PlayerPrefs.Save();}
    public static void Apply(GameObject match)
    {
        if(match==null)return;
        foreach(var resource in match.GetComponentsInChildren<LiquidResourceView>(true))resource.ApplySelectedPalette();
        var back=BackSprite(Back);
        foreach(var dealer in match.GetComponentsInChildren<HandDealer>(true))
        {
            var previous=dealer.cardBackSprite;
            if(back!=null){dealer.cardBackSprite=back;
                foreach(var image in match.GetComponentsInChildren<Image>(true))if(previous!=null&&image.sprite==previous)image.sprite=back;
                if(dealer.enemyDeckImage!=null)dealer.enemyDeckImage.sprite=back;
                var deck=dealer.deckPosition!=null?dealer.deckPosition.GetComponent<Image>():null;if(deck!=null)deck.sprite=back;
            }
        }
        foreach(var background in match.GetComponentsInChildren<LoopingGameBackground>(true))background.SetCosmetic(BackgroundSprite(Background),Background==0);
    }
}
