using System;
using UnityEngine;

// Fixed King policy selected by paired self-play and separate-seed validation.
public static class KingCpuPolicy
{
    [Serializable] sealed class Data
    {
        public string version="king-2026.12-selfplay-v2";
        public int depth=6,beamWidth=32,summonNodes=3072,summonMilliseconds=140;
        public float attack=1,risk=1,walls=1,guard=1,material=1;
        public float handDiscount,initiative,wallGift,triggerCaution;
        public float[] rankMultipliers;
    }
    static readonly string[] Ranks={"2","3","4","5","6","7","8","9","10","J","Q","K","A","Joker"};
    static Data data;
    static Data Settings
    {
        get
        {
            if(data!=null)return data;
            var json=Resources.Load<TextAsset>("AI/KingCpuPolicy");
            data=json!=null?JsonUtility.FromJson<Data>(json.text):new Data();
            if(data==null)data=new Data();
            return data;
        }
    }
    static float Bounded(float value,float fallback,float low,float high)=>
        float.IsNaN(value)||float.IsInfinity(value)?fallback:Mathf.Clamp(value,low,high);
    public static string Version=>Settings.version;
    public static float HandDiscount=>Bounded(Settings.handDiscount,0,0,20);
    public static float Initiative=>Bounded(Settings.initiative,0,0,2000);
    public static float WallGift=>Bounded(Settings.wallGift,0,0,2000);
    public static float TriggerCaution=>Bounded(Settings.triggerCaution,0,0,4);
    public static float RankMultiplier(string rank)
    {
        int index=Array.IndexOf(Ranks,rank);var values=Settings.rankMultipliers;
        return index>=0&&values!=null&&index<values.Length?Bounded(values[index],1,.1f,4):1;
    }
    public static CpuThinkingProfile Profile
    {
        get
        {
            var d=Settings;
            return new CpuThinkingProfile(Mathf.Clamp(d.depth,1,6),Mathf.Clamp(d.beamWidth,8,64),
                Mathf.Clamp(d.summonNodes,256,8192),Mathf.Clamp(d.summonMilliseconds,20,300),
                Bounded(d.attack,1,.1f,4),Bounded(d.risk,1,.1f,4),Bounded(d.walls,1,.1f,4),
                Bounded(d.guard,1,.1f,4),Bounded(d.material,1,.1f,4),0,0);
        }
    }
}
