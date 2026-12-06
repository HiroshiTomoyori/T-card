using UnityEditor;
using UnityEngine;

public sealed class HourglassTimerDetails : EditorWindow
{
    HourglassTimerSettings settings;
    Editor inspector;
    Vector2 scroll;
    [MenuItem("Tools/T-card/Timer Details",false,-19)]
    public static void Open(){
        var window=GetWindow<HourglassTimerDetails>("Timer Details");window.minSize=new Vector2(390,490);
        window.EnsureSettings();window.Show();window.Focus();
    }
    void EnsureSettings(){
        settings=AssetDatabase.LoadAssetAtPath<HourglassTimerSettings>("Assets/Resources/TCardTimer/TimerSettings.asset");
        if(settings==null){settings=CreateInstance<HourglassTimerSettings>();AssetDatabase.CreateAsset(settings,"Assets/Resources/TCardTimer/TimerSettings.asset");AssetDatabase.SaveAssets();HourglassTimerSettings.Reload();}
    }
    void OnGUI(){
        if(settings==null)EnsureSettings();
        EditorGUILayout.LabelField("Hourglass Timer",EditorStyles.boldLabel);
        EditorGUILayout.HelpBox("Changes are saved and applied to the timer during play. Countdown durations remain in Turn Manager.",MessageType.Info);
        scroll=EditorGUILayout.BeginScrollView(scroll);
        EditorGUI.BeginChangeCheck();
        float size=EditorGUILayout.Slider("Size (% of original)",settings.widthFraction/.135f*100,20,150);
        if(!Mathf.Approximately(size,settings.widthFraction/.135f*100)){Undo.RecordObject(settings,"Resize timer");settings.widthFraction=.135f*size/100;}
        if(inspector==null||inspector.target!=settings)Editor.CreateCachedEditor(settings,null,ref inspector);
        inspector.OnInspectorGUI();
        if(EditorGUI.EndChangeCheck()){EditorUtility.SetDirty(settings);AssetDatabase.SaveAssetIfDirty(settings);SceneView.RepaintAll();EditorApplication.QueuePlayerLoopUpdate();}
        EditorGUILayout.EndScrollView();
        if(GUILayout.Button("Select Settings in Inspector")){Selection.activeObject=settings;EditorGUIUtility.PingObject(settings);}
    }
    void OnDisable(){if(inspector!=null)DestroyImmediate(inspector);}
}
