using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public static class KingWallAdditionPresentation
{
    static readonly Dictionary<string, Texture2D> atlases = new Dictionary<string, Texture2D>();
    public static IEnumerator PlayLanding(RectTransform card, KingWallAdditionSettings settings)
    {
        if (card == null) yield break;
        var canvas = card.GetComponentInParent<Canvas>();
        if (canvas == null) yield break;
        canvas = canvas.rootCanvas;
        var parent = (RectTransform)canvas.transform;
        var go = new GameObject("King wall landing - AE glow particles ripple", typeof(RectTransform), typeof(Canvas), typeof(CanvasRenderer), typeof(RawImage));
        go.layer = card.gameObject.layer;
        go.transform.SetParent(parent, false);
        var overlay = go.GetComponent<Canvas>();
        overlay.overrideSorting = true;
        overlay.sortingLayerID = canvas.sortingLayerID;
        var cardCanvas = card.GetComponent<Canvas>();
        overlay.sortingOrder = Mathf.Min(32760, Mathf.Max(canvas.sortingOrder + settings.sortingOffset, cardCanvas != null ? cardCanvas.sortingOrder + 1 : 0));
        var image = go.GetComponent<RawImage>();
        image.raycastTarget = false;
        var wave=SharedIvoryRipple.Create(go.transform);
        var rt = (RectTransform)go.transform;
        var corners = new Vector3[4];
        float age = 0f, duration = settings.frameCount / Mathf.Max(1f, settings.frameRate);
        int previous = -1;
        try
        {
            while (card != null && age < duration)
            {
                card.GetWorldCorners(corners);
                var a = parent.InverseTransformPoint(corners[0]);
                var b = parent.InverseTransformPoint(corners[2]);
                float width = Mathf.Abs(b.x - a.x);
                rt.localPosition = (a + b) * .5f + (Vector3)settings.effectOffset;
                rt.localRotation = Quaternion.identity;
                rt.localScale = Vector3.one;
                rt.sizeDelta = (Vector2)settings.frameSize * (width / 130f) * settings.effectScale;
                wave.Sample(age/SharedIvoryRipple.Duration,Vector2.one*(310f*width/130f)*settings.effectScale,1,new Color(1,.98f,.86f));
                image.color = new Color(settings.tint.r * settings.brightness, settings.tint.g * settings.brightness, settings.tint.b * settings.brightness, settings.tint.a);
                int frame = Mathf.Min(settings.frameCount - 1, Mathf.FloorToInt(age * settings.frameRate));
                if (frame != previous)
                {
                    previous = frame;
                    string path = settings.atlasPrefix + (frame / 16).ToString("00");
                    if (!atlases.TryGetValue(path, out var texture) || texture == null)
                    {
                        texture = Resources.Load<Texture2D>(path);
                        if (texture != null) atlases[path] = texture;
                    }
                    if (texture == null) { Debug.LogWarning("King wall landing atlas missing: " + path); yield break; }
                    int tile = frame % 16;
                    image.texture = texture;
                    image.uvRect = new Rect(
                        (tile % 4 * settings.tileSize.x + settings.frameInset.x) / (float)texture.width,
                        1f - (tile / 4 * settings.tileSize.y + settings.frameInset.y + settings.frameSize.y) / (float)texture.height,
                        settings.frameSize.x / (float)texture.width, settings.frameSize.y / (float)texture.height);
                }
                yield return null;
                age += Time.unscaledDeltaTime * Mathf.Max(.05f, settings.speed) * Mathf.Max(.05f, settings.effectSpeed);
            }
        }
        finally { if (go != null) { go.SetActive(false); Object.Destroy(go); } }
    }
}

// The deal/landing canvases must stay above the deck but below both hands.
// Preserve all existing hand canvas settings and restore them even if the wall is disabled.
public sealed class KingWallHandLayer : MonoBehaviour, System.IDisposable
{
    struct SavedCanvas
    {
        public Canvas canvas;
        public bool sorting;
        public int order, layer;
    }
    readonly List<SavedCanvas> saved = new List<SavedCanvas>();
    readonly List<Canvas> added = new List<Canvas>();
    bool restored;
    public bool IsActive => !restored;

    public static KingWallHandLayer Begin(RectTransform wall, KingWallAdditionSettings settings)
    {
        var scope = wall.gameObject.AddComponent<KingWallHandLayer>();
        var root = wall.GetComponentInParent<Canvas>().rootCanvas;
        int above = Mathf.Min(32760, root.sortingOrder + settings.sortingOffset);
        foreach (var canvas in wall.GetComponentsInChildren<Canvas>(true))
            above = Mathf.Max(above, Mathf.Min(32760, canvas.sortingOrder + 1));
        int handOrder = Mathf.Min(32767, above + 1);
        var dealer = wall.transform.root.GetComponentInChildren<HandDealer>(true);
        if (dealer == null) return scope;
        foreach (var hand in new[] { dealer.handArea, dealer.enemyHandArea })
        {
            if (hand == null) continue;
            if (hand.GetComponent<Canvas>() == null) scope.added.Add(hand.gameObject.AddComponent<Canvas>());
            foreach (var canvas in hand.GetComponentsInChildren<Canvas>(true))
            {
                if (!scope.added.Contains(canvas)) scope.saved.Add(new SavedCanvas {
                    canvas = canvas, sorting = canvas.overrideSorting, order = canvas.sortingOrder, layer = canvas.sortingLayerID });
                canvas.overrideSorting = true;
                canvas.sortingLayerID = root.sortingLayerID;
                canvas.sortingOrder = Mathf.Max(handOrder, canvas.sortingOrder);
            }
        }
        return scope;
    }

    void Restore()
    {
        if (restored) return;
        restored = true;
        foreach (var state in saved) if (state.canvas != null)
        {
            state.canvas.overrideSorting = state.sorting;
            state.canvas.sortingOrder = state.order;
            state.canvas.sortingLayerID = state.layer;
        }
        foreach (var canvas in added) if (canvas != null)
        {
            canvas.overrideSorting = false;
            if (Application.isPlaying) Destroy(canvas); else DestroyImmediate(canvas);
        }
    }
    public void Dispose() { Restore(); if (this != null) Destroy(this); }
    void OnDisable() { Restore(); }
    void OnDestroy() { Restore(); }
}
