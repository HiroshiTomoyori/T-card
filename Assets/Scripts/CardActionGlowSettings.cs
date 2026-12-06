using UnityEngine;
[CreateAssetMenu(menuName="T-card/Card Action Glow Settings")]
public sealed class CardActionGlowSettings : ScriptableObject
{
    public bool enabledEffect = true;
    [Header("色 / 初期値は攻撃・防御ともエメラルドブルー")]
    public Color attackColor = new Color(32f/255,214f/255,196f/255,1);
    public Color defenseColor = new Color(32f/255,214f/255,196f/255,1);
    [Header("明るさと呼吸する速さ")]
    [Range(0,2)] public float brightness = 1;
    [Range(0,1)] public float minimumBrightness = .25f;
    [Min(.2f),Tooltip("暗い→明るい→暗いの1周期 / 秒")]
    public float pulsePeriod = 4.4f;
    [Min(0)] public float fadeDuration = .22f;
    [Header("形 / カード幅118px基準")]
    [Min(1)] public float blur = 15;
    [Min(.1f)] public float lineWidth = 2.5f;
    [Min(0)] public float cornerRadius = 8;
    public float edgeOffset = 2;
    public Vector2 positionOffset = Vector2.zero;
    [Header("Guard badge / fractions of the card artwork")]
    [Range(.1f, .5f)] public float guardBadgeSize = .25f;
    [Range(.65f, 1f)] public float guardBadgeIdleSizeMultiplier = .9f;
    internal float IdleGuardBadgeSize => guardBadgeSize * guardBadgeIdleSizeMultiplier;
    public Vector2 guardBadgeInset = new Vector2(.017f, .008f);
    [Min(0)] public float guardBadgeFadeIn = .16f;
    [Min(.2f)] public float guardBreathPeriod = 6f;
    [Range(0, 1)] public float guardIdleMinimum = .22f;
    public Color guardIdleGlowColor = new Color32(43, 161, 255, 255);
    [Range(0, 2)] public float guardIdleGlowStrength = 1f;
    [Range(.6f, 1.5f)] public float guardIdleGlowSpread = 1f;
    [Header("Enemy guard ripple during player attack")]
    public Color guardRippleColor = new Color32(49, 215, 198, 255);
    [Min(.2f)] public float guardRipplePeriod = 2f;
    [Range(.5f, 2f)] public float guardRippleSize = 1.4f;
    [Range(0, 3)] public float guardRippleStrength = 1.8f;
    [Range(0, 2)] public float guardFocusGlowStrength = 1f;
    [Range(0, 2)] public float guardSparkleStrength = 1f;
    [Header("Act badge / hand only; base placement and glow extent follow Guard")]
    [Range(.5f, 1.5f)] public float actBadgeSizeMultiplier = 1f;
    public Vector2 actBadgeOffset = Vector2.zero;
    public Color actGlowColor = new Color(.92f, .055f, .075f, 1f);
    [Min(.2f)] public float actBreathPeriod = 6f;
    [Range(0f, 1f)] public float actIdleMinimum = .22f;
    [Range(0f, 2f)] public float actGlowStrength = 1f;
    [Range(.5f, 1.5f)] public float actGlowSpreadMultiplier = 1f;
    static CardActionGlowSettings cached;
    public static CardActionGlowSettings Load()
    {
        if(cached!=null)return cached;
        cached=Resources.Load<CardActionGlowSettings>("TCardField/CardActionGlowSettings");
        if(cached==null){cached=CreateInstance<CardActionGlowSettings>();cached.hideFlags=HideFlags.HideAndDontSave;}
        return cached;
    }
    public float EvaluatePulse(float time)
    {
        float wave=(1-Mathf.Cos(time/Mathf.Max(.2f,pulsePeriod)*Mathf.PI*2))*.5f;
        return Mathf.Lerp(minimumBrightness,1,wave);
    }
}
