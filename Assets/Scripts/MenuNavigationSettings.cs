using UnityEngine;
[CreateAssetMenu(menuName="T-card/Menu Navigation")]
public sealed class MenuNavigationSettings : ScriptableObject
{
    [Tooltip("Insets inside the OS safe area, as fractions of each screen dimension.")]
    public Vector2 swipeInset=new Vector2(.08f,.08f);
    [Range(.05f,.5f)] public float minimumSwipeDistance=.18f;
    [Range(.2f,5)] public float minimumSwipeSpeed=1.2f;
    [Range(.15f,1)] public float maximumSwipeDuration=.55f;
    [Range(1,2)] public float axisDominance=1.2f;
    [Range(.1f,.8f)] public float transitionDuration=.44f;
    [Range(0f,.2f)] public float transitionSlideFraction=.055f;
    [Range(0f,.3f)] public float transitionBlackHold=.08f;
}
