using UnityEngine;
using UnityEngine.Video;

// A menu cosmetic owns all five destinations together, independently of match cosmetics.
public static class MenuBackgroundSets
{
    public const string Key="TCard.Cosmetics.MenuBackgroundSet.v1";
    public const int Count=2;
    const string Path="TCardMenu/BackgroundSets/";
    public static int Selected=>Mathf.Clamp(PlayerPrefs.GetInt(Key,1),0,Count-1);
    public static string Name(int set)=>set==0?"Antique Library":"Celestial Reverie";
    public static string Description(int set)=>set==0?"Five antique library and workshop backgrounds.":"Five flowing skies, coordinated across every menu screen.";
    static string Movie(MenuScreenNavigation.Page page)
    {
        switch(page)
        {
            case MenuScreenNavigation.Page.Customize:return "Violet_Reverie";
            case MenuScreenNavigation.Page.Options:return "Sky_Veil";
            case MenuScreenNavigation.Page.ModeSelect:return "Cyan_Tide";
            case MenuScreenNavigation.Page.Shop:return "Midnight_Echo";
            default:return "PastelRain";
        }
    }
    public static string PosterPath(int set,MenuScreenNavigation.Page page)=>set==0?
        (page==MenuScreenNavigation.Page.Main?"TCardMenu/VictorianLibraryBackground":"TCardMenu/Navigation/"+page):Path+Movie(page);
    public static Texture2D Poster(int set,MenuScreenNavigation.Page page)=>Resources.Load<Texture2D>(PosterPath(set,page));
    public static Sprite PosterSprite(int set,MenuScreenNavigation.Page page)=>Resources.Load<Sprite>(PosterPath(set,page));
    public static VideoClip Video(int set,MenuScreenNavigation.Page page)=>set==0?null:Resources.Load<VideoClip>(Path+Movie(page));
    public static void Save(int set){PlayerPrefs.SetInt(Key,Mathf.Clamp(set,0,Count-1));PlayerPrefs.Save();}
}
