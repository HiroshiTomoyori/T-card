using UnityEngine;
using UnityEngine.UI;

// Widths passed to CardGroup are center spans; reserve the complete outer cards too.
public static class HandStandbyLayout
{
    static ResourceManager playerResource;
    static EnemyResourceManager enemyResource;
    static TurnManager turn;
    static readonly Vector3[] corners = new Vector3[4];

    public static float CenterSpan(RectTransform hand, float cardWidth, float configuredSpan,
        bool enemy, float clearance, out float center)
    {
        center = 0f;
        if (hand == null || !Application.isPlaying) return configuredSpan;
        var canvas = hand.GetComponentInParent<Canvas>();
        if (canvas == null) return configuredSpan;
        canvas = canvas.rootCanvas;
        var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        var safe = Screen.safeArea;
        if (safe.width <= 0) safe = new Rect(0, 0, Screen.width, Screen.height);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(hand, safe.center, camera, out var middle);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(hand, new Vector2(safe.xMin, safe.center.y), camera, out var left);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(hand, new Vector2(safe.xMax, safe.center.y), camera, out var right);
        center = middle.x;
        float radius = Mathf.Min(center - left.x, right.x - center);
        if (enemy)
        {
            if (enemyResource == null) enemyResource = Object.FindFirstObjectByType<EnemyResourceManager>();
            var view = enemyResource != null ? enemyResource.EnsureLiquidView() : null;
            Reserve(hand, view != null ? view.transform as RectTransform : enemyResource != null ? enemyResource.enemyResourceText?.rectTransform : null, center, ref radius);
        }
        else
        {
            if (playerResource == null) playerResource = Object.FindFirstObjectByType<ResourceManager>();
            var view = playerResource != null ? playerResource.EnsureLiquidView() : null;
            Reserve(hand, view != null ? view.transform as RectTransform : playerResource != null ? playerResource.resourceText?.rectTransform : null, center, ref radius);
            if (turn == null) turn = Object.FindFirstObjectByType<TurnManager>();
            // The legacy hit rectangle includes large transparent margins.
            var button = turn != null && turn.endTurnButton != null && turn.endTurnButton.targetGraphic != null
                ? turn.endTurnButton.targetGraphic.rectTransform
                : turn != null && turn.endTurnButtonRoot != null ? turn.endTurnButtonRoot.transform as RectTransform : null;
            Reserve(hand, button, center, ref radius);
        }
        float edgeSpan = Mathf.Max(0f, 2f * (radius - Mathf.Max(0f, clearance)));
        return Mathf.Min(Mathf.Max(0f, configuredSpan), Mathf.Max(0f, edgeSpan - cardWidth));
    }

    static void Reserve(RectTransform hand, RectTransform obstacle, float center, ref float radius)
    {
        if (obstacle == null) return;
        obstacle.GetWorldCorners(corners);
        float min = float.PositiveInfinity, max = float.NegativeInfinity;
        foreach (var corner in corners)
        {
            float x = hand.InverseTransformPoint(corner).x;
            min = Mathf.Min(min, x); max = Mathf.Max(max, x);
        }
        // A symmetric band keeps the screen center fixed, whichever side is tighter.
        if (max <= center) radius = Mathf.Min(radius, center - max);
        else if (min >= center) radius = Mathf.Min(radius, min - center);
        else radius = 0f;
    }

    public static void FitEnemy(HandDealer dealer)
    {
        var hand = dealer.enemyHandArea as RectTransform;
        if (hand == null) return;
        var layout = hand.GetComponent<HorizontalLayoutGroup>();
        if (layout == null) return;
        int count = 0;
        foreach (Transform child in hand) if (child.gameObject.activeSelf && child.name == "EnemyHandBack") count++;
        float width = dealer.enemyHandCardSize.x;
        float span = CenterSpan(hand, width, dealer.enemyStandbyMaxWidth, true,
            dealer.enemyStandbyClearance, out float center);
        float pitch = count > 1 ? Mathf.Min(width * dealer.enemyStandbyPitchRatio, span / (count - 1)) : 0f;
        if (Mathf.Abs(center) > .01f) hand.position += hand.TransformVector(Vector3.right * center);
        float spacing = pitch - width;
        if (Mathf.Abs(layout.spacing - spacing) > .01f) layout.spacing = spacing;
        if (layout.childAlignment != TextAnchor.MiddleCenter) layout.childAlignment = TextAnchor.MiddleCenter;
    }
}
