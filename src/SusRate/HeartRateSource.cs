using System;
using System.IO;
using System.Text.RegularExpressions;

namespace SusRate;

/// <summary>
/// The local player's heart rate: straight from the HypeRate backend (HypeRateClient) when connected,
/// otherwise from the JSON file HypeRate Desktop writes (see BRIDGE.md).
/// </summary>
public static class HeartRateSource
{
    private const double PollSeconds = 1.0;
    private const double MaxAgeSeconds = 10.0;

    private static readonly Regex BpmRe = new("\"bpm\"\\s*:\\s*(\\d+)", RegexOptions.Compiled);
    private static readonly Regex TsRe = new("\"ts\"\\s*:\\s*(\\d+)", RegexOptions.Compiled);

    private static DateTime _nextPoll = DateTime.MinValue;
    private static DateTime _readingTime = DateTime.MinValue;
    private static int _bpm;
    private static string? _lastError;

    /// <summary>Current BPM, or null when neither source has a fresh value.</summary>
    public static int? Current => HypeRateClient.Current ?? FromFile;

    /// <summary>True when HypeRate Desktop has written a fresh value recently.</summary>
    public static bool HasFile => FromFile != null;

    private static int? FromFile
    {
        get
        {
            Poll();
            if (_bpm <= 0 || (DateTime.UtcNow - _readingTime).TotalSeconds > MaxAgeSeconds) return null;
            return _bpm;
        }
    }

    private static void Poll()
    {
        var now = DateTime.UtcNow;
        if (now < _nextPoll) return;
        _nextPoll = now.AddSeconds(PollSeconds);

        var file = SusRatePlugin.HeartRateFile.Value;
        try
        {
            if (!File.Exists(file)) return;

            string json;
            using (var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            using (var reader = new StreamReader(stream))
                json = reader.ReadToEnd();

            var bpm = BpmRe.Match(json);
            if (!bpm.Success || !int.TryParse(bpm.Groups[1].Value, out var value)) return;

            var ts = TsRe.Match(json);
            _readingTime = ts.Success && long.TryParse(ts.Groups[1].Value, out var ms)
                ? DateTimeOffset.FromUnixTimeMilliseconds(ms).UtcDateTime
                : File.GetLastWriteTimeUtc(file);
            _bpm = Math.Clamp(value, 0, 250);
            _lastError = null;
        }
        catch (Exception e)
        {
            // The file is replaced while we read it now and then; only log when the message changes.
            if (_lastError != e.Message) SusRatePlugin.Logger.LogWarning($"Could not read {file}: {e.Message}");
            _lastError = e.Message;
        }
    }
}
