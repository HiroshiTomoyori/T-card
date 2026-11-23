using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(CoinTossManager))]
public sealed class CoinTossInspector : Editor
{
    private Editor settingsEditor;
    private bool expanded = true;
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        var manager = (CoinTossManager)target;
        if (manager.settings == null) return;
        EditorGUILayout.Space();
        expanded = EditorGUILayout.Foldout(expanded, "Coin Settings / 演出の調整", true);
        if (!expanded) return;
        Editor.CreateCachedEditor(manager.settings, null, ref settingsEditor);
        settingsEditor.OnInspectorGUI();
        EditorGUILayout.HelpBox("Tarot: Flight Duration = 跳ねる秒数、Playback Speed = 全体の再生倍率。Size / Position、Reflection、Shadow、Exit Lightで調整します。設定アセットの値は再生停止後も維持されます。", MessageType.Info);
    }
    private void OnDisable() { if (settingsEditor != null) DestroyImmediate(settingsEditor); }
}

[CustomEditor(typeof(CoinTossSettings))]
public sealed class TarotCoinSettingsInspector : Editor
{
    [MenuItem("Tools/T-card/Coin Toss Settings")]
    static void Open(){Selection.activeObject=Resources.Load<CoinTossSettings>("TCardCoin/CoinTossSettings");}
    void Group(string title,params string[] names)
    {
        EditorGUILayout.Space();EditorGUILayout.LabelField(title,EditorStyles.boldLabel);
        foreach(var name in names)EditorGUILayout.PropertyField(serializedObject.FindProperty(name),true);
    }
    public override void OnInspectorGUI()
    {
        if(!((CoinTossSettings)target).useTarotMotion){DrawDefaultInspector();return;}
        serializedObject.Update();
        Group("Tarot / 表裏と色","useTarotMotion","justiceMeansFirst","butterflyTexture","moonTexture","butterflyUV","moonUV","coinShader","coinTint","brightness","saturation","backgroundDim");
        Group("Size / Position (432 x 924 reference)","overallScale","startDiameter","endDiameter","positionOffset","restingHeightFromTop","jumpHeight","lateralDrift","cameraDistance","depthStrength","apexSlowdown","launchProgress");
        Group("Timing / Flight Duration and result hold","duration","playbackSpeed","useUnscaledTime","settlingDelay","resultFadeSeconds","resultHoldSeconds","exitSeconds","collapsePortion");
        Group("Rotation / Settling","fullRotations","initialFlipDegrees","initialRollDegrees","rollSwayDegrees","settlingWobbleDegrees","settlingFrequency","settlingDamping");
        Group("Result / First and Second","resultFont","resultSourceFont","resultOffset","resultFontSize","resultColor");
        Group("Result visibility / 文字の縁と影","resultOutlineColor","resultOutlineWidth","resultOutlineSoftness","resultTextGlow","resultTextFaceDilate","resultTextHaloSpread","resultTextHaloSoftness","resultTextShadowColor","resultTextShadowSoftness");
        Group("Result coin highlight / 結果表示と同時に発光","resultCoinHighlightColor","resultCoinHighlightFadeIn","resultCoinHighlightStrength","resultCoinRimStrength","resultCoinHaloStrength","resultCoinHaloSpread");
        Group("Reflection / 表裏共通の光","reflectionStrength","reflectionWidth","reflectionEdgeStrength","reflectionFill","reflectionColor");
        Group("Metal edge / 厚み","thicknessRatio","edgeDark","edgeLight","edgeHighlight","reedingSpacing","reedingStrength");
        Group("Ground Shadow / 影","shadowOpacity","shadowColor","shadowOffset","shadowWidthRatio","shadowHeightRatio","shadowSoftness","airborneShadowFade");
        Group("Exit Light / 横に伸びる光","exitLightStrength","exitLightWidth","exitLightColor");
        serializedObject.ApplyModifiedProperties();
    }
}
