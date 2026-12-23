using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Unity.Profiling;
using Object=UnityEngine.Object;

// Opt-in measurements: no automatic work during normal gameplay.
[InitializeOnLoad]
public static class EffectPerformanceChecks
{
 const string Root="C:/Users/misak/Documents/Codex/2026-10-23/new-chat/work/effect-performance/";
 static EffectPerformanceChecks(){EditorApplication.update+=Tick;}
 static void Tick(){if(EditorApplication.isCompiling||EditorApplication.isUpdating)return;if(File.Exists(Root+"request")){SessionState.SetString("EffectsPerf.Label",File.ReadAllText(Root+"request").Trim());File.Delete(Root+"request");EditorApplication.isPaused=false;Application.runInBackground=true;SessionState.SetBool("EffectsPerf.Pending",true);SessionState.SetBool("EffectsPerf.OwnPlay",!EditorApplication.isPlaying);if(!EditorApplication.isPlaying){EditorApplication.isPlaying=true;return;}}if(!EditorApplication.isPlaying||!SessionState.GetBool("EffectsPerf.Pending",false)||Time.frameCount<4)return;SessionState.SetBool("EffectsPerf.Pending",false);new GameObject("Effect performance runner").AddComponent<EffectPerformanceRunner>().StartCoroutine(Run());}
 [Serializable] public class Row{public string effect;public double createMs,sampleMedianMs,sampleP95Ms,sampleMaxMs,frameMedianMs,frameP95Ms,meanAllocatedBytes;public int framesOver25Ms;}
 [Serializable] public class Report{public string label,device,unity;public int width,height,vSync,targetRate;public double refreshRate;public List<Row> rows=new List<Row>();}
 static double Percentile(List<double> values,double p){values.Sort();return values[Math.Min(values.Count-1,(int)(p*(values.Count-1)))];}
 static IEnumerator Run(){
  string label=SessionState.GetString("EffectsPerf.Label","baseline");File.WriteAllText(Root+"status.txt","RUNNING "+label);
  var roots=UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects().Where(g=>g.activeSelf&&g.name!="Effect performance runner").ToArray();foreach(var g in roots)g.SetActive(false);
  foreach(var w in Resources.FindObjectsOfTypeAll<EffectGalleryWindow>())w.Close();
  var host=new GameObject("Effect performance fixture");var gallery=host.AddComponent<EffectGalleryStage>();gallery.Paused=true;gallery.SetBackground(null,null,new Color(.04f,.04f,.05f),true);
  var report=new Report{label=label,device=SystemInfo.graphicsDeviceName,unity=Application.unityVersion,width=Screen.width,height=Screen.height,vSync=QualitySettings.vSyncCount,targetRate=Application.targetFrameRate,refreshRate=Screen.currentResolution.refreshRateRatio.value};
  var work=Measure(gallery,report);string failure=null;
  while(true){bool more=false;try{more=work.MoveNext();}catch(Exception e){failure=e.ToString();}if(!more||failure!=null)break;yield return work.Current;}
  (work as IDisposable)?.Dispose();File.WriteAllText(Root+label+".json",JsonUtility.ToJson(report,true));File.WriteAllText(Root+"status.txt",failure??"PASS "+label);
  Object.Destroy(host);foreach(var g in roots)if(g!=null)g.SetActive(true);if(SessionState.GetBool("EffectsPerf.OwnPlay",false))EditorApplication.isPlaying=false;
 }
 static IEnumerator Measure(EffectGalleryStage gallery,Report report){
  foreach(int id in new[]{3,8,10,12,17,35,36,41,42,43}){
   var sw=Stopwatch.StartNew();gallery.Select(id);gallery.Paused=true;Canvas.ForceUpdateCanvases();sw.Stop();var row=new Row{effect=EffectGalleryStage.Effects[id],createMs=sw.Elapsed.TotalMilliseconds};report.rows.Add(row);
   yield return null;yield return null;var samples=new List<double>();var frames=new List<double>();long bytes=0;
   for(int n=0;n<60;n++){
    frames.Add(Time.unscaledDeltaTime*1000);if(Time.unscaledDeltaTime>.025f)row.framesOver25Ms++;
    long start=GC.GetAllocatedBytesForCurrentThread();sw.Restart();gallery.Seek(gallery.Duration*n/60f);Canvas.ForceUpdateCanvases();sw.Stop();samples.Add(sw.Elapsed.TotalMilliseconds);bytes+=GC.GetAllocatedBytesForCurrentThread()-start;
    if(gallery.Error!=null)throw new Exception(row.effect+": "+gallery.Error);yield return null;
   }
   row.sampleMaxMs=samples.Max();row.sampleMedianMs=Percentile(samples,.5);row.sampleP95Ms=Percentile(samples,.95);row.frameMedianMs=Percentile(frames,.5);row.frameP95Ms=Percentile(frames,.95);row.meanAllocatedBytes=bytes/60.0;
   File.WriteAllText(Root+report.label+".json",JsonUtility.ToJson(report,true));
  }
 }
}
public sealed class EffectPerformanceRunner:MonoBehaviour{}
