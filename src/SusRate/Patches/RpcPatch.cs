using Hazel;
using HarmonyLib;

namespace SusRate.Patches;

[HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.HandleRpc))]
internal static class RpcPatch
{
    // Returning false skips the game's own handler for our call id only.
    public static bool Prefix(PlayerControl __instance, byte callId, MessageReader reader)
        => !Network.Receive(__instance, callId, reader);
}
