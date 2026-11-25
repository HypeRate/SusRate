namespace SusRate;

internal static class Format
{
    public const string Red = "#FF4D6D";
    public const string Grey = "#9A9A9A";

    public static string Trend(int delta) => delta switch
    {
        >= 3 => $" <color=#FF8A3D>(+{delta})</color>",
        <= -3 => $" <color=#4DD08A>({delta})</color>",
        _ => string.Empty,
    };

    public static string Bpm(int? bpm, bool spiking) => bpm switch
    {
        null => $"<color={Grey}>-- BPM</color>",
        _ when spiking => $"<color={Red}><b>{bpm} BPM !</b></color>",
        _ => $"<color={Red}>{bpm} BPM</color>",
    };
}
