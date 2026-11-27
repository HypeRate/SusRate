using System.IO.Compression;
using SusRate.UI;

var outDir = args.Length > 0 ? args[0] : "sprite-preview";
Directory.CreateDirectory(outDir);

void Save(string name, SpriteArt.Image img) => File.WriteAllBytes(Path.Combine(outDir, name + ".png"), Png(img));

Save("heart-big", SpriteArt.Heart(256, SpriteArt.HeartRed, SpriteArt.HeartShade));
Save("heart", SpriteArt.Heart(128, SpriteArt.HeartRed, SpriteArt.HeartShade));
Save("heart-plain", SpriteArt.Heart(128, SpriteArt.HeartRed, SpriteArt.HeartShade, shine: false));
Save("heart-plain-grey", SpriteArt.Heart(128, SpriteArt.Grey, SpriteArt.GreyShade, shine: false));
Save("heart-grey", SpriteArt.Heart(128, SpriteArt.Grey, SpriteArt.GreyShade));
Save("panel", SpriteArt.Panel(96, 30, 7, SpriteArt.Rgba.Hex(0xF4F4F6), SpriteArt.Black));
Save("header", SpriteArt.Panel(96, 30, 7, SpriteArt.HeartRed, SpriteArt.Black));
Save("badge", SpriteArt.Panel(96, 40, 6, SpriteArt.Rgba.Hex(0x14161B, 215), SpriteArt.Black));
Save("input", SpriteArt.Panel(64, 16, 5, SpriteArt.White, SpriteArt.Black));
Save("button-green", SpriteArt.Button(64, 18, 5, SpriteArt.Green, SpriteArt.Rgba.Hex(0x23843A)));
Save("button-grey", SpriteArt.Button(64, 18, 5, SpriteArt.Rgba.Hex(0xC9CCD3), SpriteArt.Rgba.Hex(0x8E929B)));
Save("close", SpriteArt.Close(96));
Save("check-on", SpriteArt.Checkbox(64, true));
Save("check-off", SpriteArt.Checkbox(64, false));
Save("dot-green", SpriteArt.Dot(32, SpriteArt.Green));
Save("dot-red", SpriteArt.Dot(32, SpriteArt.HeartRed));
Save("dot-yellow", SpriteArt.Dot(32, SpriteArt.Rgba.Hex(0xF5C518)));
Save("input-focus", SpriteArt.Panel(64, 16, 5, SpriteArt.Rgba.Hex(0xFFF6D6), SpriteArt.Rgba.Hex(0x1A1A1A)));
Save("dot-grey", SpriteArt.Dot(32, SpriteArt.Grey));
var calm = new float[] { 94, 95, 96, 95, 97, 96, 96, 95, 96, 97 };
var spike = new float[] { 101, 102, 101, 103, 104, 109, 116, 124, 129, 131 };
var lowish = new float[] { 80, 79, 81, 80, 78, 79, 80, 79, 79, 79 };
Save("trace-calm", SpriteArt.Polygraph(132, 52, calm, SpriteArt.Rgba.Hex(0x4CF07A)));
Save("trace-low", SpriteArt.Polygraph(132, 52, lowish, SpriteArt.Rgba.Hex(0x4CF07A)));
Save("trace-spike", SpriteArt.Polygraph(132, 52, spike, SpriteArt.Rgba.Hex(0xFFD23F)));
Save("badge-alarm", SpriteArt.Panel(96, 40, 6, SpriteArt.Rgba.Hex(0xC8102E, 235), SpriteArt.Black));
var calmLong = new float[] { 95, 96, 97, 96, 95, 96, 98, 97, 96, 95, 96, 97 };
var spikeLong = new float[] { 100, 101, 100, 102, 101, 103, 106, 112, 119, 125, 129, 131 };
Save("strip-calm", SpriteArt.Polygraph(400, 40, calmLong, SpriteArt.Rgba.Hex(0x2FBF5A), false));
Save("strip-spike", SpriteArt.Polygraph(400, 40, spikeLong, SpriteArt.Rgba.Hex(0xE5233B), false));
Save("glow-red", SpriteArt.Glow(96, 22, 18, SpriteArt.Rgba.Hex(0xFF2A44, 230)));
Save("sticker", SpriteArt.Sticker(96, SpriteArt.White));
Save("sticker-red", SpriteArt.Sticker(96, SpriteArt.Rgba.Hex(0xFFE3E7)));
Save("game-tile", SpriteArt.GameTile(64, SpriteArt.Rgba.Hex(0xB4B9BE), SpriteArt.Rgba.Hex(0xC6CACE), SpriteArt.Rgba.Hex(0x8C9197)));
Save("game-frame", SpriteArt.GameFrame(64));
Console.WriteLine($"Wrote sprites to {Path.GetFullPath(outDir)}");

static byte[] Png(SpriteArt.Image img)
{
    var raw = new MemoryStream();
    for (var y = img.Height - 1; y >= 0; y--) // stored bottom row first, PNG wants top first
    {
        raw.WriteByte(0);
        raw.Write(img.Pixels, y * img.Width * 4, img.Width * 4);
    }
    var z = new MemoryStream();
    using (var zs = new ZLibStream(z, CompressionLevel.Optimal, true)) zs.Write(raw.ToArray());

    var png = new MemoryStream();
    png.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });
    var ihdr = new byte[13];
    BE(ihdr, 0, img.Width); BE(ihdr, 4, img.Height);
    ihdr[8] = 8; ihdr[9] = 6;
    Chunk(png, "IHDR", ihdr);
    Chunk(png, "IDAT", z.ToArray());
    Chunk(png, "IEND", Array.Empty<byte>());
    return png.ToArray();
}

static void BE(byte[] b, int o, int v) { b[o] = (byte)(v >> 24); b[o + 1] = (byte)(v >> 16); b[o + 2] = (byte)(v >> 8); b[o + 3] = (byte)v; }

static void Chunk(Stream s, string type, byte[] data)
{
    var len = new byte[4]; BE(len, 0, data.Length); s.Write(len);
    var td = System.Text.Encoding.ASCII.GetBytes(type).Concat(data).ToArray();
    s.Write(td);
    var crc = new byte[4]; BE(crc, 0, (int)Crc(td)); s.Write(crc);
}

static uint Crc(byte[] d)
{
    var c = 0xFFFFFFFFu;
    foreach (var b in d)
    {
        c ^= b;
        for (var k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xEDB88320u ^ (c >> 1) : c >> 1;
    }
    return c ^ 0xFFFFFFFFu;
}
