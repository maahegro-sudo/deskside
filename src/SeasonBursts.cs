// Special effects for seasons and holidays that play once. Most come from the hand when a gesture starts them.
using System;

namespace Deskside
{
    partial class EffectEngine
    {
        // Things thrown up from a place that fall again: number, x, y, how old, and how solid.
        void Toss(int seed, double age, int count, double during, double wide, double high, double x, double y, Action<int, double, double, double, double> draw)
        {
            for (int i = 0; i < count; i++)
            {
                double t = age - i / (double)count * during; if (t < 0) continue; double vx = (Rand(seed, i, 1) - 0.5) * 2 * wide, vy = -high * (0.65 + 0.5 * Rand(seed, i, 2)), py = y + (vy * t + 0.85 * t * t) * h; if (py > h * 1.15) continue;
                draw(i, x + vx * t * h, py, t, Fade(age));
            }
        }
        // Lettering that pops up. "Wide" is how much of the picture's height it covers.
        void Shout(string text, double x, double y, double wide, double pop, double alpha, int top, int low, int edge, double turn = 0) { if (pop <= 0 || alpha <= 0) return; double full = Math.Min(wide * h, w * 0.94); var s = art.Say(text, (int)(full / (text.Length * 0.66 + 0.7)), top, low, edge); Put(s, x, y, full * pop, turn, alpha); }
        // Things that fall, land on the bottom edge and bounce.
        void Drop(int seed, double age, string[] what, int count, double size)
        {
            for (int i = 0; i < count; i++)
            {
                double t = age - Rand(seed, i, 0) * 1.6; if (t < 0) continue; string name = what[i % what.Length]; double s = h * size * (0.75 + 0.5 * Rand(seed, i, 1)), floor = 1 - s / h * 0.45, hit = Math.Sqrt((floor + 0.12) / 0.95), y = -0.12 + 0.95 * t * t, turn = (Rand(seed, i, 3) - 0.5) * 4 * Math.Min(t, hit);
                if (t > hit) { double b = (t - hit) / 0.44; y = b < 1 ? floor - 0.15 * 4 * b * (1 - b) : b < 1.6 ? floor - 0.04 * 4 * (b - 1) / 0.6 * (1.6 - b) / 0.6 : floor; turn += Math.Min(1.6, b) * (i % 2 == 0 ? 0.3 : -0.3); }
                Put(art.Get(name, s), (0.03 + 0.94 * ((i + Rand(seed, i, 2)) / count)) * w, y * h, s, turn, Fade(age));
            }
        }

        // ---- Halloween

        void BatSwarm(int seed, double age)
        {
            double x, y, u; Hand(out x, out y, out u); double k = Fade(age); Glow(x, y, u * 2, 0x8A3BFF, 0.5 * Math.Max(0, 1 - age * 1.2));
            for (int i = 0; i < 44; i++) { double t = age - i * 0.035; if (t < 0) continue; double a = i * 2.399 + Math.Sin(t * 1.5 + i) * 0.5, d = h * (0.05 + t * (0.18 + 0.32 * Rand(seed, i, 1)) + t * t * 0.07), s = h * (0.035 + 0.02 * Math.Min(4, t) * (0.6 + Rand(seed, i, 2))) * Pop(t, 0.3); Put(art.Get("bat", s), x + Math.Cos(a) * d * 1.25, y + Math.Sin(a) * d * 0.8 - t * h * 0.04, s, Math.Cos(a) * 0.35, k, 0.62 + 0.38 * Math.Sin(t * 17 + i * 2)); }
        }
        // It starts small at the hand, rushes up close and melts away.
        void Boo(int seed, double age)
        {
            double x, y, u; Hand(out x, out y, out u); double rush = Math.Min(1, age / 0.8), k = age < 2.8 ? 1 : Math.Max(0, 1 - (age - 2.8) / 1.2), q = rush * rush * (3 - 2 * rush), s = u + (h * 0.82 - u) * q + Math.Max(0, age - 2.8) * h * 0.3; double cx = x + (w * 0.5 - x) * q, cy = y + (h * 0.5 - y) * q + Math.Sin(age * 3) * h * 0.012; Darken(0.35 * q * k);
            Glow(cx, cy, s * 0.95, 0x9DB8FF, 0.35 * k); Put(art.Get("ghost", s), cx, cy, s, Math.Sin(age * 2.6) * 0.06, 0.9 * k, 1 + 0.03 * Math.Sin(age * 9)); double shake = age < 1.9 ? Math.Sin(age * 40) * 0.02 : 0; Shout("BOO!", w * 0.5, h * 0.84, 0.95, Pop(age - 0.75, 0.4), k, 0xFFE27A, 0xFF6A1E, 0x2A0E3E, shake - 0.05);
        }
        void TrickOrTreat(int seed, double age)
        {
            double x, y, u; Hand(out x, out y, out u); double k = Fade(age), s = u * 1.9 * Pop(age), squash = age < 2 ? 1 + 0.06 * Math.Sin(age * 24) : 1; Glow(x, y, u * 2.4, 0xFF8A1E, 0.5 * k); Toss(seed, age - 0.25, 60, 1.9, 0.55, 1.05, x, y - u * 0.5, delegate(int i, double px0, double py0, double t, double a) { string what = sweets[i % 6]; double c = h * (0.045 + 0.03 * Rand(seed, i, 4)) * (what == "candycorn" ? 0.75 : 1); Put(art.Get(what, c), px0, py0, c, t * 5 * (Rand(seed, i, 5) - 0.5) + i, a); });
            Put(art.Get("pumpkin", u * 1.9), x, y, s, Math.Sin(age * 6) * 0.05, k, squash); Glow(x, y + s * 0.05, s * 0.5, 0xFFD23A, (0.35 + 0.1 * Math.Sin(age * 11)) * k);
        }
        void WitchFlight(int seed, double age)
        {
            double k = Math.Min(1, age * 2) * Fade(age, 1.4), mx = w * 0.74, my = h * 0.28, r = h * 0.2; Darken(0.3 * k); Glow(mx, my, r * 2.4, 0xB9C4FF, 0.4 * k); Disc(mx, my, r, 0xF4EFD2, k); foreach (var c in new[] { new[] { -0.35, -0.2, 0.2 }, new[] { 0.25, 0.3, 0.26 }, new[] { 0.35, -0.38, 0.13 }, new[] { -0.2, 0.45, 0.12 }, new[] { -0.55, 0.22, 0.1 } }) Disc(mx + c[0] * r, my + c[1] * r, c[2] * r, 0xDAD3AE, 0.75 * k);
            double p = age / 3.9, x = (-0.25 + 1.5 * p) * w, y = h * (0.42 - 0.24 * Math.Sin(p * Math.PI) + 0.02 * Math.Sin(age * 4)), s = h * 0.34; for (int i = 0; i < 70; i++) { double t = age - i * 0.055; if (t < 0 || t > 1.6) continue; double q = i * 0.055 / 3.9, sx = (-0.25 + 1.5 * q) * w - s * 0.45, sy = h * (0.42 - 0.24 * Math.Sin(q * Math.PI)) + (Rand(seed, i, 1) - 0.3) * h * 0.05 + t * t * h * 0.05; Put(art.Get(i % 2 == 0 ? "star:C6A0FF" : "star", h * 0.03), sx, sy, h * 0.032 * (1 - t / 1.6), t * 3 + i, k); }
            Put(art.Get("witch", s), x, y, s, -Math.Cos(p * Math.PI) * 0.2, 1); for (int i = 0; i < 9; i++) { double t = age - 0.3 - i * 0.1; if (t < 0) continue; double b = h * (0.045 + 0.03 * Rand(seed, i, 3)); Put(art.Get("bat", b), (-0.1 + 0.33 * t) * w - i * h * 0.03, h * (0.14 + 0.4 * Rand(seed, i, 4)) + Math.Sin(t * 4 + i) * h * 0.03, b, 0.1, 1, 0.62 + 0.38 * Math.Sin(t * 16 + i)); }
        }
        void SpiderDrop(int seed, double age)
        {
            for (int i = 0; i < 9; i++)
            {
                double t = age - i * 0.09, x = (0.06 + 0.88 * ((i * 4 % 9 + Rand(seed, i, 1) * 0.6) / 9)) * w, s = h * (0.1 + 0.09 * Rand(seed, i, 2)), low = h * (0.2 + 0.5 * Rand(seed, i, 3)); if (t < 0) continue; double fall = Math.Min(1, t / 0.45), bounce = t > 0.45 ? Math.Exp(-(t - 0.45) * 2.4) * Math.Sin((t - 0.45) * 11) * 0.22 : 0, up = Math.Max(0, t - 2.7 - i * 0.05), y = (low + s) * (fall * fall + bounce) - s - up * up * h * 0.9; if (y < -s) continue;
                double swing = Math.Sin(t * 2 + i) * h * 0.012; Rod(x, 0, x + swing, y - s * 0.3, Math.Max(0.7, h / 850.0), 0xF0F2FA, 0.9); Put(art.Get("spider", s), x + swing, y, s, Math.PI + Math.Sin(t * 3 + i) * 0.12, 1, 1 + 0.05 * Math.Sin(t * 20 + i));
            }
        }

        // ---- autumn

        void LeafWhirl(int seed, double age)
        {
            double x, y, u; Hand(out x, out y, out u); double k = Fade(age); for (int i = 0; i < 80; i++) { double t = age - i * 0.03; if (t < 0) continue; double a = i * 2.4 + t * (4.2 - Math.Min(2.6, t)) * 0.9, d = h * (0.05 + 0.17 * t + 0.07 * Rand(seed, i, 1) * t), s = h * (0.04 + 0.05 * Rand(seed, i, 2)) * Pop(t, 0.35); Put(art.Get(fallen[i % 5], s), x + Math.Cos(a) * d * 1.3, y + Math.Sin(a) * d * 0.75 - t * h * 0.03, s, t * 3 + i, k, 0.35 + 0.65 * Math.Abs(Math.Cos(t * 3 + i))); }
        }
        void TurkeyRun(int seed, double age)
        {
            double p = age / 3.8, s = h * 0.34, x = (1.2 - 1.45 * p) * w, hop = Math.Abs(Math.Sin(age * 9)), y = h * 0.86 - hop * h * 0.05; for (int i = 0; i < 60; i++) { double born = i * 0.06, t = age - born; if (t < 0 || t > 1.5) continue; double bx = (1.2 - 1.45 * born / 3.8) * w; if (i % 3 == 0) Put(art.Get("puff", h * 0.1), bx + s * 0.3 + t * h * 0.05, h * 0.97 - t * h * 0.03, h * (0.05 + 0.08 * t), i, 0.55 * (1 - t / 1.5)); else Put(art.Get(fallen[i % 5], h * 0.05), bx + s * 0.3 + (Rand(seed, i, 1)) * h * 0.2, h * (0.9 - Rand(seed, i, 2) * 0.35 * Math.Min(1, t * 2)) + t * t * h * 0.1, h * 0.05, t * 5 + i, 1 - t / 1.5); }
            Put(art.Get("turkey", s), x, y, s, Math.Sin(age * 18) * 0.09, 1, 1 + 0.04 * Math.Sin(age * 18)); double hat = s * 0.46; Put(art.Get("pilgrim", hat), x, y - s * 0.41 - hop * h * 0.012, hat, Math.Sin(age * 18 + 1) * 0.12); Shout("Gobble gobble!", w * 0.5, h * 0.17, 1.05, Pop(age - 0.5), Fade(age), 0xFFE9A8, 0xF08A24, 0x5A2410, 0.02 * Math.Sin(age * 6));
        }
        void HarvestShower(int seed, double age) { Drop(seed, age, new[] { "gourd", "corn", "apple", "acorn", "maple:D9541E", "gourd", "maple:E2B33B" }, 32, 0.095); }

        // ---- Christmas

        void JingleBells(int seed, double age)
        {
            double k = Fade(age), come = Pop(age, 0.6); foreach (int side in new[] { -1, 1 }) for (int i = 0; i < 2; i++) { double s = h * (0.3 - i * 0.1), x = w * 0.5 + side * w * (0.4 - i * 0.17), drop = h * (0.02 + i * 0.01) - (1 - come) * h * 0.5, ring = Math.Sin(age * 6.5 + i * 0.7) * 0.42 * side * Math.Min(1, age * 2) * (0.35 + 0.65 * k), cx = x - Math.Sin(ring) * s * 0.5, cy = drop + Math.Cos(ring) * s * 0.52; Glow(cx, cy, s * 0.8, 0xFFD25A, 0.25 * k); Put(art.Get("bell", s), cx, cy, s, ring, k); }
            for (int i = 0; i < 30; i++) { double t = age - 0.3 - i * 0.1; if (t < 0 || t > 1.7) continue; bool left = i % 2 == 0; double x = w * (left ? 0.12 : 0.88) + (left ? 1 : -1) * t * h * (0.12 + 0.2 * Rand(seed, i, 1)), y = h * 0.3 + (Rand(seed, i, 2) - 0.45) * t * h * 0.36, s = h * 0.055; Put(art.Get(i % 3 == 0 ? "note:FFD25A" : i % 3 == 1 ? "flake" : "note:F2545B", s), x, y, s * Pop(t, 0.3), Math.Sin(t * 5 + i) * 0.3, (1 - t / 1.7) * 1.4 * k); }
        }
        void SnowSwirl(int seed, double age)
        {
            double x, y, u; Hand(out x, out y, out u); double k = Fade(age); Glow(x, y, u * 2.4, 0xA9D4FF, 0.55 * k * Math.Min(1, age * 4)); for (int i = 0; i < 130; i++) { double t = age - i * 0.018; if (t < 0) continue; double a = i * 2.399 + t * 2.4, d = h * (0.03 + (1 - Math.Exp(-t * 0.8)) * (0.2 + 0.55 * Rand(seed, i, 1))), px0 = x + Math.Cos(a) * d * 1.2, py0 = y + Math.Sin(a) * d * 0.8 + t * t * h * 0.015, s = h * (0.014 + 0.045 * Rand(seed, i, 2)) * Pop(t, 0.3); if (i % 3 == 0) Glow(px0, py0, s * 0.6, 0xFFFFFF, k); else Put(art.Get("flake", s), px0, py0, s, t * 1.5 + i, k); }
            for (int i = 0; i < 12; i++) { double b = age * 2 + i * 0.4, q = b % 1.0, a = i * 0.52 + (int)b; Sparkle(x + Math.Cos(a) * u * (0.6 + 2 * Rand(seed, i, 5)), y + Math.Sin(a) * u * (0.6 + 1.6 * Rand(seed, i, 6)), u * 0.35, 0xDFF1FF, k * Math.Sin(q * Math.PI)); }
        }
        void CandyCanes(int seed, double age) { double x, y, u; Hand(out x, out y, out u); Toss(seed, age, 42, 1.5, 0.6, 1.1, x, y, delegate(int i, double px0, double py0, double t, double a) { string what = new[] { "cane", "ginger", "candy:D81E34", "cane", "holly", "candy:2FA85A" }[i % 6]; double s = h * (what == "cane" ? 0.052 : what == "ginger" ? 0.09 : 0.075) * (0.8 + 0.5 * Rand(seed, i, 4)) * Pop(t, 0.25); Put(art.Get(what, s), px0, py0, s, t * 5 * (Rand(seed, i, 5) - 0.5) + i, a); }); }

        // ---- New Year

        void Countdown(int seed, double age)
        {
            const double beat = 0.72; int n = (int)(age / beat); double x = w * 0.5, y = h * 0.42;
            if (n < 3) { double t = age - n * beat, k = Math.Min(1, (beat - t) * 6); Darken(0.25); for (int r = 0; r < 2; r++) Hoop(x, y, h * (0.2 + 0.16 * r + t * 0.25), h * 0.014, 0xFFD25A, 0.7 * k * (1 - r * 0.4)); Shout((3 - n).ToString(), x, y, 0.62 * (1.36 / 1.36), Pop(t, 0.35), k, 0xFFF6CC, 0xF2A81E, 0x3A2204); return; }
            double go = age - 3 * beat, f = Fade(age); Brighten(Math.Max(0, 0.14 - go * 0.5), 0xFFE9B0); for (int i = 0; i < 6; i++) Shell(seed + i * 13, w * new[] { 0.16, 0.84, 0.32, 0.7, 0.08, 0.93 }[i], h * new[] { 0.22, 0.2, 0.12, 0.13, 0.45, 0.46 }[i], go - i * 0.17, h * 0.24, gold[i % 5], gold[(i + 1) % 5], i % 3 == 2 ? 3 : 0, f); Confetti(seed, go + 0.5);
            Shout("Happy", x, h * 0.75, 0.62, Pop(go, 0.45), f, 0xFFF6CC, 0xF2A81E, 0x3A2204, -0.04); Shout("New Year!", x, h * 0.9, 1.05, Pop(go - 0.12, 0.45), f, 0xFFF6CC, 0xF2A81E, 0x3A2204, -0.04);
        }
        void ChampagnePop(int seed, double age)
        {
            double x, y, u; Hand(out x, out y, out u); double k = Fade(age), side = x > w * 0.5 ? -1 : 1, lean = side * 0.5, high = u * 3.6, wide = high / 3, shake = age < 0.45 ? Math.Sin(age * 60) * 0.05 : 0, tx = x + Math.Sin(lean) * high * 0.5, ty = y - Math.Cos(lean) * high * 0.5, t0 = age - 0.45;
            if (t0 > 0) { Glow(tx, ty, u * 1.6, 0xFFF0C0, 0.8 * Math.Max(0, 1 - t0 * 2)); for (int i = 0; i < 190; i++) { double t = t0 - i * 0.012; if (t < 0 || t > 1.7) continue; double a = lean - Math.PI / 2 + (Rand(seed, i, 1) - 0.5) * 0.75, v = h * (0.85 + 0.75 * Rand(seed, i, 2)), bx = tx + Math.Cos(a) * v * t, by = ty + Math.Sin(a) * v * t + 0.95 * t * t * h, r = h * (0.006 + 0.011 * Rand(seed, i, 3)); if (i % 3 == 0) Disc(bx, by, r * 0.8, 0xFFFBEA, 0.9 * k); else { Glow(bx, by, r * 2, 0xFFDF8A, 0.6 * k); Disc(bx, by, r * 0.5, 0xFFF3CC, 0.8 * k); } }
                double c = t0; if (c < 1.6) Put(art.Get("acorn", u * 0.24), tx + Math.Sin(lean) * h * 1.3 * c, ty - Math.Cos(lean) * h * 1.35 * c + 0.9 * c * c * h, u * 0.24, c * 16); }
            Put(art.Get("bottle", wide), x, y, wide * Pop(age, 0.3), lean + shake, k); for (int s = -1; s <= 1; s += 2) { double q = Pop(age - 0.9, 0.5); if (q <= 0) continue; double g = h * 0.11, meet = Math.Min(1, Math.Max(0, age - 1.3) * 3), gx = w * 0.5 + s * h * (0.2 - 0.135 * meet) , gy = h * 0.79; Put(art.Get("flute", g), gx, gy, g * q, s * -0.2 * meet, k); } double clink = age - 1.63; if (clink > 0 && clink < 1) for (int i = 0; i < 10; i++) { double a = i * 0.628; Sparkle(w * 0.5 + Math.Cos(a) * h * 0.16 * clink, h * 0.67 + Math.Sin(a) * h * 0.13 * clink, h * 0.05, 0xFFF0B8, (1 - clink) * k); }
        }
        // Two strings that go off from the bottom up. Each bang is a small, local light.
        void Firecrackers(int seed, double age)
        {
            const int many = 15; double k = Fade(age); foreach (int side in new[] { -1, 1 })
            {
                double x = w * (side < 0 ? 0.13 : 0.87), swing = Math.Sin(age * 2.2 + side) * h * 0.02; int left = many - (int)Math.Max(0, (age - 0.55) / 0.19); double deep = h * 0.052; Rod(x, 0, x + swing * 0.7, Math.Max(0, left) * deep, Math.Max(1, h * 0.003), 0xC22030, k);
                for (int i = 0; i < many; i++)
                {
                    double y = (i + 0.7) * deep, at = 0.55 + (many - 1 - i) * 0.19, t = age - at, sx = x + swing * i / many; if (t < 0) { double shake = t > -0.5 ? Math.Sin(age * 45 + i) * 0.12 : 0; foreach (int s in new[] { -1, 1 }) Put(art.Get("cracker", h * 0.027), sx + s * h * 0.021, y, h * 0.027, s * -0.5 + shake); continue; }
                    if (t < 0.55) { Glow(sx, y, h * 0.1 * (0.6 + t), 0xFFC24A, 0.7 * (1 - t / 0.55)); for (int b = 0; b < 7; b++) { double a = b * 0.9 + i; Beam(sx + Math.Cos(a) * h * 0.02, y + Math.Sin(a) * h * 0.02, sx + Math.Cos(a) * h * (0.03 + 0.13 * t), y + Math.Sin(a) * h * (0.03 + 0.13 * t), h * 0.004, 0xFFE9A8, 1 - t / 0.55); } }
                    Put(art.Get("puff", h * 0.14), sx + side * -t * h * 0.03, y - t * h * 0.05, h * (0.06 + 0.07 * t), i, Math.Max(0, 0.45 - t * 0.3) * k); for (int b = 0; b < 8; b++) { double vx = (Rand(seed + i, b, 1) - 0.5) * 0.8, vy = -0.45 * Rand(seed + i, b, 2); Put(art.Get(b % 3 == 0 ? "petal:F7C23A" : "petal:E0202E", h * 0.024), sx + vx * t * h * Math.Exp(-t * 0.5), y + (vy * t + 0.42 * t * t) * h, h * 0.022, t * 8 + b, k, 0.3 + 0.7 * Math.Cos(t * 9 + b)); }
                }
            }
        }
        void LuckyEnvelopes(int seed, double age) { double x, y, u; Hand(out x, out y, out u); Glow(x, y, u * 2.4, 0xFFB03A, 0.45 * Fade(age)); Toss(seed, age, 46, 1.7, 0.6, 1.1, x, y, delegate(int i, double px0, double py0, double t, double a) { bool coin = i % 2 == 1; double s = h * (coin ? 0.045 : 0.078) * (0.85 + 0.4 * Rand(seed, i, 4)) * Pop(t, 0.25); Put(art.Get(coin ? "coin" : "packet", s), px0, py0, s, (Rand(seed, i, 5) - 0.5) * t * 4, a, coin ? Math.Cos(t * 9 + i) : 0.55 + 0.45 * Math.Cos(t * 3 + i)); }); }

        // ---- Valentine's

        void CupidsArrow(int seed, double age)
        {
            double x, y, s, hx0, hy0; Around(0.5, out x, out y, out s); Above(-1.3, x, y, s, out hx0, out hy0); hy0 = Math.Max(s * 0.55, hy0); double big = s * 0.95 * Pop(age, 0.5) * (1 + 0.07 * Math.Sin(age * 8)), hit = 1.05, k = Fade(age), from = -s * 2.4, len = s * 1.9; bool struck = age >= hit; double after = Math.Max(0, age - hit), gone = Math.Max(0, Math.Min(1, (age - 3.1) * 2.5));
            Glow(hx0, hy0, s * 1.2, 0xFF5C8A, 0.45 * k); double shake = struck ? Math.Sin(after * 34) * Math.Exp(-after * 4) * 0.2 : 0; double f = Math.Min(1, Math.Max(0, age - 0.5) / (hit - 0.5)), ax = from + (hx0 + s * 0.12 - from) * f, ay = hy0 + (1 - f) * s * 0.7 - Math.Sin(f * Math.PI) * s * 0.4, turn = struck ? -0.16 : -0.35 + f * 0.19;
            Put(art.Get("heart:E8234E", s * 0.95), hx0, hy0, big, shake, 1 - gone); if (age > 0.5) Put(art.Get("arrow", len), ax, ay, len, turn + shake * 0.4, 1 - gone); if (struck) { Put(art.Get("heart:F0476C", s * 0.6), hx0 + s * 0.05, hy0 + s * 0.02, big * 0.56, shake, 1 - gone); }
            for (int i = 0; i < 46; i++) { double t = after - (i < 24 ? 0 : 2.05); if (t <= 0 || t > 2) continue; double a = i * 2.399, v = s * (0.7 + 1.9 * Rand(seed, i, 1)) * (1 - Math.Exp(-t * 2)), c = s * (0.1 + 0.18 * Rand(seed, i, 2)); Put(art.Get(i % 2 == 0 ? "heart:FF6B8E" : "heart:FFB3C6", c), hx0 + Math.Cos(a) * v, hy0 + Math.Sin(a) * v + t * t * s * 0.28, c, t * 2 + i, k * Math.Min(1, (2 - t) * 1.4)); }
        }
        void LoveLetters(int seed, double age)
        {
            double k = Fade(age); for (int i = 0; i < 22; i++) { double t = age - Rand(seed, i, 0) * 1.5; if (t < 0) continue; double s = h * (0.1 + 0.07 * Rand(seed, i, 1)), y = -0.1 + t * (0.27 + 0.13 * Rand(seed, i, 2)), x = 0.03 + 0.94 * ((i * 7 % 22 + Rand(seed, i, 3)) / 22) + 0.05 * Math.Sin(t * 2.2 + i); Put(art.Get("letter", s), x * w, y * h, s, Math.Sin(t * 2.2 + i + 1) * 0.35, k, 0.75 + 0.25 * Math.Cos(t * 1.7 + i)); }
            for (int i = 0; i < 26; i++) { double t = age - 0.3 - Rand(seed, i, 4) * 1.9; if (t < 0) continue; double s = h * (0.026 + 0.03 * Rand(seed, i, 5)); Put(art.Get(i % 2 == 0 ? "heart:F0325C" : "heart:FF9BB5", s), (Rand(seed, i, 6) + 0.03 * Math.Sin(t * 3 + i)) * w, (1.05 - t * (0.28 + 0.2 * Rand(seed, i, 7))) * h, s, Math.Sin(t * 2 + i) * 0.3, k); }
        }
        void HeartFireworks(int seed, double age) { int[] tones = { 0xFF4F78, 0xFFA3C0, 0xFF6B4A, 0xFF86D0 }; double k = Fade(age); for (int i = 0; i < 7; i++) { double t = age - i * 0.42, cx = w * (0.12 + 0.76 * ((i * 3 % 7 + 0.5 * Rand(seed, i, 1)) / 6.5)), cy = h * (0.15 + 0.3 * Rand(seed, i, 2)); if (t < 0) continue; if (t < 0.35) { double q = t / 0.35, at = h + (cy - h) * (1 - (1 - q) * (1 - q)); Beam(cx, Math.Min(h, at + h * 0.09), cx, at, h * 0.005, 0xFFC8D6, 0.8); } else Shell(seed + i, cx, cy, t - 0.35, h * (0.17 + 0.06 * Rand(seed, i, 3)), tones[i % 4], 0xFFFFFF, 1, k); } }

        // ---- St Patrick's

        void LuckyClovers(int seed, double age)
        {
            double x, y, u; Hand(out x, out y, out u); double k = Fade(age); Glow(x, y, u * 2.2, 0x49E07A, 0.5 * k); for (int i = 0; i < 54; i++) { double t = age - 0.1 - i * 0.028; if (t < 0) continue; double a = i * 2.399 + t * 0.35, d = u * (0.4 + (1 - Math.Exp(-t * 1.5)) * (1 + 3.4 * Rand(seed, i, 1))), s = u * (0.25 + 0.38 * Rand(seed, i, 2)) * Pop(t, 0.35); bool lucky = i % 7 == 3; Put(art.Get(lucky ? "luckyclover:F2C23A" : i % 2 == 0 ? "clover:2FA84F" : "clover:5CCF7A", s), x + Math.Cos(a) * d * 1.15, y + Math.Sin(a) * d * 0.85 + t * t * u * 0.16, s, t * (i % 2 == 0 ? 1.2 : -1.2) + i, k); }
            double big = u * 1.8 * Pop(age, 0.5) * (1 + 0.04 * Math.Sin(age * 6)); Put(art.Get("luckyclover:27A04A", u * 1.8), x, y - u * 0.4, big, Math.Sin(age * 2.2) * 0.12, k * Math.Max(0, Math.Min(1, (3.4 - age) * 2)));
        }
        void PotOfGold(int seed, double age)
        {
            double x, y, u; Hand(out x, out y, out u); double k = Fade(age), s = u * 2 * Pop(age, 0.4), shake = age < 2.4 ? Math.Sin(age * 30) * 0.03 : 0; Glow(x, y - u * 0.6, u * 2.2, 0xFFD25A, 0.55 * k); Toss(seed, age - 0.35, 90, 2.1, 0.5, 1.12, x, y - u * 0.7, delegate(int i, double px0, double py0, double t, double a) { double c = h * (0.032 + 0.024 * Rand(seed, i, 4)); Put(art.Get("coin", c), px0, py0, c, t * 2 + i, a, Math.Cos(t * (7 + 5 * Rand(seed, i, 5)) + i)); });
            Put(art.Get("pot", u * 2), x, y, s, shake, k); for (int i = 0; i < 8; i++) Sparkle(x + (Rand(seed, i, 6) - 0.5) * u * 2, y - u * (0.3 + 1.2 * Rand(seed, i, 7)), u * 0.4, 0xFFF3C0, k * Math.Pow(Math.Max(0, Math.Sin(age * 3.4 + i * 1.7)), 3));
        }
        void OverRainbow(int seed, double age)
        {
            double k = Fade(age, 1.4), r = Math.Min(w * 0.47, h * 0.94), cx = w * 0.5, cy = h * 1.02, go = Math.Min(1, age / 1.3); go = go * go * (3 - 2 * go); Rainbow(cx, cy, r, h * 0.17, 0, Math.PI * go, 0.72 * k); double a = Math.PI * go, m = r - h * 0.085, ex = cx - Math.Cos(a) * m, ey = cy - Math.Sin(a) * m; if (go < 1) { Glow(ex, ey, h * 0.2, 0xFFFFFF, 0.9); for (int i = 0; i < 7; i++) Sparkle(ex + (Rand(seed, i, (int)(age * 14)) - 0.5) * h * 0.2, ey + (Rand(seed + 1, i, (int)(age * 14)) - 0.5) * h * 0.2, h * 0.05, 0xFFF3C0, 0.9); }
            foreach (int s in new[] { -1, 1 }) { double q = Pop(age - (s < 0 ? 0 : 1.2), 0.5), c = h * 0.36; if (q > 0) { Put(art.Get("cloud:F4F8FF", c), cx + s * m, h * 0.95, c * q, 0, k); Put(art.Get("cloud:FFFFFF", c), cx + s * m - s * c * 0.3, h * 0.99, c * 0.75 * q, 0, k); } } for (int i = 0; i < 26; i++) { double b = Math.PI * Rand(seed, i, 1), t = age - b / Math.PI * 1.3; if (t < 0) continue; double d = r - h * 0.17 * Rand(seed, i, 2); Sparkle(cx - Math.Cos(b) * d, cy - Math.Sin(b) * d, h * 0.036, 0xFFFFFF, k * Math.Pow(Math.Max(0, Math.Sin(t * 3 + i)), 3)); }
        }

        // ---- Easter

        void EggSurprise(int seed, double age)
        {
            double x, y, u; Hand(out x, out y, out u); double k = Fade(age), s = u * 1.9, crack = 1.15, wob = age < crack ? Math.Sin(age * 22) * 0.13 * Math.Min(1, age * 1.4) : 0; if (age < crack) { Put(art.Get("egg:7CC7F2", s), x, y, s * Pop(age, 0.4), wob); return; }
            double t = age - crack, up = Pop(t, 0.5); Glow(x, y, s * 1.4, 0xFFF0B0, 0.6 * Math.Max(0, 1 - t * 0.7)); for (int i = 0; i < 40; i++) { double q = t - 0.02 * (i % 8); if (q < 0) continue; double a = i * 2.399, v = u * (0.8 + 2.6 * Rand(seed, i, 1)) * (1 - Math.Exp(-q * 2)), c = u * (0.2 + 0.24 * Rand(seed, i, 2)); Put(art.Get("flower:" + new[] { "F48FB1", "FFFFFF", "FFD54F", "B79BF0" }[i % 4], c), x + Math.Cos(a) * v, y + Math.Sin(a) * v * 0.85 + q * q * u * 0.4, c * Pop(q, 0.3), q * 2 + i, k); }
            double hop = Math.Abs(Math.Sin(t * 5)) * u * 0.14 * (t < 2 ? 1 : 0.3); Put(art.Get("chick", s * 0.86), x, y - s * 0.06 - up * s * 0.3 - hop, s * 0.86, Math.Sin(t * 5) * 0.09, k); Put(art.Get("shell:7CC7F2", s), x, y + s * 0.3, s * 0.96, Math.Sin(t * 5) * 0.03, k); Put(art.Get("shelltop:7CC7F2", s), x + t * u * 1.5, y - s * 0.5 - (2.6 * t - 2.9 * t * t) * u, s * 0.92, t * 3.2, k); if (t < 1.8) Shout("Cheep!", x - u * 0.2, Math.Max(h * 0.12, y - s * 1.35), 0.42, Pop(t - 0.3, 0.35), Math.Min(1, (1.8 - t) * 4), 0xFFFFFF, 0xFFE27A, 0xB8570A, -0.08);
        }
        void EggToss(int seed, double age) { double x, y, u; Hand(out x, out y, out u); Glow(x, y, u * 2, 0xFFF0B0, 0.4 * Math.Max(0, 1 - age)); Toss(seed, age, 52, 1.8, 0.62, 1.1, x, y, delegate(int i, double px0, double py0, double t, double a) { bool f = i % 4 == 3; double s = h * (f ? 0.05 : 0.055) * (0.8 + 0.5 * Rand(seed, i, 4)) * Pop(t, 0.25); Put(art.Get(f ? "flower:" + new[] { "FFFFFF", "F48FB1", "FFD84F" }[i / 4 % 3] : eggs[i % 6], s), px0, py0, s, t * 5 * (Rand(seed, i, 5) - 0.5) + i, a); }); }
        void BunnyHop(int seed, double age)
        {
            for (int i = 0; i < 5; i++)
            {
                double t = age - i * 0.36, s = h * (0.26 - i % 3 * 0.045); if (t < 0) continue; double hops = t * 2.1, q = hops % 1.0, x = -s * 0.6 + t * w * 0.46, y = h - s * 0.4 - Math.Sin(q * Math.PI) * h * 0.15, turn = -Math.Cos(q * Math.PI) * 0.28;
                for (int e = 0; e < 7; e++) { double at = (e + 1) / 2.1; if (t < at) break; double ex = -s * 0.6 + at * w * 0.46 - s * 0.35, c = h * 0.058, land = Math.Min(1, (t - at) * 5); if ((e + i) % 2 == 0) Put(art.Get(eggs[(e + i * 2) % 6], c), ex, h - c * 0.56, c * land, 0.2 * Math.Sin(e + i), Fade(age)); } Put(art.Get("rabbit", s), x, y, s, turn, 1, 1 + 0.07 * Math.Sin(q * Math.PI));
            }
        }

        // ---- summer

        // Water rises over the lens, falls back and runs off.
        void Splash(int seed, double age)
        {
            double rise = age < 0.45 ? 1 - Math.Pow(1 - age / 0.45, 2) : Math.Max(0, 1 - Math.Pow((age - 0.45) / 1.5, 2)), k = Fade(age); if (rise > 0)
            {
                Buffer.BlockCopy(px, 0, copy, 0, px.Length); var top = new double[w]; for (int x = 0; x < w; x++) { double u = x / (double)h, side = Math.Abs(x / (double)w - 0.5) * 2; top[x] = h * (1 - rise * (0.42 + 0.26 * side + 0.05 * Math.Sin(u * 7 + age * 6 + seed) + 0.03 * Math.Sin(u * 17 - age * 9) + 0.014 * Math.Sin(u * 41 + age * 13))); }
                Rows.For(0, h, y => { for (int x = 0; x < w; x++) { double deep = y - top[x]; if (deep < -1) continue; int i = (y * w + x) * 4; double u = x / (double)h, v = y / (double)h, wave = Math.Sin(u * 24 + v * 9 + age * 7) + Math.Sin(v * 31 - u * 11 - age * 6), edge = Math.Min(1, deep + 1); int bend = (int)(wave * h * 0.011), sx = Math.Max(0, Math.Min(w - 1, x + bend)), sy = Math.Max(0, Math.Min(h - 1, y + bend / 2)), s = (sy * w + sx) * 4; double foam = Math.Max(0, 1 - deep / (h * 0.022)), glint = Math.Max(0, wave - 1.25) * 0.55, tint = 0.34 + 0.2 * Math.Min(1, deep / (h * 0.5)); double[] sea = { 232, 184, 40 }; for (int j = 0; j < 3; j++) { double c = copy[s + j] * (1 - tint) + sea[j] * tint; c += (255 - c) * Math.Min(1, foam * 0.85 + glint); px[i + j] = (byte)(px[i + j] + (c - px[i + j]) * edge); } } });
            }
            for (int i = 0; i < 150; i++) { double t = age - 0.12 - Rand(seed, i, 1) * 0.4; if (t < 0 || t > 2) continue; double x = Rand(seed, i, 2), v = 0.9 + 0.75 * Rand(seed, i, 3), dx = (Rand(seed, i, 4) - 0.5) * 0.5, y = 0.86 - v * t + 0.95 * t * t, r = h * (0.004 + 0.012 * Math.Pow(Rand(seed, i, 5), 2)), cx = (x + dx * t) * w, cy = y * h; if (cy > h) continue; Disc(cx, cy, r, 0x8FE0F7, 0.75); Disc(cx - r * 0.3, cy - r * 0.35, r * 0.4, 0xFFFFFF, 0.9); }
            for (int i = 0; i < 26; i++) { double t = age - 1 - Rand(seed, i, 6) * 0.5; if (t < 0) continue; double r = h * (0.009 + 0.013 * Rand(seed, i, 7)), x = Rand(seed, i, 8) * w, y = Rand(seed, i, 9) * h * 0.8 + t * t * h * (0.02 + 0.09 * Rand(seed, i, 10)); double a = k * Math.Min(1, t * 6); Shape(x, y, r * 1.5, 0xBFEAF8, 0.34 * a, (dx, dy) => r - Math.Sqrt(dx * dx + dy * dy * 0.7)); Hoop(x, y, r, Math.Max(1, r * 0.17), 0xDFF6FF, 0.4 * a); Disc(x - r * 0.35, y - r * 0.45, r * 0.25, 0xFFFFFF, 0.95 * a); }
        }
        void IceCreams(int seed, double age) { string[] what = { "icecream:FF9EC0", "popsicle:F2454E", "icecream:9BE0C0", "icecream:C79A6B", "popsicle:FF8A3D", "icecream:FFE08A" }; double k = Fade(age); for (int i = 0; i < 30; i++) { double t = age - Rand(seed, i, 0) * 1.7; if (t < 0) continue; double s = h * (0.065 + 0.03 * Rand(seed, i, 1)); Put(art.Get(what[i % 6], s), (0.02 + 0.96 * ((i * 11 % 30 + Rand(seed, i, 2)) / 30)) * w, (-0.15 + t * (0.3 + 0.16 * Rand(seed, i, 3)) + 0.05 * t * t) * h, s, Math.Sin(t * 2.4 + i) * 0.5 + (Rand(seed, i, 4) - 0.5), k); } }
        void BeachBalls(int seed, double age)
        {
            double k = Fade(age); for (int i = 0; i < 9; i++) { double t = age - i * 0.17; if (t < 0) continue; double s = h * (0.13 + 0.09 * Rand(seed, i, 1)), dir = i % 2 == 0 ? 1 : -1, high = 0.62 - 0.1 * Rand(seed, i, 2), period = 0.95 + 0.2 * Rand(seed, i, 3), q = t / period + 0.5, b = q % 1.0, x = (dir > 0 ? 0 : w) + dir * (t * w * (0.22 + 0.12 * Rand(seed, i, 4)) - s * 0.5), y = h - s * 0.5 - h * high * Math.Pow(0.82, (int)q) * 4 * b * (1 - b), press = Math.Min(b, 1 - b) < 0.05 && q > 0.6 ? 1.1 : 1; Put(art.Get("beachball", s), x, y, s * (press > 1 ? 0.97 : 1), dir * t * 4, k, press); }
        }

        // ---- 4th of July

        void FreedomFireworks(int seed, double age) { double k = Fade(age); Darken(0.16 * k * Math.Min(1, age * 3)); for (int i = 0; i < 9; i++) { double t = age - i * 0.31, cx = w * (0.08 + 0.84 * ((i * 4 % 9 + 0.6 * Rand(seed, i, 1)) / 8.6)), cy = h * (0.12 + 0.3 * Rand(seed, i, 2)); if (t < 0) continue; if (t < 0.35) { double q = t / 0.35, at = h + (cy - h) * (1 - (1 - q) * (1 - q)); Beam(cx, Math.Min(h, at + h * 0.1), cx, at, h * 0.005, 0xFFE3B0, 0.8); } else Shell(seed + i, cx, cy, t - 0.35, h * (0.21 + 0.08 * Rand(seed, i, 3)), flag[i % 3], flag[(i + 1) % 3], i % 4 == 2 ? 2 : 0, k); } }
        void StarSalute(int seed, double age)
        {
            double x, y, u; Hand(out x, out y, out u); double k = Fade(age); string[] tones = { "star:F0344A", "star:F4F7FF", "star:3F6BE0" }; for (int r = 0; r < 3; r++) { double t = age - r * 0.18; if (t > 0 && t < 1.3) Hoop(x, y, u * (0.4 + t * 2.6), u * 0.13 * (1.3 - t), flag[r], 0.85 * (1 - t / 1.3)); }
            for (int arm = 0; arm < 3; arm++) for (int i = 0; i < 24; i++) { double t = age - i * 0.05; if (t < 0) continue; double a = arm * 2.094 + i * 0.27 + age * 0.5, d = u * (0.5 + t * (1.15 + 0.25 * Math.Sin(i))), s = u * (0.28 + 0.24 * Rand(seed, i, arm)) * Pop(t, 0.3); Put(art.Get(tones[arm], u * 0.5), x + Math.Cos(a) * d * 1.1, y + Math.Sin(a) * d * 0.85, s, t * 2.4 + i, k); }
            double big = u * 1.6 * Pop(age, 0.45); Glow(x, y, u * 1.5, 0xBFD0FF, 0.5 * k); Put(art.Get("star:F0344A", u * 1.6), x, y, big, age * 0.5, k); Put(art.Get("star:F4F7FF", u * 1.2), x, y, big * 0.72, age * 0.5, k); Put(art.Get("star:3F6BE0", u * 0.8), x, y, big * 0.46, age * 0.5, k);
        }
        void BottleRockets(int seed, double age)
        {
            double k = Fade(age); for (int i = 0; i < 8; i++)
            {
                double start = i * 0.24, t = age - start, x0 = w * (0.07 + 0.86 * (i * 3 % 8) / 7.0), lean = (Rand(seed, i, 1) - 0.5) * 0.26, fly = 0.95, top = h * (0.62 + 0.24 * Rand(seed, i, 2)); if (t < 0) continue; Func<double, double[]> at = q => new[] { x0 + lean * top * q + Math.Sin(q * 16 + i) * h * 0.012, h * 1.03 - top * (1 - (1 - q) * (1 - q)) }; double p = t / fly;
                for (int s = 0; s < 34; s++) { double born = s / 34.0 * fly, old = t - born; if (old < 0 || old > 0.8) continue; var from = at(born / fly); Glow(from[0] + (Rand(seed + i, s, 1) - 0.5) * h * 0.02, from[1] + h * 0.05 + old * h * 0.06, h * (0.011 + 0.014 * old), s % 3 == 0 ? 0xFFFFFF : 0xFFB84A, (1 - old / 0.8) * 0.8); }
                if (p < 1) { var now = at(p); var next = at(p + 0.02); double turn = Math.Atan2(next[0] - now[0], now[1] - next[1]), s = h * 0.034; Rod(now[0], now[1], now[0] - Math.Sin(turn) * h * 0.13, now[1] + Math.Cos(turn) * h * 0.13, h * 0.0028, 0xD9B98A, 1); Put(art.Get("cracker", s), now[0], now[1], s, turn); Glow(now[0] - Math.Sin(turn) * h * 0.045, now[1] + Math.Cos(turn) * h * 0.045, h * 0.035, 0xFFE0A0, 0.9); } else { var end = at(1); Shell(seed + i * 7, end[0], end[1], t - fly, h * 0.15, flag[i % 3], flag[(i + 1) % 3], i % 2 == 0 ? 2 : 0, k); }
            }
        }

        // ---- birthdays and festivals

        void HappyBirthday(int seed, double age)
        {
            double k = Fade(age), s = h * 0.44, come = Pop(age, 0.6), x = w * 0.5, y = h * 1.25 - come * h * 0.48, blow = 2.3; Glow(x, y - s * 0.3, s * 0.9, 0xFFC46A, 0.35 * k * (age < blow ? 1 : 0.2)); Put(art.Get("cake", s), x, y, s, 0, k);
            for (int i = 0; i < 5; i++) { double fx = x + (-0.2 + i * 0.1) * s, fy = y - s * 0.375, out0 = age - blow - i * 0.05; if (out0 < 0) Flame(fx, fy, s * 0.032, age + i, k); else for (int p = 0; p < 4; p++) { double t = out0 - p * 0.12; if (t > 0 && t < 1.2) Put(art.Get("puff", s * 0.12), fx + Math.Sin(t * 4 + i) * s * 0.02, fy - t * s * 0.35, s * (0.04 + 0.08 * t), 0, 0.5 * (1 - t / 1.2)); } }
            string[] tones = { "balloon:F2545B", "balloon:3A86FF", "balloon:F7B538", "balloon:B15EFF", "balloon:3BB273" }; for (int i = 0; i < 12; i++) { double t = age - Rand(seed, i, 1) * 1.3; if (t < 0) continue; double b = h * (0.12 + 0.05 * Rand(seed, i, 2)), bx = i % 2 == 0 ? 0.02 + 0.24 * Rand(seed, i, 3) : 0.98 - 0.24 * Rand(seed, i, 3); Put(art.Get(tones[i % 5], b), bx * w + Math.Sin(t * 1.6 + i) * h * 0.02, (1.15 - t * (0.3 + 0.12 * Rand(seed, i, 4))) * h, b, Math.Sin(t * 1.4 + i) * 0.1, k); }
            if (age > blow) Confetti(seed, age - blow + 0.6); Shout("Happy Birthday!", x, h * 0.15, 1.5, Pop(age - 0.35, 0.5), k, 0xFFF3C4, 0xFF7FB0, 0x5A1B6E, 0.025 * Math.Sin(age * 4));
        }
        // Clouds of colour, as thrown at Holi.
        void ColourPowder(int seed, double age)
        {
            double x, y, u; Hand(out x, out y, out u); double k = Fade(age, 1.1); int[] tones = { 0xFF2E88, 0xFFC21E, 0x22C1E8, 0x7BE03A, 0x9B4DFF, 0xFF6A2A };
            for (int i = 0; i < 9; i++) { double t = age - i * 0.13; if (t < 0) continue; double a = i * 2.399 + 0.6, far = (1 - Math.Exp(-t * 2.2)) * (0.12 + 0.5 * Rand(seed, i, 1)), cx = x + Math.Cos(a) * far * h * 1.35, cy = y + Math.Sin(a) * far * h * 0.8; int tone = tones[i % 6];
                for (int p = 0; p < 9; p++) { double b = p * 0.698 + i, d = (0.05 + 0.09 * (1 - Math.Exp(-t * 1.6))) * h * (p == 0 ? 0 : 1), r = h * (0.05 + 0.12 * (1 - Math.Exp(-t * 1.8))) * (0.8 + 0.4 * Rand(seed + i, p, 2)); Powder(cx + Math.Cos(b) * d, cy + Math.Sin(b) * d - t * h * 0.012, r, tone, 0.5 * k * Math.Min(1, t * 8) * Math.Max(0, 1 - t * 0.2)); }
                for (int p = 0; p < 30; p++) { double b = Rand(seed + i, p, 3) * 6.283, v = h * (0.1 + 0.32 * Rand(seed + i, p, 4)) * (1 - Math.Exp(-t * 2.4)); Disc(cx + Math.Cos(b) * v, cy + Math.Sin(b) * v + t * t * h * 0.03, Math.Max(0.9, h * (0.0016 + 0.0028 * Rand(seed + i, p, 5))), tone, 0.85 * k); } }
        }
        void Powder(double cx, double cy, double r, int colour, double alpha)
        {
            if (alpha <= 0.01) return; int x0 = Math.Max(0, (int)(cx - r)), x1 = Math.Min(w - 1, (int)(cx + r)), y0 = Math.Max(0, (int)(cy - r)), y1 = Math.Min(h - 1, (int)(cy + r)); if (x1 < x0 || y1 < y0) return; int cr = colour >> 16 & 255, cg = colour >> 8 & 255, cb = colour & 255; float over = (float)(1 / (r * r)), a = (float)alpha * 256;
            Action<int> line = y => { float dy = (float)(y - cy), dx = (float)(x0 - cx); for (int x = x0, i = (y * w + x0) * 4; x <= x1; x++, i += 4, dx++) { float f = 1 - (dx * dx + dy * dy) * over; if (f <= 0) continue; int q = (int)(f * f * a); px[i] += (byte)((cb - px[i]) * q >> 8); px[i + 1] += (byte)((cg - px[i + 1]) * q >> 8); px[i + 2] += (byte)((cr - px[i + 2]) * q >> 8); } }; if ((long)(x1 - x0) * (y1 - y0) > 30000) Rows.For(y0, y1 + 1, line); else for (int y = y0; y <= y1; y++) line(y);
        }
        void BeadToss(int seed, double age)
        {
            double x, y, u; Hand(out x, out y, out u); string[] tones = { "bead:7A2BC4", "bead:F2B52A", "bead:1FA35C" }; int[] glint = { 0x9A5BE4, 0xFFD25A, 0x3FC37C }; double k = Fade(age);
            Toss(seed, age, 15, 1.8, 0.62, 1.12, x, y, delegate(int i, double px0, double py0, double t, double a) { double r = h * (0.07 + 0.03 * Rand(seed, i, 4)), spin = t * (3 + 2 * Rand(seed, i, 5)) * (i % 2 == 0 ? 1 : -1), flat = 0.62 + 0.3 * Math.Sin(t * 3 + i); for (int b = 0; b < 22; b++) { double q = b * 0.2856 + spin; Put(art.Get(tones[i % 3], h * 0.016), px0 + Math.Cos(q) * r, py0 + Math.Sin(q) * r * flat * (1 + 0.15 * Math.Sin(q)), h * 0.0165, 0, a); } });
            for (int i = 0; i < 40; i++) { double t = age - Rand(seed, i, 6) * 1.6; if (t < 0) continue; Put(art.Get(i % 2 == 0 ? "star:F2C23A" : "petal:" + glint[i % 3].ToString("X6"), h * 0.026), Rand(seed, i, 7) * w, (-0.05 + t * (0.25 + 0.15 * Rand(seed, i, 8))) * h, h * 0.024, t * 4 + i, k, 0.4 + 0.6 * Math.Cos(t * 5 + i)); }
        }
        void MarigoldShower(int seed, double age)
        {
            string[] tones = { "marigold:F7931E", "marigold:FFC22E", "marigold:E8622A", "petal:FFB02E", "petal:F7931E" }; double k = Fade(age); for (int i = 0; i < 76; i++) { double t = age - Rand(seed, i, 0) * 1.8; if (t < 0) continue; bool petal = i % 5 > 2; double s = h * (petal ? 0.026 : 0.045 + 0.045 * Rand(seed, i, 1)); Put(art.Get(tones[i % 5], s), (Rand(seed, i, 2) + 0.025 * Math.Sin(t * 2.4 + i)) * w, (-0.08 + t * (0.26 + 0.2 * Rand(seed, i, 3)) + 0.03 * t * t) * h, s, t * (Rand(seed, i, 4) - 0.5) * 5 + i, k, petal ? 0.4 + 0.6 * Math.Cos(t * 3 + i) : 0.8 + 0.2 * Math.Cos(t * 2 + i)); }
        }
        void Dreidels(int seed, double age)
        {
            double k = Fade(age); for (int i = 0; i < 6; i++) { double t = age - i * 0.16; if (t < 0) continue; double s = h * (0.17 - 0.02 * (i % 3)), x = w * (0.1 + 0.8 * i / 5.0) + Math.Sin(t * 1.8 + i) * h * 0.04, land = Math.Min(1, t / 0.5), floor = h - s * 0.7 - i % 2 * h * 0.03, y = -s + (floor + s) * land * land - (t > 0.5 && t < 0.9 ? Math.Sin((t - 0.5) / 0.4 * Math.PI) * h * 0.06 : 0), slow = Math.Max(0, t - 2.4), tilt = Math.Sin(t * 7 + i) * (0.05 + slow * 0.14), spin = Math.Cos((t * 13 - slow * slow * 3) + i); Glow(x, y, s * 0.8, 0x6FA8FF, 0.25 * k); Put(art.Get("dreidel", s), x, y, s, tilt, k, 0.32 + 0.68 * Math.Abs(spin)); if (t < 2.6 && t > 0.5) for (int l = 0; l < 2; l++) { double a = t * 9 + l * 3.14; Beam(x + Math.Cos(a) * s * 0.6, y + s * 0.18 + Math.Sin(a) * s * 0.08, x + Math.Cos(a + 0.7) * s * 0.6, y + s * 0.18 + Math.Sin(a + 0.7) * s * 0.08, h * 0.004, 0xDDEBFF, 0.6 * k); } }
            for (int i = 0; i < 34; i++) { double t = age - 0.2 - Rand(seed, i, 1) * 1.9; if (t < 0) continue; double s = h * (0.034 + 0.02 * Rand(seed, i, 2)); Put(art.Get("coin", s), Rand(seed, i, 3) * w, (-0.06 + 0.15 * t + 0.32 * t * t) * h, s, i, k, Math.Cos(t * 8 + i)); }
        }
        void RainbowBlast(int seed, double age)
        {
            double x, y, u; Hand(out x, out y, out u); double k = Fade(age), go = 1 - Math.Exp(-age * 1.9), dir = x > w * 0.5 ? -1 : 1, len = Math.Sqrt(w * w + h * h) * go, a0 = -0.42 + 0.1 * Math.Sin(age * 1.4), c = Math.Cos(a0) * dir, n = Math.Sin(a0);
            Rows.For(0, h, line =>
            {
                double dy = line - y; for (int col = 0, i = line * w * 4; col < w; col++, i += 4)
                {
                    double dx = col - x, d = dx * c + dy * n; if (d <= 0 || d > len) continue; double off = (-dx * n + dy * c) * dir, q = d / len, wide = u * (0.16 + 0.42 * q), v = (off - Quick.Sin(q * 9 - age * 7) * u * 0.3 * q) / wide + 3; if (v <= 0 || v >= 6) continue;
                    int b = (int)v; double part = v - b, edge = Math.Min(1, Math.Min(v, 6 - v) * wide * 0.7), mix = Math.Max(0, 1 - Math.Min(part, 1 - part) * wide * 0.8) * 0.5, shine = 0.14 * Quick.Sin(q * 30 - age * 14 + b), alpha = 0.86 * k * edge * Math.Min(1, (len - d) / (u * 0.8)); int near = part < 0.5 ? Math.Max(0, b - 1) : Math.Min(5, b + 1);
                    for (int j = 0; j < 3; j++) { int sh = j * 8; double t = (bow[b] >> sh & 255) * (1 - mix) + (bow[near] >> sh & 255) * mix; t += (shine > 0 ? 255 - t : t) * shine; px[i + j] = (byte)(px[i + j] + (t - px[i + j]) * alpha); }
                }
            });
            Glow(x, y, u * 1.3, 0xFFFFFF, 0.8 * k); for (int i = 0; i < 46; i++) { double t = age - Rand(seed, i, 1) * 2.2; if (t < 0 || t > 1.6) continue; double a = -0.42 + (Rand(seed, i, 2) - 0.5) * 0.9, d = t * h * (0.55 + 0.6 * Rand(seed, i, 3)), s = u * (0.18 + 0.28 * Rand(seed, i, 4)); Put(art.Get(i % 3 == 0 ? "heart:" + bow[i % 6].ToString("X6") : "star:" + bow[i % 6].ToString("X6"), s), x + dir * Math.Cos(a) * d, y + Math.Sin(a) * d + t * t * h * 0.05, s, t * 4 + i, k * (1 - t / 1.6) * 1.5); }
        }
    }
}
