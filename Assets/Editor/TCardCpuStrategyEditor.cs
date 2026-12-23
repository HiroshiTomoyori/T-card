using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class CpuDifficultyHierarchy
{
    static readonly CpuDifficulty[] Modes = {
        CpuDifficulty.Jack, CpuDifficulty.Queen, CpuDifficulty.King
    };
    static readonly string[] Names = { "Jack", "Queen", "King" };
    static readonly GUIContent[] Compact = {
        new GUIContent("J", "Jack"), new GUIContent("Q", "Queen"), new GUIContent("K", "King")
    };

    static CpuDifficultyHierarchy()
    {
        EditorApplication.hierarchyWindowItemOnGUI += DrawHierarchy;
    }

    public static void SetMode(TCardEnemyAIBrain brain, CpuDifficulty mode)
    {
        if (brain == null || brain.Difficulty == mode) return;
        Undo.RecordObject(brain, "CPU 戦略を変更");
        brain.ApplyDifficulty(mode);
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
            bool selected = brain.Difficulty == Modes[i];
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
                bool selected = brain.Difficulty == Modes[i];
                if (GUILayout.Toggle(selected, Names[i], EditorStyles.miniButton) && !selected)
                    SetMode(brain, Modes[i]);
            }
        }
        string description = brain.Difficulty == CpuDifficulty.King
            ? "探索範囲を広げ、勝ち筋と防御を優先します。"
            : brain.Difficulty == CpuDifficulty.Jack
            ? "ウォール攻撃と勝ち筋を強く優先します。"
            : brain.Difficulty == CpuDifficulty.Queen
                ? "防御と盤面の維持を重視します。" : "攻撃と防御を均等に評価します。";
        EditorGUILayout.HelpBox(description, MessageType.Info);
    }
}

[CustomEditor(typeof(TCardEnemyAIBrain))]
public sealed class CpuDifficultyInspector : Editor
{
    public override void OnInspectorGUI()
    {
        CpuDifficultyHierarchy.DrawInspector((TCardEnemyAIBrain)target);
        serializedObject.Update();
        DrawPropertiesExcluding(serializedObject, "m_Script", "cpuStrategy");
        serializedObject.ApplyModifiedProperties();
    }
}
