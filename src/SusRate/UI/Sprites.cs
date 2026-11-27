using System.Collections.Generic;
using UnityEngine;
using static SusRate.UI.SpriteArt;

namespace SusRate.UI;

/// <summary>Turns <see cref="SpriteArt"/> images into Unity sprites once and keeps them across scenes.</summary>
internal static class Sprites
{
    private static readonly Dictionary<string, Sprite> Cache = new();

    // 9-slice sprites: pixels per unit chosen so corners stay the same size on screen.
    public static Sprite Panel => Sliced("panel", () => SpriteArt.Panel(96, 30, 7, Rgba.Hex(0xF4F4F6), Black), 37, 150);
    public static Sprite Header => Sliced("header", () => SpriteArt.Panel(96, 30, 7, HeartRed, Black), 37, 150);
    public static Sprite Badge => Sliced("badge", () => SpriteArt.Panel(96, 40, 6, Rgba.Hex(0x14161B, 215), Black), 46, 128);
    public static Sprite GlowRed => Sliced("glow-red", () => SpriteArt.Glow(96, 22, 18, Rgba.Hex(0xFF2A44, 230)), 40, 160);
    public static Sprite GameTile => Sliced("game-tile", () => SpriteArt.GameTile(64, Rgba.Hex(0xB4B9BE), Rgba.Hex(0xC6CACE), Rgba.Hex(0x8C9197)), 12, 200);
    public static Sprite GameTileHover => Sliced("game-tile-hover", () => SpriteArt.GameTile(64, Rgba.Hex(0xCDD1D5), Rgba.Hex(0xDDE0E3), Rgba.Hex(0x9EA3A9)), 12, 200);
    public static Sprite GameFrame => Sliced("game-frame", () => SpriteArt.GameFrame(64), 18, 200);
    public static Sprite Dim => Sliced("dim", () => SpriteArt.Panel(16, 1, 0, Rgba.Hex(0x000000, 140), Rgba.Hex(0x000000, 140)), 0, 16);
    public static Sprite Input => Sliced("input", () => SpriteArt.Panel(64, 16, 5, White, Black), 22, 120);
    public static Sprite InputFocused => Sliced("input-focus", () => SpriteArt.Panel(64, 16, 5, Rgba.Hex(0xFFF6D6), Rgba.Hex(0x1A1A1A)), 22, 120);
    public static Sprite GreenButton => Sliced("btn-green", () => SpriteArt.Button(64, 18, 5, Green, Rgba.Hex(0x23843A)), 24, 120);

    // Simple sprites, sized with UiKit.SetSize.
    public static Sprite Heart => Simple("heart", () => SpriteArt.Heart(128, HeartRed, HeartShade));
    public static Sprite HeartGrey => Simple("heart-grey", () => SpriteArt.Heart(128, Grey, GreyShade));

    // Without the shine, for a number written on the heart.
    public static Sprite HeartPlain => Simple("heart-plain", () => SpriteArt.Heart(128, HeartRed, HeartShade, shine: false));
    public static Sprite HeartPlainGrey => Simple("heart-plain-grey", () => SpriteArt.Heart(128, Grey, GreyShade, shine: false));
    public static Sprite Close => Simple("close", () => SpriteArt.Close(96));
    public static Sprite CheckOn => Simple("check-on", () => SpriteArt.Checkbox(64, true));
    public static Sprite CheckOff => Simple("check-off", () => SpriteArt.Checkbox(64, false));
    public static Sprite DotGreen => Simple("dot-green", () => SpriteArt.Dot(32, Green));
    public static Sprite DotRed => Simple("dot-red", () => SpriteArt.Dot(32, HeartRed));
    public static Sprite DotGrey => Simple("dot-grey", () => SpriteArt.Dot(32, Grey));
    public static Sprite DotYellow => Simple("dot-yellow", () => SpriteArt.Dot(32, Rgba.Hex(0xF5C518)));

    public static readonly Rgba TraceGreen = Rgba.Hex(0x2FBF5A);
    public static readonly Rgba TraceRed = Rgba.Hex(0xE5233B);

    /// <summary>A live polygraph sprite with its own texture, redrawn with <see cref="DrawTrace"/>.</summary>
    public static Sprite NewTrace(int w, int h)
    {
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.HideAndDontSave,
        };
        tex.LoadRawTextureData(new byte[w * h * 4]);
        tex.Apply(false, false);
        var sprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
        sprite.hideFlags = HideFlags.HideAndDontSave;
        return sprite;
    }

    public static void DrawTrace(Sprite sprite, float[] values, bool alarm)
    {
        var tex = sprite.texture;
        var img = SpriteArt.Polygraph(tex.width, tex.height, values, alarm ? TraceRed : TraceGreen, screen: false);
        tex.LoadRawTextureData(img.Pixels);
        tex.Apply(false, false);
    }

    private static Sprite Simple(string key, System.Func<Image> draw) => Get(key, draw, 0, 100);

    private static Sprite Sliced(string key, System.Func<Image> draw, int border, float ppu) => Get(key, draw, border, ppu);

    private static Sprite Get(string key, System.Func<Image> draw, int border, float ppu)
    {
        if (Cache.TryGetValue(key, out var cached) && cached != null) return cached;

        var img = draw();
        var tex = new Texture2D(img.Width, img.Height, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.HideAndDontSave,
        };
        tex.LoadRawTextureData(img.Pixels);
        tex.Apply(false, false);

        var sprite = Sprite.Create(tex, new Rect(0, 0, img.Width, img.Height), new Vector2(0.5f, 0.5f), ppu, 0,
            SpriteMeshType.FullRect, new Vector4(border, border, border, border));
        sprite.hideFlags = HideFlags.HideAndDontSave;
        sprite.name = "SusRate." + key;
        Cache[key] = sprite;
        return sprite;
    }
}
