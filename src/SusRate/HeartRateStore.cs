using System;
using System.Collections.Generic;
using System.Linq;

namespace SusRate;

/// <summary>Latest heart rates of all players (including the local one), keyed by PlayerId.</summary>
public static class HeartRateStore
{
    public const double MaxAgeSeconds = 10.0;
    private const double HistorySeconds = 20.0;
    private const double SpikeWindowSeconds = 10.0;
    private const int SpikeRise = 15;

    private sealed class Track
    {
        public readonly List<(DateTime Time, int Bpm)> Samples = new();
        public int Count;
    }

    private static readonly Dictionary<byte, Track> Tracks = new();

    public static void Report(byte playerId, int bpm)
    {
        if (!Tracks.TryGetValue(playerId, out var track)) Tracks[playerId] = track = new Track();
        var now = DateTime.UtcNow;
        track.Samples.Add((now, bpm));
        track.Count++;
        track.Samples.RemoveAll(s => (now - s.Time).TotalSeconds > HistorySeconds);
    }

    public static void Clear() => Tracks.Clear();

    /// <summary>BPM values of the last 20 seconds, oldest first (for the polygraph trace).</summary>
    public static float[] History(byte playerId)
        => Tracks.TryGetValue(playerId, out var track)
            ? track.Samples.Select(s => (float)s.Bpm).ToArray()
            : System.Array.Empty<float>();

    /// <summary>Number of samples ever reported for this player; changes when a new value arrives.</summary>
    public static int Version(byte playerId) => Tracks.TryGetValue(playerId, out var track) ? track.Count : 0;

    public static int? Get(byte playerId) => Latest(playerId)?.Bpm;

    /// <summary>BPM change compared with about five seconds ago (0 when there is no history).</summary>
    public static int Trend(byte playerId)
    {
        var latest = Latest(playerId);
        if (latest == null) return 0;
        var older = Tracks[playerId].Samples.LastOrDefault(s => (latest.Value.Time - s.Time).TotalSeconds >= 5);
        return older.Bpm == 0 ? 0 : latest.Value.Bpm - older.Bpm;
    }

    /// <summary>True when the heart rate rose by at least 15 BPM within the last ten seconds.</summary>
    public static bool IsSpiking(byte playerId)
    {
        var latest = Latest(playerId);
        if (latest == null) return false;
        var window = Tracks[playerId].Samples
            .Where(s => (latest.Value.Time - s.Time).TotalSeconds <= SpikeWindowSeconds);
        return latest.Value.Bpm - window.Min(s => s.Bpm) >= SpikeRise;
    }

    private static (DateTime Time, int Bpm)? Latest(byte playerId)
    {
        if (!Tracks.TryGetValue(playerId, out var track) || track.Samples.Count == 0) return null;
        var last = track.Samples[^1];
        return (DateTime.UtcNow - last.Time).TotalSeconds > MaxAgeSeconds ? null : last;
    }
}
