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
    public static Image Heart(int size, Rgba body, Rgba shade, bool shine = true)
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
            ((x, y) => shine ? Segment(x, y, Px(-0.40f), Py(0.74f), Px(-0.30f), Py(0.88f), size * 0.045f) : 1f, White));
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

    /// <summary>
    /// Polygraph trace: the BPM history as a thick line with a soft glow on a dark strip with grid ticks.
    /// Values are oldest first; the scale adapts (at least 20 BPM tall) so small changes still move.
    /// Cheap enough to redraw a few times per second: one pass over the pixels, no supersampling.
    /// </summary>
    public static Image Polygraph(int w, int h, float[] values, Rgba line, bool screen = true)
    {
        var px = new byte[w * h * 4];
        // A small dark monitor screen with rounded corners, a thin rim and a faint grid.
        var rr = h * 0.28f;
        for (var x = 0; x < w; x++)
        for (var y = 0; y < h; y++)
        {
            var d = RoundRect(x + 0.5f, y + 0.5f, w / 2f, h / 2f, w / 2f - 0.5f, h / 2f - 0.5f, rr);
            if (d > 0.5f || !screen) continue;
            var edge = Math.Clamp(0.5f - d, 0, 1);
            var rim = d > -1.5f;
            var grid = x % (w / 8) == 0 || y == h / 2;
            var c = rim ? new Rgba(70, 78, 92, 255) : grid ? new Rgba(22, 34, 30, 255) : new Rgba(8, 12, 16, 255);
            Put(px, w, x, y, c with { A = (byte)(c.A * edge * 0.92f) });
        }
        if (values.Length < 2) return new Image(w, h, px);

        float min = float.MaxValue, max = float.MinValue;
        foreach (var v in values) { min = MathF.Min(min, v); max = MathF.Max(max, v); }
        var mid = (min + max) / 2;
        var range = MathF.Max(max - min, 12f);
        var pad = h * 0.2f;
        float Yof(float v) => pad + (v - (mid - range / 2)) / range * (h - 2 * pad);

        // Sample the polyline per column (linear interpolation between values).
        var ys = new float[w];
        for (var x = 0; x < w; x++)
        {
            var t = x / (float)(w - 1) * (values.Length - 1);
            var i = Math.Min((int)t, values.Length - 2);
            var f = t - i;
            ys[x] = Yof(values[i] * (1 - f) + values[i + 1] * f);
        }

        const float core = 1.9f, glow = 5f;
        for (var x = 0; x < w; x++)
        {
            // Vertical span covered by the segment to the neighbours, so steep jumps stay connected.
            var lo = MathF.Min(ys[x], x > 0 ? (ys[x] + ys[x - 1]) / 2 : ys[x]);
            var hi = MathF.Max(ys[x], x > 0 ? (ys[x] + ys[x - 1]) / 2 : ys[x]);
            if (x < w - 1) { lo = MathF.Min(lo, (ys[x] + ys[x + 1]) / 2); hi = MathF.Max(hi, (ys[x] + ys[x + 1]) / 2); }
            for (var y = 0; y < h; y++)
            {
                var fy = y + 0.5f;
                var d = fy < lo ? lo - fy : fy > hi ? fy - hi : 0f;
                var a = Math.Clamp(core + 0.5f - d, 0, 1);            // anti-aliased core
                var g = Math.Clamp(1 - d / glow, 0, 1) * 0.35f;        // glow around it
                var alpha = MathF.Max(a, g);
                if (alpha <= 0) continue;
                // Fade the oldest part in from the left, like a trace scrolling in.
                alpha *= Math.Clamp(x / (w * 0.18f), 0.15f, 1f);
                var white = a * 0.35f;                                 // hot white centre
                var c = new Rgba(
                    (byte)(line.R + (255 - line.R) * white), (byte)(line.G + (255 - line.G) * white),
                    (byte)(line.B + (255 - line.B) * white), (byte)(alpha * 255));
                Blend(px, w, x, y, c);
            }
        }
        // Bright dot at the newest value (right end).
        var ey = ys[w - 1];
        for (var y = 0; y < h; y++)
        for (var x = w - 8; x < w; x++)
        {
            var d = MathF.Sqrt((x + 0.5f - (w - 4)) * (x + 0.5f - (w - 4)) + (y + 0.5f - ey) * (y + 0.5f - ey));
            var a = Math.Clamp(3.2f - d, 0, 1);
            if (a > 0) Blend(px, w, x, y, new Rgba(255, 255, 255, (byte)(a * 255)));
        }
        return new Image(w, h, px);
    }

    /// <summary>9-slice soft glow: a rounded rectangle whose alpha fades out over <paramref name="blur"/> px.</summary>
    public static Image Glow(int size, int radius, int blur, Rgba color)
    {
        var px = new byte[size * size * 4];
        var half = size / 2f;
        for (var y = 0; y < size; y++)
        for (var x = 0; x < size; x++)
        {
            var d = RoundRect(x + 0.5f, y + 0.5f, half, half, half - blur, half - blur, radius);
            var a = d <= 0 ? 1f : MathF.Max(0, 1 - d / blur);
            a = a * a * (3 - 2 * a); // smooth falloff
            Put(px, size, x, y, color with { A = (byte)(color.A * a) });
        }
        return new Image(size, size, px);
    }

    /// <summary>Round sticker: white disc with a thick black outline (like the game's vote stickers).</summary>
    public static Image Sticker(int size, Rgba fill)
    {
        var c = size / 2f;
        return Render(size, size,
            ((x, y) => Circle(x, y, c, c, c - 1), Black),
            ((x, y) => Circle(x, y, c, c, c - 1 - size * 0.08f), fill));
    }

    /// <summary>
    /// 9-slice button tile like the game's top-right buttons (measured from a screenshot): no black
    /// outline, just a soft grey edge, a flat light grey face and a slightly darker bottom edge.
    /// </summary>
    public static Image GameTile(int size, Rgba face, Rgba light, Rgba dark)
    {
        var half = size / 2f;
        return Render(size, size,
            ((x, y) => RoundRect(x, y, half, half, half - 0.5f, half - 0.5f, 4), Rgba.Hex(0x7F8388)),
            ((x, y) => RoundRect(x, y, half, half, half - 1.5f, half - 1.5f, 3), dark),
            ((x, y) => RoundRect(x, y, half, half + 1, half - 1.5f, half - 2.5f, 3), face),
            ((x, y) => MathF.Max(RoundRect(x, y, half, half + 1, half - 1.5f, half - 2.5f, 3), half + 6 - y), light));
    }

    /// <summary>
    /// 9-slice frame around the tiles, measured from the game: thin dark outer edge, a wide grey rim
    /// (13 px at 96 px), a thin black line and a dark inner well.
    /// </summary>
    public static Image GameFrame(int size)
    {
        var half = size / 2f;
        return Render(size, size,
            ((x, y) => RoundRect(x, y, half, half, half - 0.5f, half - 0.5f, 15), Rgba.Hex(0x1C1F22)),
            ((x, y) => RoundRect(x, y, half, half, half - 2, half - 2, 13.5f), Rgba.Hex(0x5B6065)),
            ((x, y) => MathF.Max(RoundRect(x, y, half, half, half - 2, half - 2, 13.5f), size - 9 - y), Rgba.Hex(0x666B70)),
            ((x, y) => RoundRect(x, y, half, half, half - 14.5f, half - 14.5f, 5), Rgba.Hex(0x0E0F10)),
            ((x, y) => RoundRect(x, y, half, half, half - 16.5f, half - 16.5f, 4), Rgba.Hex(0x222528)));
    }

    private static void Put(byte[] px, int w, int x, int y, Rgba c)
    {
        var i = (y * w + x) * 4;
        px[i] = c.R; px[i + 1] = c.G; px[i + 2] = c.B; px[i + 3] = c.A;
    }

    private static void Blend(byte[] px, int w, int x, int y, Rgba c)
    {
        var i = (y * w + x) * 4;
        var sa = c.A / 255f;
        var da = px[i + 3] / 255f;
        var oa = sa + da * (1 - sa);
        if (oa <= 0) return;
        for (var k = 0; k < 3; k++)
        {
            var sc = k == 0 ? c.R : k == 1 ? c.G : c.B;
            px[i + k] = (byte)MathF.Round((sc * sa + px[i + k] * da * (1 - sa)) / oa);
        }
        px[i + 3] = (byte)MathF.Round(oa * 255);
    }

    private static Rgba WithAlpha(this Rgba c, byte a) => c with { A = a };
}
