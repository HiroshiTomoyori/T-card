using UnityEngine;

[CreateAssetMenu(menuName = "T-card/King Wall Addition Settings")]
public sealed class KingWallAdditionSettings : ScriptableObject
{
    [Header("Deck transfer and depth landing")]
    [Min(.05f)] public float speed = 1f;
    [Min(.01f)] public float approachDuration = .32f;
    [Min(0f)] public float hoverHold = .04f;
    [Min(.01f)] public float landingDuration = .18f;
    [Min(1f)] public float hoverScale = 1.26f;
    [Header("AE landing light / particles / fine ripple")]
    public Color tint = Color.white;
    [Range(0f, 1f)] public float brightness = 1f;
    [Min(.1f)] public float effectScale = 1f;
    public Vector2 effectOffset;
    [Min(.05f)] public float effectSpeed = 1f;
    [Range(1, 1000)] public int sortingOffset = 240;
    public string atlasPrefix = "TCardKingWall/Landing_";
    public int frameCount = 57;
    public float frameRate = 60f;
    public Vector2Int frameSize = new Vector2Int(352, 352);
    public Vector2Int tileSize = new Vector2Int(360, 360);
    public Vector2Int frameInset = new Vector2Int(4, 4);
    static KingWallAdditionSettings cached;
    public static KingWallAdditionSettings Load()
    {
        if (cached == null) cached = Resources.Load<KingWallAdditionSettings>("TCardKingWall/KingWallAdditionSettings");
        if (cached == null) { cached = CreateInstance<KingWallAdditionSettings>(); cached.hideFlags = HideFlags.HideAndDontSave; }
        return cached;
    }
}
