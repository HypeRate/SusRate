using TMPro;
using UnityEngine;

namespace SusRate.UI;

/// <summary>
/// The heart tile in the top-right corner, left of the game's own buttons (chat, settings, map) and in
/// their style and size: a framed square tile with a big heart beating at your real BPM and the number
/// on the heart (room for three digits). It follows those buttons, so it sits right in the lobby and in
/// a round. Click: SusRate panel.
/// </summary>
internal static class HeartBadge
{
    private static GameObject? _root;
    private static SpriteRenderer _frame = null!;
    private static SpriteRenderer _tile = null!;
    private static SpriteRenderer _heart = null!;
    private static TextMeshPro _text = null!;
    private static float _phase;

    private static float _nextLayout;
    private static Vector3 _anchorLocal;   // tile centre in the HUD's own space (moves with the HUD/camera)
    private static float _height = 0.45f;
    private static int _failedBuilds;
    private static bool _loggedLayout;

    public static void Update(HudManager hud)
    {
        if (_root == null)
        {
            // The HUD (and the tile with it) is rebuilt on every scene change, so only failed builds in a
            // row count: give up after three of those (see LogOutput.log), never after normal rebuilds.
            if (_failedBuilds >= 3) return;
            _failedBuilds++;
            Build(hud);
            _failedBuilds = 0;
        }
        var root = _root!;

        var show = SusRatePlugin.ShowInHud.Value && MeetingHud.Instance == null && ExileController.Instance == null;
        if (root.activeSelf != show) root.SetActive(show);
        if (!show) return;

        if (Time.time >= _nextLayout)
        {
            _nextLayout = Time.time + 0.5f;
            Layout(hud);
        }
        root.transform.localPosition = _anchorLocal;

        var local = PlayerControl.LocalPlayer;
        var bpm = HeartRateSource.Current;
        if (bpm != null)
        {
            _heart.sprite = Sprites.HeartPlain;
            _phase += Time.deltaTime * bpm.Value / 60f;
            var spiking = local != null && HeartRateStore.IsSpiking(local.PlayerId);
            _text.text = bpm.Value.ToString();
            _text.color = spiking ? new Color(1f, 0.85f, 0.25f) : Color.white;
            _text.fontSize = _height * (bpm.Value >= 100 ? 3.5f : 4.1f);
            UiKit.SetSize(_heart, _height * 0.9f * (1f + 0.1f * UiKit.Beat(_phase)));
        }
        else
        {
            _heart.sprite = Sprites.HeartPlainGrey;
            _phase += Time.deltaTime * 0.25f;
            _text.text = Hint();
            _text.color = Color.white;
            _text.fontSize = _height * 3.6f;
            UiKit.SetSize(_heart, _height * 0.9f * (1f + 0.04f * Mathf.Sin(_phase * Mathf.PI * 2)));
        }

        var hovered = UiKit.Hit(_frame, UiKit.Mouse(hud.UICamera));
        _tile.sprite = hovered ? Sprites.GameTileHover : Sprites.GameTile;
        if (hovered && UnityEngine.Input.GetMouseButtonDown(0)) SettingsPanel.Toggle(hud);
    }

    private static string Hint() => HypeRateClient.Status switch
    {
        HypeRateClient.State.NoDeviceId or HypeRateClient.State.Rejected or HypeRateClient.State.NoApiKey => "?",
        HypeRateClient.State.Connecting or HypeRateClient.State.Reconnecting => "...",
        _ => "--",
    };

    /// <summary>Finds the leftmost of the game's top-right buttons and sits just left of it, same height.</summary>
    private static void Layout(HudManager hud)
    {
        Bounds? leftmost = null;
        void Consider(GameObject? go)
        {
            if (go == null || !go.activeInHierarchy) return;
            Bounds? b = null;
            foreach (var sr in go.GetComponentsInChildren<SpriteRenderer>())
            {
                if (sr == null || !sr.enabled || sr.sprite == null) continue;
                if (b == null) b = sr.bounds;
                else { var u = b.Value; u.Encapsulate(sr.bounds); b = u; }
            }
            if (b == null || b.Value.size.y < 0.1f || b.Value.size.y > 1.5f) return;
            if (leftmost == null || b.Value.min.x < leftmost.Value.min.x) leftmost = b;
        }
        Consider(hud.Chat != null && hud.Chat.chatButton != null ? hud.Chat.chatButton.gameObject : null);
        Consider(hud.SettingsButton);
        Consider(hud.MapButton != null ? hud.MapButton.gameObject : null);
        Consider(hud.MatchInfoButton != null ? hud.MatchInfoButton.gameObject : null);

        float height, right, centerY;
        if (leftmost is { } lb)
        {
            // The measured bounds include the game's frame, so our frame gets exactly that height
            // and the tile inside is what is left after our rim.
            height = lb.size.y / FrameToTile;
            right = lb.min.x - lb.size.y * Gap;  // same gap as between the game's own frame groups
            centerY = lb.center.y;
        }
        else
        {
            var cam = hud.UICamera;
            var corner = cam.ViewportToWorldPoint(new Vector3(1, 1, 0));
            height = 0.45f;
            right = corner.x - 1.6f;
            centerY = corner.y - 0.45f;
        }
        var width = TileWidth;

        if (Mathf.Abs(height - _height) > 0.01f)
        {
            _height = height;
            Resize();
        }
        var world = new Vector3(right - TileWidth / 2 - Pad, centerY, hud.transform.position.z - 5f);
        _anchorLocal = hud.transform.InverseTransformPoint(world);

        // Sizes above are world units: cancel any scale on the HUD so they come out 1:1.
        var s = hud.transform.lossyScale;
        _root!.transform.localScale = new Vector3(s.x != 0 ? 1f / s.x : 1f, s.y != 0 ? 1f / s.y : 1f, 1f);

        if (!_loggedLayout)
        {
            _loggedLayout = true;
            Diag.Info("badge", $"layout: buttons={(leftmost is { } b ? $"min.x {b.min.x:F2} center.y {b.center.y:F2} size {b.size.x:F2}x{b.size.y:F2}" : "not found")}, " +
                $"tile {height:F2}, hud scale {s.x:F2}/{s.y:F2}, layer {UiKit.TopLayer}, anchor {_anchorLocal}");
        }
    }

    // Frame rim + dark well around the tile: 28.5 px of the frame sprite at 200 px per unit, plus the well margin.
    private static float Pad => _height * PadRatio;
    private const float PadRatio = 0.28f;
    private const float FrameToTile = 1f + 2f * PadRatio; // frame height / tile height
    private const float Gap = 0.14f;                       // gap between frame groups / frame height
    private static float TileWidth => _height;

    private static void Resize()
    {
        var w = TileWidth;
        _frame.size = new Vector2(w + 2 * Pad, _height + 2 * Pad);
        _tile.size = new Vector2(w, _height);
        _heart.transform.localPosition = new Vector3(0, -_height * 0.01f, -0.02f);
        _text.transform.localPosition = new Vector3(0, _height * 0.06f, -0.03f);
        _text.rectTransform.sizeDelta = new Vector2(w, _height);
    }

    private static void Build(HudManager hud)
    {
        var root = UiKit.Child("SusRateBadge", hud.transform, 0, 0, -5f);
        try
        {
            var t = root.transform;
            _frame = UiKit.Sliced("Frame", t, Sprites.GameFrame, 0, 0, 1, 1, 0);
            _tile = UiKit.Sliced("Tile", t, Sprites.GameTile, 0, 0, 1, 1, 1);
            _heart = UiKit.Icon("Heart", t, Sprites.HeartPlainGrey, 0, 0, 0.3f, 3);
            _text = UiKit.Text("Bpm", t, 0, 0, 3f, TextAlignmentOptions.Center, Color.white, true, 3, 1f);
            _root = root;
            Resize();
            _nextLayout = 0; // lay out right away
            Diag.Info("badge", "built");
        }
        catch
        {
            // Never leave a half-built tile on screen; retry on the next frame.
            Object.Destroy(root);
            _root = null;
            throw;
        }
    }
}
