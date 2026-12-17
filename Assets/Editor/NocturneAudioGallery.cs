using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

[FilePath("ProjectSettings/TCardAudioGallery.asset", FilePathAttribute.Location.ProjectFolder)]
public sealed class AudioGalleryAssignments : ScriptableSingleton<AudioGalleryAssignments>
{
    [SerializeField] public List<AudioClip> clips = new List<AudioClip>();
    public void Store(){Save(true);}
}

// Planning slots only. Assignments do not override the original game's audio.
public sealed class NocturneAudioGallery : EditorWindow
{
    Vector2 scroll;
    [MenuItem("T-card/Audio Gallery")]
    static void Open(){GetWindow<NocturneAudioGallery>("Audio Gallery");}
    void OnGUI()
    {
        var catalog=AudioGalleryAssignments.instance;
        var cues=(SoundCue[])System.Enum.GetValues(typeof(SoundCue));
        while(catalog.clips.Count<cues.Length)catalog.clips.Add(null);
        int assigned=0;foreach(var clip in catalog.clips)if(clip!=null)assigned++;
        EditorGUILayout.LabelField("AUDIO PLANNING",EditorStyles.boldLabel);
        EditorGUILayout.LabelField(assigned+" / "+cues.Length+" assigned");
        EditorGUILayout.HelpBox("Reference slots for future sound work. Empty slots show what remains. Game playback uses the restored original audio.",MessageType.Info);
        scroll=EditorGUILayout.BeginScrollView(scroll);
        for(int i=0;i<cues.Length;i++) {
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField(ObjectNames.NicifyVariableName(cues[i].ToString()),GUILayout.Width(145));
            EditorGUI.BeginChangeCheck();
            var clip=(AudioClip)EditorGUILayout.ObjectField(catalog.clips[i],typeof(AudioClip),false);
            if(EditorGUI.EndChangeCheck()){catalog.clips[i]=clip;catalog.Store();}
            var style=new GUIStyle(EditorStyles.miniLabel);style.normal.textColor=clip!=null?new Color(.35f,.75f,.48f):new Color(.65f,.65f,.65f);
            EditorGUILayout.LabelField(clip!=null?"Assigned":"Unassigned",style,GUILayout.Width(72));
            EditorGUILayout.EndHorizontal();
        }
        EditorGUILayout.EndScrollView();
    }
}
