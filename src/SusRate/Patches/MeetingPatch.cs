using System.Collections.Generic;
using HarmonyLib;
using SusRate.UI;
using TMPro;
using UnityEngine;

namespace SusRate.Patches;

/// <summary>
/// The lie detector: under every name in the meeting a plaque in the heart-badge style with a heart
/// beating at that player's real BPM, the number and a live polygraph trace of the last 20 seconds.
/// A spike (+15 BPM in ten seconds) turns the plaque red, the trace yellow, and makes it tremble.
/// </summary>
[HarmonyPatch(typeof(MeetingHud), nameof(MeetingHud.Update))]
internal static class MeetingPatch
{
    private const string PlaqueName = "SusRatePlaque";

    // The plaque is designed in its own units (like the HUD badge) and scaled to the name's line height.
    private const float PlaqueW = 3.05f;
    private const float PlaqueH = 0.62f;

    private sealed class Plaque
    {
        public Transform Root = null!;
        public SpriteRenderer Bg = null!;
        public SpriteRenderer Heart = null!;
        public SpriteRenderer Trace = null!;
        public Sprite TraceSprite = null!;
        public TextMeshPro Text = null!;
        public Vector3 Home;
        public float Phase;
        public int Version = -1;
        public bool Alarm;
    }

    private static readonly Dictionary<byte, Plaque> Plaques = new();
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
            if (!Plaques.TryGetValue(id, out var p) || p.Root == null) Plaques[id] = p = Build(area);
            Animate(p, id);
        }
    }

    public static void Reset()
    {
        // The trace textures are kept across scenes (HideAndDontSave), so free them explicitly.
        foreach (var p in Plaques.Values)
        {
            if (p.TraceSprite == null) continue;
            Object.Destroy(p.TraceSprite.texture);
            Object.Destroy(p.TraceSprite);
        }
        Plaques.Clear();
        _meeting = System.IntPtr.Zero;
    }

    private static void Animate(Plaque p, byte id)
    {
        var bpm = HeartRateStore.Get(id);
        var alarm = bpm != null && HeartRateStore.IsSpiking(id);

        // Heart beats at the player's BPM; a grey, still heart when there is none.
        p.Phase += Time.deltaTime * (bpm ?? 0) / 60f;
        p.Heart.sprite = bpm != null ? Sprites.Heart : Sprites.HeartGrey;
        UiKit.SetSize(p.Heart, 0.48f * (bpm != null ? 1f + (alarm ? 0.24f : 0.15f) * UiKit.Beat(p.Phase) : 1f));

        p.Text.text = bpm == null
            ? "<color=#9AA0A8><size=80%>NO DATA</size></color>"
            : alarm ? $"<b>{bpm}</b><size=55%> BPM</size><color=#FFD23F><b>!</b></color>" : $"<b>{bpm}</b><size=55%> BPM</size>";

        // Redraw the trace only when a new value came in or the alarm state flipped.
        var version = HeartRateStore.Version(id);
        if (version != p.Version || alarm != p.Alarm)
        {
            p.Version = version;
            Sprites.DrawTrace(p.TraceSprite, HeartRateStore.History(id), alarm);
        }
        p.Trace.gameObject.SetActive(bpm != null);

        if (alarm != p.Alarm) p.Bg.sprite = alarm ? Sprites.BadgeAlarm : Sprites.Badge;
        p.Alarm = alarm;

        // Tremble while alarmed, like a needle jumping on paper.
        p.Root.localPosition = alarm
            ? p.Home + new Vector3(Mathf.Sin(Time.time * 47f), Mathf.Sin(Time.time * 61f + 1f), 0) * 0.012f
            : p.Home;
    }

    private static Plaque Build(PlayerVoteArea area)
    {
        var name = area.NameText;
        var parent = name.transform.parent;
        var old = parent.Find(PlaqueName);
        if (old != null) Object.Destroy(old.gameObject);

        // Size: plaque height ≈ one name line, placed one line below the name, left edge on the name's left edge.
        var lineHeight = name.fontSize / 10f * name.transform.localScale.y;
        var scale = lineHeight * 1.1f / PlaqueH;
        var rect = name.rectTransform.rect;
        var nameLeft = name.transform.localPosition.x + rect.xMin * name.transform.localScale.x;
        var home = new Vector3(nameLeft + PlaqueW * scale / 2, name.transform.localPosition.y - lineHeight * 1.12f,
            name.transform.localPosition.z - 0.01f);

        var root = new GameObject(PlaqueName);
        root.layer = name.gameObject.layer;
        root.transform.SetParent(parent, false);
        root.transform.localPosition = home;
        root.transform.localScale = Vector3.one * scale;
        var t = root.transform;
        var order = name.sortingOrder + 1 - UiKit.BaseOrder; // UiKit adds BaseOrder

        var p = new Plaque { Root = t, Home = home };
        p.Bg = UiKit.Sliced("Background", t, Sprites.Badge, 0, 0, PlaqueW, PlaqueH, order);
        p.Heart = UiKit.Icon("Heart", t, Sprites.HeartGrey, -PlaqueW / 2 + 0.34f, 0.01f, 0.48f, order + 2);
        p.Text = UiKit.Text("Bpm", t, -PlaqueW / 2 + 0.64f, 0.02f, 2.9f, TextAlignmentOptions.Left, Color.white, true, order + 2, 1.1f);
        p.Text.font = name.font;

        // Polygraph strip on the right side of the plaque.
        var trace = UiKit.Child("Trace", t, PlaqueW / 2 - 0.66f, 0f, -0.015f).AddComponent<SpriteRenderer>();
        trace.sprite = Sprites.NewTrace(132, 52);
        p.TraceSprite = trace.sprite;
        trace.sortingOrder = UiKit.BaseOrder + order + 1;
        UiKit.SetSize(trace, 1.08f);
        p.Trace = trace;
        return p;
    }
}
