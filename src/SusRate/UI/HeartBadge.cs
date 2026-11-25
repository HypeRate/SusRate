using TMPro;
using UnityEngine;

namespace SusRate.UI;

/// <summary>
/// The heart badge in the bottom-left corner: a pulsing heart beating at your real BPM.
/// Click it to open the SusRate panel.
/// </summary>
internal static class HeartBadge
{
    private const float Width = 2.15f;
    private const float Height = 0.74f;

    private static GameObject? _root;
    private static SpriteRenderer _bg = null!;
    private static SpriteRenderer _heart = null!;
    private static TextMeshPro _text = null!;
    private static float _phase;

    public static void Update(HudManager hud)
    {
        if (_root == null) Build(hud);
        var root = _root!;

        var show = SusRatePlugin.ShowInHud.Value && MeetingHud.Instance == null && ExileController.Instance == null;
        if (root.activeSelf != show) root.SetActive(show);
        if (!show) return;

        var cam = hud.UICamera;
        var corner = cam.ViewportToWorldPoint(Vector3.zero);
        root.transform.position = new Vector3(corner.x + 0.25f + Width / 2, corner.y + 0.3f + Height / 2,
            hud.transform.position.z - 5f);

        var local = PlayerControl.LocalPlayer;
        var bpm = HeartRateSource.Current;
        if (bpm != null)
        {
            _heart.sprite = Sprites.Heart;
            _phase += Time.deltaTime * bpm.Value / 60f;
            var spiking = local != null && HeartRateStore.IsSpiking(local.PlayerId);
            var trend = local != null ? HeartRateStore.Trend(local.PlayerId) : 0;
            _text.text = $"{bpm}<size=50%> BPM</size>{TrendArrow(trend)}";
            _text.color = spiking ? new Color(1f, 0.42f, 0.47f) : Color.white;
            UiKit.SetSize(_heart, 0.56f * (1f + 0.14f * UiKit.Beat(_phase)));
        }
        else
        {
            _heart.sprite = Sprites.HeartGrey;
            _phase += Time.deltaTime * 0.25f; // slow "breathing" while waiting
            _text.text = $"<size=62%>{Hint()}</size>";
            _text.color = new Color(0.85f, 0.87f, 0.9f);
            UiKit.SetSize(_heart, 0.56f * (1f + 0.05f * Mathf.Sin(_phase * Mathf.PI * 2)));
        }

        var hovered = UiKit.Hit(_bg, UiKit.Mouse(cam));
        root.transform.localScale = Vector3.one * (hovered ? 1.05f : 1f);
        if (hovered && UnityEngine.Input.GetMouseButtonDown(0) && MeetingHud.Instance == null)
            SettingsPanel.Toggle(hud);
    }

    private static string Hint() => HypeRateClient.Status switch
    {
        HypeRateClient.State.NoDeviceId => "SET UP",
        HypeRateClient.State.Connecting or HypeRateClient.State.Reconnecting => "CONNECTING",
        HypeRateClient.State.Rejected => "CHECK ID",
        HypeRateClient.State.NoApiKey => "NO KEY",
        _ => "NO WATCH",
    };

    private static string TrendArrow(int delta) => delta switch
    {
        >= 3 => $" <size=45%><color=#FF9A4D>+{delta}</color></size>",
        <= -3 => $" <size=45%><color=#5BE38A>{delta}</color></size>",
        _ => string.Empty,
    };

    private static void Build(HudManager hud)
    {
        _root = UiKit.Child("SusRateBadge", hud.transform, 0, 0, -5f);
        var t = _root.transform;
        _bg = UiKit.Sliced("Background", t, Sprites.Badge, 0, 0, Width, Height, 0);
        _heart = UiKit.Icon("Heart", t, Sprites.HeartGrey, -Width / 2 + 0.42f, 0.01f, 0.56f, 2);
        _text = UiKit.Text("Bpm", t, -Width / 2 + 0.78f, 0.02f, 3.4f, TextAlignmentOptions.Left, Color.white, true, 3, 1.6f);
    }
}
