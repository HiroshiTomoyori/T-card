using UnityEngine;

[CreateAssetMenu(menuName = "T-card/Tap Ripple Settings", fileName = "TapRippleSettings")]
public sealed class TapRippleSettings : ScriptableObject
{
    public bool enabledEffect = true;
    [Range(.1f, 1f)] public float screenWidthFraction = .55f;
    [Range(0f, 1f)] public float opacity = .45f;
    public Color tint = Color.white;
    [Min(.1f)] public float speed = 1f;
    [Range(1, 24)] public int simultaneousTaps = 12;
    [Range(0, 32767)] public int sortingOrder = 32760;
    [Min(1)] public float frameRate = 30f;
}
