using System;
using System.Collections.Generic;
using UnityEngine;

// Move the UI canvas contents together, including overlay canvases and impact effects.
// A camera transform alone cannot shake Screen Space Overlay UI.
public sealed class AttackScreenShake : IDisposable
{
    struct Entry
    {
        public RectTransform rect;
        public Vector3 position, scale;
    }
    readonly List<Entry> entries = new List<Entry>();
    readonly RectTransform canvas;
    public Vector2 Offset { get; private set; }
    public float Zoom { get; private set; } = 1f;

    public AttackScreenShake(RectTransform canvas)
    {
        this.canvas = canvas;
        foreach (Transform child in canvas)
            if (child is RectTransform rect)
                entries.Add(new Entry { rect = rect, position = rect.localPosition, scale = rect.localScale });
    }

    // x/y: displacement in 720px-wide UI units; z: additional uniform zoom.
    public static Vector3 Sample(AttackMotionSettings s, float age, float attackDirection)
    {
        if (!s.screenShakeEnabled || age < 0f || age >= s.screenShakeDuration) return Vector3.zero;
        float envelope = Mathf.Pow(1f - age / Mathf.Max(.01f, s.screenShakeDuration), s.screenShakeDecay);
        float phase = age * s.screenShakeFrequency;
        return new Vector3(
            s.screenShakeSideways * envelope * Mathf.Sin(phase * 1.554f),
            attackDirection * s.screenShakeStrength * envelope * Mathf.Cos(phase),
            s.screenShakeZoom * envelope);
    }

    public void Apply(Vector3 sample)
    {
        if (canvas == null) return;
        Offset = (Vector2)sample * (canvas.rect.width / 720f);
        Zoom = 1f + Mathf.Max(0f, sample.z);
        Vector3 center = canvas.rect.center;
        foreach (var entry in entries)
        {
            if (entry.rect == null) continue;
            entry.rect.localPosition = center + (entry.position - center) * Zoom + (Vector3)Offset;
            entry.rect.localScale = entry.scale * Zoom;
        }
    }

    public void Dispose()
    {
        foreach (var entry in entries)
        {
            if (entry.rect == null) continue;
            entry.rect.localPosition = entry.position;
            entry.rect.localScale = entry.scale;
        }
        entries.Clear();
        Offset = Vector2.zero;
        Zoom = 1f;
    }
}
