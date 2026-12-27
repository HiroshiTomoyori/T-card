using System.Collections;
using UnityEngine;

// One sequential loader; complete uploads before the coin and opening deal begin.
public sealed class MatchPresentationWarmup : MonoBehaviour
{
    static MatchPresentationWarmup instance;
    public static bool Ready { get; private set; }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetState() { instance = null; Ready = false; }
    public static void Begin()
    {
        if (Ready || instance != null) return;
        var host = new GameObject("Match presentation preparation");
        DontDestroyOnLoad(host);
        instance = host.AddComponent<MatchPresentationWarmup>();
    }
    public static IEnumerator WaitUntilReady()
    {
        Begin();
        while (!Ready) yield return null;
    }
    IEnumerator Start()
    {
        yield return OpeningDeckBakedAnimation.Preload();
        yield return CardSwiftBadge.PreloadAssets();
        yield return CardMonarchBadge.PreloadAssets();
        // Resolve native attack textures before the first battle, not on contact.
        yield return Resources.LoadAsync<AEAttackSettings>("TCardAttackEffects/AEAttackSettings");
        foreach (var path in new[] {
            "TCardAct/ActBadge-Rose", "TCardAct/ActBadge-Glow", "TCardField/GuardBadge-Shield" })
        {
            var request = Resources.LoadAsync<Texture2D>(path);
            yield return request;
        }
        yield return SwiftPlayPresentation.LoadPages();
        yield return GuardInterceptPresentation.LoadPages();
        yield return PetalDestructionPresentation.LoadPages();
        yield return ReversePlayClip.Warmup();
        yield return AceAfterglowClip.Warmup();
        yield return NineSirenEffect.Warmup();
        FaceOffPresentation.PrewarmFont();
        yield return null;
        Ready = true;
        Destroy(gameObject);
    }
}
