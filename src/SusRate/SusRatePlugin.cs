using System;
using System.IO;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;

namespace SusRate;

[BepInAutoPlugin("io.hyperate.susrate", "SusRate")]
[BepInProcess("Among Us.exe")]
public partial class SusRatePlugin : BasePlugin
{
    public Harmony Harmony { get; } = new(Id);

    public static ConfigEntry<string> DeviceId { get; private set; } = null!;
    public static ConfigEntry<string> ApiKeyOverride { get; private set; } = null!;
    public static ConfigEntry<string> HeartRateFile { get; private set; } = null!;
    public static ConfigEntry<bool> ShareHeartRate { get; private set; } = null!;
    public static ConfigEntry<bool> ShowInHud { get; private set; } = null!;

    public static BepInEx.Logging.ManualLogSource Logger { get; private set; } = null!;

    public override bool Unload()
    {
        HypeRateClient.Stop();
        Harmony.UnpatchSelf();
        return true;
    }

    public override void Load()
    {
        Logger = Log;

        DeviceId = Config.Bind("HypeRate", "DeviceId", string.Empty,
            "Your HypeRate ID (as in your HypeRate app or overlay link). Easiest: type /hr YOUR-ID in the lobby chat.");
        ApiKeyOverride = Config.Bind("HypeRate", "ApiKey", string.Empty,
            "Leave empty. Only for developers who want to use their own HypeRate API key.");
        HeartRateFile = Config.Bind("HeartRate", "File", DefaultHeartRateFile(),
            "Fallback: JSON file that HypeRate Desktop keeps up to date: {\"bpm\":92,\"ts\":<unix ms>}.");
        ShareHeartRate = Config.Bind("Privacy", "ShareHeartRate", true,
            "Send your heart rate to the other players in the lobby (they need SusRate too).");
        ShowInHud = Config.Bind("Display", "ShowInHud", true,
            "Show your own heart rate in the top corner of the screen.");

        Harmony.PatchAll();
        HypeRateClient.Restart();
        Log.LogInfo($"SusRate {Version} loaded, HypeRate: {HypeRateClient.Status}");
    }

    private static string DefaultHeartRateFile() => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "HypeRate", "SusRate", "heartrate.json");
}
