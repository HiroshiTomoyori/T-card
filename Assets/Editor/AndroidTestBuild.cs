using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

// Explicit request-file build, so ordinary editor use never starts an Android build.
[InitializeOnLoad]
public static class AndroidTestBuild
{
    const string Root="C:/Users/misak/Documents/Codex/2026-10-23/new-chat/work/android-test/";
    static bool busy;
    static AndroidTestBuild(){EditorApplication.update+=Tick;}
    static void Tick()
    {
        if(busy||EditorApplication.isCompiling||EditorApplication.isUpdating||!File.Exists(Root+"request"))return;
        if(EditorApplication.isPlaying){EditorApplication.isPlaying=false;return;}
        if(EditorUserBuildSettings.activeBuildTarget!=BuildTarget.Android) {
            File.WriteAllText(Root+"status.txt","Switching to Android and importing mobile assets");
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android,BuildTarget.Android);return;
        }
        busy=true;File.Delete(Root+"request");
        var oldArch=PlayerSettings.Android.targetArchitectures;
        var oldId=PlayerSettings.GetApplicationIdentifier(BuildTargetGroup.Android);
        string oldName=PlayerSettings.productName;
        bool oldBundle=EditorUserBuildSettings.buildAppBundle;
        try {
            File.WriteAllText(Root+"status.txt","Building ARM64 Android APK");
            PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;
            PlayerSettings.Android.optimizedFramePacing=true;
            string id=oldId;
            if(string.IsNullOrEmpty(id)||System.Text.RegularExpressions.Regex.IsMatch(id,@"(^|\.)[0-9]"))id="com.misak.tcard";
            // Optional separate preview app: preserve an installed app signed with a different key.
            if(File.Exists(Root+"package-override.txt")) {
                string previewId=File.ReadAllText(Root+"package-override.txt").Trim();
                if(!System.Text.RegularExpressions.Regex.IsMatch(previewId,@"^[A-Za-z][A-Za-z0-9_]*(\.[A-Za-z][A-Za-z0-9_]*)+$"))throw new Exception("Invalid preview application ID");
                id=previewId;
                PlayerSettings.productName="T-card Preview";
            }
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android,id);
            EditorUserBuildSettings.buildAppBundle=false;
            string path=Root+"T-card-Android-Test.apk";
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                scenes=new[]{"Assets/Scenes/SampleScene.unity"},locationPathName=path,
                target=BuildTarget.Android,options=BuildOptions.None
            });
            if(report.summary.result!=BuildResult.Succeeded)throw new Exception(report.summary.result+"; errors="+report.summary.totalErrors);
            File.WriteAllText(Root+"package.txt",id);
            File.WriteAllText(Root+"result.txt","PASS: "+path+"; bytes="+report.summary.totalSize+"; time="+report.summary.totalTime);
            File.WriteAllText(Root+"status.txt","APK ready");
        } catch(Exception e) {File.WriteAllText(Root+"result.txt","FAIL: "+e);Debug.LogException(e);}
        finally {
            PlayerSettings.Android.targetArchitectures=oldArch;
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android,oldId);
            PlayerSettings.productName=oldName;
            EditorUserBuildSettings.buildAppBundle=oldBundle;
        }
    }
}
