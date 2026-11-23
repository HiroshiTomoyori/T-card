using UnityEngine;
using TMPro;

[CreateAssetMenu(menuName = "T-card/Coin Toss Settings", fileName = "CoinTossSettings")]
public sealed class CoinTossSettings : ScriptableObject
{
    [Header("Tarot Coin / AE motion and lighting")]
    public bool useTarotMotion;
    public TMP_FontAsset resultFont;
    public Font resultSourceFont;
    [Tooltip("The front (Justice) result means FIRST. Reverse (Wheel) means SECOND.")]
    public bool justiceMeansFirst = true;
    [Min(.1f)] public float cameraDistance = 640f;
    [Range(0f, .8f)] public float depthStrength = .578125f;
    [Range(0f, .2f)] public float apexSlowdown = .095f;
    [Range(0f, .3f)] public float launchProgress = .06f;
    [Min(0f)] public float settlingDamping = 7.5f;
    [Min(.1f)] public float settlingFrequency = 4.1f;
    [Min(0f)] public float settlingDelay = .33f;
    [Min(.01f)] public float resultFadeSeconds = .18f;
    [Min(.01f)] public float exitSeconds = .55f;
    [Range(.05f, 1f)] public float collapsePortion = .31f;
    public Vector2 resultOffset = new Vector2(0,100);
    public Color resultColor = new Color(.15f,.14f,.12f,1);
    [Min(8)] public float resultFontSize = 20.8f;
    [Header("Result visibility / 文字の縁と影")]
    public Color resultOutlineColor = new Color(1f,.98f,.9f,1f);
    [Range(0f,.4f)] public float resultOutlineWidth = .11f;
    [Range(0f,.5f)] public float resultOutlineSoftness = .035f;
    [Range(0f,1f)] public float resultTextGlow = .65f;
    [Range(0f,.4f)] public float resultTextFaceDilate = .12f;
    [Range(0f,.6f)] public float resultTextHaloSpread = .26f;
    [Range(.1f,1f)] public float resultTextHaloSoftness = .9f;
    public Color resultTextShadowColor = new Color(.015f,.02f,.03f,.75f);
    [Range(0f,1f)] public float resultTextShadowSoftness = .4f;
    [Header("Result coin highlight / 結果表示と同時に発光")]
    public Color resultCoinHighlightColor = new Color(1f,.96f,.82f,1f);
    [Min(.01f)] public float resultCoinHighlightFadeIn = .1f;
    [Range(0f,2f)] public float resultCoinHighlightStrength = .55f;
    [Range(0f,2f)] public float resultCoinRimStrength = .7f;
    [Range(0f,2f)] public float resultCoinHaloStrength = .32f;
    [Min(.1f)] public float resultCoinHaloSpread = 10f;
    public float ResultHighlightAt(float seconds) => Mathf.SmoothStep(0,1,Mathf.Clamp01((seconds-ResultStart)/Mathf.Max(.01f,resultCoinHighlightFadeIn)));

    [Range(0f,1f)] public float reflectionStrength = 1f;
    [Range(.01f,1f)] public float reflectionWidth = .247f;
    [Range(0f,1f)] public float reflectionEdgeStrength = .06f;
    [Range(0f,.3f)] public float reflectionFill = .03f;
    public Color reflectionColor = new Color(1,.945f,.84f,1);
    [Range(0f,2f)] public float exitLightStrength = 1f;
    [Min(1)] public float exitLightWidth = 176f;
    public Color exitLightColor = new Color(1,.94f,.8f,1);
    public float ResultStart => Mathf.Max(.1f,duration) + Mathf.Max(0,settlingDelay);
    public float ExitStart => ResultStart + Mathf.Max(.01f,resultFadeSeconds) + Mathf.Max(0,resultHoldSeconds);
    public float TotalSeconds => ExitStart + Mathf.Max(.01f,exitSeconds);
    [Header("Design / デザイン")]
    public Texture2D butterflyTexture;
    public Texture2D moonTexture;
    public Shader coinShader;
    [Tooltip("Texture UV bounds; update these if replacing the source images. x,y = lower left, z,w = size.")]
    public Vector4 butterflyUV = new Vector4(0, 0, 1, 1);
    public Vector4 moonUV = new Vector4(0, 0, 1, 1);
    public Color coinTint = Color.white;
    [Range(0.1f, 2f)] public float brightness = 1f;
    [Range(0f, 2f)] public float saturation = 1f;
    [Range(0f, 0.3f)] public float sheen = 0.09f;
    [Range(0f, 0.8f)] public float backgroundDim = 0.42f;

    [Header("Size and Position / 大きさ・位置 (432 x 924 基準)")]
    [Min(0.1f)] public float overallScale = 1f;
    [Min(1)] public float startDiameter = 180f;
    [Min(1)] public float endDiameter = 224f;
    [Range(0f, 0.65f)] public float perspectiveStrength = 0.43f;
    public Vector2 positionOffset = Vector2.zero;
    [Range(0f, 1f)] public float restingHeightFromTop = 0.59f;
    [Min(0)] public float jumpHeight = 194f;
    public float lateralDrift = 10f;

    [Header("Timing / 時間")]
    [Min(0.1f)] public float duration = 2f;
    [Min(0.05f)] public float playbackSpeed = 1f;
    [Min(0)] public float resultHoldSeconds = 0.9f;
    public bool useUnscaledTime = true;
    [Range(0.1f, 0.95f)] public float flightPortion = 0.82f;
    [Range(0.1f, 1f)] public float spinPortion = 0.91f;

    [Header("Rotation and Landing / 回転・着地")]
    [Min(1)] public int fullRotations = 2;
    public float initialFlipDegrees = 12f;
    [Range(0.1f, 0.99f)] public float brakingStart = 0.83f;
    public float initialRollDegrees = -12f;
    public float rollSwayDegrees = 5f;
    [Min(0)] public float bounceHeight = 15f;
    [Min(0)] public float settlingWobbleDegrees = 7f;

    [Header("Edge / 厚み・側面")]
    [Range(0f, 0.1f)] public float thicknessRatio = 0.041f;
    public Color edgeDark = new Color(101f / 255f, 69f / 255f, 28f / 255f);
    public Color edgeLight = new Color(197f / 255f, 143f / 255f, 65f / 255f);
    public Color edgeHighlight = new Color(239f / 255f, 196f / 255f, 111f / 255f);
    [Min(1)] public float reedingSpacing = 5f;
    [Range(0f, 1f)] public float reedingStrength = 0.55f;
    [Header("Ground Shadow / 動きに追従する影")]
    [Range(0f, 1f)] public float shadowOpacity = 0.45f;
    public Color shadowColor = new Color(.12f,.085f,.045f,1);
    [Tooltip("着地位置からの影オフセット。Yは下向き (432×924基準)")]
    public Vector2 shadowOffset = new Vector2(8,4);
    [Range(.1f,1.5f)] public float shadowWidthRatio = .7f;
    [Range(.01f,1.5f)] public float shadowHeightRatio = .085f;
    [Range(.2f,3f)] public float shadowSoftness = 1f;
    [Range(0,1)] public float airborneShadowFade = .6f;
    [Range(0,1)] public float contactShadowStrength = .3f;
}
