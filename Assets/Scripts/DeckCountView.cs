using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent, DefaultExecutionOrder(650)]
public sealed class DeckCountView : MonoBehaviour
{
    HandDealer dealer;
    Canvas canvas;
    RectTransform root;
    CanvasGroup visibility;
    [SerializeField, Min(.01f)] float fadeInSeconds = .45f;
    float fadeStarted = -1f;
    readonly Text[] labels = new Text[2];
    readonly OpeningShuffleView[] stacks = new OpeningShuffleView[2];
    readonly Vector3[] corners = new Vector3[4];
    float nextStackLookup;
    public static void Ensure(HandDealer owner) {
        var view = owner.GetComponent<DeckCountView>();
        if (view == null) view = owner.gameObject.AddComponent<DeckCountView>();
        view.dealer = owner;
    }
    void LateUpdate()
    {
        if (dealer == null) dealer = GetComponent<HandDealer>();
        bool visible = GameUISettings.ShowDeckCount && dealer != null && dealer.isActiveAndEnabled && dealer.OpeningHandConfirmed;
        if (!visible) { Hide(); return; }
        if (canvas == null && dealer.handArea != null) canvas = dealer.handArea.GetComponentInParent<Canvas>()?.rootCanvas;
        if (canvas == null) return;
        if (root == null) Build();
        PlaceBehindHands();
        if (fadeStarted < 0f) fadeStarted = Time.unscaledTime;
        visibility.alpha = Mathf.SmoothStep(0f, 1f, (Time.unscaledTime - fadeStarted) / fadeInSeconds);
        root.gameObject.SetActive(true);
        if (Time.unscaledTime >= nextStackLookup) {
            stacks[0] = OpeningShuffleView.ForDeck(dealer.deckPosition);
            stacks[1] = OpeningShuffleView.ForDeck(dealer.enemyDeckPosition);
            nextStackLookup = Time.unscaledTime + 1f;
        }
        for (int i = 0; i < 2; i++) {
            var deck = i == 0 ? dealer.deckPosition : dealer.enemyDeckPosition;
            var face = stacks[i] != null ? stacks[i].TopCardRect : deck;
            var label = labels[i];
            bool show = deck != null && deck.gameObject.activeInHierarchy && face != null;
            label.gameObject.SetActive(show); if (!show) continue;
            face.GetWorldCorners(corners);
            Vector3 low = root.InverseTransformPoint(corners[0]), high = root.InverseTransformPoint(corners[2]);
            var size = new Vector2(Mathf.Abs(high.x-low.x), Mathf.Abs(high.y-low.y));
            var rect = label.rectTransform;
            rect.anchoredPosition = root.InverseTransformPoint(face.TransformPoint(face.rect.center));
            rect.sizeDelta = new Vector2(Mathf.Max(40, size.x), Mathf.Max(36, size.y * .55f));
            label.fontSize = Mathf.Clamp(Mathf.RoundToInt(size.y * .32f), 18, 36);
            string count = dealer.RemainingDeckCount(i == 1).ToString();
            if (label.text != count) label.text = count;
        }
    }
    void Build()
    {
        var go = new GameObject("Deck counts - direct numbers", typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup));
        go.layer = canvas.gameObject.layer; root = (RectTransform)go.transform; root.SetParent(canvas.transform, false);
        root.anchorMin = Vector2.zero; root.anchorMax = Vector2.one; root.offsetMin = root.offsetMax = Vector2.zero;
        visibility = go.GetComponent<CanvasGroup>(); visibility.alpha = 0f;
        visibility.interactable = visibility.blocksRaycasts = false;
        // Inherit the match canvas order; sibling placement keeps numbers above
        // the deck artwork but below the hand, including cards lifted for dragging.
        var overlay = go.GetComponent<Canvas>(); overlay.overrideSorting = false;
        overlay.sortingLayerID = canvas.sortingLayerID; overlay.sortingOrder = canvas.sortingOrder;
        var font = Resources.Load<Font>("TCardResource/Lora-Regular") ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        for (int i = 0; i < 2; i++) {
            var item = new GameObject(i == 0 ? "Player deck count" : "Enemy deck count", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            item.layer = go.layer; item.transform.SetParent(root, false);
            var rect = (RectTransform)item.transform; rect.anchorMin = rect.anchorMax = Vector2.one * .5f;
            var label = item.GetComponent<Text>(); label.font = font; label.color = Color.black;
            label.alignment = TextAnchor.MiddleCenter; label.raycastTarget = false;
            label.horizontalOverflow = HorizontalWrapMode.Overflow; label.verticalOverflow = VerticalWrapMode.Overflow;
            item.AddComponent<MenuLetterGlow>(); labels[i] = label;
        }
    }
    void PlaceBehindHands()
    {
        Transform common = dealer.handArea != null ? dealer.handArea.parent : canvas.transform;
        foreach (var zone in new[] { dealer.enemyHandArea, dealer.deckPosition, dealer.enemyDeckPosition }) {
            if (zone == null) continue;
            while (common != null && zone != common && !zone.IsChildOf(common)) common = common.parent;
        }
        if (common == null) common = canvas.transform;
        if (root.parent != common) {
            root.SetParent(common, false); root.anchorMin = Vector2.zero; root.anchorMax = Vector2.one;
            root.offsetMin = root.offsetMax = Vector2.zero;
        }
        int before = common.childCount;
        foreach (var hand in new[] { dealer.handArea, dealer.enemyHandArea }) {
            if (hand == null || hand == common) continue;
            Transform branch = hand;
            while (branch.parent != common && branch.parent != null) branch = branch.parent;
            if (branch.parent == common) before = Mathf.Min(before, branch.GetSiblingIndex());
        }
        int current = root.GetSiblingIndex();
        if (current < before) before--;
        if (current != before) root.SetSiblingIndex(before);
    }
    void Hide() { fadeStarted = -1f; if (visibility != null) visibility.alpha = 0f; if (root != null) root.gameObject.SetActive(false); }
    void OnDisable() => Hide();
    void OnDestroy() { if (root != null) Destroy(root.gameObject); }
}
