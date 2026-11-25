using System.Collections.Generic;
using HarmonyLib;
using SusRate.UI;
using TMPro;
using UnityEngine;

namespace SusRate.Patches;

/// <summary>
/// The lie detector: under every name in the meeting a small heart beating at that player's real BPM,
/// next to the number. A spike (+15 BPM in ten seconds) turns it red and bold.
/// </summary>
[HarmonyPatch(typeof(MeetingHud), nameof(MeetingHud.Update))]
internal static class MeetingPatch
{
    private const string LabelName = "SusRateBpm";
    private static readonly Dictionary<byte, float> Phases = new();

    public static void Postfix(MeetingHud __instance)
    {
        if (__instance.playerStates == null) return;
        foreach (var area in __instance.playerStates)
        {
            if (area == null || area.NameText == null) continue;
            var (heart, label) = LabelFor(area);
            var id = area.PlayerId;
            var bpm = HeartRateStore.Get(id);
            var spiking = HeartRateStore.IsSpiking(id);

            Phases.TryGetValue(id, out var phase);
            phase += Time.deltaTime * (bpm ?? 0) / 60f;
            Phases[id] = phase;

            var nameSize = area.NameText.fontSize;
            var baseSize = nameSize / 10f * 0.62f;
            heart.sprite = bpm != null ? Sprites.Heart : Sprites.HeartGrey;
            UiKit.SetSize(heart, baseSize * (bpm != null ? 1f + 0.16f * UiKit.Beat(phase) : 1f));

            label.text = bpm == null
                ? "<color=#8A8F98>--</color>"
                : spiking ? $"<color=#FF4D6D><b>{bpm} BPM!</b></color>" : $"<b>{bpm}</b><size=70%> BPM</size>";
        }
    }

    public static void Reset() => Phases.Clear();

    private static (SpriteRenderer Heart, TextMeshPro Label) LabelFor(PlayerVoteArea area)
    {
        var name = area.NameText;
        var parent = name.transform.parent;
        var existing = parent.Find(LabelName);
        if (existing != null)
            return (existing.Find("Heart").GetComponent<SpriteRenderer>(), existing.Find("Text").GetComponent<TextMeshPro>());

        // Container sits where the name is, in the name's own scale, one line lower.
        var container = new GameObject(LabelName);
        container.layer = name.gameObject.layer;
        container.transform.SetParent(parent, false);
        container.transform.localScale = name.transform.localScale;
        var lineHeight = name.fontSize / 10f;
        container.transform.localPosition = name.transform.localPosition + new Vector3(0, -lineHeight * 0.95f * name.transform.localScale.y, 0);

        // Names are left-aligned: start at the left edge of the name's text box.
        var rect = name.rectTransform.rect;
        var startX = rect.xMin;
        var order = name.sortingOrder + 1;

        var heartGo = new GameObject("Heart");
        heartGo.layer = name.gameObject.layer;
        heartGo.transform.SetParent(container.transform, false);
        heartGo.transform.localPosition = new Vector3(startX + lineHeight * 0.35f, 0, -0.01f);
        var heart = heartGo.AddComponent<SpriteRenderer>();
        heart.sprite = Sprites.HeartGrey;
        heart.sortingOrder = order;
        UiKit.SetSize(heart, lineHeight * 0.62f);

        var textGo = new GameObject("Text");
        textGo.layer = name.gameObject.layer;
        textGo.transform.SetParent(container.transform, false);
        textGo.transform.localPosition = new Vector3(startX + lineHeight * 0.78f, 0, -0.01f);
        var label = textGo.AddComponent<TextMeshPro>();
        label.font = name.font;
        label.fontSharedMaterial = name.fontSharedMaterial;
        label.fontSize = name.fontSize * 0.72f;
        label.enableAutoSizing = false;
        label.alignment = TextAlignmentOptions.Left;
        label.enableWordWrapping = false;
        label.color = Color.white;
        label.sortingOrder = order;
        label.rectTransform.pivot = new Vector2(0f, 0.5f);
        label.rectTransform.sizeDelta = new Vector2(rect.width, lineHeight);
        return (heart, label);
    }
}
