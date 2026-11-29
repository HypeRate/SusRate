using System.Collections.Generic;
using HarmonyLib;
using SusRate.UI;
using TMPro;
using UnityEngine;

namespace SusRate.Patches;

/// <summary>
/// The lie detector, drawn right on each name plate in the meeting: above the name a heart beating at
/// that player's real BPM, the number in the same outlined style as the name, and a thin polygraph trace
/// of the last 20 seconds. A spike (+15 BPM in ten seconds) turns number and trace red and puts a soft,
/// pulsing red glow around the whole plate.
/// </summary>
[HarmonyPatch(typeof(MeetingHud), nameof(MeetingHud.Update))]
internal static class MeetingPatch
{
    private const string RootName = "SusRateDetector";
    private const float RowOffset = 0.95f; // lines above the name's centre (the plate's top edge is ~1.4 lines up)

    private sealed class Detector
    {
        public Transform Root = null!;
        public SpriteRenderer Heart = null!;
        public TextMeshPro Text = null!;
        public SpriteRenderer Trace = null!;
        public Sprite TraceSprite = null!;
        public SpriteRenderer? Glow;
        public float HeartSize;
        public float Phase;
        public int Version = -1;
        public bool Alarm;
    }

    private static readonly Dictionary<byte, Detector> Detectors = new();
    private static System.IntPtr _meeting;

    public static void Postfix(MeetingHud __instance)
    {
        if (__instance.playerStates == null) return;
        // Compare native pointers: the managed wrapper may differ between calls for the same object.
        if (_meeting != __instance.Pointer)
        {
            Reset();
            _meeting = __instance.Pointer; // new meeting, new vote areas
        }

        foreach (var area in __instance.playerStates)
        {
            if (area == null || area.NameText == null) continue;
            var id = area.PlayerId;
            Diag.Run("meeting", () =>
            {
                if (!Detectors.TryGetValue(id, out var d) || d.Root == null) Detectors[id] = d = Build(area);
                Animate(d, id);
            });
        }
    }

    public static void Reset()
    {
        // The trace textures are kept across scenes (HideAndDontSave), so free them explicitly.
        foreach (var d in Detectors.Values)
        {
            if (d.TraceSprite == null) continue;
            Object.Destroy(d.TraceSprite.texture);
            Object.Destroy(d.TraceSprite);
        }
        Detectors.Clear();
        _meeting = System.IntPtr.Zero;
    }

    private static void Animate(Detector d, byte id)
    {
        var bpm = HeartRateStore.Get(id);
        var alarm = bpm != null && HeartRateStore.IsSpiking(id);

        d.Phase += Time.deltaTime * (bpm ?? 0) / 60f;
        d.Heart.sprite = bpm != null ? Sprites.Heart : Sprites.HeartGrey;
        var grow = bpm == null ? 1f : (alarm ? 1.2f : 1f) * (1f + (alarm ? 0.2f : 0.14f) * UiKit.Beat(d.Phase));
        UiKit.SetSize(d.Heart, d.HeartSize * grow);

        d.Text.text = bpm == null
            ? "<color=#9AA0A8>--</color>"
            : alarm
                ? $"<color=#FF4D6D>{bpm}<size=58%> BPM</size></color>"
                : $"{bpm}<size=58%> BPM</size>";

        // Redraw the trace only when a new value came in or the alarm state flipped.
        var version = HeartRateStore.Version(id);
        if (version != d.Version || alarm != d.Alarm)
        {
            d.Version = version;
            Sprites.DrawTrace(d.TraceSprite, HeartRateStore.History(id), alarm);
        }
        d.Trace.gameObject.SetActive(bpm != null);
        d.Alarm = alarm;

        if (d.Glow != null)
        {
            d.Glow.gameObject.SetActive(alarm);
            if (alarm) d.Glow.color = new Color(1, 1, 1, 0.775f + 0.225f * Mathf.Sin(Time.time * Mathf.PI * 2f)); // pulses once a second
        }
    }

    private static Detector Build(PlayerVoteArea area)
    {
        var name = area.NameText;
        var parent = name.transform.parent;
        var old = parent.Find(RootName);
        if (old != null) Object.Destroy(old.gameObject);

        // Work in the name's own space: one line above the name, starting at the name's left edge.
        // Above, not below: when the votes are revealed the game puts the voters' icons in the row under
        // the name.
        var root = new GameObject(RootName);
        root.layer = name.gameObject.layer;
        root.transform.SetParent(parent, false);
        root.transform.localScale = name.transform.localScale;
        var line = name.fontSize / 10f;
        root.transform.localPosition = name.transform.localPosition + new Vector3(0, line * RowOffset * name.transform.localScale.y, -0.01f);
        var t = root.transform;

        var rect = name.rectTransform.rect;
        var x0 = rect.xMin;
        var order = name.sortingOrder + 1;
        var layer = name.sortingLayerID;
        var d = new Detector { Root = t, HeartSize = line * 0.78f };

        d.Heart = Sprite("Heart", t, Sprites.HeartGrey, x0 + line * 0.42f, 0, layer, order);
        UiKit.SetSize(d.Heart, d.HeartSize);

        var textGo = new GameObject("Bpm");
        textGo.layer = root.layer;
        textGo.transform.SetParent(t, false);
        textGo.transform.localPosition = new Vector3(x0 + line * 0.92f, 0, -0.01f);
        var text = textGo.AddComponent<TextMeshPro>();
        text.font = name.font;
        text.fontSharedMaterial = name.fontSharedMaterial; // same outline as the name
        text.fontSize = name.fontSize * 0.82f;
        text.enableAutoSizing = false;
        text.alignment = TextAlignmentOptions.Left;
        text.enableWordWrapping = false;
        text.color = Color.white;
        text.sortingLayerID = layer;
        text.sortingOrder = order;
        text.rectTransform.pivot = new Vector2(0f, 0.5f);
        text.rectTransform.sizeDelta = new Vector2(rect.width * 0.5f, line);
        d.Text = text;

        // Thin trace right of the number, no background: it is drawn on the plate itself. It ends well
        // before the plate's top-right corner, where the game shows the "voted" and reporter icons.
        var traceSprite = Sprites.NewTrace(200, 40);
        d.TraceSprite = traceSprite;
        d.Trace = Sprite("Trace", t, traceSprite, rect.xMin + rect.width * 0.62f, 0, layer, order);
        var traceWidth = rect.width * 0.32f;
        d.Trace.transform.localScale = new Vector3(traceWidth / 2f, line * 0.72f / 0.4f, 1f); // sprite is 2 × 0.4 units

        d.Glow = BuildGlow(area);
        return d;
    }

    private static SpriteRenderer Sprite(string name, Transform parent, Sprite sprite, float x, float y, int layer, int order)
    {
        var go = new GameObject(name);
        go.layer = parent.gameObject.layer;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(x, y, -0.01f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingLayerID = layer;
        sr.sortingOrder = order;
        return sr;
    }

    /// <summary>A soft red glow sized to the plate's background, just behind it.</summary>
    private static SpriteRenderer? BuildGlow(PlayerVoteArea area)
    {
        var bg = area.Background;
        if (bg == null) return null;
        var go = new GameObject("SusRateGlow");
        go.layer = bg.gameObject.layer;
        go.transform.SetParent(area.transform, false);
        var b = bg.bounds;
        go.transform.position = new Vector3(b.center.x, b.center.y, bg.transform.position.z + 0.01f);

        var scale = area.transform.lossyScale;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = Sprites.GlowRed;
        sr.drawMode = SpriteDrawMode.Sliced;
        const float pad = 0.22f; // world units around the plate
        sr.size = new Vector2((b.size.x + 2 * pad) / scale.x, (b.size.y + 2 * pad) / scale.y);
        sr.sortingLayerID = bg.sortingLayerID;
        sr.sortingOrder = bg.sortingOrder - 1;
        go.SetActive(false);
        return sr;
    }
}
