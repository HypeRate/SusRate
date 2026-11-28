using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace SusRate;

/// <summary>
/// Shares heart rates through the HypeRate backend instead of the game: every SusRate player joins the
/// topic lobby:&lt;GameId&gt; on the socket HypeRateClient already has open, announces their player key
/// (friend code), and gets the heart rates of everyone else in the same room. Works on every server,
/// official ones included, because nothing extra goes through the game's network.
/// Protocol: HypeRate-2.0 src/server/lobbies.js.
/// </summary>
public static class Lobby
{
    public sealed record Membership(string Code, string Player, bool Share);

    private const double MaxAgeSeconds = 60.0; // devices may only send when the value changes
    private static readonly TimeSpan SyncInterval = TimeSpan.FromMilliseconds(500);

    private static Membership? _wanted;
    private static readonly ConcurrentDictionary<string, (int Bpm, long Ticks)> Values = new();
    private static string? _lastError;

    /// <summary>Main thread: the lobby this client should be in, or null for none.</summary>
    public static void Want(Membership? membership) => Volatile.Write(ref _wanted, membership);

    /// <summary>Fresh heart rate of another player in the lobby, by player key.</summary>
    public static int? Get(string player)
        => Values.TryGetValue(player, out var v) && TimeSpan.FromTicks(DateTime.UtcNow.Ticks - v.Ticks).TotalSeconds <= MaxAgeSeconds
            ? v.Bpm
            : null;

    /// <summary>Background: keeps the socket's lobby membership in line with <see cref="Want"/>.</summary>
    internal static async Task SyncAsync(Func<string, Task> send, CancellationToken ct)
    {
        Membership? joined = null; // a new socket starts outside any lobby
        Values.Clear();
        var refs = 100;
        try
        {
            while (!ct.IsCancellationRequested)
            {
                var want = Volatile.Read(ref _wanted);
                if (want != joined)
                {
                    if (joined != null)
                        await send(Frame(joined.Code, "phx_leave", "{}", ++refs));
                    if (want != null)
                    {
                        var payload = $"{{\"player\":{JsonSerializer.Serialize(want.Player)},\"share\":{(want.Share ? "true" : "false")}}}";
                        await send(Frame(want.Code, "phx_join", payload, ++refs));
                        SusRatePlugin.Logger.LogInfo($"[lobby] joining room {want.Code} (sharing: {want.Share})");
                    }
                    joined = want;
                    Values.Clear();
                }
                await Task.Delay(SyncInterval, ct);
            }
        }
        catch (OperationCanceledException)
        {
        }
    }

    private static string Frame(string code, string ev, string payload, int reference)
        => $"{{\"topic\":\"lobby:{code}\",\"event\":\"{ev}\",\"payload\":{payload},\"ref\":\"{reference}\"}}";

    /// <summary>Background: handles a message on a lobby topic.</summary>
    internal static void Handle(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            if (!root.TryGetProperty("event", out var ev) || !root.TryGetProperty("payload", out var payload)) return;
            switch (ev.GetString())
            {
                case "phx_reply":
                    if (payload.TryGetProperty("status", out var status) && status.GetString() == "error")
                    {
                        var reason = payload.TryGetProperty("response", out var r) ? r.ToString() : "?";
                        if (reason != _lastError) SusRatePlugin.Logger.LogWarning($"[lobby] join refused: {reason}");
                        _lastError = reason;
                    }
                    else if (payload.TryGetProperty("response", out var response) && response.TryGetProperty("members", out var joinedMembers))
                    {
                        ApplyMembers(joinedMembers);
                    }
                    break;
                case "lobby_state":
                    if (payload.TryGetProperty("members", out var members)) ApplyMembers(members);
                    break;
                case "lobby_hr":
                    if (payload.TryGetProperty("player", out var player) && payload.TryGetProperty("hr", out var hr)
                        && hr.ValueKind == JsonValueKind.Number && hr.TryGetInt32(out var bpm))
                        Set(player.GetString(), bpm);
                    break;
            }
        }
        catch (Exception e)
        {
            SusRatePlugin.Logger.LogWarning($"[lobby] ignored a broken message: {e.Message}");
        }
    }

    private static void ApplyMembers(JsonElement members)
    {
        if (members.ValueKind != JsonValueKind.Array) return;
        var present = new HashSet<string>();
        foreach (var m in members.EnumerateArray())
        {
            if (!m.TryGetProperty("player", out var p) || p.GetString() is not { } player) continue;
            present.Add(player);
            if (m.TryGetProperty("hr", out var hr) && hr.ValueKind == JsonValueKind.Number && hr.TryGetInt32(out var bpm))
                Set(player, bpm);
        }
        foreach (var key in Values.Keys)
            if (!present.Contains(key)) Values.TryRemove(key, out _);
    }

    private static void Set(string? player, int bpm)
    {
        if (string.IsNullOrEmpty(player) || bpm is <= 0 or > 250) return;
        Values[player] = (bpm, DateTime.UtcNow.Ticks);
    }

    /// <summary>The key a player is known by in the lobby: friend code, else PUID, else client id.</summary>
    public static string? PlayerKey(NetworkedPlayerInfo? info)
    {
        if (info == null) return null;
        if (!string.IsNullOrEmpty(info.FriendCode)) return info.FriendCode;
        if (!string.IsNullOrEmpty(info.Puid)) return info.Puid;
        return info.ClientId >= 0 ? $"client-{info.ClientId}" : null;
    }
}
