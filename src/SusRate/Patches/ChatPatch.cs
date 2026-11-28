using HarmonyLib;

namespace SusRate.Patches;

/// <summary>
/// "/hr ABC123" in the chat saves the HypeRate ID and connects, "/hr off" forgets it,
/// "/hr" opens the SusRate window. These messages are never sent to the other players.
/// </summary>
[HarmonyPatch(typeof(ChatController), nameof(ChatController.SendChat))]
internal static class ChatPatch
{
    public static bool Prefix(ChatController __instance)
    {
        var field = __instance.freeChatField?.textArea;
        if (field == null) return true;
        var text = (field.text ?? string.Empty).Trim();
        if (!text.StartsWith("/hr", System.StringComparison.OrdinalIgnoreCase)) return true;
        if (text.Length > 3 && text[3] != ' ') return true; // e.g. "/hrm", not ours

        var arg = text.Substring(3).Trim();
        string reply;
        if (arg.Length == 0)
        {
            // Opens the SusRate window (the only way back when the heart badge is switched off).
            field.Clear();
            __instance.Close();
            if (HudManager.InstanceExists) Diag.Run("panel", () => UI.SettingsPanel.Open(HudManager.Instance));
            return false;
        }
        else if (arg.Equals("off", System.StringComparison.OrdinalIgnoreCase))
        {
            SusRatePlugin.DeviceId.Value = string.Empty;
            HypeRateClient.Restart();
            reply = "SusRate: HypeRate ID removed.";
        }
        else if (HypeRateClient.DeviceIdRe.IsMatch(arg))
        {
            SusRatePlugin.DeviceId.Value = arg;
            HypeRateClient.Restart();
            reply = $"SusRate: connecting to HypeRate ID {arg} ...";
        }
        else
        {
            reply = "SusRate: that does not look like a HypeRate ID. Example: /hr abc123";
        }

        __instance.AddChatWarning(reply);
        field.Clear();
        return false;
    }
}
