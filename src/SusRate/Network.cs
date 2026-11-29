using System;
using Hazel;

namespace SusRate;

/// <summary>
/// Shares heart rates between players. Main route: the HypeRate lobby topic (<see cref="Lobby"/>), which
/// works on every server. Extra route for players without a HypeRate connection (HypeRate Desktop file
/// only): one custom RPC on PlayerControl, which players without SusRate ignore. The RPC is never sent
/// on official servers (see <see cref="OnOfficialServer"/>).
/// </summary>
public static class Network
{
    public const byte RpcId = 213;
    private const byte ProtocolVersion = 1;
    private const double SendSeconds = 2.0;

    private static DateTime _nextSend = DateTime.MinValue;
    private static int? _rpcDecisionGame;

    private static string RegionName()
    {
        try
        {
            var region = ServerManager.Instance != null ? ServerManager.Instance.CurrentRegion : null;
            return region == null ? "no region" : $"{region.Name} via {region.PingServer}";
        }
        catch
        {
            return "region unknown";
        }
    }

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
        var client = AmongUsClient.Instance;
        if (local == null)
        {
            Lobby.Want(null);
            return;
        }

        var now = DateTime.UtcNow;
        if (now < _nextSend) return;
        _nextSend = now.AddSeconds(SendSeconds);

        SyncLobby(client, local);
        ReportLobbyValues(local);

        var bpm = HeartRateSource.Current;
        if (bpm == null) return;
        HeartRateStore.Report(local.PlayerId, bpm.Value);

        if (!SusRatePlugin.ShareHeartRate.Value) return;
        if (client == null || !client.AmConnected) return;
        // The RPC is only for players without a HypeRate socket; with one, the lobby carries the value.
        if (HypeRateClient.Status == HypeRateClient.State.Connected) return;
        var official = OnOfficialServer;
        if (_rpcDecisionGame != client.GameId)
        {
            // Once per room, so a log shows for every game whether SusRate sent anything through it.
            _rpcDecisionGame = client.GameId;
            SusRatePlugin.Logger.LogInfo(official
                ? $"[rpc] room {client.GameId}: official Innersloth server, not sending the heart rate RPC"
                : $"[rpc] room {client.GameId}: sending the heart rate RPC ({client.NetworkMode}, {RegionName()})");
        }
        if (official) return;

        var writer = client.StartRpcImmediately(local.NetId, RpcId, SendOption.None, -1);
        writer.Write(ProtocolVersion);
        writer.WritePacked(bpm.Value);
        client.FinishRpcImmediately(writer);
    }

    /// <summary>Joins the HypeRate lobby for this game room while connected to both, leaves it otherwise.</summary>
    private static void SyncLobby(AmongUsClient? client, PlayerControl local)
    {
        var key = Lobby.PlayerKey(local.Data);
        if (client == null || !client.AmConnected || client.GameId == 0 || key == null
            || HypeRateClient.Status != HypeRateClient.State.Connected)
        {
            Lobby.Want(null);
            return;
        }
        Lobby.Want(new Lobby.Membership(client.GameId.ToString(), key, SusRatePlugin.ShareHeartRate.Value));
    }

    /// <summary>Feeds the heart rates received through the lobby into the store, matched by player key.</summary>
    private static void ReportLobbyValues(PlayerControl local)
    {
        foreach (var pc in PlayerControl.AllPlayerControls)
        {
            if (pc == null || pc.PlayerId == local.PlayerId) continue;
            var key = Lobby.PlayerKey(pc.Data);
            if (key == null) continue;
            if (Lobby.Get(key) is { } bpm) HeartRateStore.Report(pc.PlayerId, bpm);
        }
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
