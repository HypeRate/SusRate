namespace SusRate;

internal static class Status
{
    /// <summary>One line for the HUD when there is no heart rate yet.</summary>
    public static string Hint() => HypeRateClient.Status switch
    {
        HypeRateClient.State.NoDeviceId => "SusRate: type /hr YOUR-ID in the chat",
        HypeRateClient.State.Connecting => "SusRate: connecting to HypeRate ...",
        HypeRateClient.State.Rejected => "SusRate: HypeRate ID not found, check /hr",
        HypeRateClient.State.Reconnecting => "SusRate: HypeRate offline, retrying ...",
        HypeRateClient.State.NoApiKey => "SusRate: no HypeRate key in this build",
        _ => "SusRate: waiting for your heart rate ...",
    };

    public static string Describe()
    {
        var id = SusRatePlugin.DeviceId.Value;
        var bpm = HeartRateSource.Current;
        var source = HypeRateClient.Current != null ? "HypeRate" : HeartRateSource.HasFile ? "HypeRate Desktop" : "none";
        return $"SusRate: ID {(id.Length > 0 ? id : "not set")}, {HypeRateClient.Status}, "
            + $"heart rate {(bpm?.ToString() ?? "--")} BPM (source: {source}). Change with /hr YOUR-ID.";
    }
}
