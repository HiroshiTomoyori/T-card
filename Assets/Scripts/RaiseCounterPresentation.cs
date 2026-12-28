using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class RaiseCounterPresentation : MonoBehaviour
{
    const int FrameCount = 96;
    const int IdleFrameCount = 180;
    const int AtlasColumns = 8;
    const int AtlasRows = 12;
    const float TileSize = 192f;
    const float Pitch = 196f;
    public const float ClipDuration = FrameCount / 60f;
    public const float IdleSpeed = .5f;

    [SerializeField, Min(4)] float diamondSize = 40f;
    [SerializeField, Min(0)] float rightGap = 10f;
    [SerializeField, Min(0)] float horizontalGap = 10f;
    [SerializeField, Min(.1f)] float extinguishDuration = ClipDuration;
    Texture2D idleAtlas, spendAtlas;

    public static Rect FrameUV(int frame, bool idle = false)
    {
        int columns = idle ? 10 : AtlasColumns, rows = idle ? 18 : AtlasRows;
        frame = Mathf.Clamp(frame, 0, (idle ? IdleFrameCount : FrameCount) - 1);
        return new Rect((frame % columns * Pitch + 2.5f) / (columns * Pitch),
            ((rows - 1 - frame / columns) * Pitch + 2.5f) / (rows * Pitch),
            (TileSize - 1f) / (columns * Pitch), (TileSize - 1f) / (rows * Pitch));
    }

    public static int IdleFrame(float elapsed)
        => Mathf.Clamp(Mathf.FloorToInt(Mathf.Repeat(Mathf.Max(0, elapsed) * IdleSpeed * 60f, IdleFrameCount)), 0, IdleFrameCount - 1);

    public static int SpentFrame(float elapsed, float duration = ClipDuration)
    {
        duration = Mathf.Max(.1f, duration);
        if (elapsed >= duration) return FrameCount - 1;
        return Mathf.Clamp(Mathf.FloorToInt(Mathf.Max(0, elapsed) / duration * FrameCount), 0, FrameCount - 1);
    }

    sealed class Side
    {
        internal RectTransform Root;
        internal readonly RawImage[] Marks = new RawImage[HandDealer.RaiseLimit];
        internal readonly float[] SpendStarted = new float[HandDealer.RaiseLimit];
        internal int LastRemaining = -1;
    }

    readonly Side player = new Side();
    readonly Side opponent = new Side();
    HandDealer dealer;

    internal void Initialize(HandDealer owner)
    {
        dealer = owner;
        idleAtlas = Resources.Load<Texture2D>("TCardRaiseCounter/Rim");
        spendAtlas = Resources.Load<Texture2D>("TCardRaiseCounter/Pulse");
    }

    void LateUpdate()
    {
        if (dealer == null || spendAtlas == null || idleAtlas == null) return;
        bool show = !HandDealer.IsRedrawSelecting && (dealer.turnManager == null || !dealer.turnManager.IsBattleEnded);
        UpdateSide(player, dealer.deckPosition, dealer.PlayerRaisesRemaining, show);
        UpdateSide(opponent, dealer.enemyDeckPosition, dealer.EnemyRaisesRemaining, show);
    }

    void UpdateSide(Side side, RectTransform deck, int remaining, bool visible)
    {
        if (deck == null) return;
        if (side.Root == null)
        {
            if (!visible) return;
            var deckCanvas = deck.GetComponentInParent<Canvas>(true);
            if (deckCanvas == null) return;
            var root = new GameObject("Raise charges", typeof(RectTransform));
            side.Root = (RectTransform)root.transform;
            PlaceBehindHands(side.Root, deckCanvas.rootCanvas.transform);
            side.Root.anchorMin = side.Root.anchorMax = new Vector2(.5f, .5f);
            side.Root.sizeDelta = Vector2.zero;
            for (int i = 0; i < side.Marks.Length; i++)
            {
                var icon = new GameObject("Raise diamond " + (i + 1), typeof(RectTransform), typeof(RawImage));
                icon.transform.SetParent(side.Root, false);
                var mark = icon.GetComponent<RawImage>();
                mark.rectTransform.anchorMin = mark.rectTransform.anchorMax = new Vector2(.5f, .5f);
                mark.raycastTarget = false;
                side.Marks[i] = mark;
            }
        }

        side.Root.gameObject.SetActive(visible);
        if (!visible)
        {
            side.LastRemaining = -1;
            return;
        }

        bool enemy = side == opponent;
        var canvas = side.Root.GetComponentInParent<Canvas>().rootCanvas;
        Camera camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        var group = (RectTransform)canvas.transform;
        var deckArt = enemy && dealer.enemyDeckImage != null ? dealer.enemyDeckImage.rectTransform : deck;
        var view = OpeningShuffleView.ForDeck(deck);
        Vector3 center = view != null ? view.TopPosition : deckArt.TransformPoint(deckArt.rect.center);
        Vector2 localCenter = group.InverseTransformPoint(center);
        float halfDeck = Mathf.Abs(group.InverseTransformVector(deckArt.TransformVector(Vector3.right * deckArt.rect.width * .5f)).x);
        float rawSize = diamondSize / .60f; // Video diamond occupies 60% of the square canvas.
        float step = diamondSize + horizontalGap;
        float groupWidth = rawSize + (side.Marks.Length - 1) * step;
        float offset = halfDeck + rightGap + groupWidth * .5f;
        float direction = enemy ? -1f : 1f;
        Vector2 deckScreen = RectTransformUtility.WorldToScreenPoint(camera, group.TransformPoint(localCenter));
        float screenScale = Mathf.Abs(RectTransformUtility.WorldToScreenPoint(camera,
            group.TransformPoint(localCenter + Vector2.right)).x - deckScreen.x);
        float needed = (halfDeck + rightGap + groupWidth) * screenScale;
        float preferredSpace = direction > 0 ? Screen.safeArea.xMax - deckScreen.x : deckScreen.x - Screen.safeArea.xMin;
        float oppositeSpace = direction > 0 ? deckScreen.x - Screen.safeArea.xMin : Screen.safeArea.xMax - deckScreen.x;
        if (preferredSpace < needed && oppositeSpace > preferredSpace) direction = -direction;
        Vector2 markCenter = localCenter + Vector2.right * (offset * direction);
        Vector2 screen = RectTransformUtility.WorldToScreenPoint(camera, group.TransformPoint(markCenter));
        float screenHalfWidth = groupWidth * .5f * screenScale;
        if (Screen.safeArea.width > screenHalfWidth * 2 + 4)
            screen.x = Mathf.Clamp(screen.x, Screen.safeArea.xMin + screenHalfWidth + 2f,
                Screen.safeArea.xMax - screenHalfWidth - 2f);
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(group, screen, camera, out Vector2 location))
            side.Root.position = group.TransformPoint(location);

        float now = Time.unscaledTime;
        if (side.LastRemaining < 0 || remaining > side.LastRemaining)
        {
            for (int i = 0; i < side.SpendStarted.Length; i++) side.SpendStarted[i] = float.NegativeInfinity;
        }
        else
        {
            for (int i = remaining; i < side.LastRemaining; i++) side.SpendStarted[i] = now;
        }
        side.LastRemaining = remaining;

        for (int i = 0; i < side.Marks.Length; i++)
        {
            var mark = side.Marks[i];
            mark.rectTransform.sizeDelta = Vector2.one * rawSize;
            mark.rectTransform.anchoredPosition = Vector2.right * ((i - (side.Marks.Length - 1) * .5f) * step);
            bool spent = i >= remaining; // Left-to-right indices: the rightmost is consumed first.
            mark.texture = spent ? spendAtlas : idleAtlas;
            int frame = spent ? SpentFrame(now - side.SpendStarted[i], extinguishDuration) : IdleFrame(now);
            mark.uvRect = FrameUV(frame, !spent);

        }
    }

    void PlaceBehindHands(RectTransform counter, Transform canvasRoot)
    {
        Transform playerHand = dealer.handArea;
        Transform enemyHand = dealer.enemyHandArea;
        Transform hand = playerHand != null ? playerHand : enemyHand;
        Transform parent = canvasRoot;
        if (hand != null && hand.IsChildOf(canvasRoot))
        {
            parent = hand.parent;
            // Both hand branches draw above the counters under their common ancestor.
            while (parent != canvasRoot && enemyHand != null && !enemyHand.IsChildOf(parent))
                parent = parent.parent;
        }

        // Preserve canvas units when the game screen scales its children.
        counter.SetParent(canvasRoot, false);
        if (parent != canvasRoot) counter.SetParent(parent, true);
        foreach (Transform handArea in new[] { playerHand, enemyHand })
        {
            if (handArea == null || handArea == parent || !handArea.IsChildOf(parent)) continue;
            Transform branch = handArea;
            while (branch.parent != parent) branch = branch.parent;
            int handIndex = branch.GetSiblingIndex();
            if (counter.GetSiblingIndex() > handIndex) counter.SetSiblingIndex(handIndex);
        }
    }

    void OnDisable()
    {
        if (player.Root != null) player.Root.gameObject.SetActive(false);
        if (opponent.Root != null) opponent.Root.gameObject.SetActive(false);
    }

    void OnDestroy()
    {
        if (player.Root != null) Destroy(player.Root.gameObject);
        if (opponent.Root != null) Destroy(opponent.Root.gameObject);
    }
}
