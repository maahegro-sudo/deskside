// More moving backgrounds. What stays the same is painted once, so only what moves is worked out for each picture.
using System;
using System.Collections.Generic;
using System.Linq;

namespace Deskside
{
    static partial class Places
    {
        // Like Once, for things that aren't just numbers.
        static Func<float, T> Each<T>(Func<float, T> make) { Tuple<float, T> last = null; return t => { var l = last; if (l == null || l.Item1 != t) last = l = Tuple.Create(t, make(t)); return l.Item2; }; }
        static float Mix1(float a, float b, float k) { return a + (b - a) * k; }
        static float Cos(float x) { return Sin(x + 1.5707963f); }

        // What only depends on how far across a spot is, worked out once for each picture: a few numbers for every column, from a little left of the picture to a little right of it.
        const int Columns = 1080; const float Beside = 0.12f, PerColumn = Columns / (Wide + 2 * Beside);
        static Func<float, float[]> Across(int many, Func<int, float, float, float> make) { return Once(t => { var all = new float[(Columns + 2) * many]; for (int n = 0, k = 0; n < Columns + 2; n++) for (int i = 0; i < many; i++) all[k++] = make(i, n / PerColumn - Beside, t); return all; }); }
        static int Column(float x, out float part) { x = (x + Beside) * PerColumn; x = x < 0 ? 0 : x > Columns ? Columns : x; int n = (int)x; part = x - n; return n; }
        static float Between(float[] all, int at, int many, float part) { float a = all[at]; return a + (all[at + many] - a) * part; }
        // The angle of a line, off by less than 0.0004.
        static float Angle(float y, float x)
        {
            float ax = Abs(x), ay = Abs(y); bool steep = ay > ax; float q = steep ? ax / ay : ax == 0 ? 0 : ay / ax, z = q * q, a = ((-0.046496475f * z + 0.15931422f) * z - 0.32762276f) * z * q + q; if (steep) a = 1.5707963f - a; if (x < 0) a = 3.1415927f - a; return y < 0 ? -a : a;
        }

        // ---- colours and light

        static Shade Flow(int a, int b, int c, int d, int shine)
        {
            V va = new V(a), vb = new V(b), vc = new V(c), vd = new V(d), vs = new V(shine);
            return (x, y, t) =>
            {
                float q = t * 0.13f, u = x + 0.3f * Sin(y * 1.9f + q) + 0.12f * Sin(y * 3.7f - q * 1.3f), v = y + 0.26f * Sin(x * 1.6f - q * 0.8f) + 0.1f * Sin(x * 3.3f + q * 1.1f);
                float p = 0.5f + 0.5f * Sin(u * 1.9f + q * 0.7f), r = 0.5f + 0.5f * Sin(v * 2.7f - q * 0.9f + u), s = 0.5f + 0.5f * Sin((u - v) * 1.8f + q * 0.6f + 2); V m = Mix(Mix(Mix(va, vb, p), vc, r * r), vd, s * s * 0.8f); return Mix(m, vs, 0.55f * p * p * s * r);
            };
        }

        // Thin lines of light that swing slowly.
        static Shade LightLines(int one, int two)
        {
            V a = new V(one), b = new V(two); const int many = 22; var table = Once(t => { var all = new float[many * 641]; for (int i = 0; i < many; i++) { float k = i / (many - 1f); for (int n = 0; n <= 640; n++) { float x = n * Wide / 640; all[n * many + i] = 0.55f + 0.17f * Sin(x * 1.7f + t * 0.21f + k * 1.5f) * (0.5f + k) + 0.09f * Sin(x * 3.6f - t * 0.17f + k * 2.6f) + (k - 0.5f) * 0.3f * Sin(x * 1.3f + t * 0.11f + 0.7f); } } return all; });
            // Which lines come near each 48th of a column, a bit for each.
            var close = Each(t => { var all = table(t); var bits = new int[640 * 48]; for (int n = 0; n < 640; n++) for (int i = 0; i < many; i++) { float at = all[n * many + i]; int low = Math.Min(47, Floor((at + 0.0452f) * 48)); for (int k = Math.Max(0, Floor((at - 0.0452f) * 48)); k <= low; k++) bits[n * 48 + k] |= 1 << i; } return bits; });
            return (x, y, t) =>
            {
                var all = table(t); int n = (int)(x * 640 / Wide); if (n < 0) n = 0; else if (n > 639) n = 639; int part = (int)(y * 48), here = close(t)[n * 48 + (part < 0 ? 0 : part > 47 ? 47 : part)]; n *= many; float dx = x - 0.9f, dy = y - 0.55f; V c = new V(0x05070F) + Mix(b, a, y) * (0.13f * Exp(-(dx * dx + dy * dy * 3) * 1.3f)); float w1 = 0, w2 = 0;
                for (int i = 0; here != 0; i++, here >>= 1) { if ((here & 1) == 0) continue; float d = y - all[n + i]; if (d > 0.045f || d < -0.045f) continue; float slope = (all[n + many + i] - all[n + i]) * 360, e = d * d / (1 + slope * slope), g = 0.0000021f / (e + 0.0000026f) * (1 - Abs(d) / 0.045f); float k = i / (many - 1f); w1 += g * (1 - k); w2 += g * k; }
                return c + a * (w1 * 0.55f) + b * (w2 * 0.55f) + new V(1, 1, 1) * (0.09f * (w1 + w2)) * Bell(dx * 1.1f);
            };
        }

        // Lights out of focus that drift, each at its own pace.
        static Shade Bokeh(int back, int glow, int[] tones, int many)
        {
            V b = new V(back), g = new V(glow); var all = tones.Select(c => new V(c)).ToArray();
            var now = Each(t =>
            {
                var lamps = new List<Lamp>(); for (int i = 0; i < many; i++) { float far = Rnd(i, 1, 31), size = 0.02f + 0.1f * far * far, up = Part(Rnd(i, 2, 31) - t * (0.003f + 0.006f * far)); lamps.Add(new Lamp { X = Part(Rnd(i, 3, 31) + 0.0035f * t * (Rnd(i, 4, 31) - 0.5f)) * 2.2f - 0.2f, Y = up * 1.3f - 0.15f + 0.012f * Sin(t * 0.3f + i), Size = size, Bright = (0.5f - 0.3f * far) * (0.7f + 0.3f * Sin(t * (0.4f + 0.7f * Rnd(i, 5, 31)) + i)) * Ease(0, 0.1f, up) * Ease(1, 0.9f, up), Colour = all[(int)(Rnd(i, 6, 31) * all.Length)] }); } return Near(lamps);
            });
            return (x, y, t) => { float dx = x - 1.15f, dy = y - 0.75f; return Mix(b, g, 0.85f * Exp(-(dx * dx + dy * dy) * 1.7f) + 0.2f * Fog(x * 0.4f + t * 0.002f, y * 0.4f)) + Lamps(now(t), x, y, 0); };
        }

        // Ink that curls through water, or gold through black.
        static Shade Ink(int water, int one, int two, int three, bool gold)
        {
            V w = new V(water), a = new V(one), b = new V(two), c3 = new V(three);
            return (x, y, t) =>
            {
                float s = t * 0.055f, u = x * 2.1f + 0.5f, v = y * 2.1f; for (int i = 1; i < 5; i++) { float k = i * 1.35f, m = 0.95f / i; float nu = u + m * Sin(k * v + s * (1 + 0.23f * i) + i * 1.7f); v += m * Sin(k * nu - s * (1.2f - 0.11f * i) + i * 2.9f); u = nu; }
                float p = 0.5f + 0.5f * Sin(u * 1.1f + v * 0.7f), q = 0.5f + 0.5f * Sin(v * 1.3f - u * 0.5f + 1), r = 0.5f + 0.5f * Sin(u * 2.3f - v * 1.7f + s);
                if (gold) { float shine = p * p * p, edge = Ease(0.62f, 0.98f, r) * Ease(0.15f, 0.8f, q); V c0 = Mix(w, a, q); c0 = Mix(c0, b, Ease(0.3f, 0.95f, p) * (0.25f + 0.75f * q)); return Mix(c0, c3, 0.8f * edge * shine + 0.35f * edge) + c3 * (0.4f * Power8(edge * p)); }
                float wisp = 0.86f + 0.28f * Fog(u * 0.13f, v * 0.13f); V c = Mix(w, a, Ease(0.3f, 0.85f, p) * wisp); c = Mix(c, b, Ease(0.45f, 1, q) * 0.85f * wisp); return Mix(c, c3, Ease(0.55f, 1, r) * (0.25f + 0.6f * p));
            };
        }

        static float Power8(float x) { x *= x; x *= x; return x * x; }

        // Rings of light that come nearer.
        static Shade Tunnel()
        {
            Func<int, V> paint = k => Mix(Mix(0x2AD4FF, 0x8A4BFF, 0.5f + 0.5f * Sin(k * 0.9f)), new V(0xFF3FA4), Ease(0.55f, 1, 0.5f + 0.5f * Sin(k * 0.53f + 1))); var tilt = Once(t => { float turn = 0.12f * Sin(t * 0.13f); return new[] { Cos(turn), Sin(turn) }; });
            // The rings in sight, from the nearest on.
            var tones = Each(t => { int from = Floor(t * 0.55f); var all = new V[64]; for (int k = 0; k < 64; k++) all[k] = paint(from + k); return all; });
            return (x, y, t) =>
            {
                float dx = x - Wide / 2, dy = y - 0.5f, cos = tilt(t)[0], sin = tilt(t)[1], ax = dx * cos - dy * sin, ay = dy * cos + dx * sin, r = Math.Max(Abs(ax) * 0.866f + Abs(ay) * 0.5f, Abs(ay)) + 0.0001f, z = 0.32f / r + t * 0.55f; int k = Floor(z); float f = z - k, near = Ease(0.015f, 0.55f, r);
                float a = Angle(ay, ax) / Tau * 6 + 0.5f, corner = Abs(Part(a) - 0.5f), beam = Exp(-Abs(f - 0.5f) * (26 - 12 * near)), rail = Exp(-(0.5f - corner) * 34); int ring = k - Floor(t * 0.55f); V tone = ring >= 0 && ring < 64 ? tones(t)[ring] : paint(k);
                V c = new V(0x04050D) + Mix(new V(0x0A1030), new V(0x1A0F38), f) * (near * 0.85f); float lit = Rnd(k, 3) > 0.25f ? 1 : 0.25f; return c + tone * (beam * near * 1.25f * lit) + new V(1, 1, 1) * (0.55f * Exp(-Abs(f - 0.5f) * 90) * near * lit) + new V(0.25, 0.5, 1) * (rail * near * 0.4f) + new V(0.4, 0.55, 1) * (0.7f * Exp(-r * 17));
            };
        }

        // Some are quicker to draw as dots and lines on top of a painted picture than spot by spot.
        static Func<int, int, Action<byte[], float>> On(Shade back, Action<byte[], int, int, float> draw)
        {
            return (w, h) => { var still = new byte[w * h * 4]; Draw(back, still, w, h, 0, true); return (px, t) => { Buffer.BlockCopy(still, 0, px, 0, still.Length); draw(px, w, h, t); }; };
        }
        static void Add(byte[] px, int at, V c, float k)
        {
            int b = px[at] + (int)(c.B * k * 255), g = px[at + 1] + (int)(c.G * k * 255), r = px[at + 2] + (int)(c.R * k * 255); px[at] = (byte)(b > 255 ? 255 : b); px[at + 1] = (byte)(g > 255 ? 255 : g); px[at + 2] = (byte)(r > 255 ? 255 : r);
        }
        // A soft dot: x, y and size as elsewhere, from 0 to 1 down the picture.
        static void Dot(byte[] px, int w, int h, float x, float y, float r, V c, float k)
        {
            x = (x - Wide / 2) * h + w / 2f; y *= h; r = Math.Max(r * h, 0.9f); int l = Math.Max(0, (int)(x - r)), e = Math.Min(w - 1, (int)(x + r) + 1), top = Math.Max(0, (int)(y - r)), low = Math.Min(h - 1, (int)(y + r) + 1); float m = 1 / (r * r);
            for (int j = top; j <= low; j++) for (int i = l; i <= e; i++) { float dx = i + 0.5f - x, dy = j + 0.5f - y, d = 1 - (dx * dx + dy * dy) * m; if (d > 0) Add(px, (j * w + i) * 4, c, k * d * d * (3 - 2 * d)); }
        }
        static void Thread(byte[] px, int w, int h, float ax, float ay, float bx, float by, float wide, V c, float k)
        {
            ax = (ax - Wide / 2) * h + w / 2f; bx = (bx - Wide / 2) * h + w / 2f; ay *= h; by *= h; wide = Math.Max(wide * h, 0.8f); bool steep = Abs(by - ay) > Abs(bx - ax); if (steep) { float n = ax; ax = ay; ay = n; n = bx; bx = by; by = n; } if (ax > bx) { float n = ax; ax = bx; bx = n; n = ay; ay = by; by = n; } if (bx - ax < 0.5f) return;
            float slope = (by - ay) / (bx - ax), across = wide * Root(1 + slope * slope); int most = steep ? h : w, other = steep ? w : h;
            for (int i = Math.Max(0, (int)ax); i <= Math.Min(most - 1, (int)bx); i++) { float mid = ay + (i + 0.5f - ax) * slope; for (int j = Math.Max(0, (int)(mid - across)); j <= Math.Min(other - 1, (int)(mid + across)); j++) { float d = 1 - Abs(j + 0.5f - mid) / across; if (d > 0) Add(px, (steep ? i * w + j : j * w + i) * 4, c, k * d); } }
        }

        // Which tile each spot is in never changes, so for each picture only the tiles' colours are worked out.
        static Action<byte[], float> HexPulse(int w, int h)
        {
            const float size = 0.062f; const int cols = 40, rows = 24; var tile = new short[w * h]; var face = new float[w * h]; var rim = new float[w * h]; var dark = new float[w * h];
            Rows.For(0, h, j => { for (int i = 0; i < w; i++) for (int n = 0; n < 4; n++)
            {
                float x = (i + 0.25f + 0.5f * (n & 1) - w / 2f) / h + Wide / 2, y = (j + 0.25f + 0.5f * (n >> 1)) / h, q = (0.57735f * x - y / 3) / size, r = 2 / 3f * y / size, s = -q - r; int a = Floor(q + 0.5f), b = Floor(r + 0.5f), c = Floor(s + 0.5f); float da = Abs(a - q), db = Abs(b - r), dc = Abs(c - s); if (da > db && da > dc) a = -b - c; else if (db > dc) b = -a - c;
                float dx = Abs(x - size * 1.732f * (a + b / 2f)), dy = Abs(y - size * 1.5f * b), d = Math.Max(dx, dx * 0.5f + dy * 0.866f) / (size * 0.866f), gap = 1 - 0.8f * Ease(0.94f, 0.97f, d); int at = j * w + i; tile[at] = (short)(Math.Max(0, Math.Min(rows - 1, b + 1)) * cols + Math.Max(0, Math.Min(cols - 1, a + 12)));
                face[at] += (0.2f + 0.35f * d * d) * gap / 4; rim[at] += Ease(0.8f, 0.9f, d) * Ease(0.965f, 0.92f, d) * gap / 4; dark[at] += (1.15f - 0.4f * d) * gap / 4;
            } });
            var now = new V[cols * rows]; var lit = new float[cols * rows]; var own1 = new float[cols * rows]; var step = new V(0x0B0E16);
            return (px, t) =>
            {
                for (int k = 0; k < now.Length; k++)
                {
                    int a = k % cols - 12, b = k / cols - 1; float mx = size * 1.732f * (a + b / 2f), my = size * 1.5f * b, g = Rnd(a, b, 5), wave = 0.5f + 0.5f * Sin(mx * 3.1f + my * 1.7f - t * 0.7f + 1.6f * Sin(my * 2.6f + t * 0.23f)), own = Math.Max(0, Sin(t * (0.25f + 0.4f * g) + g * 40));
                    lit[k] = (float)Math.Pow(wave, 5) * 0.85f + own * own * own * own * 0.5f * (g > 0.6f ? 1 : 0); own1[k] = 0.75f + 0.5f * g; now[k] = Mix(Mix(0x1F6BFF, 0x19E0D0, 0.5f + 0.5f * Sin(mx * 2 + t * 0.1f)), new V(0x9A4BFF), Ease(0.3f, 1, my + 0.2f * Sin(t * 0.13f)));
                }
                Rows.Calmly(h, j => { for (int i = 0, n = j * w; i < w; i++, n++) { int k = tile[n]; float l = lit[k], add = l * face[n] + rim[n] * (0.1f + 1.15f * l), d = dark[n] * own1[k]; V c = now[k]; int at = n * 4; px[at] = Byte(Cap(step.B * d + c.B * add) * 255); px[at + 1] = Byte(Cap(step.G * d + c.G * add) * 255); px[at + 2] = Byte(Cap(step.R * d + c.R * add) * 255); px[at + 3] = 255; } });
            };
        }

        // Dots joined by lines where they come close to each other.
        static void Network(byte[] px, int w, int h, float t)
        {
            const float cell = 0.145f; const int cols = 16, rows = 10; var x = new float[cols * rows]; var y = new float[cols * rows];
            for (int j = 0; j < rows; j++) for (int i = 0; i < cols; i++) { int k = j * cols + i; x[k] = (i - 1 + 0.55f * Sin(t * (0.12f + 0.2f * Rnd(i, j, 1)) + 40 * Rnd(i, j, 2))) * cell; y[k] = (j - 1 + 0.55f * Sin(t * (0.12f + 0.2f * Rnd(i, j, 3)) + 40 * Rnd(i, j, 4))) * cell; }
            for (int a = 0; a < x.Length; a++)
            {
                float lx = x[a] - 1.25f, ly = y[a] - 0.35f, glow = 0.45f + 0.6f * Exp(-(lx * lx + ly * ly) * 1.6f), size = 0.0035f + 0.003f * Rnd(a, 5);
                for (int b = a + 1; b < Math.Min(x.Length, a + 2 * cols + 3); b++) { float dx = x[a] - x[b], dy = y[a] - y[b], d = Root(dx * dx + dy * dy); if (d < 0.2f) Thread(px, w, h, x[a], y[a], x[b], y[b], 0.0016f, new V(0.2, 0.6, 0.95), Ease(0.2f, 0.07f, d) * glow * 0.75f); }
                Dot(px, w, h, x[a], y[a], size, new V(0.7, 0.95, 1), 1.1f * glow); Dot(px, w, h, x[a], y[a], size * 5.5f, new V(0.15, 0.5, 0.9), 0.4f * glow);
            }
        }
        static V Deep(float x, float y, float t) { float lx = x - 1.25f, ly = y - 0.35f; return Mix(0x050B18, 0x0F2C4A, Exp(-(lx * lx + ly * ly) * 1.6f) + 0.25f * Fog(x * 0.4f, y * 0.4f)); }

        // A sea of dots that rises and falls.
        static void DotWave(byte[] px, int w, int h, float t)
        {
            for (int row = 0; row < 44; row++)
            {
                float z = 4.6f * (float)Math.Pow(0.93, row), k = 1 / z, fade = Ease(4.7f, 2, z), step = 0.062f * k; int half = (int)(0.95f / step) + 1; if (half > 90) half = 90;
                for (int i = -half; i <= half; i++)
                {
                    float wx = i * 0.062f, high = 0.5f * Sin(wx * 2.4f + t * 0.6f) * Cos(z * 1.7f + t * 0.35f) + 0.32f * Sin(wx * 4.1f - t * 0.45f + z * 2.6f) + 0.2f * Sin(z * 5.2f - t * 0.8f), y = 0.33f + k * (0.36f - 0.15f * high); if (y > 1.03f) continue;
                    V c = Mix(new V(0.16, 0.3, 1), new V(1, 0.3, 0.72), 0.5f + 0.62f * high); float r = 0.0021f + 0.0034f * k * (0.8f + 0.35f * high); Dot(px, w, h, Wide / 2 + wx * k, y, r, c, (0.22f + 0.95f * fade) * (0.72f + 0.5f * high)); if (high > 0.45f && k > 0.4f) Dot(px, w, h, Wide / 2 + wx * k, y, r * 3.2f, c, 0.16f * fade);
                }
            }
        }
        static V Dusk(float x, float y, float t) { float dx = x - Wide / 2, dy = y - 0.36f; return Mix(0x060612, 0x120A2A, y) + new V(0.3, 0.12, 0.55) * (0.4f * Exp(-dy * dy * 26 - dx * dx * 1.2f)); }

        static Shade CodeRain()
        {
            const float w = 0.0165f, h = 0.027f; const int most = 200;
            // How far down each column's first sign is, and how long the column is.
            var fall = Once(t => { var all = new float[most * 4]; for (int layer = 0; layer < 2; layer++) for (int i = 0; i < most; i++) { float pace = (2.4f + 5 * Rnd(i, 1, layer + 40)) * (0.6f + 0.5f * layer), rows = 1 / (h * (layer == 0 ? 0.62f : 1.1f)), len = rows * (0.35f + 0.6f * Rnd(i, 2, layer + 40)), loop = rows + len + 8; int k = (layer * most + i) * 2; all[k] = Part(t * pace / loop + Rnd(i, 3, layer + 40)) * loop; all[k + 1] = len; } return all; });
            return (x, y, t) =>
            {
                V sum = new V(0x020806); var all = fall(t); for (int layer = 0; layer < 2; layer++)
                {
                    float k = layer == 0 ? 0.62f : 1.1f, gx = x / (w * k), gy = y / (h * k); int i = Floor(gx), j = Floor(gy); int at = (layer * most + Math.Max(0, Math.Min(most - 1, i))) * 2; float len = all[at + 1], back = all[at] - j; if (back < 0 || back > len) continue; back = Floor(back);
                    // Signs made of a few strokes on a small grid, that now and then change.
                    float u = (gx - i) * 6 - 0.5f, v = (gy - j) * 7 - 0.5f; int a = Floor(u), b = Floor(v); if (a < 0 || a > 4 || b < 0 || b > 5) continue; int sign = (int)(Rnd(i, j, Floor(t * (0.3f + Rnd(i, j, 9)) + Rnd(i, j, 8))) * 4096); int side = a > 2 ? 4 - a : a; bool on = Rnd(side + b * 3, sign, 11) > 0.52f || a == 2 && (sign & 1) == 0; if (!on) continue; float px = Abs(u - a - 0.5f), py = Abs(v - b - 0.5f), ink = Ease(0.62f, 0.4f, Math.Max(px, py)), fade = 1 - back / len;
                    sum += (back < 1 ? new V(0.8, 1.1, 0.9) : Mix(new V(0.01, 0.3, 0.14), new V(0.12, 0.95, 0.42), fade)) * (ink * fade * (layer == 0 ? 0.34f : 1));
                }
                return sum + new V(0.01, 0.09, 0.045) * Exp(-(y - 0.5f) * (y - 0.5f) * 5);
            };
        }

        static Shade MusicBars()
        {
            const int many = 48; var bars = Once(t => { var all = new float[many]; for (int i = 0; i < many; i++) { float far = Abs(i - 23.5f) / 24, beat = 0.5f + 0.5f * Sin(t * 3.6f); all[i] = 0.035f + 0.4f * (1 - 0.6f * far) * (0.25f + 0.75f * Fog(i * 0.083f + 0.2f, t * 0.19f)) * (0.35f + 0.9f * Fog(i * 0.031f, 0.4f + t * 0.36f)) + 0.05f * beat * (1 - far); } return all; });
            const float floor = 0.66f; var tones = new V[many]; for (int i = 0; i < many; i++) tones[i] = Mix(Mix(0x19D3FF, 0x7A5CFF, i / 24f), new V(0xFF4FA0), Ease(20, 47, i));
            var wall = Bake(320, 180, (x, y, t) => { float dx = x - Wide / 2; return Mix(0x080A18, 0x1A0F33, Ease(0, floor, y)) + new V(0.35, 0.12, 0.6) * 0.45f * Exp(-dx * dx * 2.2f - (y - 0.5f) * (y - 0.5f) * 9); }); var ground = Bake(320, 180, (x, y, t) => { float dx = x - Wide / 2; return new V(0x06070F) + new V(0.2, 0.08, 0.35) * 0.4f * Exp(-(y - floor) * 7) * Exp(-dx * dx * 2); });
            return (x, y, t) =>
            {
                var all = bars(t); bool below = y > floor; V c = below ? ground(x, y, 0) : wall(x, y, 0); float up = below ? (y - floor) * 1.25f : floor - y;
                float g = (x - 0.05f) / ((Wide - 0.1f) / many); int i = Floor(g); if (i < 0 || i >= many) return c; float u = Abs(g - i - 0.5f), high = all[i]; V tone = tones[i]; float glow = Exp(-Math.Max(0, up - high) * 16) * 0.12f, part = Part(up / 0.0165f), body = u < 0.33f && up < high ? Ease(0.42f, 0.34f, Abs(part - 0.5f)) * (0.55f + 0.75f * up / 0.4f) : 0; float weak = below ? 0.32f * Exp(-(y - floor) * 5.5f) : 1;
                return c + tone * ((body + glow) * weak) + new V(1, 1, 1) * (body > 0 && up > high - 0.02f ? 0.4f * weak * body : 0);
            };
        }

        static Shade Bubbles()
        {
            var now = Once(t => { var all = new float[26 * 4]; for (int i = 0; i < 26; i++) { float far = Rnd(i, 1, 33), up = Part(Rnd(i, 2, 33) + t * (0.008f + 0.016f * far)), r = 0.022f + 0.075f * far * far; all[i * 4] = Rnd(i, 3, 33) * 1.9f - 0.06f + 0.03f * Sin(t * 0.4f + i * 2); all[i * 4 + 1] = 1.12f - up * 1.25f; all[i * 4 + 2] = r; all[i * 4 + 3] = 0.45f + 0.55f * far; } return all; }); var back = Blend(0xCFE4FA, 0xE9D5F5, 0xFCE3E1, 0xBFE6EC);
            return (x, y, t) =>
            {
                V c = back(x, y, 0); var all = now(t);
                for (int i = 0; i < 104; i += 4)
                {
                    float r = all[i + 2], dy = y - all[i + 1]; if (dy > r || dy < -r) continue; float dx = x - all[i]; if (dx > r || dx < -r) continue; dx /= r; dy /= r; float d2 = dx * dx + dy * dy; if (d2 > 1) continue; float d = Root(d2), rim = d2 * d2 * d2, hue = d * 5 + dx * 2.2f + dy * 1.4f + t * 0.35f + i, strong = all[i + 3];
                    V film = new V(0.5f + 0.5f * Sin(hue), 0.5f + 0.5f * Sin(hue + 2.1f), 0.5f + 0.5f * Sin(hue + 4.2f)); c = Mix(c, Mix(c * 0.96f, film, 0.4f), (0.1f + 0.75f * rim) * strong * Ease(1, 0.96f, d)); float hx = dx + 0.38f, hy = dy + 0.44f, sx = dx - 0.42f, sy = dy - 0.46f; c += new V(1, 1, 1) * ((0.85f * Ease(0.2f, 0.06f, Root(hx * hx * 0.7f + hy * hy * 1.6f)) + 0.28f * Ease(0.13f, 0.02f, Root(sx * sx + sy * sy)) + 0.22f * Ease(0.86f, 0.97f, d) * Ease(1, 0.97f, d)) * strong);
                }
                return c;
            };
        }

        // ---- space

        static Shade Orbit()
        {
            // Mostly the round edge of the Earth at night turning to day, seen from a space station.
            const float mx = 0.95f, my = 2.05f, r = 1.42f; Func<float, V> glow = side => Mix(new V(0.16, 0.34, 0.95), new V(0.45, 0.75, 1.1), side);
            var space = Bake(960, 540, (x, y, t) =>
            {
                float dx = x - mx, dy = y - my, side = Ease(-0.75f, 0.95f, dx), rim = Math.Max(0, Root(dx * dx + dy * dy) - r); V stars = new V(0x02030A) + new V(0.9, 0.95, 1) * (Star(x, y, 34, 0.12f) * 0.8f + Star(x * 0.8f + y * 0.6f, y * 0.8f - x * 0.6f, 78, 0.2f) * 0.5f);
                return stars + glow(side) * ((0.12f + 0.95f * side) * (Exp(-rim * 60) + 0.28f * Exp(-rim * 14))) + new V(1.3, 1.1, 0.85) * (Exp(-((x - 1.7f) * (x - 1.7f) + (y - 0.73f) * (y - 0.73f)) * 30) * 0.75f);
            });
            // Where on the globe each spot is.
            var globe = Bake(960, 540, (x, y, t) => { float nx = (x - mx) / r, ny = (y - my) / r; return new V(Math.Atan2(nx, Math.Sqrt(Math.Max(0, 1 - nx * nx - ny * ny))), Math.Asin(Math.Max(-1, Math.Min(1, ny))) * 1.15, 0); });
            return (x, y, t) =>
            {
                float dx = x - mx, dy = y - my, d = Root(dx * dx + dy * dy), rim = d - r; if (rim > 0) return space(x, y, 0);
                float side = Ease(-0.75f, 0.95f, dx), ny = dy / r; V air = glow(side), place = globe(x, y, 0); float u = place.R * 0.42f + t * 0.0016f, v = place.G * 0.62f; float land = Ease(0.5f, 0.55f, Fog(u + 0.1f, v) * 0.72f + Fog(u * 3.1f, v * 3.1f) * 0.28f), swirl = Fog(u * 1.3f + 0.4f, v * 1.3f + t * 0.0004f), clouds = Ease(0.44f, 0.78f, Fog(u * 2 + 0.24f * swirl + t * 0.0006f, v * 3 + 0.3f * swirl) * 0.7f + Fog(u * 6.3f, v * 7) * 0.3f), light = Ease(-0.42f, 0.6f, dx + 0.1f * ny);
                V day = Mix(Mix(0x0A3A7A, 0x1767A8, Fog(u * 2, v * 2)), Mix(0x4C6A38, 0xB0945C, Fog(u * 4 + 0.2f, v * 4)), land); day = Mix(day, new V(1, 1, 1), clouds * 0.92f); float town = light >= 1 || land < 0.2f ? 0 : Ease(0.2f, 1, land) * Ease(0.45f, 0.75f, Fog(u * 3.1f + v * 2, v * 3.1f - u * 2)) * (0.12f + Ease(0.52f, 0.72f, Grain(u * 1.3f, v, 17))) * (1 - clouds * 0.8f); V night = new V(0x03060F) + new V(0.05, 0.08, 0.14) * clouds * 0.7f + new V(1.6, 1.02, 0.42) * town;
                V c = Mix(night, day * (0.35f + 0.85f * light), light); return c + new V(0.7, 0.3, 0.12) * (0.25f * Bell((light - 0.3f) * 5)) + air * ((0.1f + 0.85f * side) * Exp(rim * 15) * 0.8f);
            };
        }

        static Shade Galaxy()
        {
            Func<float, float, float> away = (x, y) => { float dx = x - 1.08f, dy = y - 0.46f, u = dx * 0.93f + dy * 0.37f, v = (-dx * 0.37f + dy * 0.93f) * 2.05f; return Root(u * u + v * v) + 0.0001f; };
            // The arms as they are at the start, as a cosine and a sine so they can be turned, and everything that stays put.
            var arms = Bake(960, 540, (x, y, t) => { float dx = x - 1.08f, dy = y - 0.46f, u = dx * 0.93f + dy * 0.37f, v = (-dx * 0.37f + dy * 0.93f) * 2.05f; double w = 2 * (Math.Atan2(v, u) + 3.9 * Math.Log(away(x, y) + 0.05)); return new V(Math.Cos(w), Math.Sin(w), 0); });
            var still = Bake(960, 540, (x, y, t) => { float r = away(x, y); return new V(0x03040B) + new V(0.05, 0.04, 0.12) * Fog(x * 0.5f, y * 0.5f) + new V(1.3, 1.08, 0.82) * (0.95f * Exp(-r * 17) + 0.3f * Exp(-r * 6)) + new V(0.85, 0.92, 1) * (Star(x * 0.8f + y * 0.6f, y * 0.8f - x * 0.6f, 74, 0.25f) * 0.45f * Ease(0.12f, 0.5f, r)); });
            var turned = Once(t => { float a = t * 0.035f; return new[] { Cos(a), Sin(a), Cos(2 * a), Sin(2 * a) }; });
            return (x, y, t) =>
            {
                var turn = turned(t); V at = arms(x, y, 0); float dx = x - 1.08f, dy = y - 0.46f, u = dx * 0.93f + dy * 0.37f, v = (-dx * 0.37f + dy * 0.93f) * 2.05f, r = Root(u * u + v * v) + 0.0001f, arm = 0.5f + 0.5f * (at.R * turn[2] + at.G * turn[3]), px = u * turn[0] + v * turn[1], py = v * turn[0] - u * turn[1];
                V c = still(x, y, 0); if (r < 0.95f)
                {
                    float fog = Fog(px * 0.8f + 0.5f, py * 0.8f + 0.5f), fine = Fog(px * 2.9f, py * 2.9f), fall = Exp(-r * 3.3f) * Ease(0.95f, 0.45f, r), body = fall * (0.18f + 1.5f * arm * arm * (0.35f + 0.9f * fog)), dust = Ease(0.45f, 0.8f, fine) * arm * Ease(0.05f, 0.2f, r);
                    c += Mix(new V(1.1, 0.82, 0.58), new V(0.42, 0.55, 1.15), Ease(0.03f, 0.42f, r)) * (body * 1.35f * (1 - 0.55f * dust)) + new V(1, 0.3, 0.45) * (0.75f * fall * arm * Ease(0.62f, 0.85f, fine));
                }
                float near = Star(px + 3, py + 3, 62, 0.4f), far = Star(x, y, 31, 0.22f); if (near > 0) near *= Exp(-r * 2.2f) * 1.1f; if (far > 0) near += far * (0.55f + 0.25f * Sin(t * 1.3f + x * 50)) * Ease(0.12f, 0.5f, r); return c + new V(0.85, 0.92, 1) * near;
            };
        }

        static Shade BlackHole()
        {
            const float hole = 0.105f; var sky = Bake(1280, 720, (x, y, t) =>
            {
                float dx = x - 1.38f, dy = y - 0.33f, u = dx * 0.978f + dy * 0.208f, v = -dx * 0.208f + dy * 0.978f, d = Root(u * u + v * v) + 0.0001f, pull = hole * hole * 1.6f / (d * d + 0.004f), sx = x + dx * pull, sy = y + dy * pull;
                return new V(0x020308) + new V(0.05, 0.03, 0.09) * Fog(sx * 0.4f, sy * 0.4f) + new V(0.85, 0.9, 1) * ((Star(sx, sy, 33, 0.13f) * 0.8f + Star(sx * 0.8f + sy * 0.6f, sy * 0.8f - sx * 0.6f, 80, 0.2f) * 0.5f) * Ease(hole, hole * 1.8f, d));
            });
            return (x, y, t) =>
            {
                float dx = x - 1.38f, dy = y - 0.33f, u = dx * 0.978f + dy * 0.208f, v = -dx * 0.208f + dy * 0.978f, d = Root(u * u + v * v) + 0.0001f; V c = sky(x, y, 0);
                // The inside turns faster than the outside. Two takes fade into each other, or it would wind up ever tighter.
                Func<float, float, float> ring = (r, a) => { if (r < 0.15f || r > 0.62f) return 0; float pace = 0.0175f / (r * (float)Math.Sqrt(r)), streak = Fog(r * 3.4f, 0.4f + 0.02f * Sin(a * 2 + t * 0.2f)) * 0.55f; for (int n = 0; n < 2; n++) { float go = Part(t / 48 + n * 0.5f), s = a - (go - 0.5f) * 48 * pace; streak += Fog(r * 1.4f + 0.1f * Sin(s) + n * 0.4f, 0.7f + 0.13f * Cos(s)) * 0.75f * (1 - Abs(go * 2 - 1)); } return Ease(0.15f, 0.19f, r) * Exp(-(r - 0.17f) * 5.2f) * Ease(0.62f, 0.42f, r) * (0.15f + 1.45f * streak * streak); };
                // The far side of the disc, bent up over the hole, then the hole, then the near side.
                float over = d - hole, bend = Ease(0.115f, 0.0f, over) * Ease(-0.004f, 0.012f, over), halo = bend == 0 ? 0 : bend * (0.45f + 0.55f * Ease(0.03f, -0.1f, v)) * (0.55f + 0.7f * Fog(d * 6, 0.3f + 0.05f * Sin(Angle(v, u) - t * 0.2f))); float flat = v / 0.13f, rr = Root(u * u + flat * flat), disc = rr < 0.15f || rr > 0.62f ? 0 : ring(rr, Angle(flat, u)), side = 1 - 0.55f * u / (Abs(u) + 0.12f);
                V hot = new V(1.5, 0.78, 0.3), white = new V(1.4, 1.25, 1.05); c += Mix(hot, white, halo) * (halo * 1.15f * side); c += white * (0.85f * Bell(over * 210)); if (d < hole && !(v > 0)) c = new V(); else if (d < hole) c = c * Ease(hole - 0.004f, hole, d);
                if (v > 0 || d > hole) c += Mix(new V(1.2, 0.4, 0.12), white, Ease(0.12f, 0.75f, disc)) * (disc * 1.5f * side); return c + hot * (0.12f * Exp(-Abs(v) * 13) * Exp(-u * u * 4.5f));
            };
        }

        static Shade StarTrails()
        {
            const float px = 1.1f, py = 0.3f; var ground = Bake(960, 540, (x, y, t) => { for (int i = 1; i >= 0; i--) { float top = 0.8f + 0.09f * i - (Ridge(x, 0.33f + i * 0.4f, 0.35f) - 0.5f) * 0.22f; if (y > top) return Mix(0x0A1220, 0x04060B, i) + new V(0.03, 0.06, 0.1) * Exp(-(y - top) * 40); } return new V(-1, 0, 0); });
            var pine = Bake(960, 540, (x, y, t) => new V(Pines(x, y, 0.99f, 0.3f, 77) * Ease(0.62f, 0.5f, x) + Pines(x, y, 1.0f, 0.2f, 78) * Ease(1.35f, 1.5f, x), 0, 0));
            // The stars, two to a ring: where they start, how long their trails are and their colour. No length means no star.
            var start = new float[1024]; var length = new float[1024]; var colour = new V[1024]; for (int layer = 0; layer < 2; layer++) for (int s = 0; s < 2; s++) for (int k = 0; k < 256; k++)
            {
                int n = (layer * 2 + s) * 256 + k; start[n] = Rnd(k, layer, 200 + s); length[n] = Rnd(k, layer, 204 + s) > 0.72f ? 0 : 0.07f + 0.17f * Rnd(k, layer, 202 + s); colour[n] = Mix(Mix(0x9DC3FF, 0xFFFFFF, Rnd(k, layer, 206 + s)), new V(0xFFCF9A), Rnd(k, layer, 208 + s) > 0.78f ? 0.8f : 0) * (0.4f + 0.6f * Rnd(k, layer, 210 + s));
            }
            return (x, y, t) =>
            {
                float tree = pine(x, y, 0).R; V land = ground(x, y, 0); V dark = new V(0x03050A); if (land.R >= 0) return Mix(land, dark, tree); float dx = x - px, dy = y - py, r = Root(dx * dx + dy * dy), a = Angle(dy, dx) / Tau; V c = Mix(0x060B22, 0x1D3F6A, Ease(0, 0.9f, y)) + new V(0.35, 0.22, 0.2) * Exp(-(0.92f - y) * 6) * 0.6f;
                for (int layer = 0; layer < 2; layer++) { float rows = 115 + layer * 62, q = r * rows; int k = Floor(q); float f = Abs(q - k - 0.5f); if (f > 0.42f || k > 255) continue; for (int s = 0; s < 2; s++) { int n = (layer * 2 + s) * 256 + k; float turn = Part(a - t * 0.0022f + start[n]), len = length[n]; if (turn > len || len == 0) continue; float along = turn / len; c += colour[n] * (Ease(0.42f, 0.1f, f) * Ease(0, 0.05f, along) * (0.12f + 0.75f * along * along)); } }
                return Mix(c, dark, tree);
            };
        }

        // ---- water

        static Shade MoonSea()
        {
            const float line = 0.5f, mx = 1.22f, my = 0.2f; var sky = Bake(960, 540, (x, y, t) => { float dx = x - mx, dy = y - my, d = Root(dx * dx + dy * dy); V c = Mix(0x060B1F, 0x2B4C7C, Ease(0, line, y)) + new V(0.32, 0.42, 0.6) * Exp(-d * 5) * 0.9f + new V(0.85, 0.92, 1) * ((Star(x, y, 30, 0.25f) * 0.7f + Star(x + 4, y, 66, 0.25f) * 0.4f) * Ease(0.12f, 0.35f, d) * Ease(0.5f, 0.3f, y)); if (d < 0.064f) c = Mix(c, Mix(0xC9D2DE, 0xFFFDF2, 0.25f + 0.9f * Fog(x * 3.2f, y * 3.2f)), Ease(0.064f, 0.061f, d)); return c; });
            return (x, y, t) =>
            {
                float dx = x - mx; if (y < line) { V s = sky(x, y, 0); float bank = Ease(0.52f, 0.8f, Fog(x * 0.32f + t * 0.0022f, y * 1.5f + 0.35f)), lit = Exp(-(dx * dx + (y - my) * (y - my)) * 9); return Mix(s, Mix(0x1B2C4E, 0xB9C8DE, lit), bank * 0.72f); }
                float z = 0.09f / (y - line + 0.012f), a = Fog((x - 0.9f) * z * 0.45f + t * 0.007f, z * 1.5f + t * 0.018f), b = Fog((x - 0.9f) * z * 1.1f - t * 0.012f, z * 3.4f + t * 0.03f), near = Ease(line, 1, y), c1 = Fog((x - 0.9f) * (1.9f - near) + t * 0.012f, (float)Math.Pow(y - line, 0.7) * 6.5f - t * 0.035f), wave = Mix1(a * 0.6f + b * 0.4f, c1, 0.35f + 0.4f * near), path = Exp(-dx * dx / (0.003f + 0.05f * near)), spark = Ease(0.54f - 0.05f * path, 0.68f, wave + (b - 0.5f) * 0.12f);
                return Mix(0x29486F, 0x071126, Ease(0, 0.8f, near)) * (0.6f + 0.8f * wave) + new V(0.85, 0.95, 1.1) * (path * (spark * 1.15f + 0.14f * (1 - near))) + new V(0.2, 0.28, 0.4) * Exp(-(y - line) * 60);
            };
        }

        // Waves running up a beach, seen from above.
        static Shade Shoreline()
        {
            var beach = Bake(960, 540, (x, y, t) =>
            {
                float u = x * 0.94f + y * 0.34f, v = y * 0.94f - x * 0.34f, at = u + 0.035f * Sin(v * 4.2f + 0.7f) + (Fog(v * 0.6f, 0.3f) - 0.5f) * 0.16f, wetline = 1.02f + 0.012f * Sin(v * 6); V sand = Mix(0xE3C896, 0xF6E6C4, 0.5f * Fog(x * 0.9f, y * 0.9f) + 0.5f * Grain(x, y, 8)) * (0.94f + 0.08f * Fog(u * 1.4f, v * 0.5f));
                return Mix(sand, sand * new V(0.72, 0.68, 0.62), Ease(wetline + 0.02f, wetline - 0.03f, at));
            });
            return (x, y, t) =>
            {
                float u = x * 0.94f + y * 0.34f, v = y * 0.94f - x * 0.34f, wob = 0.035f * Sin(v * 4.2f + 0.7f) + (Fog(v * 0.6f, 0.3f) - 0.5f) * 0.16f, at = u + wob, breath = 0.055f * Sin(t * 0.42f) + 0.018f * Sin(t * 0.73f + v * 3), d = at - 0.92f - breath;
                if (d > 0.014f) return beach(x, y, 0) * (1 - 0.18f * Exp(-(d - 0.014f) * 70));
                float s = t * 0.01f, warp = Fog(x * 0.8f + s, y * 0.8f - s), net = Abs(Fog(x * 1.7f + warp * 0.35f + s, y * 1.7f - s * 0.8f) - 0.5f), net2 = Abs(Fog(x * 2.1f - s, y * 2.1f + warp * 0.35f + 0.4f) - 0.5f), light = Exp(-Math.Min(net, net2) * 34), deep = Ease(0, 0.75f, -d); V sea = Mix(Mix(0xBDEBDD, 0x35C1C9, Ease(0, 0.3f, deep)), new V(0x0B6FA6), Ease(0.25f, 1, deep)); sea += new V(0.22, 0.3, 0.28) * (light * (1 - 0.65f * deep)) + new V(0.02, 0.05, 0.05) * (warp - 0.5f) * 3; if (d > -0.13f) sea = Mix(sea, beach(x, y, 0) * new V(0.85, 0.95, 0.92), 0.55f * Ease(-0.13f, 0, d));
                // Foam at the edge, and lines of it coming in behind.
                float lace = Ease(0.075f, 0.012f, Math.Min(Abs(Fog(x * 3.1f + warp * 0.5f, y * 3.1f + s) - 0.5f), Abs(Fog(x * 3.7f - s, y * 3.7f + warp * 0.5f + 0.2f) - 0.5f))), foam = Ease(0.022f, 0, Abs(d + 0.004f + (Fog(x * 3, y * 3) - 0.5f) * 0.018f)); for (int i = 0; i < 3; i++) { float go = Part(t * 0.052f + i / 3f), where = -0.62f + 0.62f * go, e = d - where + (Fog(v * 0.9f + i * 0.3f, 0.6f) - 0.5f) * 0.09f, strong = Ease(0, 0.35f, go) * Ease(1, 0.85f, go); if (e > 0.012f || e < -0.2f) continue; foam = Math.Max(foam, strong * (Ease(0.012f, 0, e) * Ease(-0.022f, -0.004f, e) + 0.75f * lace * Ease(-0.2f, -0.01f, e) * go)); }
                foam = Math.Max(foam, 0.8f * lace * Ease(-0.13f, -0.01f, d)); return Mix(sea, new V(0.99, 1, 1), Math.Min(1, foam)) * (d > 0 ? 1 - 0.4f * Ease(0, 0.014f, d) * (1 - foam) : 1);
            };
        }

        static Shade Pond()
        {
            // Rain on still water with the trees of the far bank in it.
            Shade back = (x, y, t) => { V c = Mix(0x9FC7C4, 0x2E5D57, Ease(0.05f, 0.85f, y)); float tree = Ease(0.42f, 0.62f, Fog(x * 0.7f, y * 0.45f + 0.2f) + 0.35f * (0.35f - y)); c = Mix(c, Mix(0x234A34, 0x4C7F4C, Fog(x * 1.6f, y * 0.8f)), tree * 0.85f); return Mix(c, new V(0xDCEDE4), 0.55f * Ease(0.58f, 0.8f, Fog(x * 0.6f + 0.3f, y * 0.5f))); }; var water = Soft(480, 270, 4, back);
            var pads = Bake(960, 540, (x, y, t) => { V c = new V(-1, 0, 0); for (int i = 0; i < 11; i++) { float mx = (i % 2 == 0 ? 0.02f + 0.42f * Rnd(i, 1, 44) : 1.32f + 0.45f * Rnd(i, 1, 44)), my = 0.3f + 0.68f * Rnd(i, 2, 44), r = (0.045f + 0.05f * Rnd(i, 3, 44)) * (0.6f + my * 0.7f), dx = (x - mx) / r, dy = (y - my) / (r * 0.5f), d = Root(dx * dx + dy * dy), a = (float)Math.Atan2(dy, dx), cut = Rnd(i, 4, 44) * 6.2f - 3.1f, away = Abs(a - cut); if (d > 1 || away < 0.22f) continue; c = Mix(0x2C6B3A, 0x86B85A, 0.3f + 0.4f * Rnd(i, 5, 44) + 0.3f * (dy * -0.5f)) * (0.86f + 0.2f * Ease(0.12f, 0.02f, Abs(Part(a * 1.75f) - 0.5f))) * (1 - 0.25f * Ease(0.85f, 1, d)); } return c; });
            var drops = Once(t => { var all = new float[26 * 5]; for (int i = 0; i < 26; i++) { float go = t * 0.42f + Rnd(i, 1, 45); int lap = Floor(go); go -= lap; all[i * 5] = Rnd(i, lap, 46) * 1.9f - 0.06f; all[i * 5 + 1] = 0.1f + 0.95f * Rnd(i, lap, 47); all[i * 5 + 2] = go * 0.21f; all[i * 5 + 3] = (1 - go) * (1 - go) * Ease(0, 0.05f, go); all[i * 5 + 4] = go; } return all; });
            return (x, y, t) =>
            {
                V pad = pads(x, y, 0); if (pad.R >= 0.02f) return pad; float gx = 0, gy = 0; var all = drops(t); for (int i = 0; i < 130; i += 5) { float r = all[i + 2] + 0.03f, dy = (y - all[i + 1]) * 1.9f; if (dy > r || dy < -r) continue; float dx = x - all[i]; if (dx > r || dx < -r) continue; float d = Root(dx * dx + dy * dy) + 0.0001f, e = d - all[i + 2]; if (e > 0.03f || e < -0.07f) continue; float w = Sin(e * 190) * Exp(-e * e * 1300) * all[i + 3]; gx += dx / d * w; gy += dy / d * w; }
                float still = (Fog(x * 0.9f + t * 0.01f, y * 2.4f) - 0.5f) * 0.02f; V c = water(x + gx * 0.09f + still, y + gy * 0.09f, 0); return c + new V(0.75, 0.85, 0.85) * (gy * -0.42f) + new V(1, 1, 1) * (0.25f * Math.Max(0, gy + gx - 0.35f));
            };
        }

        static Shade Falls()
        {
            const float mid = 1.18f; Func<float, float> half = y => 0.17f + 0.05f * Ease(0.2f, 0.75f, y) + 0.018f * (Fog(0.3f, y * 1.4f) - 0.5f);
            var rocks = Bake(960, 540, (x, y, t) =>
            {
                float lx = x - mid, light = Exp(-(lx * lx * 1.5f + (y - 0.1f) * (y - 0.1f) * 1.2f)); V c = Mix(0x9CC6CF, 0xEAF4EC, light); if (y < 0.17f + 0.05f * Fog(x * 0.8f, 0.2f)) return Mix(c, Mix(0x35603F, 0x8FB46A, Grain(x, y, 4)), Ease(0.45f, 0.6f, Grain(x, y, 2.4f) + 0.28f * Ease(0.12f, 0.5f, Abs(lx))) * 0.85f);
                float g = x / 0.034f + (Fog(x * 0.8f, 0.4f) - 0.5f) * 3 + 0.25f * Fog(x, y * 0.5f); int k = Floor(g); float u = g - k - 0.5f, step = y / 0.17f + 9 * Rnd(k, 261); int cut = Floor(step); float down = step - cut, h1 = Rnd(k, cut, 262), end = 0.8f + 0.09f * Rnd(k, 263) - 0.05f * Bell(lx * 4); V rock = Mix(0x232E31, 0x7C8986, 0.25f + 0.4f * h1 + (u + 0.5f) * (x < mid ? 0.35f : -0.35f) + (x < mid ? 0 : 0.35f)) * (1 - 0.75f * Ease(0.4f, 0.5f, Abs(u))) * (0.8f + 0.35f * Grain(x, y, 6)) * (1 - 0.4f * Ease(0.06f, 0, down));
                float moss = Ease(0.42f, 0.62f, Grain(x, y * 0.6f, 2.6f) + 0.5f * Ease(0.42f, 0.15f, y) + 0.3f * Ease(0.68f, 0.84f, y) + 0.16f * Ease(0.12f, 0, down) - 0.14f); rock = Mix(rock, Mix(0x1F4A2A, 0x7FA24C, 0.15f + 0.75f * Grain(x, y, 8)), moss * 0.88f); if (y > end) rock = Mix(0x1A2426, 0x59665F, Grain(x, y, 5)); return rock * (0.55f + 0.7f * light);
            });
            return (x, y, t) =>
            {
                V c = rocks(x, y, 0); float dx = x - mid, w = half(y), pool = 0.83f + 0.012f * Sin(x * 5), edge = Ease(w, w - 0.035f, Abs(dx) + (Fog(x * 3, y * 1.2f - t * 0.5f) - 0.5f) * 0.045f) * Ease(0.13f, 0.16f, y);
                if (y < pool + 0.03f && edge > 0) { float drop = Root(Math.Max(0, y - 0.1f)), a = Fog(x * 2.6f, drop * 1.3f - t * 0.55f), b = Fog(x * 6.3f + 0.4f, drop * 1.9f - t * 0.8f), white = 0.3f + 0.55f * a + 0.45f * (b - 0.3f); c = Mix(c, Mix(new V(0x5E93A3), new V(0xF7FCFC), white), edge * (0.72f + 0.35f * a)); }
                if (y > pool) { float z = 0.1f / (y - pool + 0.08f), ripple = Fog(x * z * 1.6f + 0.2f * Sin(t * 0.3f), z * 2.2f - t * 0.07f), n2 = Fog(x * z * 3 - t * 0.03f, z * 4 - t * 0.1f); c = Mix(0x1D4C50, 0x6FB0AC, 0.65f * ripple + 0.35f * n2) + new V(0.6, 0.7, 0.7) * (0.75f * Exp(-dx * dx * 11) * Ease(0.4f, 0.7f, ripple) * Ease(1.02f, pool, y)); }
                float mist = Exp(-(y - 0.82f) * (y - 0.82f) * 38) * Exp(-dx * dx * 6.5f) * (0.45f + 0.9f * Fog(x * 0.7f - t * 0.006f, y * 0.9f + t * 0.028f)); return Mix(c, new V(0.93, 0.98, 0.98), Math.Min(0.92f, mist)) + new V(0.1, 0.11, 0.07) * Exp(-(dx * dx + y * y) * 2);
            };
        }

        static Shade Jellyfish()
        {
            // Six jellyfish (place, size, beat, colour).
            var swim = Once(t => { var all = new float[6 * 5]; for (int i = 0; i < 6; i++) { float s = 0.07f + 0.06f * Rnd(i, 1, 51), beat = t * (0.8f + 0.4f * Rnd(i, 2, 51)) + i * 1.7f; all[i * 5] = 0.12f + 1.55f * (i + 0.5f) / 6 + 0.05f * Sin(t * 0.11f + i); all[i * 5 + 1] = 1.25f - 1.6f * Part(t * 0.0115f + i * 0.4f + 0.12f * Rnd(i, 4, 51)) + 0.012f * Sin(beat - 0.8f); all[i * 5 + 2] = s; all[i * 5 + 3] = Sin(beat); all[i * 5 + 4] = Rnd(i, 5, 51); } return all; });
            return (x, y, t) =>
            {
                V c = Mix(0x0B3F7A, 0x030A24, Ease(0, 0.95f, y)); float a = (x - 0.9f) / (y + 0.7f); c += new V(0.06, 0.22, 0.4) * (Ease(0.4f, 0.85f, Fog(a * 0.6f + t * 0.003f, 0.3f + t * 0.005f)) * Ease(0.9f, 0, y)); c += new V(0.4, 0.7, 0.9) * (0.5f * Star(x + 0.01f * Sin(t * 0.3f + y * 5), y + t * 0.006f, 30, 0.14f)); var all = swim(t);
                for (int i = 0; i < 6; i++)
                {
                    float s = all[i * 5 + 2], dx = (x - all[i * 5]) / s, dy = (y - all[i * 5 + 1]) / s; if (dx > 2.2f || dx < -2.2f || dy < -2 || dy > 5.2f) continue; float beat = all[i * 5 + 3]; V tone = Mix(Mix(0xFF7AC8, 0x7A9BFF, all[i * 5 + 4]), new V(0x6FF0E0), Ease(0.7f, 1, all[i * 5 + 4])); float g2 = dx * dx + dy * dy; c += tone * (0.2f * Exp(-g2 * 0.9f));
                    float wide = 1 + 0.13f * beat, high = 1 - 0.1f * beat, ex = dx / wide, ey = dy / high; if (ey < 0.32f) { float d = Root(ex * ex + ey * ey * (ey < 0 ? 1.25f : 7)), frill = 0.28f + 0.05f * Sin(ex * 17); if (d < 1 && ey < frill) { float rim = d * d * d, rib = 0.5f + 0.5f * Cos((float)Math.Asin(Math.Max(-1, Math.Min(1, ex))) * 11); c = Mix(c, tone * 0.55f, 0.35f * Ease(1, 0.96f, d)) + tone * ((0.22f + 0.6f * rim + 0.14f * rib * (0.4f + rim)) * Ease(1, 0.95f, d)) + new V(1, 1, 1) * (0.3f * Exp(-((ex + 0.35f) * (ex + 0.35f) * 7 + (ey + 0.55f) * (ey + 0.55f) * 22))); float q = Root((Abs(ex) - 0.2f) * (Abs(ex) - 0.2f) + (ey + 0.3f) * (ey + 0.3f) * 2); c += tone * (0.32f * Ease(0.2f, 0.13f, q)); } }
                    if (dy > 0.05f) { float len = dy / 5; for (int n = 0; n < 7; n++) { float at = (n - 3) * 0.26f * wide * (1 - 0.35f * len) + (0.1f + 0.5f * len) * Sin(dy * 1.5f - t * 1.1f + n * 0.9f + i) * 0.55f, off = dx - at; bool arm = n > 1 && n < 5; float most = arm ? 0.62f : 1; if (len > most || off > 0.3f || off < -0.3f) continue; float w = arm ? 0.085f + 0.035f * Sin(dy * 7 + n - t) : 0.022f; c += tone * ((arm ? 0.34f : 0.5f) * Ease(w, w * 0.2f, Abs(off)) * (1 - len / most)); } }
                }
                return c;
            };
        }

        // ---- outside

        static Shade BlueSky()
        {
            return (x, y, t) =>
            {
                float s = t * 0.0042f; V sky = Mix(0x1E68BE, 0xA9D6F2, Ease(0, 1, y)); float sx = x - 0.25f, sy = y - 0.12f, sun = sx * sx + sy * sy; sky += new V(0.5, 0.46, 0.36) * Exp(-sun * 7);
                float k = 1.45f - 0.55f * y, u = (x - 0.9f) * k * 0.42f + s, v = y * k * 0.62f, warp = Fog(u * 0.7f + 0.3f, v * 0.7f + s * 0.4f) * 0.22f, a = Fog(u + warp, v) * 0.66f + Fog(u * 2.7f - s * 0.5f, v * 2.7f + warp) * 0.24f + Fog(u * 7, v * 7 + s) * 0.1f, b = Fog(u + warp - 0.03f, v - 0.045f) * 0.7f + Fog(u * 2.7f - s * 0.5f - 0.05f, v * 2.7f + warp - 0.08f) * 0.3f, thick = Ease(0.47f, 0.63f, a), lit = Ease(-0.11f, 0.1f, a - b + 0.02f), core = Ease(0.56f, 0.8f, a); V cloud = Mix(new V(0xB4C4DA), new V(1.12, 1.1, 1.06), 0.25f + 0.85f * lit - 0.25f * core); return Mix(sky, cloud, thick * 0.96f);
            };
        }

        static Shade Fireflies()
        {
            var wood = Bake(960, 540, (x, y, t) =>
            {
                float mx = x - 1.15f, my = y - 0.3f, moon = Exp(-(mx * mx + my * my) * 2.6f); V c = Mix(0x0B2530, 0x6FB3B4, moon); for (int layer = 0; layer < 5; layer++) { float near = layer / 4f, gap = 0.1f + layer * 0.075f, best = 0; for (int j = -1; j <= 1; j++) { int k = Floor(x / gap) + j; float mid = (k + 0.5f + (Rnd(k, layer, 211) - 0.5f) * 0.8f) * gap + (y - 0.5f) * (Rnd(k, layer, 212) - 0.5f) * 0.06f, r = (0.006f + layer * 0.0085f) * (0.7f + 0.6f * Rnd(k, layer, 213)) * (1 + 0.7f * Ease(0.72f, 0.95f, y)); best = Math.Max(best, Ease(r + 0.002f, r - 0.002f, Abs(x - mid) + (Fog(x * 4, y * 2) - 0.5f) * 0.008f)); } V tone = Mix(new V(0x3C7880), new V(0x050E12), Root(near)); c = Mix(c, tone * (0.8f + 0.4f * Fog(x * 6, y * 0.8f)), best); float leaves = Ease(0.5f, 0.6f, Fog(x * (1.6f - near * 0.5f) + layer * 0.3f, y * 1.5f + layer * 0.17f) + 0.4f * (0.27f - y)); leaves *= Ease(0.62f - 0.4f * near, 0.16f - 0.1f * near, y); c = Mix(c, tone * 0.9f, leaves * (0.5f + 0.5f * near)); float floor = 0.77f + layer * 0.045f + (Fog(x * 0.8f, layer * 0.2f) - 0.5f) * 0.08f - 0.02f * Fog(x * 14, layer * 0.3f); c = Mix(c, Mix(new V(0x1F4A46), new V(0x030806), near) * (0.7f + 0.7f * Grain(x, y, 5)), Ease(floor, floor + 0.012f, y)); c = Mix(c, new V(0x4C8C94), (1 - near) * 0.2f * moon); } return c;
            });
            var bugs = Each(t => { var all = new List<Lamp>(); for (int i = 0; i < 80; i++) { float far = Rnd(i, 1, 214), blink = Math.Max(0, Sin(t * (0.5f + 0.5f * Rnd(i, 2, 214)) + i * 2.1f)); all.Add(new Lamp { X = Rnd(i, 3, 214) * Wide + 0.07f * Sin(t * (0.13f + 0.1f * Rnd(i, 4, 214)) + i) + 0.02f * Sin(t * 0.7f + i * 3), Y = 0.4f + 0.55f * Rnd(i, 5, 214) + 0.05f * Sin(t * (0.17f + 0.1f * Rnd(i, 6, 214)) + i * 2) + 0.014f * Sin(t * 0.9f + i), Size = 0.022f + 0.06f * far * far, Bright = (0.12f + 0.88f * blink * blink) * (0.6f + 0.7f * far) }); } var near = Near(all); return near; });
            return (x, y, t) =>
            {
                V c = wood(x, y, 0); c = Mix(c, new V(0x5FA0A4), 0.16f * Ease(0.45f, 0.8f, Fog(x * 0.4f + t * 0.004f, y * 1.2f)) * Bell((y - 0.74f) * 4)); int cx = (int)(x * 10), cy = (int)(y * 10); if (cx < 0 || cx > 17 || cy < 0 || cy > 10) return c;
                foreach (var l in bugs(t)[cy * 18 + cx]) { float dx = x - l.X, dy = y - l.Y, d = (dx * dx + dy * dy) / (l.Size * l.Size); if (d > 1) continue; float e = 1 - d; c += new V(0.75, 0.95, 0.25) * (l.Bright * (0.5f * e * e * e + 1.3f * Exp(-d * 60))) + new V(0.5, 0.45, 0.3) * (l.Bright * Exp(-d * 160)); } return c;
            };
        }

        static Shade GoldenField()
        {
            const float line = 0.5f; var gusts = Across(3, (layer, x, t) => (Fog(x * 0.3f - t * 0.035f, 0.2f + layer * 0.2f + t * 0.008f) - 0.35f) * 0.33f + 0.012f * Sin(t * 1.7f + x * 9 + layer));
            return (x, y, t) =>
            {
                float sx = x - 0.5f, sy = y - 0.4f, d = Root(sx * sx + sy * sy); V c = new V(); if (y <= line - 0.006f) { c = Mix(Mix(0x6C86B4, 0xFBC98A, Ease(0, 0.45f, y)), new V(0xFFEDB8), Exp(-d * 4)); c = Mix(c, Mix(0xD99A8A, 0xFFE0B0, Ease(0.05f, 0.45f, y)), 0.6f * Ease(0.5f, 0.78f, Fog(x * 0.3f + t * 0.0015f, y * 1.8f + 0.3f))) + new V(1, 0.85, 0.5) * Ease(0.05f, 0.044f, d); } float hill = y < 0.43f || y > line - 0.006f ? 1 : line - 0.05f * Ridge(x, 0.7f, 0.4f) - 0.012f * Fog(x * 5, 0.2f) * Ease(0.4f, 0.7f, Fog(x * 0.9f, 0.5f)); if (y > hill) c = Mix(0xA98A78, 0x75654F, Ease(hill, line, y));
                if (y > line - 0.006f) { float z = 0.1f / (y - line + 0.02f), gust = Fog((x - 0.9f) * z * 0.32f - t * 0.035f, z * 0.7f + t * 0.008f), fine = Grain(x + 0.01f * gust, y * 0.6f, 9); V wheat = Mix(0x9A6A2C, 0xF3C763, 0.18f + 0.75f * gust + 0.4f * (fine - 0.5f)); c = Mix(wheat, new V(0xFFDDA0), 0.6f * Exp(-(y - line) * 9)); }
                // Ears of wheat in front, bending with the wind.
                float part; int column = Column(x, out part) * 3; var bend = gusts(t); for (int layer = 0; layer < 3; layer++)
                {
                    float gap = 0.017f + 0.008f * layer, foot = 1.12f, reach = 0.36f + 0.09f * layer, up = foot - y; if (up > reach * 1.15f) continue; float wind = Between(bend, column + layer, 3, part); float px = x - wind * up * up * 2.3f; int k0 = Floor(px / gap);
                    for (int j = -1; j <= 1; j++) { int k = k0 + j; float tall = reach * (0.68f + 0.42f * Rnd(k, layer, 221)), q = up / tall; if (q > 1) continue; float mx = (k + 0.5f + 0.6f * (Rnd(k, layer, 222) - 0.5f)) * gap, dx = Abs(px - mx), ear = q - 0.74f, w = ear > 0 ? gap * 0.24f * Root(Math.Max(0, 1 - (ear - 0.13f) * (ear - 0.13f) / 0.017f)) * (0.78f + 0.3f * Abs(Sin(ear * 74))) : gap * 0.05f; if (dx > w + 0.0015f) { if (ear > 0 && dx < gap * 0.55f && Abs(Part(dx / gap * 5 - ear * 11) - 0.5f) < 0.07f) c = Mix(c, new V(0xF6D98C), 0.45f); continue; } V stem = Mix(Mix(0x8A6326, 0xE7B64E, q), new V(0xFFE9A8), ear > 0 ? 0.45f * Ease(w, 0, dx) : 0) * (0.62f + 0.16f * layer + 0.25f * Rnd(k, layer, 223)); c = Mix(c, stem, Ease(w + 0.0015f, w - 0.0005f, dx)); }
                }
                return c + new V(0.36, 0.2, 0.05) * Exp(-d * 2.6f) * 0.8f;
            };
        }

        static Shade Train()
        {
            var pace = new[] { 0.004f, 0.012f, 0.035f, 0.09f };
            // The window frame stays; what's outside passes at a speed that depends on how near it is.
            var inside = Bake(960, 540, (x, y, t) =>
            {
                float d = Box(x, y, 0.89f, 0.4f, 0.8f, 0.335f, 0.07f); if (d < 0) return new V(-1, 0, 0); V wall = Mix(0x8B8378, 0xC9C0B2, 0.55f + 0.2f * Fog(x, y)) * (0.75f + 0.25f * Ease(0.9f, 0, y)); if (d < 0.02f) return new V(0x2C2A2A) * (0.8f + 1.2f * Ease(0.02f, 0, d)); if (d < 0.034f) return wall * 1.12f; if (y > 0.83f) { V table = Wood(x, y, 0x5E3C22, 0x9B6A40); return y < 0.846f ? table * 1.35f : table * (0.85f + 0.2f * Exp(-(x - 0.9f) * (x - 0.9f) * 2)); } return wall * (1 - 0.25f * Exp(-(d - 0.034f) * 40));
            });
            // How high each row of hills is.
            var hills = Across(4, (i, x, t) => 0.41f + i * 0.055f - (Ridge(x + t * pace[i], 0.12f + i * 0.21f, 0.3f + 0.05f * i) - 0.5f) * (0.24f - i * 0.055f));
            return (x, y, t) =>
            {
                V room = inside(x, y, 0); if (room.R >= 0) return room; V c = new V(); int from = -1; bool near0 = y > 0.64f; float part; int column = Column(x, out part) * 4; var tops = hills(t); for (int i = 3; i >= 0 && from < 0 && !near0; i--) if (y - 0.003f > Between(tops, column + i, 4, part)) from = i;
                // Only from the nearest hill that covers the rest.
                if (from < 0 && !near0) { c = Mix(0x5F9BD2, 0xF6E3C6, Ease(0.05f, 0.46f, y)); c = Mix(c, new V(1, 0.99, 0.96), 0.8f * Ease(0.5f, 0.72f, Fog(x * 0.36f + t * 0.0025f, y * 1.4f))); }
                for (int i = Math.Max(0, from); i < 4 && !near0 && y > 0.2f; i++) { float u = x + t * pace[i], near = i / 3f, depth = y - Between(tops, column + i, 4, part); if (i > 0) { float gap = 0.035f + 0.02f * i; int k = Floor(u / gap); if (Rnd(k, i, 231) > 0.5f) { float mx = (k + 0.5f) * gap, p2; int own = Column(mx - t * pace[i], out p2) * 4; float foot = Between(tops, own + i, 4, p2), tall = gap * (0.6f + 0.6f * Rnd(k, i, 232)), ex = (u - mx) / (gap * 0.42f), ey = (y - foot + tall * 0.45f) / (tall * 0.55f); float e = ex * ex + ey * ey; if (e < 1.5626f) { e = Root(e) + (Fog(u * 7, y * 7) - 0.5f) * 0.5f; c = Mix(c, Mix(Mix(new V(0x7C9C8C), new V(0x2C5A2C), near), new V(0xB9C46A), 0.3f * Ease(0.3f, -0.7f, ex + ey)), Ease(1, 0.88f, e)); } } } if (depth < 0) continue; V land = Mix(Mix(new V(0x92ACBE), new V(0x6E9A3E), near), Mix(new V(0xB9C7C4), new V(0xD3C96A), near), Ease(0.35f, 0.65f, Fog(u * (0.5f + 0.2f * i), depth * 2 + i * 0.3f))); c = Mix(c, land * (0.93f + 0.14f * Fog(u * 3, y * 9)), Ease(0, 0.002f, depth)); }
                if (y > 0.64f) { float dy = y - 0.64f, u = x + t * (0.35f + dy * 6), streak = Fog(u * 0.5f, y * 9); c = Mix(Mix(0x5C8A34, 0x9DB64E, streak), new V(0x8A7B66), Ease(0.045f, 0.075f, dy)) * (0.85f + 0.3f * streak); }
                // Poles and wires close by.
                float go = Part((x + t * 0.95f) / 2.9f) * 2.9f, pole = Abs(go - 1.4f); c = Mix(c, new V(0x3B3A3C), Ease(0.016f, 0.006f, pole) * 0.88f); if (y > 0.12f && y < 0.14f && pole < 0.075f) c = Mix(c, new V(0x3B3A3C), 0.8f * Ease(0.075f, 0.06f, pole)); float sag = Part((x + t * 0.95f - 1.4f) / 2.9f); sag = sag * (1 - sag) * 4; for (int w = 0; w < 2; w++) c = Mix(c, new V(0x33343A), 0.6f * Ease(0.0024f, 0.0008f, Abs(y - 0.125f - w * 0.045f - 0.055f * sag)));
                float shine = Ease(0.07f, 0, Abs(x - y * 0.5f - 0.36f)) + 0.6f * Ease(0.025f, 0, Abs(x - y * 0.5f - 0.5f)); return c + new V(1, 1, 1) * (0.055f * shine);
            };
        }

        static Shade Traffic()
        {
            // A motorway at night from a bridge: white lights come nearer, red ones go away.
            const float vx = 0.95f, line = 0.44f; var town = Soft(640, 360, 2, (x, y, t) =>
            {
                V c = Mix(0x070A1C, 0x3A2A55, Ease(0, line, y)) + new V(0.5, 0.26, 0.16) * 0.6f * Exp(-Abs(y - line) * 11); for (int layer = 0; layer < 2; layer++) { float wide = 0.07f + 0.03f * layer, g = x / wide + layer * 0.4f; int k = Floor(g); float top = line - (0.05f + 0.26f * Rnd(k, layer, 241)) * (0.4f + 0.8f * Bell(((k + 0.5f - layer * 0.4f) * wide - 0.5f - layer) * 1.4f)); if (y > top && y < line + 0.02f && Part(g) > 0.06f) { c = Mix(0x2A2342, 0x14142A, layer); float wx = Part(g) * wide / 0.0088f, wy = (y - top) / 0.0125f; if (Abs(Part(wx) - 0.5f) < 0.28f && Abs(Part(wy) - 0.5f) < 0.3f && Rnd(Floor(wx) + k * 30, Floor(wy), 243 + layer) > 0.62f) c = Mix(0xFFC777, 0xCFE0FF, Rnd(Floor(wx) + k * 30, Floor(wy), 245) > 0.75f ? 1 : 0) * 1.05f; } }
                if (y > line) { float z = 0.1f / (y - line + 0.004f), u = (x - vx) * z; c = Mix(0x14141F, 0x1E1C28, Fog(u * 2, z)) + new V(0.3, 0.18, 0.12) * Exp(-(y - line) * 16) * 0.6f; if (Abs(u) > 1.12f) c = new V(0x07090D) * (0.8f + 0.5f * Fog(x * 2, y * 2)); if (Abs(u) < 0.022f) c = new V(0x23222B) + new V(0.05, 0.05, 0.06) * Ease(0.022f, 0.012f, Abs(u)); float lane = Abs(Part(Abs(u) / 0.345f - 0.13f) - 0.5f) * 2; if (Abs(u) < 1.09f && Abs(u) > 0.2f && lane > 0.96f && Part(z * 1.3f) < 0.5f) c += new V(0.3, 0.3, 0.32) * Ease(line, 0.6f, y); } return c;
            });
            var cars = Each(t =>
            {
                var all = new List<Lamp>(); for (int i = 0; i < 44; i++) { bool come = i % 2 == 0; int lane = i / 2 % 3; float go = Part((come ? t : -t) * (0.05f + 0.022f * Rnd(i, 1, 247)) * 1 + Rnd(i, 2, 247)), z = 6.4f * (float)Math.Pow(0.028f, go) , k = 0.1f / z, y = line + k * 0.93f, u = (come ? -1 : 1) * (0.2f + 0.345f * lane + 0.02f), size = 0.0032f + 0.034f * k; if (y > 1.2f) continue; float bright = Ease(0, 0.12f, go) * (come ? 1.25f : 1); foreach (float s in new[] { -0.07f, 0.07f }) all.Add(new Lamp { X = vx + (u + s) * k / 0.1f * 1, Y = y, Size = size * 1.6f, Bright = bright, Colour = come ? new V(1, 0.93, 0.78) : new V(1, 0.09, 0.07) }); }
                for (int i = 0; i < 14; i++) { float go = 0.42f + 0.56f * (i / 2) / 6f, z = 6 * (float)Math.Pow(0.035f, go), k = 0.1f / z; all.Add(new Lamp { X = vx + (i % 2 == 0 ? -1.3f : 1.3f) * k / 0.1f, Y = line - k * 1.35f, Size = 0.005f + 0.05f * k, Bright = 0.95f, Colour = new V(1, 0.72, 0.38) }); } return Near(all);
            });
            return (x, y, t) =>
            {
                V c = town(x, y, 0); int cx = (int)(x * 10), cy = (int)(y * 10); if (cx < 0 || cx > 17 || cy < 0 || cy > 10) return c; var near = cars(t); foreach (var l in near[cy * 18 + cx]) { float dx = x - l.X, dy = y - l.Y, d = (dx * dx + dy * dy) / (l.Size * l.Size); if (d < 1) c += l.Colour * (l.Bright * (0.9f * Ease(0.5f, 0.2f, d) + 0.4f * (1 - d) * (1 - d))); }
                // The trails they leave, brighter where cars are, and the shine of the road.
                if (y > line + 0.004f) { float z = 0.1f / (y - line), u = (x - vx) * z, far = Abs(u); if (far > 0.08f && far < 1.12f) { bool come = u < 0; float lane = Part((far - 0.0475f) / 0.345f) - 0.5f, side = Abs(Abs(lane) - 0.2f), deep = (float)Math.Log(z), run = Fog(deep * 0.42f + (come ? t : -t) * 0.075f, 0.13f + 0.29f * Floor((far - 0.0475f) / 0.345f) + (come ? 0.5f : 0)); V tone = come ? new V(1, 0.86, 0.62) : new V(1, 0.1, 0.07); float near1 = Ease(line, line + 0.1f, y); c += tone * ((0.15f + 1.1f * Ease(0.42f, 0.75f, run)) * (0.75f * Exp(-side * side * 900) + 0.2f * Exp(-side * side * 40)) * (0.35f + 0.65f * near1)); }
                } return c;
            };
        }

        // ---- rooms

        static Shade Curtains()
        {
            var window = Bake(960, 540, (x, y, t) =>
            {
                V outside = Mix(0x9CCBEE, 0xFDF6E4, Ease(0, 0.7f, y)); float green = Ease(0.42f, 0.62f, Fog(x * 0.5f, y * 0.6f) + 0.5f * (y - 0.62f)); outside = Mix(outside, Mix(0x5E9A55, 0xC8DE94, Fog(x * 0.9f + 0.2f, y * 0.9f)), green * 0.85f);
                float fx = Math.Min(Abs(x - Wide / 2), Math.Min(Abs(x - 0.42f), Abs(x - Wide + 0.42f))), fy = Math.Min(Abs(y - 0.4f), Abs(y - 0.93f)); if (fx < 0.011f || fy < 0.011f) outside = new V(0xF2EEE8) * (0.8f + 0.12f * Ease(0, 0.011f, Math.Min(fx, fy))); if (y > 0.94f) outside = Mix(0xC9A077, 0xE9CBA2, Fog(x * 0.4f, y * 6));
                return outside;
            });
            return (x, y, t) =>
            {
                float breeze = 0.5f + 0.5f * Sin(t * 0.31f) * Sin(t * 0.17f + 1), side = x < Wide / 2 ? -1 : 1, from = side < 0 ? x : Wide - x, open = 0.36f + 0.05f * Sin(y * 2.6f + t * 0.5f + side) * breeze * y + 0.13f * y * y * (0.4f + 0.6f * breeze); V outside = window(x, y, 0);
                float u = from / open, wave = u * 7.2f + 0.7f * Sin(u * 5 + 1) + 0.5f * Sin(y * 2.2f - t * 0.6f + side) * breeze * y, fold = 0.5f + 0.5f * Sin(wave * 3.1f), thin = 0.5f + 0.5f * Sin(wave * 7.3f + y * 0.6f); if (u > 1.012f) return outside * (1 - 0.1f * Exp(-(from - open) * 18));
                V cloth = Mix(0x9F917F, 0xFFF9EE, 0.06f + 0.72f * fold + 0.24f * thin); cloth = Mix(cloth, outside, 0.1f + 0.14f * fold) * (0.74f + 0.32f * u); return Mix(outside, cloth, Ease(1.012f, 0.995f, u) * 0.97f);
            };
        }

        static Shade Candles()
        {
            var where = new[] { 0.16f, 0.74f, 0.1f, 0.36f, 0.79f, 0.075f, 0.55f, 0.72f, 0.055f, 1.2f, 0.73f, 0.06f, 1.42f, 0.8f, 0.085f, 1.64f, 0.75f, 0.1f }; int many = where.Length / 3; var dots = new List<Lamp>(); for (int i = 0; i < 40; i++) dots.Add(new Lamp { X = Rnd(i, 1, 251) * Wide, Y = 0.06f + 0.5f * Rnd(i, 2, 251), Size = 0.015f + 0.05f * Rnd(i, 3, 251), Bright = 0.09f + 0.16f * Rnd(i, 4, 251), Beat = 0.5f + 1.1f * Rnd(i, 5, 251), Colour = Mix(0xFF9A45, 0xFFD9A0, Rnd(i, 6, 251)) }); var near = Near(dots);
            var beats = Once(t => { var all = new float[many * 2]; for (int i = 0; i < many; i++) { all[i * 2] = 0.84f + 0.3f * (Fog(t * 0.35f + i * 0.13f, 0.2f + i * 0.17f) - 0.5f) + 0.1f * (Fog(t * 1.3f, i * 0.21f) - 0.5f); all[i * 2 + 1] = 0.5f * (Fog(t * 0.22f, 0.5f + i * 0.13f) - 0.5f); } return all; });
            // The light of all of them together is so soft that a small picture of it will do.
            const int gw = 160, gh = 90; var lit = Once(t => { var now = beats(t); var all = new float[(gw + 1) * (gh + 1)]; for (int j = 0; j <= gh; j++) for (int n = 0; n <= gw; n++) { float sum = 0; for (int i = 0; i < many; i++) { float dx = n * Wide / gw - where[i * 3], dy = j / (float)gh - where[i * 3 + 1] + where[i * 3 + 2] * 1.4f + 0.02f; sum += now[i * 2] * Exp(-(dx * dx + dy * dy) * 14); } all[j * (gw + 1) + n] = sum; } return all; });
            const float table = 0.86f; var wood = Bake(960, 540, (x, y, t) => y > 0.85f ? Wood(x, y, 0x1E100A, 0x5A3420) : new V());
            return (x, y, t) =>
            {
                var now = beats(t); V c = Mix(0x120A0C, 0x2E1812, Ease(0, table, y)); if (y > table) c = wood(x, y, 0); var soft = lit(t); float su = Math.Max(0, Math.Min(gw - 0.001f, x * gw / Wide)), sv = Math.Max(0, Math.Min(gh - 0.001f, y * gh)); int si = (int)su, sj = (int)sv; su -= si; si += sj * (gw + 1); sv -= sj; float high = soft[si] + (soft[si + 1] - soft[si]) * su, low = soft[si + gw + 1] + (soft[si + gw + 2] - soft[si + gw + 1]) * su; V warm = new V(1, 0.62, 0.3) * (high + (low - high) * sv);
                c = c * (new V(0.6, 0.55, 0.55) + warm * 2.1f) + warm * 0.085f; if (y < table) c += Lamps(near, x, y, t);
                for (int i = 0; i < many; i++)
                {
                    float mx = where[i * 3], half = where[i * 3 + 2] * 0.5f, foot = 0.875f + 0.2f * (where[i * 3 + 1] - 0.74f), top = where[i * 3 + 1] - where[i * 3 + 2] * 1.4f, dx = x - mx; if (Abs(dx) > 0.14f) continue; float melt = top + half * 0.16f * (dx / half) * (dx / half) * -1 + 0.004f; if (Abs(dx) < half && y > melt && y < foot + half * 0.1f * (1 - dx * dx / half / half)) { float down = (y - top) / (foot - top); V wax = Mix(0xE9D3B0, 0xFFF3DC, 0.5f - dx / half * 0.35f) * (0.36f + 0.24f * (1 - Abs(dx) / half)); c = wax + new V(1.15, 0.58, 0.2) * (now[i * 2] * Exp(-down * 2.6f) * 0.95f); }
                    float fx = dx, fy = top - 0.006f - y, tall = 0.075f * (0.75f + 4 * where[i * 3 + 2]) * now[i * 2]; if (Abs(fx) < 0.0018f && fy > -0.008f && fy < 0.014f) c = new V(0x1A0E08); float q = (fy + 0.001f) / tall; if (q > 0 && q < 1) { fx -= now[i * 2 + 1] * 0.03f * q * q; float w = 0.0165f * (0.7f + 4 * where[i * 3 + 2]) * Root(q) * (1 - q) * 2.1f, e = Abs(fx) / (w + 0.0001f); float f = Ease(1.05f, 0.45f, e); c = Mix(c, Mix(Mix(new V(0.35, 0.4, 1), new V(1.5, 0.75, 0.2), Ease(0.02f, 0.22f, q)), new V(1.6, 1.4, 0.9), Ease(0.75f, 0.1f, e) * Ease(0.12f, 0.4f, q)), f * 0.95f); } float gx = dx, gy = y - top + tall * 0.55f; c += new V(1, 0.55, 0.18) * (now[i * 2] * 0.5f * Exp(-(gx * gx + gy * gy * 0.6f) * 520));
                }
                return c;
            };
        }
    }
}
