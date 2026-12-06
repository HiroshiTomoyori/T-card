using UnityEngine;

public static class GameUISettings
{
    public const string HandCardIconsKey = "TCard.UI.ShowHandCardIcons";
    public const string DeckCountKey = "TCard.UI.ShowDeckCount";
    static bool deckLoaded, showDeckCount;
    public static bool ShowDeckCount {
        get {
            if (!deckLoaded) { showDeckCount = PlayerPrefs.GetInt(DeckCountKey, 0) != 0; deckLoaded = true; }
            return showDeckCount;
        }
    }
    static bool loaded, showHandCardIcons;
    public static bool ShowHandCardIcons {
        get {
            if (!loaded) {
                showHandCardIcons = PlayerPrefs.GetInt(HandCardIconsKey, 1) != 0;
                loaded = true;
            }
            return showHandCardIcons;
        }
    }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetCache() { loaded = deckLoaded = false; }
    public static void SetShowDeckCount(bool visible) {
        deckLoaded = true; showDeckCount = visible;
        PlayerPrefs.SetInt(DeckCountKey, visible ? 1 : 0); PlayerPrefs.Save();
    }
    public static void SetShowHandCardIcons(bool visible) {
        loaded = true;
        showHandCardIcons = visible;
        PlayerPrefs.SetInt(HandCardIconsKey, visible ? 1 : 0);
        PlayerPrefs.Save();
    }
}
