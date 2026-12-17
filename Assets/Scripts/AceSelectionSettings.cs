using UnityEngine;

[CreateAssetMenu(menuName = "T-card/ACE Selection Settings")]
public sealed class AceSelectionSettings : ScriptableObject
{
    public Color tint = Color.white;
    [Min(.1f)] public float speed = 1f;
    [Min(.1f)] public float size = 1f;
    public Vector2 offset = Vector2.zero;
    [Min(.1f)] public float introDuration = .78f;
    [Min(.1f)] public float breathPeriod = 2f;
    [Range(0f, 1f)] public float minimumBreath = .82f;
    [Min(.1f)] public float confirmationDuration = .85f;
    [Min(0f)] public float confirmationExpansion = 126f;
    [Min(0f)] public float confirmationLift = 46.5f;
    [Min(1f)] public float confirmationScale = 91f / 86f;
    public int sortingOffset = 100;
    [Header("Crimson Afterglow / AE confirmation")]
    public bool useAfterglow=true;
    [Min(.1f)] public float afterglowDuration=3f;
    [Min(.1f)] public float afterglowSize=1f;
    public Vector2 afterglowOffset=Vector2.zero;
    public Color afterglowTint=Color.white;
    static AceSelectionSettings cached;
    public static AceSelectionSettings Load()
    {
        if (cached == null) cached = Resources.Load<AceSelectionSettings>("TCardAceSelection/Settings");
        if (cached == null) { cached = CreateInstance<AceSelectionSettings>(); cached.hideFlags = HideFlags.HideAndDontSave; }
        return cached;
    }
}
