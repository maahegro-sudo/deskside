// The keep-on effects for seasons and holidays. The ones that play once are in SeasonBursts.cs.
using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Deskside
{
    partial class EffectEngine
    {
        // From July on, the glasses are for the year to come.
        static string PartyYear { get { var now = DateTime.Now; return (now.Month > 6 ? now.Year + 1 : now.Year).ToString("0000"); } }

        // ---- tools

        void Flame(double x, double y, double wide, double t, double k = 1)
        {
            if (k <= 0) return; double beat = 1 + 0.08 * Math.Sin(t * 9 + x * 0.7) + 0.05 * Math.Sin(t * 14.3 + x);
            Glow(x, y - wide * 0.8, wide * 4.2, 0xFF9A2E, 0.5 * k * beat); double tall = wide * beat; Put(art.Get("flame", wide), x, y - tall * 0.78, tall, Math.Sin(t * 5 + x) * 0.07, k);
        }
        // Where a spot of a hat is: across and down from its middle, in shares of its width.
        void OnHat(string name, double wide, double v, double u, double down, out double x, out double y)
        {
            Spot(0, v - High(name, wide) / 2, Back - 0.07, out x, out y); double c = Math.Cos(ht), n = Math.Sin(ht), a = u * wide * hs, b = down * wide * hs; x += a * c - b * n; y += a * n + b * c;
        }
        // A string hung in loops, with something at each place along it.
        void String(double loops, double top, double deep, int colour, int count, Action<int, double, double, double> hang)
        {
            double thick = Math.Max(1, h / 400.0); for (int x = 0; x < w; x++) { double y = Art.Sag(x / (double)w, loops, top, deep) * h; for (int k = -(int)thick - 1; k <= thick + 1; k++) Dot(x, (int)y + k, colour, Math.Min(1, thick + 0.5 - Math.Abs(k + (int)y - y))); }
            for (int i = 0; i < count; i++) { double x = (i + 0.5) / count; hang(i, x * w, Art.Sag(x, loops, top, deep) * h, Math.Cos(x * loops % 1.0 * Math.PI)); }
        }
        // Things that hang from the top on threads and swing a little.
        void Hanging(int seed, int count, double t, double least, double more, int thread, Action<int, double, double, double> draw)
        {
            for (int i = 0; i < count; i++)
            {
                double x = (i + 0.5) / count * w, drop = h * (least + Rand(seed, i, 1) * more), swing = Math.Sin(t * (0.7 + Rand(seed, i, 3) * 0.4) + i * 1.3) * 0.06, ex = x + Math.Sin(swing) * drop, ey = Math.Cos(swing) * drop;
                Rod(x, 0, ex, ey, Math.Max(0.7, h / 900.0), thread, 0.85); draw(i, ex, ey, -swing);
            }
        }

        // One firework: 0 round, 1 a heart, 2 a star, 3 a golden willow. "Age" runs to about 1.9 seconds.
        void Shell(int seed, double cx, double cy, double age, double reach, int colour, int second, int kind, double k = 1)
        {
            if (age < 0 || age > 1.95 || k <= 0) return; double open = 1 - Math.Exp(-age * 3.2), fade = k * Math.Min(1, (1.95 - age) * 1.3); int many = kind == 1 ? 46 : kind == 2 ? 60 : 84;
            Glow(cx, cy, reach * 1.1, colour, 0.34 * Math.Max(0, 1 - age * 1.5) * k);
            for (int i = 0; i < many; i++)
            {
                double a = i * Math.PI * 2 / many, r = kind == 0 ? 0.35 + 0.65 * Math.Sqrt(Rand(seed, i, 1)) : 1, dx = Math.Cos(a) * r, dy = Math.Sin(a) * r;
                if (kind == 1) { double s = Math.Sin(a); dx = s * s * s; dy = -(13 * Math.Cos(a) - 5 * Math.Cos(2 * a) - 2 * Math.Cos(3 * a) - Math.Cos(4 * a)) / 16; }
                else if (kind == 2) { double q = a / (Math.PI * 2) * 5 % 1.0, inner = 0.42 + 0.58 * Math.Abs(q * 2 - 1); dx = Math.Cos(a - Math.PI / 2) * inner; dy = Math.Sin(a - Math.PI / 2) * inner; }
                else if (kind == 3) { r = 0.3 + 0.7 * Rand(seed, i, 1); dx = Math.Cos(a) * r; dy = Math.Sin(a) * r - 0.12; }
                double heavy = kind == 3 ? 0.42 : 0.13; int tone = kind == 3 ? 0xFFC65A : i % 3 == 0 ? second : colour; double px0 = 0, py0 = 0;
                for (int tail = kind == 3 ? 4 : 3; tail >= 0; tail--)
                {
                    double back = Math.Max(0, age - tail * 0.055), go = 1 - Math.Exp(-back * 3.2), x = cx + dx * reach * go, y = cy + dy * reach * go + back * back * reach * heavy;
                    if (px0 != 0) Beam(px0, py0, x, y, Math.Max(1.4, h * 0.0046), tone, fade * (0.42 - tail * 0.08)); px0 = x; py0 = y;
                }
                Glow(px0, py0, h * 0.014, tone, fade * 0.5); Disc(px0, py0, Math.Max(0.9, h * 0.0032), Lit(tone, 0.08), fade * (0.6 + 0.4 * Math.Sin(age * 9 + i * 2.4)));
            }
        }
        // Rockets going up at the sides, where they leave the face alone.
        void Display(int seed, double t, int[] tones, bool shapes)
        {
            for (int k = 0; k < 4; k++)
            {
                double beat = (t + k * 0.95) / 3.8; int n = (int)beat; double age = (beat - n) * 3.8; int s = seed + k * 31 + n * 97; double side = (k + n) % 2 == 0 ? 0.05 + Rand(s, 1, 1) * 0.24 : 0.71 + Rand(s, 1, 1) * 0.24, cy = 0.13 + Rand(s, 1, 2) * 0.27, rise = age / 0.85, x = side * w, y = cy * h;
                if (rise < 1) { double go = 1 - Math.Pow(1 - rise, 2), at = h * 1.02 + (y - h * 1.02) * go; Beam(x, Math.Min(h, at + h * 0.1 * (1 - rise) + 4), x, at, Math.Max(1.5, h * 0.005), 0xFFD9A0, 0.75); Glow(x, at, h * 0.02, 0xFFF0C8, 0.9); }
                else Shell(s, x, y, age - 0.85, h * (0.17 + Rand(s, 1, 3) * 0.09), tones[(k + n) % tones.Length], tones[(k + n + 1) % tones.Length], shapes ? (k + n) % 4 == 3 ? 2 : (k * 2 + n) % 5 == 4 ? 3 : 0 : (k + n) % 3 == 2 ? 3 : 0);
            }
        }
        static readonly int[] flag = { 0xFF2038, 0xF4F6FF, 0x2F62FF }, gold = { 0xFFB52E, 0xFF3F8E, 0x2FC4FF, 0xFFE7A8, 0x9A5BFF };

        // A band of the rainbow between two angles, blended so what's behind shows through.
        static readonly int[] bow = { 0xF5414F, 0xFF9331, 0xFFE047, 0x4ED06A, 0x3FA2FF, 0x8B5BF0 };
        void Rainbow(double cx, double cy, double r, double thick, double from, double to, double alpha)
        {
            if (alpha <= 0 || to <= from) return; double inner = r - thick; int y0 = Math.Max(0, (int)(cy - r - 2)), y1 = Math.Min(h, (int)(cy + r + 2)); if (y1 <= y0) return;
            Rows.For(y0, y1, y =>
            {
                double dy = y + 0.5 - cy, out2 = r * r - dy * dy; if (out2 <= 0) return; double far = Math.Sqrt(out2); int x0 = Math.Max(0, (int)(cx - far)), x1 = Math.Min(w - 1, (int)(cx + far) + 1);
                for (int x = x0; x <= x1; x++)
                {
                    double dx = x + 0.5 - cx, d2 = dx * dx + dy * dy; if (d2 < inner * inner || d2 > r * r) continue; double a = Math.Atan2(-dy, -dx); if (a < -Math.PI / 2) a += Math.PI * 2; if (a < from || a > to) continue;
                    double q = (r - Math.Sqrt(d2)) / thick * 6, soft = Math.Min(1, Math.Min(q, 6 - q) * 1.6) * Math.Min(1, (to - a) * 14 + (to >= Math.PI ? 1 : 0)); int c = (int)Math.Min(5, Math.Max(0, q - 0.5)), n = Math.Min(5, c + 1); double mix = Math.Max(0, Math.Min(1, q - 0.5 - c)), k = alpha * soft; int i = (y * w + x) * 4;
                    for (int j = 0; j < 3; j++) { int sh = j * 8; double v = (bow[c] >> sh & 255) * (1 - mix) + (bow[n] >> sh & 255) * mix; px[i + j] = (byte)(px[i + j] + (v - px[i + j]) * k); }
                }
            });
        }

        // ---- Halloween

        void PumpkinHead(double t)
        {
            if (!Found()) return; double k = Side, sway = Math.Sin(t * 1.2) * 0.012; Around("gourd", 2.5, 0, -0.37, sway, 1, -0.2); Around("pumpkin", 2.5, 0, -0.37, sway, 0.75, -0.2, 1 - k); double beat = (0.62 + 0.14 * Math.Sin(t * 7) + 0.08 * Math.Sin(t * 12.7)) * ha * (1 - k), x, y;
            foreach (int s in new[] { -1, 1 }) { Spot(s * 0.71, -0.4, 0.1, out x, out y); Glow(x, y, hs * 0.36, 0xFFB02E, beat); } for (int i = -1; i <= 1; i++) { Spot(i * 0.46, 0.32, 0.1, out x, out y); Glow(x, y, hs * 0.36, 0xFFA020, beat * 0.8); }
        }
        void VampireFace(double t)
        {
            if (!Found()) return; Around("collar", 2.7, 0, 0.9, 0, 0.9, -0.3); Lay("vampire", 1.447, 0, -0.056, Skin); double x, y; foreach (int s in new[] { -1, 1 }) { Spot(s * 0.225, -0.16, 0.03, out x, out y); Glow(x, y, hs * 0.12, 0xFF1A26, ha * Sees(s * 0.225) * (0.42 + 0.14 * Math.Sin(t * 1.7))); }
            for (int i = 0; i < 3; i++) { double a = t * 1.3 + i * 2.09, near = 0.5 + 0.5 * Math.Sin(a); Spot(Math.Cos(a) * 0.95, -0.92 - 0.1 * Math.Sin(a * 1.7), Back, out x, out y); double s = hs * (0.26 + 0.13 * near); Put(art.Get("bat", s), x, y + Math.Sin(t * 9 + i) * hs * 0.03, s, Math.Sin(a) * 0.2, ha, 0.72 + 0.28 * Math.Sin(t * 14 + i * 2)); }
        }
        void Ghosts(double t)
        {
            for (int i = 0; i < 7; i++)
            {
                double side = i % 2 == 0 ? 0.13 : 0.87, x = (side + 0.09 * Math.Sin(t * (0.22 + 0.05 * i) + i * 2.1)) * w, trip = (Rand(901, i, 1) + t * (0.035 + 0.02 * Rand(901, i, 2))) % 1.0, y = (1.15 - trip * 1.35) * h + Math.Sin(t * 1.5 + i) * h * 0.02, s = h * (0.12 + 0.11 * Rand(901, i, 3)), k = 0.8 * Math.Min(1, Math.Min(trip, 1 - trip) * 6);
                Glow(x, y, s * 1.2, 0xAFC6FF, 0.2 * k); Put(art.Get("ghost", s), x, y, s, Math.Sin(t * 1.3 + i * 1.7) * 0.14, k, (i % 4 < 2 ? 1 : -1) * (0.95 + 0.05 * Math.Sin(t * 2 + i)));
            }
        }
        void Bats(double t)
        {
            for (int i = 0; i < 18; i++)
            {
                double depth = i / 18.0, trip = Rand(911, i, 1) + t * (0.05 + 0.09 * depth); int turn = (int)trip; double p = trip - turn, dir = Rand(912 + turn, i, 1) > 0.5 ? 1 : -1, x = (dir > 0 ? p : 1 - p) * 1.3 - 0.15, y = 0.05 + Rand(912 + turn, i, 2) * 0.4 + 0.07 * Math.Sin(p * 11 + i), s = h * (0.04 + depth * depth * 0.15);
                double wide = 0.72 + 0.28 * Math.Sin(t * (15 - depth * 5) + i * 2.3); Put(art.Get("bat", s), x * w, y * h - (1 - wide) * s * 0.12, s, dir * 0.12 + Math.Sin(p * 11 + i) * 0.2, 0.96, wide);
            }
        }
        void Cobwebs(double t)
        {
            foreach (var c in new[] { new[] { 0.0, 0, 0.56, 1 }, new[] { 1.0, 0, 0.44, 1 }, new[] { 0.0, 1, 0.27, 1 }, new[] { 1.0, 1, 0.34, 1 } }) { double s = h * c[2]; Put(art.Get("web", s), c[0] == 0 ? s / 2 : w - s / 2, c[1] == 0 ? s / 2 : h - s / 2, s, c[1] == 0 ? 0 : c[0] == 0 ? -Math.PI / 2 : Math.PI / 2, 0.95, c[0] == 0 ? 1 : -1); }
            for (int i = 0; i < 3; i++) { double x = w * new[] { 0.17, 0.82, 0.92 }[i], drop = h * (new[] { 0.36, 0.27, 0.5 }[i] + 0.09 * Math.Sin(t * (0.4 + i * 0.13) + i * 2)), swing = Math.Sin(t * 0.8 + i) * h * 0.012, s = h * new[] { 0.105, 0.075, 0.06 }[i]; Rod(x, 0, x + swing, drop, Math.Max(0.6, h / 1100.0), 0xE8ECFA, 0.8); Put(art.Get("spider", s), x + swing, drop + s * 0.3, s, Math.Sin(t * 1.1 + i) * 0.1 + Math.PI, 1, 1 + 0.03 * Math.Sin(t * 8 + i)); }
        }
        void HauntedFog(double t)
        {
            Darken(0.2);
            Veil(10, delegate(double x, double y, float[] to, int at) { double n = Drift(x * 2.1 - t * 0.18, y * 3, t * 0.13) * 0.6 + Drift(x * 5.4 + t * 0.26, y * 6, t * 0.22) * 0.4, k = Math.Max(0, n - 0.2) * (0.06 + y * y * y * 1.3) * 250, q = 0.5 + 0.5 * Math.Sin(x * 2.2 + t * 0.21); to[at] = (float)(k * (0.62 + 0.36 * q)); to[at + 1] = (float)(k * (1 - 0.7 * q)); to[at + 2] = (float)(k * (0.34 + 0.4 * q)); });
            // Pairs of eyes open in the dark at the edges, look about and close.
            for (int i = 0; i < 9; i++) { double beat = t * 0.17 + Rand(921, i, 1), p = beat % 1.0; int n = (int)beat; if (p > 0.72) continue; double open = Math.Min(1, Math.Min(p, 0.72 - p) * 16) * (Math.Abs(p - 0.4) < 0.012 ? 0.1 : 1), x = Rand(922 + n, i, 1) * 0.22, y = 0.1 + Rand(922 + n, i, 2) * 0.72, s = h * (0.011 + 0.01 * Rand(922 + n, i, 3)), look = Math.Sin(t * 0.9 + i) * s * 0.35; if (i % 2 == 1) x = 1 - x; int tone = i % 3 == 0 ? 0xFF5030 : i % 3 == 1 ? 0xFFD23A : 0x8CFF5A;
                foreach (int e in new[] { -1, 1 }) { double ex = x * w + e * s * 1.5, ey = y * h; Glow(ex, ey, s * 3.2, tone, 0.45 * open); double high = Math.Max(0.12, open); Shape(ex, ey, s + 1, tone, Math.Min(1, open * 2), (dx, dy) => s - Math.Sqrt(dx * dx + dy * dy / high / high * 1.5)); Shape(ex + look, ey, s + 1, 0x120804, Math.Min(1, open * 2), (dx, dy) => s * 0.6 * high - Math.Sqrt(dx * dx * 5 + dy * dy)); } }
        }
        static readonly string[] sweets = { "candy:F2454E", "candycorn", "candy:9B4DFF", "candy:F78F1E", "candycorn", "candy:3BB273" };
        void Sweets(double t) { Falling(931, 42, t, 0.07, 0.2, 0.03, delegate(int i, double x, double y, double depth) { double s = h * (0.03 + depth * 0.05) * (sweets[i % 6] == "candycorn" ? 0.72 : 1); Put(art.Get(sweets[i % 6], s), x, y, s, t * (0.5 + Rand(931, i, 5)) * (i % 2 == 0 ? 1 : -1) + i, 0.98); }); }

        // ---- autumn

        static readonly string[] fallen = { "maple:D9541E", "maple:E8932A", "maple:B7351F", "maple:E2B33B", "maple:A6521E" };
        void MapleLeaves(double t) { Falling(941, 48, t, 0.06, 0.16, 0.06, delegate(int i, double x, double y, double depth) { bool nut = i % 9 == 4; double s = h * (0.028 + depth * 0.062) * (nut ? 0.6 : 1); Put(art.Get(nut ? "acorn" : fallen[i % 5], s), x, y, s, Math.Sin(t * 0.9 + i) * 1.1 + i, 0.97, nut ? 1 : 0.3 + 0.7 * Math.Abs(Math.Cos(t * (0.7 + Rand(941, i, 6)) + i * 2))); }); }
        void HarvestGarland(double t)
        {
            // Leaves in three layers along the loops, then fruit and small lamps.
            for (int layer = 0; layer < 3; layer++) for (int i = 0; i < 40; i++) { double x = (i + 0.5 * (layer % 2) + 0.25) / 40, s = h * (0.074 - layer * 0.006 + Rand(951, i, layer) * 0.018), y = (Art.Sag(x, 3, 0.004, 0.08) + (Rand(952, i, layer) - 0.5) * 0.045) * h; Put(art.Get(fallen[(i * 3 + layer * 2) % 5], s), x * w, y, s, Rand(953, i, layer) * 6.283 + Math.Sin(t * 0.8 + i) * 0.05, 1); }
            for (int i = 0; i < 15; i++) { double x = (i + 0.5) / 15, y = (Art.Sag(x, 3, 0.016, 0.08) + 0.012) * h; string what = new[] { "gourd", "acorn", "apple", "acorn", "gourd" }[i % 5]; double s = h * (what == "gourd" ? 0.082 : what == "apple" ? 0.05 : 0.036); Put(art.Get(what, s), x * w, y, s, Math.Sin(t * 0.7 + i) * 0.08 + (i % 2 - 0.5) * 0.25); }
            for (int i = 0; i < 36; i++) { double x = (i + 0.5) / 36, y = (Art.Sag(x, 3, 0.02, 0.08) + (Rand(954, i, 1) - 0.4) * 0.04) * h; Glow(x * w, y, h * 0.022, 0xFFC766, 0.45 + 0.35 * Math.Sin(t * (0.9 + Rand(954, i, 2)) + i * 1.9)); }
        }

        // ---- Christmas

        void TreeHat(double t) { if (!Found()) return; Top("treehat", 0.98, -0.44, Math.Sin(t * 1.1) * 0.015, 1); double x, y; OnHat("treehat", 0.98, -0.44, 0, -0.48, out x, out y); Glow(x, y, hs * 0.36, 0xFFDF8A, ha * (0.42 + 0.12 * Math.Sin(t * 2))); for (int i = 0; i < 9; i++) { OnHat("treehat", 0.98, -0.44, (Rand(961, i, 1) - 0.5) * 0.6 * (0.3 + i / 9.0), -0.28 + i * 0.09, out x, out y); Glow(x, y, hs * 0.09, festive[i % 5], ha * (0.45 + 0.45 * Math.Sin(t * 2 + i * 2.1))); } }
        void CaneFrame(double t)
        {
            Cover(art.CaneFrame(w, h)); for (int i = 0; i < 20; i++) { double q = Rand(963, i, 1), side = i % 4, x = side == 0 ? 0.017 * h / w : side == 1 ? 1 - 0.017 * h / w : q, y = side < 2 ? q : side == 2 ? 0.017 : 0.983; Sparkle(x * w, y * h, h * 0.03, 0xFFFFFF, Math.Pow(Math.Max(0, Math.Sin(t * (0.7 + q * 0.5) + i * 2.3)), 6)); }
        }

        // ---- New Year

        void GlitterHat(double t) { if (!Found()) return; Top("glitterhat", 1.42, -0.4); double x, y; for (int i = 0; i < 9; i++) { double beat = t * 0.6 + Rand(971, i, 1); int n = (int)beat; OnHat("glitterhat", 1.42, -0.4, (Rand(972 + n, i, 1) - 0.5) * 0.5, -0.32 + Rand(972 + n, i, 2) * 0.45, out x, out y); Sparkle(x, y, hs * 0.15, 0xFFF0B8, ha * Math.Pow(Math.Sin(beat % 1.0 * Math.PI), 3)); } }
        void FireworksSky(double t) { Display(981, t, gold, true); }
        void Streamers(double t)
        {
            int[] tones = { 0xF2B632, 0xE9EDF5, 0xD9921A, 0xFFDF8A, 0x2A2D38 };
            for (int i = 0; i < 30; i++)
            {
                double at = (i + Rand(991, i, 1)) / 30, edge = Math.Abs(at - 0.5) * 2, len = h * (0.07 + 0.42 * edge * edge * (0.6 + 0.4 * Rand(991, i, 2)) + 0.07 * Rand(991, i, 3)), turns = 5 + Rand(991, i, 4) * 5, r = h * (0.007 + 0.006 * Rand(991, i, 5)), thick = h * 0.0042, move = t * (0.5 + 0.3 * Rand(991, i, 6)) + i; int tone = tones[i % 5]; int n = (int)(len / Math.Max(1, thick * 0.8));
                for (int k = 0; k < n; k++) { double q = k / (double)n, a = q * turns * 6.283 + move, x = at * w + Math.Sin(a) * r * (1 + q) + Math.Sin(t * 0.7 + i + q * 2) * q * h * 0.018, light = 0.5 + 0.5 * Math.Cos(a); Disc(x, q * len, thick, Lit(tone, light * 0.9 - 0.42), 0.97); }
            }
            for (int i = 0; i < 18; i++) { double beat = t * 0.4 + Rand(992, i, 1); int n = (int)beat; double x = Rand(993 + n, i, 1), e = Math.Abs(x - 0.5) * 2; Sparkle(x * w, Rand(993 + n, i, 2) * h * (0.08 + 0.38 * e * e), h * 0.03, 0xFFF3C8, Math.Pow(Math.Sin(beat % 1.0 * Math.PI), 4)); }
        }
        static int Lit(int c, double by) { int to = by > 0 ? 255 : 0, o = 0; by = Math.Abs(by); for (int k = 0; k < 24; k += 8) { int v = c >> k & 255; o |= (int)(v + (to - v) * by) << k; } return o; }
        void RedLanterns(double t) { Hanging(1001, 7, t, 0.03, 0.12, 0xE8B53F, delegate(int i, double x, double y, double turn) { double s = h * (0.12 + 0.05 * Rand(1001, i, 5)), beat = 0.42 + 0.06 * Math.Sin(t * 1.6 + i * 2); double cx = x + Math.Sin(-turn) * s * 0.7, cy = y + s * 0.72; Glow(cx, cy, s * 1.25, 0xFF6A2A, beat); Put(art.Get("redlantern", s), cx, cy, s, turn); Glow(cx, cy - s * 0.1, s * 0.42, 0xFFD27A, beat); }); }
        // A paper dragon winds across the top, rests, and comes back.
        void GoldenDragon(double t)
        {
            double trip = (t + 2) % 17 / 13; if (trip > 1) return; double size = h * 0.2; const int many = 40; Func<double, double[]> at = q => new[] { -0.2 * w + q * (w * 1.4 + h * 1.1), h * (0.2 + 0.085 * Math.Sin(q * 19) + 0.03 * Math.Sin(q * 8 + 1)) };
            for (int i = many; i > 0; i--)
            {
                double q = trip - i * 0.0125 * 720 * 1.78 / Math.Max(1, w) * h / 720; var p = at(q); var next = at(q + 0.004); double turn = Math.Atan2(next[1] - p[1], next[0] - p[0]), s = size * (0.3 + 0.24 * Math.Sin(Math.PI * Math.Min(1, (many - i + 4) / (double)many * 0.75))) * (i > many - 8 ? 0.4 + 0.075 * (many - i) : 1);
                if (i % 2 == 0) Put(art.Get("candycorn", s * 0.5), p[0] - Math.Sin(-turn) * s * 0.62, p[1] - Math.Cos(turn) * s * 0.62, s * 0.5, turn - 0.35); if (i == 9 || i == 25) { double kick = Math.Sin(t * 5 + i) * 0.4; Put(art.Get("leaf:F2B63A", s * 0.9), p[0] + s * 0.1, p[1] + s * 0.62, s * 0.9, 1.4 + kick); }
                Put(art.Get(i % 2 == 0 ? "bead:E0341E" : "bead:F09A22", s), p[0], p[1], s, turn, 1, 0.8); Disc(p[0] + Math.Sin(turn) * -s * 0.28, p[1] + Math.Cos(turn) * s * 0.28, s * 0.14, 0xFFE08A, 0.85);
            }
            var head = at(trip); var ahead = at(trip + 0.004); double lean = Math.Atan2(ahead[1] - head[1], ahead[0] - head[0]); Glow(head[0], head[1], size * 1.1, 0xFFC24A, 0.3); Put(art.Get("dragon", size * 1.25), head[0] + size * 0.32, head[1] - size * 0.06, size * 1.25, lean * 0.8 + Math.Sin(t * 3) * 0.05);
            for (int i = 0; i < 16; i++) { double age = (Rand(1011, i, 1) + t * 0.6) % 1.0; Sparkle(head[0] - size * (0.4 + age * 6), head[1] + (Rand(1011, i, 2) - 0.5) * size * 2, h * 0.022, 0xFFE08A, Math.Sin(age * Math.PI)); }
            // The pearl it chases.
            double bx = head[0] + size * 1.55, by = head[1] + Math.Sin(t * 2.3) * size * 0.25; Glow(bx, by, size * 0.7, 0xFFB03A, 0.6); Put(art.Get("bead:FFF0C8", size * 0.26), bx, by, size * 0.26);
        }

        // ---- Valentine's

        void HeartHeadband(double t) { if (!Found()) return; Top("heartband", 1.24, -0.54, Math.Sin(t * 2.4) * 0.03, 0.75); double x, y; for (int i = 0; i < 5; i++) { double p = (t * 0.4 + i / 5.0) % 1.0; Spot((Rand(1021, i, 1) - 0.5) * 1.3, -0.95 - p * 0.55, Back, out x, out y); double s = hs * (0.09 + 0.06 * Rand(1021, i, 2)); Put(art.Get("heart:FF6B8E", s), x, y, s, Math.Sin(t + i) * 0.3, ha * Math.Sin(p * Math.PI)); } }
        void KissMarks(double t) { if (!Found()) return; foreach (var k in new[] { new[] { 0.32, 0.17, 0.3, 0.32 }, new[] { -0.34, 0.1, 0.25, -0.38 }, new[] { 0.12, -0.5, 0.23, 0.2 }, new[] { -0.26, 0.42, 0.19, 0.12 } }) Wear("lips:D4143C", k[2], k[0], k[1], Skin(k[0]) + 0.01, k[3], 0.25); }
        void RoseFrame(double t)
        {
            string[] tones = { "rose:D81E3C", "rose:F0577F", "rose:F7A6BC", "rose:B01030" };
            for (int corner = 0; corner < 4; corner++)
            {
                int sx = corner % 2 == 0 ? 1 : -1, sy = corner < 2 ? 1 : -1; double cx = sx > 0 ? 0 : w, cy = sy > 0 ? 0 : h, big = corner == 0 || corner == 3 ? 1 : 0.76;
                for (int pass = 0; pass < 2; pass++) for (int i = 0; i < 13; i++)
                {
                    bool along = i % 2 == 0; double q = (i / 2 + (along ? 0 : 0.5)) / 6.5, off = Rand(1031 + corner, i, 1) * 0.035, a = (along ? q * 0.47 : off + 0.018) * big, b = (along ? off + 0.018 : q * 0.4) * big, sway = Math.Sin(t * 0.9 + i + corner) * h * 0.0025, x = cx + sx * a * h, y = cy + sy * b * h + sway, s = h * (0.125 - q * 0.06) * big;
                    if (pass == 0) { Put(art.Get("leaf:3F8F4A", s * 0.95), x + sx * s * (along ? 0.35 : 0.25), y + sy * s * (along ? 0.25 : 0.35), s * 0.95, i * 1.9 + corner + Math.Sin(t * 0.8 + i) * 0.06); Put(art.Get("leaf:2C6E38", s * 0.8), x + sx * s * 0.1, y + sy * s * 0.5, s * 0.8, i * 2.7); } else Put(art.Get(tones[(i * 3 + corner) % 4], s), x, y, s, i * 1.3 + Math.Sin(t * 0.6 + i) * 0.04);
                }
            }
            Falling(1032, 14, t, 0.05, 0.11, 0.05, delegate(int i, double x, double y, double depth) { double s = h * (0.018 + depth * 0.018); Put(art.Get("petal:F0406A", s), x, y, s, t + i, 0.9, 0.4 + 0.6 * Math.Cos(t * 1.3 + i)); });
        }
        void HeartLights(double t)
        {
            int[] tones = { 0xFF3B62, 0xFF8FB4, 0xFFFFFF, 0xF0325C, 0xFFB3CB }; String(3, 0.012, 0.075, 0x7A2A3C, 24, delegate(int i, double x, double y, double lean) { double s = h * 0.038, on = 0.5 + 0.5 * Math.Sin(t * 1.6 + i * 2.1); Glow(x, y + s * 0.6, s * 2.2, tones[i % 5], 0.16 + 0.5 * on); Put(art.Get("heart:" + tones[i % 5].ToString("X6"), s), x, y + s * 0.55, s, lean * 0.2 + Math.Sin(t + i) * 0.05); Glow(x, y + s * 0.5, s * 0.5, 0xFFFFFF, 0.1 + 0.4 * on); });
        }

        // ---- St Patrick's

        void Leprechaun(double t) { if (!Found()) return; Lay("beard:E0701A", 1.12, 0, 0.42, Skin); Top("lephat", 1.55, -0.38); }
        void Shamrocks(double t) { Falling(1041, 50, t, 0.06, 0.16, 0.045, delegate(int i, double x, double y, double depth) { double s = h * (0.024 + depth * 0.05); bool lucky = i % 11 == 6; if (lucky) Glow(x, y, s * 1.2, 0xFFE38A, 0.5); Put(art.Get(lucky ? "luckyclover:E9B93A" : i % 3 == 0 ? "clover:49C26B" : i % 3 == 1 ? "clover:2FA84F" : "clover:1F8A42", s), x, y, s, Math.Sin(t * 0.8 + i) * 0.9 + i, 0.97, 0.45 + 0.55 * Math.Abs(Math.Cos(t * 0.8 + i * 2))); }); }
        void RainbowGold(double t)
        {
            Rainbow(w * 0.5, h * 1.06, Math.Min(w * 0.49, h * 1.03), h * 0.13, 0, Math.PI, 0.5 + 0.05 * Math.Sin(t * 0.8));
            foreach (int s in new[] { -1, 1 }) { double x = w * 0.5 + s * (Math.Min(w * 0.49, h * 1.03) - h * 0.07), y = h * 0.89, big = h * 0.24; x = Math.Max(big * 0.5, Math.Min(w - big * 0.5, x)); Glow(x, y - big * 0.4, big * 0.9, 0xFFD25A, 0.4); Put(art.Get("pot", big), x, y, big); for (int i = 0; i < 6; i++) Sparkle(x + (Rand(1051 + s, i, 1) - 0.5) * big * 0.75, y - big * (0.22 + 0.24 * Rand(1051 + s, i, 2)), h * 0.034, 0xFFF3C0, Math.Pow(Math.Max(0, Math.Sin(t * 1.1 + i * 1.7 + s)), 5)); }
        }

        // ---- Easter

        void ChickHat(double t)
        {
            if (!Found()) return; double peek = 0.5 + 0.5 * Math.Sin(t * 1.1), x, y; const double wide = 0.78, v = -0.6; double high = High("shell:7CC7F2", wide); peek = Math.Min(1, peek * 1.5); Spot(0, v - high - 0.02 - peek * 0.17, Back - 0.07, out x, out y); double s = 0.6 * hs; Put(art.Get("chick", s), x, y, s, ht + Math.Sin(t * 2.2) * 0.07, ha); Top("shell:7CC7F2", wide, v, 0, 1);
        }
        static readonly string[] eggs = { "egg:F48FB1", "egg:7CC7F2", "egg:FFD54F", "egg:A78BFA", "egg:7BD88F", "egg:FF9E6B" };
        void EggGarland(double t)
        {
            String(3, 0.01, 0.07, 0xF7E9C8, 15, delegate(int i, double x, double y, double lean) { double s = h * 0.056, swing = lean * 0.12 + Math.Sin(t * 1.1 + i * 1.4) * 0.07; if (i % 3 == 2) { Put(art.Get("flower:" + new[] { "FFFFFF", "F48FB1", "FFD84F" }[i / 3 % 3], s * 1.15), x, y + s * 0.2, s * 1.15, swing + i); return; } Put(art.Get(eggs[i % 6], s), x - Math.Sin(swing) * s * 0.75, y + s * 0.78, s, swing); Put(art.Get("butterfly:" + new[] { "FF7FA6", "6FA8FF", "FFB84D" }[i % 3], s * 0.62), x, y + s * 0.04, s * 0.62, swing); });
        }
        void Meadow(double t)
        {
            int[] tones = { 0xF48FB1, 0xFFFFFF, 0xFFD54F, 0xB79BF0, 0xFF8A65, 0xFF6F91 }; Cover(art.Grass(w, h, 0));
            for (int i = 0; i < 26; i++) { double x = (i + Rand(1061, i, 1)) / 26, e = Math.Abs(x - 0.5) * 2, tall = h * (0.07 + 0.13 * e * e + 0.05 * Rand(1061, i, 2)), lean = Math.Sin(t * 1.1 + x * 9) * 0.09 + (Rand(1061, i, 3) - 0.5) * 0.25, tx = x * w + Math.Sin(lean) * tall, ty = h - Math.Cos(lean) * tall, s = h * (0.045 + 0.03 * Rand(1061, i, 4)); Rod(x * w, h, tx, ty, Math.Max(1, h * 0.0028), 0x3F8F3E, 1); Put(art.Get("flower:" + tones[i % 6].ToString("X6"), s), tx, ty, s, i + lean); }
            Cover(art.Grass(w, h, 1)); for (int i = 0; i < 5; i++) { double e = i % 2 == 0 ? 0.03 + 0.05 * i : 0.97 - 0.05 * i, s = h * 0.062; Put(art.Get(eggs[i], s), e * w, h - s * 0.55, s, (i - 2) * 0.13); }
            for (int i = 0; i < 4; i++) { double a = t * (0.35 + 0.06 * i) + i * 1.7, x = (i % 2 == 0 ? 0.16 : 0.84) + 0.12 * Math.Sin(a), y = 0.72 + 0.12 * Math.Sin(a * 1.7 + i), s = h * 0.05; Put(art.Get("butterfly:" + new[] { "FF8A3D", "3F8CFF", "FFCF3D", "F06BB0" }[i], s), x * w, y * h, s, Math.Cos(a) * 0.4, 1, 0.35 + 0.65 * Math.Abs(Math.Sin(t * 7 + i))); }
        }

        // ---- summer

        void SnorkelMask(double t)
        {
            if (!Found()) return; double x, y, x1, y1; Spot(st > 0.3 ? -0.62 : 0.62, -0.28, -0.12, out x, out y); double s = 0.36 * hs; Put(art.Get("snorkel", s), x, y, s, ht + (st > 0.3 ? -0.06 : 0.06), ha, st > 0.3 ? -1 : 1);
            foreach (int side in new[] { -1, 1 }) { double k = Math.Max(0, Math.Min(1, (-side * st - 0.12) * 6)); if (k <= 0) continue; Spot(side * 0.57, -0.17, Lens(0.57), out x, out y); Spot(side * 0.55, -0.2, -0.6, out x1, out y1); Rod(x, y, x1, y1, hs * 0.045, 0x12202C, ha * k); } Lay("divemask", 1.2, 0, -0.12, Lens);
            for (int i = 0; i < 9; i++) { double p = (t * 0.35 + Rand(1071, i, 1)) % 1.0; Spot((st > 0.3 ? -0.66 : 0.66) + Math.Sin(t * 3 + i) * 0.05, -0.95 - p * 0.9, -0.12, out x, out y); double r = hs * (0.02 + 0.03 * Rand(1071, i, 2)); Glow(x, y, r * 1.5, 0xBDEFFF, ha * 0.5 * (1 - p)); Hoop(x, y, r, Math.Max(1, r * 0.2), 0xE6FAFF, ha * 0.8 * (1 - p)); }
        }
        void Tropics(double t)
        {
            foreach (int side in new[] { -1, 1 })
            {
                double cx = side < 0 ? 0 : w; string[] greens = { "palm:2F8F4E", "palm:3BA55C", "palm:1F7A44" };
                for (int i = 0; i < 6; i++) { double s = h * (0.5 - 0.04 * (i % 3)), a = (i < 4 ? -0.15 + i * 0.42 : -0.2 - (i - 4) * 0.45) + Math.Sin(t * 0.7 + i * 1.3) * 0.035, top = i < 4 ? -0.02 : 1.02, turn = i < 4 ? a : a; double x = cx + (side < 0 ? 1 : -1) * Math.Cos(turn) * s * 0.42, y = top * h + Math.Sin(turn) * s * 0.42; Put(art.Get(greens[i % 3], s), x, y, s, side < 0 ? turn : -turn, 1, side < 0 ? 1 : -1); }
                foreach (var f in new[] { new[] { 0.05, 0.05, 0.13 }, new[] { 0.17, 0.02, 0.09 }, new[] { 0.02, 0.17, 0.08 }, new[] { 0.05, 0.95, 0.14 }, new[] { 0.16, 0.99, 0.09 } }) { double s = h * f[2]; Put(art.Get(f[2] > 0.1 ? "hibiscus:FF4F7B" : f[1] < 0.1 ? "hibiscus:FFB02E" : "hibiscus:FF7A4D", s), cx + (side < 0 ? 1 : -1) * f[0] * h, f[1] * h, s, side * (0.3 + f[1]) + Math.Sin(t * 0.8 + f[0] * 30) * 0.05); }
            }
        }
        void Sunshine(double t)
        {
            double x = w * 0.9, y = h * 0.1; Veil(16, delegate(double vx, double vy, float[] to, int at) { double dx = vx - 0.9 * w / h, dy = vy - 0.1, k = Math.Exp(-Math.Sqrt(dx * dx + dy * dy) * 2.1) * 120; to[at] = (float)(k * 0.25); to[at + 1] = (float)(k * 0.72); to[at + 2] = (float)k; });
            for (int i = 0; i < 18; i++) { double a = i * Math.PI / 9 + t * 0.09, len = h * (i % 2 == 0 ? 1.1 : 0.62) * (0.9 + 0.1 * Math.Sin(t * 0.9 + i * 1.7)); for (int part = 0; part < 6; part++) { double from = part / 6.0 * len, to = (part + 1) / 6.0 * len; Beam(x + Math.Cos(a) * from, y + Math.Sin(a) * from, x + Math.Cos(a) * to, y + Math.Sin(a) * to, h * (i % 2 == 0 ? 0.022 : 0.013) * (1 - part * 0.09), 0xFFC24A, 0.17 * (1 - part / 6.0)); } }
            Glow(x, y, h * 0.24, 0xFFE08A, 0.95); Glow(x, y, h * 0.13, 0xFFFFFF, 1);
            // Reflections in the lens, on a line through the middle.
            foreach (var f in new[] { new[] { 0.45, 0.05, 0xFFB35C }, new[] { 0.8, 0.028, 0x9BE8C0 }, new[] { 1.15, 0.07, 0xFF9FB0 }, new[] { 1.5, 0.036, 0x8FC8FF }, new[] { 1.75, 0.09, 0xFFD98A } }) Glow(x + (w * 0.5 - x) * f[0], y + (h * 0.5 - y) * f[0], h * f[1], (int)f[2], 0.17 + 0.03 * Math.Sin(t + f[0] * 5), true);
        }

        // ---- 4th of July

        void Bunting(double t)
        {
            string[] tones = { "pennant:1D3F94", "pennant:F6F8FC", "pennant:D3202E" };
            String(3, 0.008, 0.06, 0xF2F4FA, 24, delegate(int i, double x, double y, double lean) { double s = h * 0.084, wave = Math.Sin(t * 1.9 + i * 0.8); Put(art.Get(tones[i % 3], s), x + wave * s * 0.03, y + s * 0.55, s, lean * 0.13 + wave * 0.05, 1, 0.94 + 0.06 * Math.Cos(t * 1.9 + i * 0.8)); if (i % 3 == 1) Put(art.Get("star:E03A4A", s * 0.42), x + wave * s * 0.03, y + s * 0.36, s * 0.42, wave * 0.1); });
        }
        void FlagFireworks(double t) { Display(1081, t, flag, true); }
        void Sparklers(double t)
        {
            foreach (int side in new[] { -1, 1 })
            {
                double bx = side < 0 ? w * 0.03 : w * 0.97, by = h * 1.02, lean = -side * (0.42 + 0.1 * Math.Sin(t * 0.9 + side)), len = h * 0.34, x = bx + Math.Sin(lean) * len, y = by - Math.Cos(lean) * len; Rod(bx, by, x, y, Math.Max(1.2, h * 0.0036), 0x6E7683, 1); Glow(x, y, h * 0.2, 0xFFC766, 0.5); Glow(x, y, h * 0.06, 0xFFFFFF, 0.95); int tick = (int)(t * 16);
                for (int i = 0; i < 30; i++) { double a = Rand(1091 + side, i, tick + i % 3) * 6.283, l = h * (0.03 + 0.1 * Rand(1092 + side, i, tick + i % 3)), x1 = x + Math.Cos(a) * l, y1 = y + Math.Sin(a) * l; Beam(x + Math.Cos(a) * l * 0.25, y + Math.Sin(a) * l * 0.25, x1, y1, Math.Max(1.1, h * 0.0028), i % 4 == 0 ? 0xFFFFFF : 0xFFD98A, 0.7); if (i % 5 == 0) Sparkle(x1, y1, h * 0.016, 0xFFE8B0, 0.8); }
                for (int i = 0; i < 26; i++) { double age = (Rand(1093 + side, i, 1) + t * 0.8) % 1.0, a = Rand(1093 + side, i, 2) * 6.283; Disc(x + Math.Cos(a) * h * 0.1 * age * 1.6, y + Math.Sin(a) * h * 0.08 * age + age * age * h * 0.24, Math.Max(0.8, h * 0.002), 0xFFC766, 1 - age); }
            }
        }

        // ---- birthdays and festivals

        void CakeHat(double t) { if (!Found()) return; const double wide = 1.12, v = -0.47; Top("cakehat", wide, v, 0, 1); double x, y; for (int i = 0; i < 5; i++) { OnHat("cakehat", wide, v, -0.2 + i * 0.1, -0.36, out x, out y); Flame(x, y, hs * 0.062, t + i, ha); } }
        void BalloonFrame(double t)
        {
            string[] tones = { "balloon:F2545B", "balloon:F7B538", "balloon:3A86FF", "balloon:B15EFF", "balloon:3BB273", "balloon:FF8FA3" };
            foreach (int side in new[] { -1, 1 }) for (int i = 0; i < 11; i++) { double y = 1.02 - i / 10.5, near = 0.015 + 0.075 * Rand(1101 + side, i, 1) + (i > 8 ? 0.06 * (i - 8) : 0), x = side < 0 ? near : 1 - near, s = h * (0.1 + 0.045 * Rand(1101 + side, i, 2)); Put(art.Get(tones[(i * 5 + (side > 0 ? 2 : 0)) % 6], s), x * w + Math.Sin(t * 0.8 + i * 1.3) * h * 0.006, y * h + Math.Sin(t * 1.1 + i * 2) * h * 0.009, s, Math.Sin(t * 0.7 + i) * 0.08 - side * 0.1); }
        }
        void PaperBanners(double t)
        {
            string[] tones = { "papel:E8357A", "papel:F7931E", "papel:24B6C4", "papel:7B3FD0", "papel:3BB273", "papel:F2C12E" };
            String(2, 0.006, 0.045, 0xF3EAD6, 10, delegate(int i, double x, double y, double lean) { double s = Math.Min(w / 10.0 * 0.93, h * 0.17), wave = Math.Sin(t * 1.5 + i * 0.9); Put(art.Get(tones[i % 6], s), x, y + s * 0.42, s, lean * 0.05 + wave * 0.025, 0.96, 0.97 + 0.03 * Math.Cos(t * 1.5 + i * 0.9)); });
        }
        void CarnivalMask(double t)
        {
            if (!Found()) return; Lay("feathermask", 1.22, 0, -0.545, Skin); double x, y; for (int i = 0; i < 6; i++) { Spot((i - 2.5) * 0.19, -0.33 + 0.02 * Math.Abs(i - 2.5), 0.05, out x, out y); Sparkle(x, y, hs * 0.13, 0xFFF0B8, ha * Math.Pow(Math.Max(0, Math.Sin(t * 1.4 + i * 1.9)), 6)); }
        }
        void DiwaliLamps(double t)
        {
            for (int i = 0; i < 46; i++) { double x = (i + 0.5) / 46, y = Art.Sag(x, 4, 0.004, 0.06) * h, s = h * 0.042; Put(art.Get(i % 2 == 0 ? "marigold:F7931E" : "marigold:FFC22E", s), x * w, y + Math.Sin(t + i) * h * 0.0015, s, i); }
            for (int k = 1; k < 4; k++) for (int j = 0; j < 6; j++) { double s = h * 0.034; Put(art.Get(j == 5 ? "rose:D81E3C" : j % 2 == 0 ? "marigold:FFC22E" : "marigold:F7931E", s), w * k / 4.0 + Math.Sin(t * 1.1 + k) * j * h * 0.0022, h * 0.02 + j * s * 0.72, s, j); }
            Glow(w * 0.5, h * 1.08, h * 0.5, 0xFF9A2E, 0.2); for (int i = 0; i < 9; i++) { double x = (i + 0.5) / 9 * w, s = h * (i % 2 == 0 ? 0.125 : 0.1), y = h * (i % 2 == 0 ? 0.955 : 0.93); Flame(x, y - s * 0.09, s * 0.16, t + i * 1.7); Put(art.Get("diya", s), x, y, s); Flame(x, y - s * 0.09, s * 0.16, t + i * 1.7, 0.9); }
        }
        void HanukkahCandles(double t)
        {
            Hanging(1121, 9, t, 0.03, 0.13, 0xD9E4FF, delegate(int i, double x, double y, double turn) { double r = h * (0.022 + 0.012 * Rand(1121, i, 4)), cy = y + r; int tone = i % 2 == 0 ? 0x8DB8FF : 0xFFE08A; Glow(x, cy, r * 2.2, tone, 0.34 + 0.12 * Math.Sin(t * 1.3 + i)); for (int f = 0; f < 2; f++) for (int k = 0; k < 3; k++) { double a = turn + f * Math.PI + k * 2.0944 - Math.PI / 2, b = a + 2.0944; Rod(x + Math.Cos(a) * r, cy + Math.Sin(a) * r, x + Math.Cos(b) * r, cy + Math.Sin(b) * r, Math.Max(1, r * 0.085), tone, 1); } });
            double s = h * 0.46, mx = w - s * 0.58, my = h - s * 0.47; Glow(mx, my - s * 0.3, s * 0.8, 0xFFB65A, 0.26); Put(art.Get("menorah", s), mx, my, s); for (int i = -4; i <= 4; i++) Flame(mx + i * 0.11 * s, my + s * ((i == 0 ? 0.03 : 0.145) - 0.46), s * 0.026, t + i * 1.3);
            for (int i = 0; i < 3; i++) { double d = h * (0.1 - i * 0.014), spin = Math.Cos(t * 1.6 + i * 2); Put(art.Get("dreidel", d), h * (0.09 + i * 0.12), h - d * 0.72, d, 0.12 * Math.Sin(t * 1.3 + i), 1, 0.45 + 0.55 * Math.Abs(spin)); }
        }
        void RainbowGlow(double t)
        {
            double wide = w / (double)h; Veil(14, delegate(double x, double y, float[] to, int at)
            {
                double edge = Math.Min(Math.Min(x, wide - x), Math.Min(y, 1 - y)), k = Math.Pow(Math.Max(0, 1 - edge / 0.3), 2.2) * 225 * (0.85 + 0.15 * Math.Sin(t * 1.1 + x * 3)), a = (Math.Atan2(y - 0.5, x - wide / 2) / 6.2831853 + 1 + t * 0.045) % 1.0 * 6; int i = (int)a % 6, j = (i + 1) % 6; double f = a - (int)a;
                to[at] = (float)(k / 255 * ((bow[i] & 255) * (1 - f) + (bow[j] & 255) * f)); to[at + 1] = (float)(k / 255 * ((bow[i] >> 8 & 255) * (1 - f) + (bow[j] >> 8 & 255) * f)); to[at + 2] = (float)(k / 255 * ((bow[i] >> 16 & 255) * (1 - f) + (bow[j] >> 16 & 255) * f));
            });
            for (int i = 0; i < 16; i++) { double beat = t * 0.45 + Rand(1131, i, 1); int n = (int)beat; double x = Rand(1132 + n, i, 1) * 0.2, y = Rand(1132 + n, i, 2); if (i % 2 == 0) x = 1 - x; Sparkle(x * w, y * h, h * 0.032, 0xFFFFFF, Math.Pow(Math.Sin(beat % 1.0 * Math.PI), 3)); }
        }
    }

    partial class Art
    {
        // A striped border with ribbon bows in the corners.
        public Sprite CaneFrame(int w, int h)
        {
            return Layer("canes", w, h, delegate(Graphics g)
            {
                float thick = h * 0.034f, e = thick * 0.5f, r = thick * 2.2f; using (var path = Box(e, e, w - e * 2, h - e * 2, r)) using (var stripes = new HatchlessStripes(thick * 1.1f))
                {
                    using (var p = new Pen(C(0, 70), thick * 1.35f)) g.DrawPath(p, path); using (var p = new Pen(stripes.Brush, thick)) g.DrawPath(p, path); using (var p = new Pen(C(0xFFFFFF, 105), thick * 0.24f)) { g.TranslateTransform(-thick * 0.16f, -thick * 0.18f); g.DrawPath(p, path); g.ResetTransform(); }
                }
                foreach (int cx in new[] { 0, 1 }) foreach (int cy in new[] { 0, 1 }) { float x = cx == 0 ? thick * 1.7f : w - thick * 1.7f, y = cy == 0 ? thick * 1.9f : h - thick * 1.9f, s = h * 0.13f; At(g, x, y, cx == cy ? -28 : 28, s / 100, delegate { Inside(g, "holly", 0xFFFFFF, 0, 0, 100); }); }
            });
        }
        sealed class HatchlessStripes : IDisposable
        {
            readonly Bitmap tile; public readonly TextureBrush Brush;
            public HatchlessStripes(float wide)
            {
                int n = Math.Max(8, (int)(wide * 2.6f)); tile = new Bitmap(n, n); using (var g = Graphics.FromImage(tile)) { g.SmoothingMode = SmoothingMode.AntiAlias; g.Clear(C(0xFBFCFE)); using (var b = new SolidBrush(C(0xD81E34))) for (int k = -1; k < 3; k++) g.FillPolygon(b, new[] { new PointF(k * n, 0), new PointF(k * n + n * 0.5f, 0), new PointF(k * n - n * 0.5f, n), new PointF(k * n - n, n) }); }
                Brush = new TextureBrush(tile, WrapMode.Tile);
            }
            public void Dispose() { Brush.Dispose(); tile.Dispose(); }
        }
        // Blades along the bottom, higher at the sides. The front row is drawn over the flowers.
        public Sprite Grass(int w, int h, int row)
        {
            return Layer("grass" + row, w, h, delegate(Graphics g)
            {
                var r = new Random(row + 3); float s = h / 720f; int[] greens = { 0x2F7A33, 0x3F9A3E, 0x5CB84C, 0x7ACB5A };
                for (int i = 0, n = (int)(w / s * (row == 0 ? 0.6 : 0.34)); i < n; i++)
                {
                    float x = (float)r.NextDouble() * w, e = Math.Abs(x / w - 0.5f) * 2, tall = s * ((row == 0 ? 42 : 24) + (row == 0 ? 74 : 34) * e * e + r.Next(30)), lean = (float)(r.NextDouble() - 0.5) * tall * 0.7f, wide = s * (2.2f + (float)r.NextDouble() * 2.6f); int tone = greens[r.Next(4)];
                    Tone(g, Curve(new[] { x - wide, h + 1, x - wide, h - tall * 0.4f, x + lean * 0.4f, h - tall * 0.8f, x + lean, h - tall, x + lean * 0.5f + wide, h - tall * 0.7f, x + wide, h - tall * 0.4f, x + wide, h + 1 }), Shade(tone, 0.22), Shade(tone, -0.35), 90);
                }
            });
        }
    }
}
