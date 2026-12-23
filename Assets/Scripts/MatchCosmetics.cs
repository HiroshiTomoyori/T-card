using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

// Only applied before entering a match. Menu backgrounds remain independent.
public static class MatchCosmetics
{
    public const string BackgroundKey="TCard.Cosmetics.Background.v1", BackKey="TCard.Cosmetics.Back.v1";
    public const int BackgroundCount=5, BackCount=2;
    public static int Background => Mathf.Clamp(PlayerPrefs.GetInt(BackgroundKey,0),0,BackgroundCount-1);
    public static int Back => Mathf.Clamp(PlayerPrefs.GetInt(BackKey,0),0,1);
    public static Sprite BackgroundSprite(int index)=>Resources.Load<Sprite>("TCardCustomize/"+(index==4?"PastelRainSoftDusk":index==3?"PastelBeach":index==2?"FieldOriginal":index==1?"MistLabyrinth":"CrimsonCity"));
    public static VideoClip BackgroundVideo(int index)=>index==4?Resources.Load<VideoClip>("TCardBackground/PastelRainSoftDusk"):index==0?Resources.Load<VideoClip>("TCardBackground/GothicCrimsonCityLoopHD60"):null;
    public static string BackgroundName(int index)=>index==4?"Pastel Rain":index==3?"Pastel Beach":index==2?"Field Original":index==1?"Mist Labyrinth":"Crimson City";
    public static string BackgroundDescription(int index)=>index==4?"Drifting raindrops over a soft pastel sky. Animated match background.":index==3?"Soft pastel sands and sparkling turquoise water. Match background.":index==2?"Warm ivory parchment with a softly aged texture. Match background.":index==1?"A quiet labyrinth veiled in mist. Match background.":"Crimson moonlight above a gothic city. Animated match background.";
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
        var clip=BackgroundVideo(Background);
        foreach(var background in match.GetComponentsInChildren<LoopingGameBackground>(true))
        {
            background.playbackSpeed=1f;
            background.SetCosmetic(BackgroundSprite(Background),clip!=null,clip);
        }
    }
}
