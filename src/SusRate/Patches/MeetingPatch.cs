using HarmonyLib;
using TMPro;
using UnityEngine;

namespace SusRate.Patches;

/// <summary>The lie detector: every player's heart rate under their name in the meeting.</summary>
[HarmonyPatch(typeof(MeetingHud), nameof(MeetingHud.Update))]
internal static class MeetingPatch
{
    private const string LabelName = "SusRateBpm";

    public static void Postfix(MeetingHud __instance)
    {
        if (__instance.playerStates == null) return;
        foreach (var area in __instance.playerStates)
        {
            if (area == null || area.NameText == null) continue;
            var label = LabelFor(area);
            var id = area.PlayerId;
            label.text = Format.Bpm(HeartRateStore.Get(id), HeartRateStore.IsSpiking(id));
        }
    }

    private static TextMeshPro LabelFor(PlayerVoteArea area)
    {
        var name = area.NameText;
        var parent = name.transform.parent;
        var existing = parent.Find(LabelName);
        if (existing != null) return existing.GetComponent<TextMeshPro>();

        var label = Object.Instantiate(name, parent);
        label.name = LabelName;
        label.transform.localPosition = name.transform.localPosition + new Vector3(0f, -0.23f, 0f);
        label.enableAutoSizing = false;
        label.fontSize = name.fontSize * 0.7f;
        label.color = Color.white;
        return label;
    }
}
