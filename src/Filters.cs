// Camera filters: a set of named amounts, and the engine that applies them to each frame.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Deskside
{
    class FilterSetting
    {
        public string Key, Label, Group; public int Min, Max;
        public FilterSetting(string key, string label, string group, int min, int max) { Key = key; Label = label; Group = group; Min = min; Max = max; }
    }

    // A filter is only the amounts that differ from zero, so saved files stay small and readable.
    class Filter
    {
        public Dictionary<string, int> Amounts = new Dictionary<string, int>();

        public static readonly FilterSetting[] All = {
            new FilterSetting("light", "Light", "Colour", -100, 100), new FilterSetting("contrast", "Contrast", "Colour", -100, 100),
            new FilterSetting("colour", "Colour strength", "Colour", -100, 100), new FilterSetting("warmth", "Warmth", "Colour", -100, 100),
            new FilterSetting("tint", "Green to pink", "Colour", -100, 100), new FilterSetting("fade", "Faded blacks", "Colour", 0, 100),
            new FilterSetting("wash", "Colour wash", "Style", 0, 100), new FilterSetting("hue", "Wash colour", "Style", 0, 360),
            new FilterSetting("glow", "Soft glow", "Style", 0, 100), new FilterSetting("blur", "Blur", "Style", 0, 100),
            new FilterSetting("vignette", "Dark edges", "Style", 0, 100), new FilterSetting("grain", "Film grain", "Style", 0, 100),
            new FilterSetting("poster", "Poster", "Style", 0, 100), new FilterSetting("pixel", "Pixels", "Style", 0, 100),
        };

        public static readonly KeyValuePair<string, Filter>[] BuiltIn = {
            Make("None"), Make("Lamplight", "warmth", 45, "light", 8, "glow", 25, "vignette", 25), Make("North window", "warmth", -35, "light", 12, "contrast", 10, "colour", -15),
            Make("Newsprint", "colour", -100, "contrast", 35, "grain", 30), Make("Old holiday", "fade", 45, "warmth", 30, "colour", -25, "grain", 18, "vignette", 30),
            Make("Punchy", "contrast", 30, "colour", 45), Make("Daydream", "glow", 70, "light", 10, "tint", 15, "contrast", -12),
            Make("Night signal", "wash", 85, "hue", 165, "contrast", 30, "vignette", 45), Make("Screenprint", "poster", 75, "colour", 55, "contrast", 25), Make("Arcade", "pixel", 40, "poster", 35, "colour", 40),
        };

        public static readonly KeyValuePair<string, Filter>[] Christmas = {
            Make("Christmas morning", "warmth", 28, "light", 12, "glow", 45, "colour", 18), Make("Candlelight", "warmth", 75, "light", -14, "contrast", 14, "glow", 40, "vignette", 60),
            Make("Mulled wine", "wash", 38, "hue", 350, "warmth", 25, "contrast", 16, "vignette", 40), Make("Evergreen", "tint", -45, "contrast", 18, "colour", 22, "warmth", -8, "vignette", 30),
            Make("Gingerbread", "wash", 45, "hue", 28, "warmth", 20, "contrast", 12, "glow", 20), Make("Frosty", "warmth", -60, "light", 16, "colour", -30, "glow", 45, "contrast", 8),
            Make("Silver bells", "colour", -88, "light", 10, "contrast", 26, "warmth", -14, "glow", 38), Make("Christmas card", "fade", 30, "warmth", 22, "colour", 28, "grain", 12, "vignette", 35),
        };
        public static IEnumerable<KeyValuePair<string, Filter>> Ready { get { return BuiltIn.Concat(Christmas); } }

        static KeyValuePair<string, Filter> Make(string name, params object[] pairs)
        {
            var f = new Filter();
            for (int i = 0; i < pairs.Length; i += 2) f.Amounts[(string)pairs[i]] = (int)pairs[i + 1];
            return new KeyValuePair<string, Filter>(name, f);
        }

        public int Get(string key) { int v; return Amounts.TryGetValue(key, out v) ? v : 0; }
        public Filter With(string key, int value)
        {
            var f = Copy();
            if (value == 0) f.Amounts.Remove(key); else f.Amounts[key] = value;
            return f;
        }
        public Filter Copy() { return new Filter { Amounts = new Dictionary<string, int>(Amounts) }; }
        public bool Same(Filter other) { return Amounts.Count == other.Amounts.Count && Amounts.All(p => other.Get(p.Key) == p.Value); }
    }

    // Works on 32-bit BGRA frames. One engine per preview; it reuses its buffers between frames.
    class FilterEngine
    {
        byte[] soft, spare; int[] vignette; int vignetteWidth, vignetteHeight, vignetteAmount; uint seed = 1;

        static int Clamp(double v) { return v < 0 ? 0 : v > 255 ? 255 : (int)(v + 0.5); }

        public void Apply(byte[] px, int width, int height, Filter f)
        {
            int count = width * height * 4;
            if (soft == null || soft.Length != count) { soft = new byte[count]; spare = new byte[count]; }
            int pixel = f.Get("pixel"), blur = f.Get("blur"), glow = f.Get("glow");
            if (pixel > 0) Pixelate(px, width, height, 2 + pixel * Math.Max(1, width / 26) / 100);
            if (blur > 0) { Soften(px, px, width, height, 1 + blur * width / 5000); }
            if (glow > 0) Soften(px, soft, width, height, Math.Max(2, width / 50));

            // Per-channel tone curves, worked out once per frame.
            double light = f.Get("light") * 0.7, contrast = f.Get("contrast") / 100.0, warm = f.Get("warmth") * 0.35, tint = f.Get("tint") * 0.3, fade = f.Get("fade") / 100.0;
            double slope = contrast >= 0 ? 1 + contrast * 1.2 : 1 + contrast * 0.7;
            int poster = f.Get("poster"); double steps = 12 - poster * 0.09;
            var tones = new int[3][];
            double[] shift = { -warm + tint * 0.5, -tint, warm + tint * 0.5 };
            for (int c = 0; c < 3; c++)
            {
                tones[c] = new int[256];
                for (int i = 0; i < 256; i++)
                {
                    double v = (i - 128) * slope + 128 + light;
                    v += shift[c] * (1 - Math.Abs(i - 128) / 200.0);
                    v = v * (1 - fade * 0.3) + 60 * fade;
                    tones[c][i] = Clamp(v);
                }
            }
            int[] tb = tones[0], tg = tones[1], tr = tones[2];
            var steps256 = new int[256];
            for (int i = 0; i < 256; i++) steps256[i] = poster > 0 ? Clamp(Math.Round(i / 255.0 * steps) / steps * 255) : i;

            int sat = 256 + f.Get("colour") * (f.Get("colour") > 0 ? 3 : 256) / (f.Get("colour") > 0 ? 1 : 100);
            int wash = f.Get("wash") * 256 / 100, glowMix = glow * 200 / 100, grain = f.Get("grain") * 70 / 100, dark = f.Get("vignette");
            int[] wb = null, wg = null, wr = null;
            if (wash > 0) WashCurves(f.Get("hue"), out wb, out wg, out wr);
            if (dark > 0) Vignette(width, height, dark);
            uint frameSeed = seed = seed * 1664525 + 1013904223;

            Parallel.For(0, height, y =>
            {
                uint noise = frameSeed ^ (uint)(y + 1) * 2654435761;
                for (int i = y * width * 4, n = y * width, end = i + width * 4; i < end; i += 4, n++)
                {
                    int b = px[i], g = px[i + 1], r = px[i + 2];
                    if (glowMix > 0)
                    {
                        b += (255 - b) * soft[i] / 255 * glowMix >> 9; g += (255 - g) * soft[i + 1] / 255 * glowMix >> 9; r += (255 - r) * soft[i + 2] / 255 * glowMix >> 9;
                    }
                    b = tb[b]; g = tg[g]; r = tr[r];
                    int grey = (b * 29 + g * 150 + r * 77) >> 8;
                    if (sat != 256) { b = grey + ((b - grey) * sat >> 8); g = grey + ((g - grey) * sat >> 8); r = grey + ((r - grey) * sat >> 8); }
                    if (wash > 0) { b += (wb[grey] - b) * wash >> 8; g += (wg[grey] - g) * wash >> 8; r += (wr[grey] - r) * wash >> 8; }
                    if (poster > 0) { b = steps256[b < 0 ? 0 : b > 255 ? 255 : b]; g = steps256[g < 0 ? 0 : g > 255 ? 255 : g]; r = steps256[r < 0 ? 0 : r > 255 ? 255 : r]; }
                    if (dark > 0) { int k = vignette[n]; b = b * k >> 8; g = g * k >> 8; r = r * k >> 8; }
                    if (grain > 0)
                    {
                        noise ^= noise << 13; noise ^= noise >> 17; noise ^= noise << 5;
                        int e = ((int)(noise & 255) - 128) * grain >> 8; b += e; g += e; r += e;
                    }
                    px[i] = (byte)(b < 0 ? 0 : b > 255 ? 255 : b); px[i + 1] = (byte)(g < 0 ? 0 : g > 255 ? 255 : g); px[i + 2] = (byte)(r < 0 ? 0 : r > 255 ? 255 : r); px[i + 3] = 255;
                }
            });
        }

        // Dark, mid and light versions of one hue, picked by how bright the pixel is.
        static void WashCurves(int hue, out int[] b, out int[] g, out int[] r)
        {
            b = new int[256]; g = new int[256]; r = new int[256];
            for (int i = 0; i < 256; i++)
            {
                double l = i / 255.0, s = 0.75 * (1 - Math.Abs(2 * l - 1));
                b[i] = Hue(hue + 240, l, s); g[i] = Hue(hue + 120, l, s); r[i] = Hue(hue, l, s);
            }
        }
        static int Hue(double h, double l, double s) { double k = Math.Abs(((h % 360 + 360) % 360) / 60 - 3) - 1; return Clamp((l + s * 0.5 * (Math.Max(0, Math.Min(1, k)) * 2 - 1)) * 255); }

        void Vignette(int w, int h, int amount)
        {
            if (vignette != null && vignetteWidth == w && vignetteHeight == h && vignetteAmount == amount) return;
            var map = new int[w * h];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                double dx = (x - w / 2.0) / (w / 2.0), dy = (y - h / 2.0) / (h / 2.0), d = Math.Max(0, (dx * dx + dy * dy) / 2 - 0.12) / 0.88;
                map[y * w + x] = (int)(256 * (1 - d * amount / 100.0));
            }
            vignette = map; vignetteWidth = w; vignetteHeight = h; vignetteAmount = amount;
        }

        static void Pixelate(byte[] px, int w, int h, int size)
        {
            Parallel.For(0, (h + size - 1) / size, by =>
            {
                for (int x0 = 0; x0 < w; x0 += size)
                {
                    int x1 = Math.Min(w, x0 + size), y0 = by * size, y1 = Math.Min(h, y0 + size), b = 0, g = 0, r = 0, n = (x1 - x0) * (y1 - y0);
                    for (int y = y0; y < y1; y++) for (int x = x0; x < x1; x++) { int i = (y * w + x) * 4; b += px[i]; g += px[i + 1]; r += px[i + 2]; }
                    for (int y = y0; y < y1; y++) for (int x = x0; x < x1; x++) { int i = (y * w + x) * 4; px[i] = (byte)(b / n); px[i + 1] = (byte)(g / n); px[i + 2] = (byte)(r / n); }
                }
            });
        }

        // A wide blur looks the same worked out on a smaller copy, and takes a fraction of the time.
        byte[] little;
        unsafe void Soften(byte[] from, byte[] to, int w, int h, int radius)
        {
            int by = radius >= 16 ? 4 : radius >= 6 ? 2 : 1; if (by == 1) { Blur(from, to, w, h, radius); return; }
            int W = (w + by - 1) / by, H = (h + by - 1) / by; if (little == null || little.Length != W * H * 4) little = new byte[W * H * 4];
            Parallel.For(0, H, Y =>
            {
                fixed (byte* a = from, b = little)
                {
                    int y0 = Y * by, y1 = Math.Min(h, y0 + by);
                    for (int X = 0; X < W; X++)
                    {
                        int x0 = X * by, x1 = Math.Min(w, x0 + by), n = (x1 - x0) * (y1 - y0), s0 = 0, s1 = 0, s2 = 0;
                        for (int y = y0; y < y1; y++) { byte* p = a + ((long)y * w + x0) * 4; for (int x = x0; x < x1; x++, p += 4) { s0 += p[0]; s1 += p[1]; s2 += p[2]; } }
                        byte* q = b + (Y * W + X) * 4; q[0] = (byte)(s0 / n); q[1] = (byte)(s1 / n); q[2] = (byte)(s2 / n); q[3] = 255;
                    }
                }
            });
            Blur(little, little, W, H, Math.Max(1, (radius + by / 2) / by));
            // Back up to size, blending between neighbours so no blocks show.
            Parallel.For(0, h, y =>
            {
                fixed (byte* a = little, b = to)
                {
                    int fy = Math.Max(0, (2 * y + 1) * 128 / by - 128), Y = Math.Min(H - 1, fy >> 8), Y2 = Math.Min(H - 1, Y + 1); fy &= 255;
                    byte* up = a + (long)Y * W * 4, low = a + (long)Y2 * W * 4, o = b + (long)y * w * 4;
                    for (int x = 0; x < w; x++, o += 4)
                    {
                        int fx = Math.Max(0, (2 * x + 1) * 128 / by - 128), X = Math.Min(W - 1, fx >> 8), l = X * 4, m = Math.Min(W - 1, X + 1) * 4; fx &= 255;
                        for (int c = 0; c < 3; c++) o[c] = (byte)(((up[l + c] * (256 - fx) + up[m + c] * fx) * (256 - fy) + (low[l + c] * (256 - fx) + low[m + c] * fx) * fy + 32768) >> 16);
                        o[3] = 255;
                    }
                }
            });
        }

        // Two box passes in each direction. The cost doesn't grow with the radius.
        void Blur(byte[] from, byte[] to, int w, int h, int radius)
        {
            radius = Math.Min(radius, Math.Min(w, h) / 2 - 1);
            for (int pass = 0; pass < 2; pass++)
            {
                byte[] a = pass == 0 ? from : to;
                Parallel.For(0, h, y => Line(a, spare, y * w * 4, 4, w, radius));
                Parallel.For(0, w, x => Line(spare, to, x * 4, w * 4, h, radius));
            }
        }

        static void Line(byte[] from, byte[] to, int start, int step, int n, int radius)
        {
            int size = radius * 2 + 1;
            for (int c = 0; c < 3; c++)
            {
                int o = start + c, sum = 0;
                for (int k = -radius; k <= radius; k++) sum += from[o + Math.Max(0, Math.Min(n - 1, k)) * step];
                for (int k = 0; k < n; k++)
                {
                    to[o + k * step] = (byte)(sum / size);
                    sum += from[o + Math.Min(n - 1, k + radius + 1) * step] - from[o + Math.Max(0, k - radius) * step];
                }
            }
        }
    }
}
