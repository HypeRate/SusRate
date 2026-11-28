using System;
using System.Linq;
using System.Net.WebSockets;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace SusRate;

/// <summary>
/// Receives the local player's heart rate straight from the HypeRate backend
/// (wss://app.hyperate.io/ws/&lt;deviceId&gt;, channel hr:&lt;deviceId&gt;), no HypeRate Desktop needed.
/// Runs on a background task and reconnects on its own.
/// </summary>
public static class HypeRateClient
{
    public enum State { NoDeviceId, NoApiKey, Connecting, Connected, Rejected, Reconnecting }

    private const string Host = "wss://app.hyperate.io/ws/";
    private const double MaxAgeSeconds = 60.0; // HypeRate may only send when the value changes
    private static readonly TimeSpan HeartbeatInterval = TimeSpan.FromSeconds(15);

    private static readonly Regex HrRe = new("\"hr\"\\s*:\\s*(\\d+)", RegexOptions.Compiled);
    private static readonly Regex EventRe = new("\"event\"\\s*:\\s*\"([^\"]+)\"", RegexOptions.Compiled);
    private static readonly Regex StatusRe = new("\"status\"\\s*:\\s*\"([^\"]+)\"", RegexOptions.Compiled);
    private static readonly Regex LobbyTopicRe = new("\"topic\"\\s*:\\s*\"lobby:", RegexOptions.Compiled);
    private static readonly SemaphoreSlim SendLock = new(1, 1); // ClientWebSocket allows one send at a time
    public static readonly Regex DeviceIdRe = new("^[A-Za-z0-9_-]{2,32}$", RegexOptions.Compiled);

    private static CancellationTokenSource? _cts;
    private static int _bpm;
    private static long _updatedTicks;

    public static State Status { get; private set; } = State.NoDeviceId;

    public static int? Current
    {
        get
        {
            var bpm = Volatile.Read(ref _bpm);
            var age = TimeSpan.FromTicks(DateTime.UtcNow.Ticks - Interlocked.Read(ref _updatedTicks));
            return bpm > 0 && Status == State.Connected && age.TotalSeconds <= MaxAgeSeconds ? bpm : null;
        }
    }

    private static string ApiKey
    {
        get
        {
            var fromConfig = SusRatePlugin.ApiKeyOverride.Value.Trim();
            if (fromConfig.Length > 0) return fromConfig;
            return typeof(HypeRateClient).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
                .FirstOrDefault(a => a.Key == "HypeRateApiKey")?.Value ?? string.Empty;
        }
    }

    /// <summary>(Re)connects with the device ID from the config.</summary>
    public static void Restart()
    {
        _cts?.Cancel();
        _cts = null;
        Volatile.Write(ref _bpm, 0);

        var deviceId = SusRatePlugin.DeviceId.Value.Trim();
        var key = ApiKey;
        if (deviceId.Length == 0) { Status = State.NoDeviceId; return; }
        if (key.Length == 0) { Status = State.NoApiKey; return; }

        var cts = new CancellationTokenSource();
        _cts = cts;
        Status = State.Connecting;
        Task.Run(() => RunAsync(deviceId, key, cts.Token));
    }

    public static void Stop()
    {
        _cts?.Cancel();
        _cts = null;
    }

    private static async Task RunAsync(string deviceId, string key, CancellationToken ct)
    {
        var delay = TimeSpan.FromSeconds(2);
        while (!ct.IsCancellationRequested)
        {
            try
            {
                using var ws = new ClientWebSocket();
                var uri = new Uri($"{Host}{Uri.EscapeDataString(deviceId)}?token={Uri.EscapeDataString(key)}");
                await ws.ConnectAsync(uri, ct);

                var topic = $"hr:{deviceId}";
                await SendAsync(ws, $"{{\"topic\":\"{topic}\",\"event\":\"phx_join\",\"payload\":{{}},\"ref\":\"1\"}}", ct);
                // The backend accepts the key on the upgrade (401 otherwise) and may not confirm the join,
                // so an open socket counts as connected; heart rate values follow when the device sends.
                Status = State.Connected;
                SusRatePlugin.Logger.LogInfo($"Connected to HypeRate, device {deviceId}");

                using var heartbeatCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
                var heartbeat = HeartbeatAsync(ws, heartbeatCts.Token);
                var lobby = Lobby.SyncAsync(text => SendAsync(ws, text, heartbeatCts.Token), heartbeatCts.Token);
                try
                {
                    await ReceiveAsync(ws, ct);
                }
                finally
                {
                    heartbeatCts.Cancel();
                    try { await heartbeat; } catch (OperationCanceledException) { }
                    try { await lobby; } catch (Exception) { }
                }
                delay = TimeSpan.FromSeconds(2);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                return;
            }
            catch (Exception e)
            {
                // Never log the URL: it contains the API key.
                SusRatePlugin.Logger.LogWarning($"HypeRate connection lost: {e.GetType().Name}: {e.Message}");
            }

            if (ct.IsCancellationRequested) return;
            if (Status != State.Rejected) Status = State.Reconnecting;
            try { await Task.Delay(delay, ct); } catch (OperationCanceledException) { return; }
            delay = TimeSpan.FromSeconds(Math.Min(delay.TotalSeconds * 2, 30));
        }
    }

    private static async Task ReceiveAsync(ClientWebSocket ws, CancellationToken ct)
    {
        var buffer = new byte[4096];
        var message = new StringBuilder();
        while (ws.State == WebSocketState.Open && !ct.IsCancellationRequested)
        {
            var result = await ws.ReceiveAsync(new ArraySegment<byte>(buffer), ct);
            if (result.MessageType == WebSocketMessageType.Close) return;
            message.Append(Encoding.UTF8.GetString(buffer, 0, result.Count));
            if (!result.EndOfMessage) continue;
            Handle(message.ToString());
            message.Clear();
        }
    }

    private static void Handle(string json)
    {
        if (LobbyTopicRe.IsMatch(json))
        {
            Lobby.Handle(json);
            return;
        }
        var ev = EventRe.Match(json);
        if (!ev.Success) return;
        switch (ev.Groups[1].Value)
        {
            case "phx_reply":
                var status = StatusRe.Match(json);
                if (status.Success && status.Groups[1].Value == "ok")
                {
                    if (Status != State.Connected) Status = State.Connected;
                }
                else if (status.Success && status.Groups[1].Value == "error")
                {
                    Status = State.Rejected;
                    SusRatePlugin.Logger.LogWarning($"HypeRate rejected the device ID or key: {json}");
                }
                break;
            case "hr_update":
                var hr = HrRe.Match(json);
                if (hr.Success && int.TryParse(hr.Groups[1].Value, out var bpm) && bpm is > 0 and <= 250)
                {
                    Volatile.Write(ref _bpm, bpm);
                    Interlocked.Exchange(ref _updatedTicks, DateTime.UtcNow.Ticks);
                    Status = State.Connected;
                }
                break;
        }
    }

    private static async Task HeartbeatAsync(ClientWebSocket ws, CancellationToken ct)
    {
        while (!ct.IsCancellationRequested && ws.State == WebSocketState.Open)
        {
            await Task.Delay(HeartbeatInterval, ct);
            var ts = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            await SendAsync(ws, $"{{\"event\":\"ping\",\"payload\":{{\"timestamp\":{ts}}}}}", ct);
        }
    }

    private static async Task SendAsync(ClientWebSocket ws, string text, CancellationToken ct)
    {
        await SendLock.WaitAsync(ct);
        try
        {
            await ws.SendAsync(new ArraySegment<byte>(Encoding.UTF8.GetBytes(text)), WebSocketMessageType.Text, true, ct);
        }
        finally
        {
            SendLock.Release();
        }
    }
}
