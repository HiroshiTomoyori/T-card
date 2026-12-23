using UnityEngine;

public enum CpuDifficulty { Jack, Queen, King }

// Match selection survives scene reloads; each brain receives its own profile.
public static class CpuOpponentSettings
{
    public static CpuDifficulty Selected = CpuDifficulty.King;
    public static bool Allows(CpuDifficulty cpu, bool regular) => cpu >= CpuDifficulty.Jack && cpu <= CpuDifficulty.King && (regular || cpu != CpuDifficulty.King);
    public static GameFlowManager.Difficulty Legacy(CpuDifficulty cpu) => (GameFlowManager.Difficulty)(int)cpu;
    public static CpuDifficulty FromLegacy(GameFlowManager.Difficulty cpu) => (CpuDifficulty)Mathf.Clamp((int)cpu,0,2);
    public static void ConfigureMatch(GameObject matchRoot,CpuDifficulty cpu)
    {
        if(matchRoot==null)return;
        Selected=cpu;
        foreach(var flow in Object.FindObjectsByType<GameFlowManager>(FindObjectsInactive.Include,FindObjectsSortMode.None))
            if(flow.gameObject.scene==matchRoot.scene)flow.selectedDifficulty=Legacy(cpu);
        // The scene's AI host lives alongside GameScreen, not inside it.
        foreach(var brain in Object.FindObjectsByType<TCardEnemyAIBrain>(FindObjectsInactive.Include,FindObjectsSortMode.None))
            if(brain.gameObject.scene==matchRoot.scene)brain.ApplyDifficulty(cpu);
    }
    public static CpuThinkingProfile Profile(CpuDifficulty cpu) => cpu == CpuDifficulty.Jack
        ? new CpuThinkingProfile(2, 8, 512, 90, 1.35f, .60f, .60f, .55f, .85f, 400, 550)
        : cpu == CpuDifficulty.Queen
        ? new CpuThinkingProfile(4, 16, 1024, 180, .85f, 1.45f, 1.40f, 1.50f, 1.15f, 130, 180)
        : KingCpuPolicy.Profile;
}

public readonly struct CpuThinkingProfile
{
    public readonly int Depth, BeamWidth, SummonNodes, SummonMilliseconds;
    public readonly float Attack, Risk, Walls, Guard, Material, ActionVariety, DrawVariety;
    public CpuThinkingProfile(int depth,int beam,int nodes,int milliseconds,float attack,float risk,float walls,
        float guard,float material,float actionVariety,float drawVariety)
    { Depth=depth;BeamWidth=beam;SummonNodes=nodes;SummonMilliseconds=milliseconds;Attack=attack;Risk=risk;
      Walls=walls;Guard=guard;Material=material;ActionVariety=actionVariety;DrawVariety=drawVariety; }
}
