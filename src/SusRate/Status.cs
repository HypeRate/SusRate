namespace SusRate;

internal static class Status
{
    public static string Describe()
    {
        var id = SusRatePlugin.DeviceId.Value;
        var bpm = HeartRateSource.Current;
        var source = HypeRateClient.Current != null ? "HypeRate" : HeartRateSource.HasFile ? "HypeRate Desktop" : "none";
        return $"SusRate: ID {(id.Length > 0 ? id : "not set")}, {HypeRateClient.Status}, "
            + $"heart rate {(bpm?.ToString() ?? "--")} BPM (source: {source}). Change with /hr YOUR-ID.";
    }
}
