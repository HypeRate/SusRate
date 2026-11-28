using TMPro;
using UnityEngine;

namespace SusRate.UI;

/// <summary>Small helpers to build world-space UI the way Among Us does: SpriteRenderers + TextMeshPro.</summary>
internal static class UiKit
{
    public const int BaseOrder = 30000; // far above the game's own UI (max is 32767)

    private static int? _layer;

    /// <summary>
    /// The sorting layer SusRate draws on: the one the game's own HUD buttons use (known to be visible
    /// on the HUD camera), with SusRate's very high order on top of everything else on it.
    /// </summary>
    public static int TopLayer
    {
        get
        {
            if (_layer != null) return _layer.Value;
            // Note: SortingLayer.layers / NameToID are stripped from the IL2CPP build
            // ("Method unstripping failed"), so the layer must be read from an existing renderer.
            var layer = 0;
            var layerName = "Default";
            var found = false;
            if (HudManager.InstanceExists)
            {
                var hud = HudManager.Instance;
                SpriteRenderer? sample = null;
                if (hud.Chat != null && hud.Chat.chatButton != null)
                    sample = hud.Chat.chatButton.GetComponentInChildren<SpriteRenderer>(true);
                if (sample == null && hud.SettingsButton != null)
                    sample = hud.SettingsButton.GetComponentInChildren<SpriteRenderer>(true);
                if (sample != null)
                {
                    layer = sample.sortingLayerID;
                    try { layerName = sample.sortingLayerName; } catch { layerName = "?"; }
                    found = true;
                }
            }
            SusRatePlugin.Logger.LogInfo($"[ui] sorting layer: {layerName}={layer} ({(found ? "from HUD button" : "default")})");
            if (found) _layer = layer; // keep asking until the HUD exists
            return layer;
        }
    }

    private static TMP_FontAsset? _font;
    private static Material? _fontMaterial;

    public static GameObject Child(string name, Transform parent, float x, float y, float z = -0.01f)
    {
        var go = new GameObject(name);
        go.layer = parent.gameObject.layer;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(x, y, z);
        return go;
    }

    public static SpriteRenderer Sliced(string name, Transform parent, Sprite sprite, float x, float y, float w, float h, int order)
    {
        var sr = Child(name, parent, x, y).AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.drawMode = SpriteDrawMode.Sliced;
        sr.size = new Vector2(w, h);
        sr.sortingLayerID = TopLayer;
        sr.sortingOrder = BaseOrder + order;
        return sr;
    }

    public static SpriteRenderer Icon(string name, Transform parent, Sprite sprite, float x, float y, float size, int order)
    {
        var sr = Child(name, parent, x, y).AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingLayerID = TopLayer;
        sr.sortingOrder = BaseOrder + order;
        SetSize(sr, size);
        return sr;
    }

    /// <summary>Scales a simple sprite so its width is <paramref name="size"/> world units.</summary>
    public static void SetSize(SpriteRenderer sr, float size)
    {
        var native = sr.sprite.rect.width / sr.sprite.pixelsPerUnit;
        sr.transform.localScale = Vector3.one * (size / native);
    }

    public static TextMeshPro Text(string name, Transform parent, float x, float y, float size,
        TextAlignmentOptions align, Color color, bool outline, int order, float width = 5f)
    {
        var go = Child(name, parent, x, y, -0.02f);
        var text = go.AddComponent<TextMeshPro>();
        ApplyGameFont(text);
        text.fontSize = size;
        text.alignment = align;
        text.color = color;
        text.enableWordWrapping = false;
        text.overflowMode = TextOverflowModes.Overflow;
        text.sortingLayerID = TopLayer;
        text.sortingOrder = BaseOrder + order;
        text.outlineColor = new Color32(0, 0, 0, 255);
        text.outlineWidth = outline ? 0.22f : 0f;

        // Pivot on the side we align to, so x is where the text starts (left), ends (right) or its middle.
        var pivotX = align is TextAlignmentOptions.Left or TextAlignmentOptions.MidlineLeft ? 0f
            : align is TextAlignmentOptions.Right or TextAlignmentOptions.MidlineRight ? 1f : 0.5f;
        text.rectTransform.pivot = new Vector2(pivotX, 0.5f);
        text.rectTransform.sizeDelta = new Vector2(width, size / 8f);
        return text;
    }

    /// <summary>Uses the same font asset and material as the game's own HUD text.</summary>
    public static void ApplyGameFont(TextMeshPro text)
    {
        if (_font == null)
        {
            TextMeshPro? source = null;
            var ping = Object.FindObjectOfType<PingTracker>();
            if (ping != null) source = ping.text;
            if (source == null && HudManager.InstanceExists)
                source = HudManager.Instance.GetComponentInChildren<TextMeshPro>(true);
            if (source != null)
            {
                _font = source.font;
                _fontMaterial = source.fontSharedMaterial;
            }
        }
        if (_font == null) return;
        text.font = _font;
        if (_fontMaterial != null) text.fontSharedMaterial = _fontMaterial;
    }

    /// <summary>Mouse position in world space for the HUD camera.</summary>
    public static Vector2 Mouse(Camera cam)
    {
        var p = cam.ScreenToWorldPoint(UnityEngine.Input.mousePosition);
        return new Vector2(p.x, p.y);
    }

    public static bool Hit(Renderer r, Vector2 world)
    {
        if (r == null || !r.gameObject.activeInHierarchy) return false;
        var b = r.bounds;
        return world.x >= b.min.x && world.x <= b.max.x && world.y >= b.min.y && world.y <= b.max.y;
    }

    /// <summary>"Lub-dub" pulse, 0..~1, for a phase in beats (0..1).</summary>
    public static float Beat(float phase)
    {
        var p = phase - Mathf.Floor(phase);
        var a = Mathf.Exp(-p * p / 0.004f) + Mathf.Exp(-(p - 1) * (p - 1) / 0.004f);
        var b = Mathf.Exp(-(p - 0.2f) * (p - 0.2f) / 0.003f);
        return a + 0.55f * b;
    }
}
