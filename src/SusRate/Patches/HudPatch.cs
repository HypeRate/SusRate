using HarmonyLib;

namespace SusRate.Patches;

[HarmonyPatch(typeof(HudManager), nameof(HudManager.Update))]
internal static class HudPatch
{
    public static void Postfix() => Network.Tick();
}

/// <summary>Adds the local heart rate under the ping in the top corner.</summary>
[HarmonyPatch(typeof(PingTracker), nameof(PingTracker.Update))]
internal static class PingTrackerPatch
{
    public static void Postfix(PingTracker __instance)
    {
        if (!SusRatePlugin.ShowInHud.Value) return;
        var local = PlayerControl.LocalPlayer;
        var bpm = HeartRateSource.Current;
        var line = bpm == null
            ? $"<color={Format.Grey}>{Status.Hint()}</color>"
            : Format.Bpm(bpm, local != null && HeartRateStore.IsSpiking(local.PlayerId))
              + (local != null ? Format.Trend(HeartRateStore.Trend(local.PlayerId)) : string.Empty);
        __instance.text.text += "\n" + line;
    }
}
