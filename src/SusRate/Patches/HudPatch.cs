using HarmonyLib;
using SusRate.UI;
using UnityEngine;

namespace SusRate.Patches;

/// <summary>Drives SusRate every frame while a HUD exists (lobby, game, meetings).</summary>
[HarmonyPatch(typeof(HudManager), nameof(HudManager.Update))]
internal static class HudPatch
{
    private static bool _autoOpened;
    private static float _lobbySince = -1f;

    public static void Postfix(HudManager __instance)
    {
        Network.Tick();
        HeartBadge.Update(__instance);
        SettingsPanel.Update(__instance);
        AutoOpenOnce(__instance);
    }

    /// <summary>First time in a lobby without any heart rate source: open the panel by itself.</summary>
    private static void AutoOpenOnce(HudManager hud)
    {
        if (_autoOpened || LobbyBehaviour.Instance == null)
        {
            _lobbySince = -1f;
            return;
        }
        if (_lobbySince < 0) _lobbySince = Time.time;
        if (Time.time - _lobbySince < 2.5f) return;

        _autoOpened = true;
        if (SusRatePlugin.DeviceId.Value.Length == 0 && !HeartRateSource.HasFile && !SettingsPanel.IsOpen)
            SettingsPanel.Open(hud);
    }
}
