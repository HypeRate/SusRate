using HarmonyLib;

namespace SusRate.Patches;

/// <summary>Forget other players' heart rates when leaving a lobby.</summary>
[HarmonyPatch(typeof(AmongUsClient), nameof(AmongUsClient.OnGameEnd))]
internal static class GameEndPatch
{
    public static void Postfix()
    {
        HeartRateStore.Clear();
        MeetingPatch.Reset();
    }
}
