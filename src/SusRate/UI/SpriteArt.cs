using System;

namespace SusRate.UI;

/// <summary>
/// Draws SusRate's own sprites in the chunky Among Us look: flat colours, thick black outlines,
/// a white shine. Pure C# (RGBA bytes, bottom row first like Unity), so the same code can render
/// previews outside the game. All shapes use exact signed distances, anti-aliased by 4×4 supersampling.
/// </summary>
public static class SpriteArt
{
    public readonly record struct Rgba(byte R, byte G, byte B, byte A)
    {
        public static Rgba Hex(uint rgb, byte a = 255) => new((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, a);
    }

    public sealed record Image(int Width, int Height, byte[] Pixels);

    public static readonly Rgba Black = Rgba.Hex(0x000000);
    public static readonly Rgba White = Rgba.Hex(0xFFFFFF);
    public static readonly Rgba HeartRed = Rgba.Hex(0xE5233B);
    public static readonly Rgba HeartShade = Rgba.Hex(0x9E1028);
    public static readonly Rgba Grey = Rgba.Hex(0x8A8F98);
    public static readonly Rgba GreyShade = Rgba.Hex(0x5C6068);
    public static readonly Rgba Green = Rgba.Hex(0x3BC45A);

    /// <summary>One layer: signed distance (px, negative inside) → colour.</summary>
    private delegate float Sdf(float x, float y);

    private static Image Render(int w, int h, params (Sdf Shape, Rgba Color)[] layers)
    {
        const int ss = 4;
        var px = new byte[w * h * 4];
        for (var y = 0; y < h; y++)
        for (var x = 0; x < w; x++)
        {
            float r = 0, g = 0, b = 0, a = 0;
            for (var sy = 0; sy < ss; sy++)
            for (var sx = 0; sx < ss; sx++)
            {
                var fx = x + (sx + 0.5f) / ss;
                var fy = y + (sy + 0.5f) / ss;
                // Paint layers bottom to top, "over" compositing with premultiplied alpha.
                float cr = 0, cg = 0, cb = 0, ca = 0;
                foreach (var (shape, c) in layers)
                {
                    if (shape(fx, fy) > 0) continue;
                    var la = c.A / 255f;
                    cr = c.R / 255f * la + cr * (1 - la);
                    cg = c.G / 255f * la + cg * (1 - la);
                    cb = c.B / 255f * la + cb * (1 - la);
                    ca = la + ca * (1 - la);
                }
                r += cr; g += cg; b += cb; a += ca;
            }
            const float n = ss * ss;
            r /= n; g /= n; b /= n; a /= n;
            var i = (y * w + x) * 4;
            px[i + 3] = (byte)MathF.Round(a * 255);
            if (a <= 0) continue;
            px[i] = (byte)MathF.Round(Math.Clamp(r / a, 0, 1) * 255);
            px[i + 1] = (byte)MathF.Round(Math.Clamp(g / a, 0, 1) * 255);
            px[i + 2] = (byte)MathF.Round(Math.Clamp(b / a, 0, 1) * 255);
        }
        return new Image(w, h, px);
    }

    // ── Distance functions ───────────────────────────────────────────────────

    private static float RoundRect(float x, float y, float cx, float cy, float hw, float hh, float r)
    {
        var qx = MathF.Abs(x - cx) - hw + r;
        var qy = MathF.Abs(y - cy) - hh + r;
        var ox = MathF.Max(qx, 0);
        var oy = MathF.Max(qy, 0);
        return MathF.Sqrt(ox * ox + oy * oy) + MathF.Min(MathF.Max(qx, qy), 0) - r;
    }

    private static float Circle(float x, float y, float cx, float cy, float r)
        => MathF.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) - r;

    private static float Segment(float x, float y, float ax, float ay, float bx, float by, float r)
    {
        float pax = x - ax, pay = y - ay, bax = bx - ax, bay = by - ay;
        var t = Math.Clamp((pax * bax + pay * bay) / (bax * bax + bay * bay), 0, 1);
        var dx = pax - bax * t;
        var dy = pay - bay * t;
        return MathF.Sqrt(dx * dx + dy * dy) - r;
    }

    /// <summary>Exact heart distance (Inigo Quilez), unit heart with its tip at the origin, pointing down.</summary>
    private static float HeartUnit(float px, float py)
    {
        px = MathF.Abs(px);
        if (py + px > 1)
        {
            float dx = px - 0.25f, dy = py - 0.75f;
            return MathF.Sqrt(dx * dx + dy * dy) - MathF.Sqrt(2) / 4;
        }
        float ax = px, ay = py - 1;
        var m = 0.5f * MathF.Max(px + py, 0);
        float bx = px - m, by = py - m;
        return MathF.Sqrt(MathF.Min(ax * ax + ay * ay, bx * bx + by * by)) * MathF.Sign(px - py);
    }

    // ── Sprites ──────────────────────────────────────────────────────────────

    /// <summary>Square heart sprite: black outline, red body with a darker bottom lip, white shine.</summary>
    public static Image Heart(int size, Rgba body, Rgba shade)
    {
        // The unit heart spans x -0.6..0.6 and y 0..1.1; scale it so heart + outline fill the square.
        var outlinePx = size * 0.07f;
        var scale = (size - 2 * outlinePx - 2) / 1.2f;
        float U(float x) => (x - size / 2f) / scale;
        float V(float y) => (y - size / 2f) / scale + 0.55f;
        float H(float x, float y) => HeartUnit(U(x), V(y)) * scale;          // distance in pixels
        var lip = size * 0.07f;
        float Px(float u) => u * scale + size / 2f;
        float Py(float v) => (v - 0.55f) * scale + size / 2f;
        return Render(size, size,
            ((x, y) => H(x, y) - outlinePx, Black),
            ((x, y) => H(x, y), shade),
            ((x, y) => MathF.Max(H(x, y), H(x, y - lip)), body),
            ((x, y) => Segment(x, y, Px(-0.40f), Py(0.74f), Px(-0.30f), Py(0.88f), size * 0.045f), White));
    }

    /// <summary>9-slice rounded rectangle: <paramref name="size"/> square, border = radius + outline.</summary>
    public static Image Panel(int size, int radius, int outline, Rgba fill, Rgba border)
    {
        var half = size / 2f;
        return Render(size, size,
            ((x, y) => RoundRect(x, y, half, half, half - 1, half - 1, radius), border),
            ((x, y) => RoundRect(x, y, half, half, half - 1 - outline, half - 1 - outline, MathF.Max(radius - outline, 1)), fill));
    }

    /// <summary>Like <see cref="Panel"/> with a lighter top half and darker bottom lip: a pressable button.</summary>
    public static Image Button(int size, int radius, int outline, Rgba fill, Rgba shade)
    {
        var half = size / 2f;
        var inner = half - 1 - outline;
        var r = MathF.Max(radius - outline, 1);
        return Render(size, size,
            ((x, y) => RoundRect(x, y, half, half, half - 1, half - 1, radius), Black),
            ((x, y) => RoundRect(x, y, half, half, inner, inner, r), shade),
            ((x, y) => RoundRect(x, y, half, half + outline * 0.9f, inner, inner - outline * 0.9f, r), fill));
    }

    /// <summary>Round red close button with a white X.</summary>
    public static Image Close(int size)
    {
        var c = size / 2f;
        var o = size * 0.07f;
        var arm = size * 0.17f;
        float X(float x, float y, float w) => MathF.Min(
            Segment(x, y, c - arm, c - arm, c + arm, c + arm, w),
            Segment(x, y, c - arm, c + arm, c + arm, c - arm, w));
        return Render(size, size,
            ((x, y) => Circle(x, y, c, c, c - 1), Black),
            ((x, y) => Circle(x, y, c, c, c - 1 - o), HeartShade),
            ((x, y) => Circle(x, y, c, c + o * 0.8f, c - 1 - o * 1.8f), HeartRed),
            ((x, y) => X(x, y, size * 0.075f), White));
    }

    /// <summary>Checkbox frame (white, black outline), optionally with a green tick.</summary>
    public static Image Checkbox(int size, bool ticked)
    {
        var c = size / 2f;
        var o = size * 0.09f;
        float Tick(float x, float y, float w) => MathF.Min(
            Segment(x, y, size * 0.24f, size * 0.52f, size * 0.42f, size * 0.32f, w),
            Segment(x, y, size * 0.42f, size * 0.32f, size * 0.78f, size * 0.74f, w));
        var layers = new System.Collections.Generic.List<(Sdf, Rgba)>
        {
            ((x, y) => RoundRect(x, y, c, c, c - 1, c - 1, size * 0.22f), Black),
            ((x, y) => RoundRect(x, y, c, c, c - 1 - o, c - 1 - o, size * 0.14f), White),
        };
        if (ticked)
        {
            layers.Add(((x, y) => Tick(x, y, size * 0.12f), Black));
            layers.Add(((x, y) => Tick(x, y, size * 0.065f), Green));
        }
        return Render(size, size, layers.ToArray());
    }

    /// <summary>Small status dot with outline.</summary>
    public static Image Dot(int size, Rgba color)
    {
        var c = size / 2f;
        return Render(size, size,
            ((x, y) => Circle(x, y, c, c, c - 1), Black),
            ((x, y) => Circle(x, y, c, c, c - 1 - size * 0.16f), color),
            ((x, y) => Circle(x, y, c - size * 0.1f, c + size * 0.1f, size * 0.09f), White.WithAlpha(200)));
    }

    private static Rgba WithAlpha(this Rgba c, byte a) => c with { A = a };
}
