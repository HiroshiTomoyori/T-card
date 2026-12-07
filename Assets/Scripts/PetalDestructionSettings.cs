using UnityEngine;
[CreateAssetMenu(menuName="T-card/Petal Destruction Settings")]
public sealed class PetalDestructionSettings : ScriptableObject
{
    public bool enabledEffect=true;
    [Min(.1f)] public float speed=1f;
    [Min(.1f)] public float size=1f;
    public Vector2 offset;
    public Color tint=Color.white;
    public int sortingOffset=160;
    public Vector2 sourceCardSize=new Vector2(472,744);
    public Vector2 sourceQuadOffset=new Vector2(-346,504);
    static PetalDestructionSettings cached;
    public static PetalDestructionSettings Load(){if(cached==null)cached=Resources.Load<PetalDestructionSettings>("TCardPetalDestruction/Settings");if(cached==null){cached=CreateInstance<PetalDestructionSettings>();cached.hideFlags=HideFlags.HideAndDontSave;}return cached;}
}
