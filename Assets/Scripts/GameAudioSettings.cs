using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;
// Mixer gains preserve local source fades and one-shot volumes.
[DefaultExecutionOrder(-1000)]
public sealed class GameAudioSettings : MonoBehaviour
{
 public const string BgmKey="TCard.Audio.BGM",SeKey="TCard.Audio.SE";
 static GameAudioSettings instance;AudioMixer mixer;AudioMixerGroup music,effects;
 readonly HashSet<AudioSource> bgm=new HashSet<AudioSource>();float nextScan;
 public static float BGM=>Mathf.Clamp01(PlayerPrefs.GetFloat(BgmKey,1));public static float SE=>Mathf.Clamp01(PlayerPrefs.GetFloat(SeKey,1));
 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]static void Reset(){instance=null;}
 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]static void Install(){Ensure();}
 public static GameAudioSettings Ensure(){if(instance!=null)return instance;var go=new GameObject("Persistent BGM and SE levels");DontDestroyOnLoad(go);instance=go.AddComponent<GameAudioSettings>();return instance;}
 void Start(){mixer=Resources.Load<AudioMixer>("TCardAudio/GameAudioMixer");if(mixer!=null){music=Find("Music");effects=Find("Sfx");}Apply();Route();}
 AudioMixerGroup Find(string name){var g=mixer.FindMatchingGroups(name);return g.Length>0?g[0]:null;}
 public static void SetBGM(float v){PlayerPrefs.SetFloat(BgmKey,Mathf.Clamp01(v));Ensure().Apply();}
 public static void SetSE(float v){PlayerPrefs.SetFloat(SeKey,Mathf.Clamp01(v));Ensure().Apply();}
 public static void Save(){PlayerPrefs.Save();}
 public static void AssignEffect(AudioSource source){var owner=Ensure();if(source!=null&&owner.effects!=null)source.outputAudioMixerGroup=owner.effects;}
 public static float Db(float v)=>v<=.0001f?-80:20*Mathf.Log10(v);
 public void Apply(){if(mixer==null)return;mixer.SetFloat("MusicVolume",Db(BGM));mixer.SetFloat("SfxVolume",Db(SE));}
 void Update(){if(Time.unscaledTime>=nextScan){nextScan=Time.unscaledTime+.2f;Route();}}
 public void Route(){if(music==null||effects==null)return;bgm.Clear();foreach(var t in Object.FindObjectsByType<TitleManager>(FindObjectsInactive.Include,FindObjectsSortMode.None)){bgm.Add(t.bgmSource);bgm.Add(t.difficultyBGM);bgm.Add(t.bgmAudioSource);}foreach(var d in Object.FindObjectsByType<HandDealer>(FindObjectsInactive.Include,FindObjectsSortMode.None))bgm.Add(d.bgmSource);foreach(var c in Object.FindObjectsByType<CoinTossManager>(FindObjectsInactive.Include,FindObjectsSortMode.None))bgm.Add(c.gameBgmSource);foreach(var a in Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Include,FindObjectsSortMode.None)){bool isMusic=bgm.Contains(a)||a.name.ToLowerInvariant().Contains("bgm")||(a.outputAudioMixerGroup!=null&&a.outputAudioMixerGroup.name=="Music");a.outputAudioMixerGroup=isMusic?music:effects;}}
 void OnApplicationPause(bool pause){if(pause)Save();}void OnApplicationQuit(){Save();}
}
