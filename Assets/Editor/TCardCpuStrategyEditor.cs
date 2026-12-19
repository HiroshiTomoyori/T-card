using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class TCardCpuStrategyHierarchy
{
    static readonly TCardCpuStrategy[] Modes = {
        TCardCpuStrategy.Aggressive, TCardCpuStrategy.Cautious, TCardCpuStrategy.Balanced, TCardCpuStrategy.Expert
    };
    static readonly string[] Names = { "超積極", "慎重", "バランス", "最強" };
    static readonly GUIContent[] Compact = {
        new GUIContent("攻", "超積極"), new GUIContent("慎", "慎重"), new GUIContent("均", "バランス"),
        new GUIContent("強", "最強")
    };

    static TCardCpuStrategyHierarchy()
    {
        EditorApplication.hierarchyWindowItemOnGUI += DrawHierarchy;
    }

    public static void SetMode(TCardEnemyAIBrain brain, TCardCpuStrategy mode)
    {
        if (brain == null || brain.cpuStrategy == mode) return;
        Undo.RecordObject(brain, "CPU 戦略を変更");
        brain.cpuStrategy = mode;
        EditorUtility.SetDirty(brain);
        PrefabUtility.RecordPrefabInstancePropertyModifications(brain);
        if (!Application.isPlaying && brain.gameObject.scene.IsValid())
            EditorSceneManager.MarkSceneDirty(brain.gameObject.scene);
        EditorApplication.RepaintHierarchyWindow();
    }

    static void DrawHierarchy(int instanceId, Rect rect)
    {
        var go = EditorUtility.InstanceIDToObject(instanceId) as GameObject;
        if (go == null) return;
        var brain = go.GetComponent<TCardEnemyAIBrain>();
        if (brain == null || rect.width < 130f) return;
        const float width = 23f;
        float x = rect.xMax - width * Modes.Length - 4f;
        for (int i = 0; i < Modes.Length; i++)
        {
            var button = new Rect(x + i * width, rect.y, width, rect.height);
            bool selected = brain.cpuStrategy == Modes[i];
            if (GUI.Toggle(button, selected, Compact[i], EditorStyles.miniButton) && !selected)
                SetMode(brain, Modes[i]);
        }
    }

    public static void DrawInspector(TCardEnemyAIBrain brain)
    {
        EditorGUILayout.LabelField("CPU 戦略", EditorStyles.boldLabel);
        using (new EditorGUILayout.HorizontalScope())
        {
            for (int i = 0; i < Modes.Length; i++)
            {
                bool selected = brain.cpuStrategy == Modes[i];
                if (GUILayout.Toggle(selected, Names[i], EditorStyles.miniButton) && !selected)
                    SetMode(brain, Modes[i]);
            }
        }
        string description = brain.cpuStrategy == TCardCpuStrategy.Expert
            ? "探索範囲を広げ、勝ち筋と防御を優先します。"
            : brain.cpuStrategy == TCardCpuStrategy.Aggressive
            ? "ウォール攻撃と勝ち筋を強く優先します。"
            : brain.cpuStrategy == TCardCpuStrategy.Cautious
                ? "防御と盤面の維持を重視します。" : "攻撃と防御を均等に評価します。";
        EditorGUILayout.HelpBox(description, MessageType.Info);
    }
}

[CustomEditor(typeof(TCardEnemyAIBrain))]
public sealed class TCardCpuStrategyInspector : Editor
{
    public override void OnInspectorGUI()
    {
        TCardCpuStrategyHierarchy.DrawInspector((TCardEnemyAIBrain)target);
        serializedObject.Update();
        DrawPropertiesExcluding(serializedObject, "m_Script", "cpuStrategy");
        serializedObject.ApplyModifiedProperties();
    }
}
