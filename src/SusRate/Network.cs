using System;
using Hazel;

namespace SusRate;

/// <summary>
/// Shares heart rates between players through one custom RPC on PlayerControl.
/// Players without SusRate ignore the unknown call, so they simply show no heart rate.
/// Never sent on official servers (see <see cref="OnOfficialServer"/>).
/// </summary>
public static class Network
{
    public const byte RpcId = 213;
    private const byte ProtocolVersion = 1;
    private const double SendSeconds = 2.0;

    private static DateTime _nextSend = DateTime.MinValue;
    private static bool _loggedBlocked;

    /// <summary>
    /// True in an online game on Innersloth's own servers. Their anti-cheat kicks anyone who sends an RPC
    /// it does not know, so SusRate only shares on local games and modded/custom servers.
    /// Unknown counts as official: a missed share is better than a kick.
    /// </summary>
    public static bool OnOfficialServer
    {
        get
        {
            var client = AmongUsClient.Instance;
            if (client != null && client.NetworkMode != NetworkModes.OnlineGame) return false;
            try
            {
                var region = ServerManager.Instance != null ? ServerManager.Instance.CurrentRegion : null;
                if (region == null) return true;
                if (region.TranslateName != StringNames.NoTranslation) return true; // built-in regions are translated
                var host = region.PingServer ?? string.Empty;
                return host.EndsWith("among.us", StringComparison.OrdinalIgnoreCase)
                    || host.Contains("innersloth", StringComparison.OrdinalIgnoreCase);
            }
            catch
            {
                return true;
            }
        }
    }

    /// <summary>Called every frame while a HUD exists: keeps the local value and sends it now and then.</summary>
    public static void Tick()
    {
        var local = PlayerControl.LocalPlayer;
        if (local == null) return;

        var bpm = HeartRateSource.Current;
        if (bpm == null) return;

        var now = DateTime.UtcNow;
        if (now < _nextSend) return;
        _nextSend = now.AddSeconds(SendSeconds);

        HeartRateStore.Report(local.PlayerId, bpm.Value);

        if (!SusRatePlugin.ShareHeartRate.Value) return;
        var client = AmongUsClient.Instance;
        if (client == null || !client.AmConnected) return;
        if (OnOfficialServer)
        {
            if (!_loggedBlocked)
            {
                _loggedBlocked = true;
                SusRatePlugin.Logger.LogInfo("Official Innersloth server: not sending the heart rate RPC (its anti-cheat kicks for custom RPCs).");
            }
            return;
        }

        var writer = client.StartRpcImmediately(local.NetId, RpcId, SendOption.None, -1);
        writer.Write(ProtocolVersion);
        writer.WritePacked(bpm.Value);
        client.FinishRpcImmediately(writer);
    }

    /// <summary>Handles an incoming heart rate; returns false for RPCs that are not ours.</summary>
    public static bool Receive(PlayerControl sender, byte callId, MessageReader reader)
    {
        if (callId != RpcId) return false;
        try
        {
            if (reader.ReadByte() != ProtocolVersion) return true;
            var bpm = reader.ReadPackedInt32();
            if (bpm is > 0 and <= 250) HeartRateStore.Report(sender.PlayerId, bpm);
        }
        catch (Exception e)
        {
            SusRatePlugin.Logger.LogWarning($"Ignored a broken heart rate message: {e.Message}");
        }
        return true;
    }
}
