using System;
using TMPro;
using UnityEngine;

namespace SusRate.UI;

/// <summary>
/// The SusRate window: enter your HypeRate ID, see the connection, switch sharing and the badge.
/// Built from SusRate's own sprites plus the game's font, drawn on the HUD camera.
/// </summary>
internal static class SettingsPanel
{
    private const float W = 4.9f;
    private const float H = 3.75f;
    private const int MaxIdLength = 32;

    private static GameObject? _root;
    private static SpriteRenderer _bg = null!, _close = null!, _input = null!, _connect = null!;
    private static SpriteRenderer _shareBox = null!, _badgeBox = null!, _dot = null!, _titleHeart = null!;
    private static TextMeshPro _inputText = null!, _status = null!, _connectText = null!;
    private static TextMeshPro _shareText = null!, _badgeText = null!;

    private static bool _focused;
    private static string _draft = string.Empty;
    private static string? _flash;
    private static float _flashUntil;
    private static bool _frozeMovement;
    private static float _phase;
    private static int _openedFrame;

    public static bool IsOpen => _root != null && _root.activeSelf;

    public static void Toggle(HudManager hud)
    {
        if (IsOpen) Close();
        else Open(hud);
    }

    public static void Open(HudManager hud)
    {
        if (_root == null)
        {
            try { Build(hud); }
            catch
            {
                if (_root != null) UnityEngine.Object.Destroy(_root);
                _root = null;
                throw;
            }
        }
        _root!.SetActive(true);
        _openedFrame = Time.frameCount;
        _draft = SusRatePlugin.DeviceId.Value;
        _focused = _draft.Length == 0;
        _flash = null;

        var local = PlayerControl.LocalPlayer;
        if (local != null && local.moveable)
        {
            local.moveable = false;
            _frozeMovement = true;
        }
    }

    public static void Close()
    {
        if (_root != null) _root.SetActive(false);
        _focused = false;
        if (_frozeMovement && PlayerControl.LocalPlayer != null) PlayerControl.LocalPlayer.moveable = true;
        _frozeMovement = false;
    }

    public static void Update(HudManager hud)
    {
        if (_root == null || !_root.activeSelf) return;
        if (MeetingHud.Instance != null) { Close(); return; }

        var cam = hud.UICamera;
        var center = cam.transform.position;
        // Just in front of the camera: the game picks the clicked button by depth (DepthComparer),
        // so being nearest makes the backdrop swallow clicks meant for menus underneath. The game draws
        // everything on the Default sorting layer, and its menu shaders depth-test, so z also decides
        // what is drawn on top.
        _root.transform.position = new Vector3(center.x, center.y, center.z + cam.nearClipPlane + 1f);

        var mouse = UiKit.Mouse(cam);
        HandleMouse(mouse);
        if (!_root.activeSelf) return; // closed by a click
        HandleKeyboard(hud);
        Refresh(mouse);
    }

    // ── Input ────────────────────────────────────────────────────────────────

    private static void HandleMouse(Vector2 mouse)
    {
        if (!UnityEngine.Input.GetMouseButtonDown(0) || Time.frameCount == _openedFrame) return;

        if (UiKit.Hit(_close, mouse)) { Close(); return; }
        if (UiKit.Hit(_connect, mouse)) { Connect(); return; }
        if (UiKit.Hit(_input, mouse)) { _focused = true; return; }
        if (UiKit.Hit(_shareBox, mouse) || UiKit.Hit(_shareText.GetComponent<Renderer>(), mouse))
        {
            SusRatePlugin.ShareHeartRate.Value = !SusRatePlugin.ShareHeartRate.Value;
            return;
        }
        if (UiKit.Hit(_badgeBox, mouse) || UiKit.Hit(_badgeText.GetComponent<Renderer>(), mouse))
        {
            SusRatePlugin.ShowInHud.Value = !SusRatePlugin.ShowInHud.Value;
            return;
        }
        if (!UiKit.Hit(_bg, mouse)) { Close(); return; } // click outside closes, like the game's menus
        _focused = false;
    }

    private static void HandleKeyboard(HudManager hud)
    {
        if (UnityEngine.Input.GetKeyDown(KeyCode.Escape)) { Close(); return; }
        if (!_focused || (hud.Chat != null && hud.Chat.IsOpenOrOpening)) return;

        var ctrl = UnityEngine.Input.GetKey(KeyCode.LeftControl) || UnityEngine.Input.GetKey(KeyCode.RightControl);
        if (ctrl && UnityEngine.Input.GetKeyDown(KeyCode.V))
        {
            Append(GUIUtility.systemCopyBuffer ?? string.Empty);
            return;
        }

        foreach (var c in UnityEngine.Input.inputString)
        {
            if (c == '\b') { if (_draft.Length > 0) _draft = _draft[..^1]; }
            else if (c is '\n' or '\r') { Connect(); return; }
            else Append(c.ToString());
        }
    }

    private static void Append(string text)
    {
        foreach (var c in text.Trim())
            if ((char.IsLetterOrDigit(c) || c is '-' or '_') && _draft.Length < MaxIdLength) _draft += c;
    }

    private static void Connect()
    {
        _focused = false;
        var id = _draft.Trim();
        if (!HypeRateClient.DeviceIdRe.IsMatch(id))
        {
            Flash("That does not look like a HypeRate ID");
            _focused = true;
            return;
        }
        SusRatePlugin.DeviceId.Value = id;
        HypeRateClient.Restart();
        _flash = null;
    }

    private static void Flash(string message)
    {
        _flash = message;
        _flashUntil = Time.time + 4f;
    }

    // ── Drawing ──────────────────────────────────────────────────────────────

    private static void Refresh(Vector2 mouse)
    {
        var bpm = HeartRateSource.Current;
        _phase += Time.deltaTime * (bpm ?? 15) / 60f;
        _titleHeart.sprite = bpm != null ? Sprites.Heart : Sprites.HeartGrey;
        UiKit.SetSize(_titleHeart, 0.62f * (1f + 0.12f * UiKit.Beat(_phase)));

        // Input field with blinking caret and placeholder.
        _input.sprite = _focused ? Sprites.InputFocused : Sprites.Input;
        var caret = _focused && Time.time % 1f < 0.55f ? "<color=#E5233B>|</color>" : " ";
        _inputText.text = _draft.Length > 0 || _focused
            ? $"{_draft}{caret}"
            : "<color=#9AA0A8>e.g. abc123</color>";

        // Buttons react to the mouse.
        var overConnect = UiKit.Hit(_connect, mouse);
        _connect.transform.localScale = Vector3.one * (overConnect ? 1.06f : 1f);
        _connect.color = overConnect ? Color.white : new Color(0.93f, 0.93f, 0.93f);
        var overClose = UiKit.Hit(_close, mouse);
        UiKit.SetSize(_close, overClose ? 0.7f : 0.64f);

        _shareBox.sprite = SusRatePlugin.ShareHeartRate.Value ? Sprites.CheckOn : Sprites.CheckOff;
        // Without a HypeRate connection only the RPC route is left, which official servers do not allow.
        _shareText.text = Network.OnOfficialServer && HypeRateClient.Status != HypeRateClient.State.Connected
            ? "Share with the lobby <color=#9AA0A8>(needs HypeRate ID here)</color>"
            : "Share my heart rate with the lobby";
        _badgeBox.sprite = SusRatePlugin.ShowInHud.Value ? Sprites.CheckOn : Sprites.CheckOff;

        var (dot, text) = StatusLine(bpm);
        if (_flash != null && Time.time < _flashUntil) (dot, text) = (Sprites.DotRed, _flash);
        _dot.sprite = dot;
        _status.text = text;
    }

    private static (Sprite Dot, string Text) StatusLine(int? bpm)
    {
        var fromHypeRate = HypeRateClient.Current != null;
        return HypeRateClient.Status switch
        {
            HypeRateClient.State.Connected when fromHypeRate => (Sprites.DotGreen, $"Connected  <b>{bpm} BPM</b>"),
            HypeRateClient.State.Connected => (Sprites.DotYellow, "Connected, waiting for your watch ..."),
            HypeRateClient.State.Connecting => (Sprites.DotYellow, "Connecting to HypeRate ..."),
            HypeRateClient.State.Reconnecting => (Sprites.DotYellow, "HypeRate not reachable, retrying ..."),
            HypeRateClient.State.Rejected => (Sprites.DotRed, "HypeRate ID not found"),
            HypeRateClient.State.NoApiKey => (Sprites.DotRed, "This build has no HypeRate key"),
            _ when bpm != null => (Sprites.DotGreen, $"Using HypeRate Desktop  <b>{bpm} BPM</b>"),
            _ => (Sprites.DotGrey, "Enter your HypeRate ID to start"),
        };
    }

    /// <summary>
    /// Darkens the screen behind the panel and catches clicks, so buttons of the game's own menus
    /// underneath do not react while the panel is open.
    /// </summary>
    private static void BuildBackdrop(Transform parent)
    {
        var go = UiKit.Child("Backdrop", parent, 0, 0, 0.05f);
        go.SetActive(false); // set everything up before the button's Awake runs
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = Sprites.Dim;
        sr.drawMode = SpriteDrawMode.Sliced;
        sr.size = new Vector2(40f, 20f);
        sr.sortingLayerID = UiKit.TopLayer;
        sr.sortingOrder = UiKit.BaseOrder + 5;

        var collider = go.AddComponent<BoxCollider2D>();
        collider.size = new Vector2(40f, 20f);
        var button = go.AddComponent<PassiveButton>();
        button.OnClick = new UnityEngine.UI.Button.ButtonClickedEvent();
        button.OnMouseOver = new UnityEngine.Events.UnityEvent();
        button.OnMouseOut = new UnityEngine.Events.UnityEvent();
        button.Colliders = new Collider2D[] { collider };
        button.ClickMask = null;
        go.SetActive(true);
    }

    private static void Build(HudManager hud)
    {
        _root = UiKit.Child("SusRatePanel", hud.transform, 0, 0, -20f);
        var t = _root.transform;
        var dark = new Color(0.17f, 0.18f, 0.21f);
        const float left = -W / 2 + 0.35f;
        const float top = H / 2;

        BuildBackdrop(t);
        _bg = UiKit.Sliced("Panel", t, Sprites.Panel, 0, 0, W, H, 10);
        UiKit.Sliced("Header", t, Sprites.Header, 0, top - 0.45f, W, 0.9f, 11);
        _titleHeart = UiKit.Icon("TitleHeart", t, Sprites.Heart, -1.05f, top - 0.45f, 0.62f, 13);
        UiKit.Text("Title", t, -0.62f, top - 0.43f, 4.4f, TextAlignmentOptions.Left, Color.white, true, 13, 3f)
            .text = "<b>SUSRATE</b>";
        _close = UiKit.Icon("Close", t, Sprites.Close, W / 2 - 0.12f, top - 0.12f, 0.64f, 14);

        UiKit.Text("IdLabel", t, left, 0.78f, 2.1f, TextAlignmentOptions.Left, dark, false, 12, 4f)
            .text = "<b>YOUR HYPERATE ID</b>";
        _input = UiKit.Sliced("Input", t, Sprites.Input, -0.675f, 0.24f, 2.85f, 0.66f, 12);
        _inputText = UiKit.Text("InputText", t, left + 0.18f, 0.24f, 2.9f, TextAlignmentOptions.Left, Color.black, false, 13, 2.6f);
        _connect = UiKit.Sliced("Connect", t, Sprites.GreenButton, 1.55f, 0.24f, 1.4f, 0.66f, 12);
        _connectText = UiKit.Text("ConnectText", t, 1.55f, 0.27f, 2.05f, TextAlignmentOptions.Center, Color.white, true, 13, 1.4f);
        _connectText.text = "<b>CONNECT</b>";
        _connectText.transform.SetParent(_connect.transform, true);

        _dot = UiKit.Icon("StatusDot", t, Sprites.DotGrey, left + 0.12f, -0.33f, 0.26f, 12);
        _status = UiKit.Text("Status", t, left + 0.36f, -0.33f, 2.2f, TextAlignmentOptions.Left, dark, false, 12, 4.2f);

        _shareBox = UiKit.Icon("ShareBox", t, Sprites.CheckOn, left + 0.14f, -0.88f, 0.4f, 12);
        _shareText = UiKit.Text("ShareText", t, left + 0.46f, -0.88f, 2.1f, TextAlignmentOptions.Left, dark, false, 12, 3.9f);
        _shareText.text = "Share my heart rate with the lobby";
        _badgeBox = UiKit.Icon("BadgeBox", t, Sprites.CheckOn, left + 0.14f, -1.3f, 0.4f, 12);
        _badgeText = UiKit.Text("BadgeText", t, left + 0.46f, -1.3f, 2.1f, TextAlignmentOptions.Left, dark, false, 12, 3.9f);
        _badgeText.text = "Show my heart rate top right";

        UiKit.Text("Footer", t, W / 2 - 0.3f, -H / 2 + 0.2f, 1.5f, TextAlignmentOptions.Right, new Color(0.55f, 0.57f, 0.62f), false, 12, 3f)
            .text = "powered by HypeRate  ·  /hr in chat works too";

        _root.SetActive(false);
    }
}
