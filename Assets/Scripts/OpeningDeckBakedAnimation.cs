using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

// 60fps camera-projected corners exported from After Effects. Artwork is independent.
public static class OpeningDeckBakedAnimation
{
 [Serializable] public sealed class Pose {public float travel,height,alpha,drift;public float[] corners;}
 [Serializable] public sealed class Clip {public int version,fps,frames,cards;public float duration,cardWidth,cardHeight;public Pose[] poses;}
 public static Clip Data {get;private set;}
 public static Texture2D MotionTexture {get;private set;}
 public static Shader Shader {get;private set;}
 static bool loading;
 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
 static void Reset(){Data=null;MotionTexture=null;Shader=null;loading=false;}
 public static IEnumerator Preload()
 {
  if(Data!=null)yield break;if(loading){while(loading)yield return null;yield break;}loading=true;
  try{
   var request=Resources.LoadAsync<TextAsset>("TCardOpening/OpeningDeckMotion");yield return request;
   var source=request.asset as TextAsset;if(source==null)throw new InvalidOperationException("AE opening motion is missing.");
   if(Data==null)Build(source);
   yield return null;
  }finally{loading=false;}
 }
 static void Build(TextAsset source)
 {
   var clip=JsonUtility.FromJson<Clip>(source.text);
   if(clip==null||clip.poses==null||clip.poses.Length!=clip.frames*clip.cards)throw new InvalidOperationException("AE opening motion is incomplete.");
   Data=clip;
   Shader=Resources.Load<Shader>("TCardOpening/OpeningDeckBaked");
   if(Shader==null)throw new InvalidOperationException("AE opening shader is missing.");
   var variants=new ShaderVariantCollection();variants.Add(new ShaderVariantCollection.ShaderVariant(Shader,PassType.Normal));variants.WarmUp();UnityEngine.Object.Destroy(variants);
 }
 public static void EnsureLoaded(){if(Data==null){var text=Resources.Load<TextAsset>("TCardOpening/OpeningDeckMotion");if(text==null)throw new InvalidOperationException("AE opening motion is missing.");Build(text);}}
 public static Pose At(int card,float time){EnsureLoaded();int frame=Mathf.Clamp(Mathf.RoundToInt(time*Data.fps),0,Data.frames-1);return Data.poses[frame*Data.cards+Mathf.Clamp(card,0,Data.cards-1)];}
}
