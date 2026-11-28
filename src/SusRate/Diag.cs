using System;
using System.Collections.Generic;

namespace SusRate;

/// <summary>
/// Error isolation for per-frame code: one failing part (badge, panel, meeting) must not take the
/// others down, and each distinct error is written to BepInEx/LogOutput.log once, with its stack trace.
/// </summary>
internal static class Diag
{
    private static readonly HashSet<string> Seen = new();

    public static void Run(string part, Action action)
    {
        try { action(); }
        catch (Exception e) { Error(part, e); }
    }

    public static void Error(string part, Exception e)
    {
        var key = part + "|" + e.GetType().Name + "|" + e.Message;
        if (!Seen.Add(key)) return;
        SusRatePlugin.Logger.LogError($"[{part}] {e}");
    }

    public static void Info(string part, string message) => SusRatePlugin.Logger.LogInfo($"[{part}] {message}");
}
