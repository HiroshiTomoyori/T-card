using System.IO;
using UnityEditor;
[InitializeOnLoad] public static class ReturnToPcEditing{
 const string Request="C:/Users/misak/Documents/Codex/2026-10-23/new-chat/work/return-pc-editing";
 static ReturnToPcEditing(){EditorApplication.update+=Tick;}
 static void Tick(){if(!File.Exists(Request)||EditorApplication.isCompiling||EditorApplication.isUpdating)return;if(EditorApplication.isPlaying){EditorApplication.isPlaying=false;return;}File.Delete(Request);EditorApplication.delayCall+=()=>{EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Standalone,BuildTarget.StandaloneWindows64);File.WriteAllText(Request+"-done","PC editing / Windows64 / Play stopped");};}
}
