using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// Called only by a confirmed interception, never by ordinary attacks on a Guard.
public sealed class GuardInterceptPresentation : MonoBehaviour
{
    static readonly Texture2D[] Pages = new Texture2D[8];
    public static int ActiveCount { get; private set; }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetCache() { System.Array.Clear(Pages, 0, Pages.Length); ActiveCount = 0; }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Preload()
    {
        var host = new GameObject("Guard interception preload");
        DontDestroyOnLoad(host);
        host.AddComponent<GuardInterceptPresentation>().StartCoroutine(Warmup(host));
    }
    static IEnumerator Warmup(GameObject host) { yield return LoadPages(); Destroy(host); }
    public static IEnumerator LoadPages()
    {
        for (int i = 0; i < Pages.Length; i++)
        {
            if (Pages[i] != null) continue;
            var request = Resources.LoadAsync<Texture2D>("TCardGuardIntercept/Page" + i.ToString("00"));
            yield return request;
            Pages[i] = request.asset as Texture2D;
        }
    }
    public static bool CanPresent(CardController guard) => guard != null && guard.isActiveAndEnabled &&
        CardActionIcon.CanBlock(guard) && guard.artworkImage != null;

    public static IEnumerator Play(CardController guard, MonoBehaviour battleHost = null, System.Func<IEnumerator> battle = null)
    {
        if (!CanPresent(guard)) yield break;
        GameObject visual = null, lowlight = null;
        Coroutine battleHandle = null; bool battleDone = false, handedOff = false;
        var lease = PresentationSequenceLock.Acquire(guard);
        ActiveCount++;
        try
        {
            lease.PauseGame();
            yield return LoadPages();
            if (!CanPresent(guard) || System.Array.Exists(Pages, page => page == null)) yield break;
            var art = guard.artworkImage;
            var owner = art.GetComponentInParent<Canvas>();
            if (owner == null) yield break;
            visual = new GameObject("AE | Guard interception", typeof(RectTransform), typeof(Canvas), typeof(RawImage));
            visual.layer = guard.gameObject.layer;
            visual.transform.SetParent(art.transform, false);
            var canvas = visual.GetComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingLayerID = owner.sortingLayerID;
            canvas.sortingOrder = owner.rootCanvas.sortingOrder + 245;
            lowlight = new GameObject("Guard battle lowlight", typeof(RectTransform), typeof(Canvas), typeof(AttackMotionFocusGraphic));
            lowlight.layer = guard.gameObject.layer;
            lowlight.transform.SetParent(owner.rootCanvas.transform, false);
            var lr = (RectTransform)lowlight.transform;
            lr.anchorMin = Vector2.zero; lr.anchorMax = Vector2.one; lr.offsetMin = lr.offsetMax = Vector2.zero;
            var lc = lowlight.GetComponent<Canvas>(); lc.overrideSorting = true;
            lc.sortingLayerID = canvas.sortingLayerID; lc.sortingOrder = canvas.sortingOrder - 1;
            var focus = lowlight.GetComponent<AttackMotionFocusGraphic>();
            var settings = AttackMotionSettings.Load();
            var boxes = new Vector4[32]; var colors = new Vector4[32]; var flags = new Vector4[32];
            var corners = new Vector3[4];
            var image = visual.GetComponent<RawImage>();
            image.maskable = false; image.raycastTarget = false;
            var turn = Object.FindFirstObjectByType<TurnManager>();
            for (float age = 0; age < 1f && guard != null && guard.isActiveAndEnabled && (turn == null || !turn.IsBattleEnded); age += Time.unscaledDeltaTime)
            {
                if (age >= .56f && battle != null && battleHost != null && battleHandle == null)
                    battleHandle = battleHost.StartCoroutine(RunBattle(battle(), () => battleDone = true));
                var motion = battleHost != null ? battleHost.GetComponent<AttackMotionPresentation>() : null;
                if (!handedOff && battleHandle != null && motion != null && motion.DefendingCard != null)
                {
                    // Continue the fading shield on the battle proxy, whose source card is now hidden.
                    art = motion.DefendingCard.GetComponent<Image>();
                    visual.transform.SetParent(motion.DefendingCard, false);
                    lowlight.SetActive(false); handedOff = true;
                }
                Rect face = AttackMotionPresentation.ArtworkRect(art);
                var camera = owner.rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : owner.rootCanvas.worldCamera;
                art.rectTransform.GetWorldCorners(corners);
                Vector2 min = Vector2.positiveInfinity, max = Vector2.negativeInfinity;
                foreach (var corner in corners) { var point = RectTransformUtility.WorldToScreenPoint(camera, corner); min = Vector2.Min(min, point); max = Vector2.Max(max, point); }
                boxes[0] = new Vector4((min.x + max.x) * .5f, (min.y + max.y) * .5f, max.x - min.x, max.y - min.y);
                flags[0] = new Vector4(settings.cardLowlightFeather, 1, 0, 0);
                float fade = Mathf.SmoothStep(0, 1, Mathf.Clamp01(age / settings.fadeIn)) * (battle != null ? 1 : 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(1 - settings.fadeOut, 1, age)));
                focus.Configure(settings, boxes, colors, flags, 1, fade);
                var rect = image.rectTransform;
                rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one * .5f;
                rect.localScale = Vector3.one; rect.localRotation = Quaternion.identity;
                rect.localPosition = (Vector3)face.center + Vector3.up * (178f / 280f * face.width);
                rect.sizeDelta = new Vector2(900, 1124) * (face.width / 280f);
                int frame = Mathf.Min(59, Mathf.FloorToInt(age * 60));
                int cell = frame % 8;
                image.texture = Pages[frame / 8];
                image.uvRect = new Rect(((cell % 4) * 454 + 2f) / 1816f, ((1 - cell / 4) * 566 + 2f) / 1132f, 450f / 1816f, 562f / 1132f);
                yield return null;
            }
            if (visual != null) visual.SetActive(false);
            if (lowlight != null) lowlight.SetActive(false);
            // Keep the progression/input lease across the entire handoff; never flash normal lighting.
            while (battleHandle != null && !battleDone && battleHost != null && battleHost.isActiveAndEnabled) yield return null;
        }
        finally
        {
            if (battleHandle != null && !battleDone && battleHost != null) battleHost.StopCoroutine(battleHandle);
            if (visual != null) { visual.SetActive(false); Destroy(visual); }
            if (lowlight != null) { lowlight.SetActive(false); Destroy(lowlight); }
            ActiveCount = Mathf.Max(0, ActiveCount - 1);
            lease.Dispose();
        }
    }
    static IEnumerator RunBattle(IEnumerator battle, System.Action completed)
    {
        try { yield return battle; }
        finally { completed(); }
    }
}
