using UnityEngine;

[CreateAssetMenu(menuName = "T-card/Menu Parchment")]
public sealed class MenuParchmentSettings : ScriptableObject
{
    [Header("Automatic background adaptation")]
    public bool adaptToBackground = true;
    [Range(.1f, 2)] public float adaptationInterval = .3f;
    [Range(.1f, 8)] public float adaptationResponse = 2f;
    [Range(0, .8f)] public float backgroundColorInfluence = .50f;
    [Range(0, 3)] public float backgroundColorSaturation = .40f;
    [Header("Eligible background palette colors (HSV, perceived sRGB)")]
    [Range(0, 1)] public float paletteMinimumBrightness = .28f;
    [Range(0, 1)] public float paletteMinimumSaturation = .22f;
    [Range(.5f, 1.5f)] public float surfaceBrightness = 1.12f;
    [Header("Surface")]
    [Range(0, 24)] public float backdropBlur = 20f;
    [Range(0, .8f)] public float paperOpacity = .74f;
    [Range(0, .8f)] public float centerOpacity = .35f;
    [Header("Reference layout / 400 x 887, positions measured from top left")]
    public Vector2[] itemCenters = {new Vector2(120.5f,307.5f),new Vector2(139.5f,407.5f),new Vector2(114.5f,499.5f),new Vector2(139f,590.5f)};
    public Vector2[] itemSizes = {new Vector2(173,73),new Vector2(177,59),new Vector2(153,57),new Vector2(156,59)};
    public Vector2 headingCenter = new Vector2(208,80);
    public Vector2 headingSize = new Vector2(312,50);
    public Color headingColor = new Color(.98f,.965f,.93f,1);
    [Header("Hover motion (AE preview)")]
    public float lift = 10.4f;
    public float hoverScale = 1.02f;
    public float response = 10f;
    public float suitHoverScale = 1.28f;
    public float playSuitScale = 1.3f;
    [Range(1, 4)] public float suitHoverSaturation = 2.2f;
    [Range(1, 4)] public float suitHoverAlpha = 2.7f;
    [Range(0, 1)] public float extraSuitOpacity = .65f;
    [Range(0, 1)] public float shadowOpacity = .13f;
    [Range(0, 1)] public float hoverShadowOpacity = .20f;
}

