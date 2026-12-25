// Special effects that play from a hand, for gestures. Started by hand from the menu, they play beside the head.
using System;

namespace Deskside
{
    partial class EffectEngine
    {
        // Where the effect being drawn comes from, in pixels, and how long the palm is. It keeps up with the hand while that can be seen.
        void Hand(out double x, out double y, out double size)
        {
            if (current != null && current.Size > 0) { x = current.X * w; y = current.Y * h; size = Math.Max(h * 0.085, Math.Min(h * 0.26, current.Size * h)); return; }
            Around(0.5, out x, out y, out size); x += size * 1.05; y += size * 0.3; size *= 0.55; x = Math.Min(w - size, x);
        }
        static double Pop(double t, double time = 0.45) { return t <= 0 ? 0 : t >= time ? 1 : 1 - Math.Pow(1 - t / time, 3) * Math.Cos(t / time * 7); }

        void Likes(int seed, double age)
        {
            double x, y, u; Hand(out x, out y, out u); double k = Fade(age); Glow(x, y - u * 0.3, u * 1.5, 0x3A8BFF, 0.5 * Math.Max(0, 1 - age * 1.4));
            for (int i = 0; i < 26; i++)
            {
                double t = age - 0.12 - i * 0.075; if (t < 0 || t > 2.6) continue; double p = t / 2.6, side = (Rand(seed, i, 1) - 0.5) * 2, s = u * (0.34 + Rand(seed, i, 2) * 0.42) * Pop(t); bool heart = i % 4 == 3;
                Put(art.Get(heart ? "heart:F43F5E" : i % 3 == 1 ? "like:22B8F0" : "like:2F7BF6", u * 0.8), x + side * u * 1.5 * (1 - Math.Exp(-t * 1.8)) + Math.Sin(t * 3 + i) * u * 0.12, y - u * 0.5 - t * u * (1.25 + Rand(seed, i, 3) * 0.8), s, Math.Sin(t * 2.6 + i) * 0.22, Math.Min(1, (1 - p) * 3) * k);
            }
            double big = age < 1.7 ? Pop(age) * (1 + 0.05 * Math.Sin(age * 9)) : Math.Max(0, 1 - (age - 1.7) * 4); if (big > 0) Put(art.Get("like:2F7BF6", u * 1.35), x, y - u * 0.95, u * 1.35 * big, Math.Sin(age * 5) * 0.12, 1);
        }

        // A small dark cloud gathers over the head and rains on it.
        void RainCloud(int seed, double age)
        {
            double hx, hy, hu; Hand(out hx, out hy, out hu); double x, y, s, cx, cy; Around(0.5, out x, out y, out s); Above(-1.35, x, y, s, out cx, out cy); double k = Fade(age, 1.6), come = 1 - Math.Pow(1 - Math.Min(1, age / 0.7), 3); cy = Math.Max(s * 0.42, cy);
            // It starts as a puff at the hand.
            cx = hx + (cx - hx) * come + Math.Sin(age * 1.6) * s * 0.05; cy = hy + (cy - hy) * come; double wide = s * 1.75 * (0.25 + 0.75 * come); Darken(0.2 * come * k); Glow(x, y, s * 0.9, 0x5C7BB0, 0.1 * come * k);
            if (age > 0.6) for (int i = 0; i < 70; i++)
            {
                double t = age - 0.6 - Rand(seed, i, 1) * 0.6; if (t < 0) continue; double q = t * (1.5 + Rand(seed, i, 2) * 0.6) % 1.0, dx = cx + (Rand(seed, i, 3) - 0.5) * wide * 0.8, top = cy + wide * 0.18, dy = top + q * s * 2.1, l = s * 0.1;
                Beam(dx, dy, dx - l * 0.12, dy + l, Math.Max(1, s * 0.013), 0xA9CCF5, 0.75 * k * Math.Min(1, (1 - q) * 4)); if (q > 0.85) Disc(dx + (Rand(seed, i, 4) - 0.5) * l, dy, Math.Max(1, s * 0.011), 0xD5E8FF, 0.6 * k);
            }
            double flash = age - 1.7; if (flash > 0 && flash < 1) { double f = Math.Min(1, flash * 12) * Math.Exp(-flash * 4); Glow(cx, cy, wide * 0.7, 0xB9C8FF, 0.7 * f); Bolt(seed, cx + wide * 0.18, cy + wide * 0.12, s * 0.75, s * 0.12, s * 0.008, f, 0); }
            Put(art.Get("cloud:6E7A90", wide), cx - wide * 0.12, cy - wide * 0.06, wide * 0.72, 0, 0.9 * k); Put(art.Get("cloud:566176", wide), cx, cy, wide * (1 + 0.02 * Math.Sin(age * 4)), 0, k);
        }

        void PeaceLove(int seed, double age)
        {
            double x, y, u; Hand(out x, out y, out u); double k = Fade(age); int[] rainbow = { 0xFF5D73, 0xFFB03B, 0xFFE45C, 0x5BD67D, 0x4AA8FF, 0xB07BFF };
            // Rings of colour, then flowers, hearts and peace signs winding outwards.
            for (int r = 0; r < 6; r++) { double t = age - r * 0.09; if (t < 0 || t > 1.5) continue; Hoop(x, y, u * (0.3 + t * 2.4), u * 0.07 * (1.6 - t), rainbow[r], 0.8 * (1 - t / 1.5)); }
            string[] what = { "peacesign:FF5D8F", "flower:FFFFFF", "heart:FF6B81", "peacesign:33B7A0", "flower:FFB74D", "peacesign:8B6BFF", "flower:F48FB1" };
            for (int i = 0; i < 30; i++)
            {
                double t = age - 0.05 - i * 0.05; if (t < 0) continue; double go = (1 - Math.Exp(-t * 1.3)), a = i * 2.4 + t * 0.9, d = u * (0.5 + go * (1.1 + Rand(seed, i, 1) * 2.1)), s = u * (0.3 + Rand(seed, i, 2) * 0.34) * Pop(t);
                Put(art.Get(what[i % what.Length], u * 0.65), x + Math.Cos(a) * d, y + Math.Sin(a) * d - t * u * 0.25, s, t * (i % 2 == 0 ? 0.8 : -0.8) + i, k * Math.Min(1, (3.6 - t) * 1.5));
            }
        }
        void Hoop(double cx, double cy, double r, double thick, int colour, double alpha)
        {
            if (alpha <= 0 || r < 1) return; int n = (int)Math.Max(24, Math.Min(90, r * 0.7)); double px0 = cx + r, py0 = cy; for (int i = 1; i <= n; i++) { double a = i * Math.PI * 2 / n, qx = cx + Math.Cos(a) * r, qy = cy + Math.Sin(a) * r; Beam(px0, py0, qx, qy, Math.Max(1, thick), colour, alpha); px0 = qx; py0 = qy; }
        }

        void RockFlames(int seed, double age)
        {
            double x, y, u; Hand(out x, out y, out u); double k = Fade(age), grow = Math.Min(1, age * 4); Darken(0.16 * grow * k); Glow(x, y, u * 2.6, 0xFF5A14, 0.55 * grow * k);
            for (int i = 0; i < 90; i++)
            {
                double life = 0.55 + Rand(seed, i, 1) * 0.55, t = age - Rand(seed, i, 2) * life; if (t < 0) continue; double p = t % life / life, a = Rand(seed, i, 3) * Math.PI * 2, d = u * (0.35 + Rand(seed, i, 4) * 0.5), s = u * (0.62 - p * 0.42);
                Glow(x + Math.Cos(a) * d * (1 - p * 0.5) + Math.Sin(t * 9 + i) * u * 0.06, y + u * 0.25 + Math.Sin(a) * d * 0.55 - p * u * (1.3 + Rand(seed, i, 5) * 1.1), s, p < 0.3 ? 0xFFC24A : p < 0.65 ? 0xFF7A1E : 0xE02A10, 0.5 * (1 - p) * grow * k);
            }
            for (int b = 0; b < 4; b++) { double t = age - 0.1 - b * 0.75; if (t < 0 || t > 1) continue; double f = Math.Min(1, t * 14) * Math.Exp(-t * 4.5), side = b % 2 == 0 ? 1 : -1; Bolt(seed + b * 37, x + side * u * 0.2, y - u * 0.1, -Math.Max(u * 2, y + u * 0.4), side * u * (0.8 + Rand(seed, b, 6)), u * 0.032, f, 1); }
            for (int i = 0; i < 50; i++) { double t = age - Rand(seed, i, 7) * 2.6; if (t < 0 || t > 1.3) continue; double a = -Math.PI / 2 + (Rand(seed, i, 8) - 0.5) * 2, v = u * (1.4 + Rand(seed, i, 9) * 2.6); Disc(x + Math.Cos(a) * v * t + Math.Sin(t * 6 + i) * u * 0.1, y + Math.Sin(a) * v * t + t * t * u * 0.5, Math.Max(1, u * 0.022), 0xFFD27A, (1 - t / 1.3) * k); }
            double jump = Pop(age) * Math.Min(1, Math.Max(0, 2.2 - age) * 4); for (int s = -1; s <= 1 && jump > 0; s += 2) Put(art.Get("rockhand:FFC93C", u), x + s * u * 1.75, y - u * (0.7 + 0.16 * Math.Abs(Math.Sin(age * 7 + s))), u * 0.95 * jump, s * 0.22 + Math.Sin(age * 14) * 0.08, 1, s);
        }

        void Perfect(int seed, double age)
        {
            double x, y, u; Hand(out x, out y, out u); double k = Fade(age);
            for (int r = 0; r < 3; r++) { double t = age - r * 0.22; if (t < 0 || t > 1.1) continue; Hoop(x, y, u * (0.35 + (1 - Math.Exp(-t * 3)) * 1.7), u * 0.09 * (1.1 - t), 0xFFD75E, 0.95 * (1 - t / 1.1)); }
            Glow(x, y, u * 1.7, 0xFFD25A, 0.45 * Math.Min(1, age * 5) * k); for (int i = 0; i < 16; i++) { double a = i * Math.PI / 8 + age * 0.5, near = u * 0.8, far = u * (1.15 + 0.3 * Math.Sin(age * 5 + i * 2.1)); Beam(x + Math.Cos(a) * near, y + Math.Sin(a) * near, x + Math.Cos(a) * far, y + Math.Sin(a) * far, u * 0.035, 0xFFE9A8, 0.7 * k * Math.Min(1, age * 4)); }
            for (int i = 0; i < 34; i++) { double t = age - Rand(seed, i, 1) * 1.3; if (t < 0) continue; double a = Rand(seed, i, 2) * 6.283, d = u * (0.5 + (1 - Math.Exp(-t * 1.9)) * (0.9 + Rand(seed, i, 3) * 1.8)); Put(art.Get(i % 3 == 0 ? "star:FFFFFF" : "star", u * 0.35), x + Math.Cos(a) * d, y + Math.Sin(a) * d + t * t * u * 0.18, u * (0.14 + Rand(seed, i, 4) * 0.24) * Pop(t), t * 2 + i, k * (0.6 + 0.4 * Math.Sin(t * 8 + i))); }
            Put(art.Get("tick:2FBF71", u * 1.1), x, y - u * 1.55, u * 1.1 * Pop(age - 0.15), Math.Sin(age * 4) * 0.08, k);
        }

        void HighFive(int seed, double age)
        {
            double x, y, u; Hand(out x, out y, out u); double k = Fade(age), hit = 0.22; int[] tones = { 0xFFD54A, 0xFF6B6B, 0x4ECDC4, 0x5B8CFF, 0xFF8AD8 };
            // Another hand comes in to meet yours.
            double side = x > w / 2.0 ? -1 : 1, fly = Math.Min(1, age / hit), back = Math.Max(0, age - hit), off = age < hit ? (1 - fly * fly) * u * 3 : u * 0.9 * (1 - Math.Exp(-back * 3)); double t0 = age - hit;
            if (t0 >= 0)
            {
                Brighten(Math.Max(0, 0.16 - t0) * 1.2, 0xFFF2C8); double big = Pop(t0, 0.35) * (t0 < 0.7 ? 1 : Math.Max(0, 1 - (t0 - 0.7) * 3)); if (big > 0) Put(art.Get("boom:FFC82E", u * 3), x, y, u * 3 * big, seed % 7 + t0 * 0.15, Math.Min(0.92, big));
                for (int r = 0; r < 2; r++) { double t = t0 - r * 0.16; if (t > 0 && t < 0.9) Hoop(x, y, u * (0.8 + t * 3.8), u * 0.12 * (1 - t), 0xFFFFFF, 0.8 * (1 - t / 0.9)); }
                for (int i = 0; i < 70; i++) { double t = t0 - Rand(seed, i, 1) * 0.12; if (t < 0) continue; double a = Rand(seed, i, 2) * 6.283, v = u * (1.6 + Rand(seed, i, 3) * 3.4) * (1 - Math.Exp(-t * 2.4)), px1 = x + Math.Cos(a) * v, py1 = y + Math.Sin(a) * v + t * t * u * 0.7; if (i % 5 == 0) Put(art.Get("star", u * 0.4), px1, py1, u * 0.34, t * 5 + i, k); else Beam(px1, py1, px1 + Math.Cos(t * 6 + i) * u * 0.13, py1 + Math.Sin(t * 6 + i) * u * 0.13, u * 0.085, tones[i % 5], k); }
            }
            double gone = Math.Max(0, 1 - Math.Max(0, t0 - 0.9) * 2.5); if (gone > 0) Put(art.Get("highfive:FFCC4D", u * 1.6), x + side * (off + u * 0.15), y - u * 0.1, u * 1.6, side * (0.12 + off / u * 0.12), gone, side);
        }

        // A sparkler at the fingertip that draws a trail as it moves.
        void MagicSparks(int seed, double age)
        {
            double x, y, u; Hand(out x, out y, out u); double k = Fade(age, 1.6) * Math.Min(1, age * 5); int[] tones = { 0xFFF1B8, 0x9AD8FF, 0xFFB3EC, 0xC9FFD0 };
            if (current != null) { if (current.Trail == null) current.Trail = new System.Collections.Generic.List<double[]>(); current.Trail.Add(new[] { x, y, age }); if (current.Trail.Count > 400) current.Trail.RemoveAt(0); }
            Glow(x, y, u * 1.1, 0xFFDFA0, 0.8 * k); Glow(x, y, u * 0.4, 0xFFFFFF, 0.95 * k);
            for (int i = 0; i < 150; i++)
            {
                double born = i * BurstLength / 150, t = age - born; if (t < 0 || t > 1.15) continue; double sx = x, sy = y; if (current != null) for (int q = current.Trail.Count - 1; q >= 0; q--) if (current.Trail[q][2] <= born || q == 0) { sx = current.Trail[q][0]; sy = current.Trail[q][1]; break; }
                double a = Rand(seed, i, 1) * 6.283, v = u * (0.35 + Rand(seed, i, 2) * 1.15) * (1 - Math.Exp(-t * 3)), p = t / 1.15; Put(art.Get(i % 4 == 0 ? "star" : "star:" + tones[i % 4].ToString("X6"), u * 0.3), sx + Math.Cos(a) * v, sy + Math.Sin(a) * v + t * t * u * 0.75, u * (0.1 + Rand(seed, i, 3) * 0.2) * (1 - p * 0.6), t * 4 + i, (1 - p) * k * 1.2);
            }
            for (int i = 0; i < 14; i++) { double a = Rand(seed, i, (int)(age * 18)) * 6.283, l = u * (0.25 + Rand(seed, i + 40, (int)(age * 18)) * 0.6); Beam(x + Math.Cos(a) * u * 0.1, y + Math.Sin(a) * u * 0.1, x + Math.Cos(a) * l, y + Math.Sin(a) * l, Math.Max(1, u * 0.018), tones[i % 4], 0.75 * k); }
        }

        void RingingPhone(int seed, double age)
        {
            double x, y, u; Hand(out x, out y, out u); double k = Fade(age); bool ring = age % 1.1 < 0.6; double shake = ring ? Math.Sin(age * 55) * 0.16 : 0;
            for (int r = 0; r < 9; r++) { double t = age - r * 0.42; if (t < 0 || t > 1.2) continue; Hoop(x, y - u * 0.5, u * (0.7 + t * 1.9), u * 0.055, r % 2 == 0 ? 0x58E08A : 0x7FD8FF, 0.75 * (1 - t / 1.2) * k); }
            Put(art.Get("handset:22C55E", u * 1.3), x, y - u * 0.55, u * 1.3 * Pop(age), shake, k); string[] tones = { "22C55E", "38BDF8", "F59E0B", "EC4899" };
            for (int i = 0; i < 16; i++) { double t = age - 0.3 - i * 0.17; if (t < 0 || t > 2) continue; double side = i % 2 == 0 ? 1 : -1; Put(art.Get(i % 3 == 0 ? "handset:" + tones[i % 4] : "note:" + tones[i % 4], u * 0.55), x + side * u * (0.75 + t * (0.5 + Rand(seed, i, 1) * 0.7)), y - u * 0.4 - t * u * (0.7 + Rand(seed, i, 2) * 0.7), u * (0.32 + Rand(seed, i, 3) * 0.2) * Pop(t), Math.Sin(t * 5 + i) * 0.35, Math.Min(1, (2 - t) * 1.6) * k); }
        }

        void BigLove(int seed, double age)
        {
            double x, y, u; Hand(out x, out y, out u); double k = Fade(age), beat = 1 + 0.09 * Math.Pow(Math.Max(0, Math.Sin(age * 7)), 3), grow = Math.Min(1, age / 0.6), s = u * (0.7 + 2.3 * (1 - Math.Pow(1 - grow, 3))) * beat, up = Math.Max(0, age - 1.2), top = y - u * 0.15 - up * up * u * 0.35;
            Glow(x, top, s * 1.05, 0xFF5C8A, 0.6 * k); string[] tones = { "FF5C7A", "FF8FB1", "E11D48", "FFC2D4" };
            for (int i = 0; i < 48; i++) { double t = age - 0.25 - i * 0.045; if (t < 0) continue; double a = i * 2.399, v = u * (0.6 + Rand(seed, i, 1) * 3.2) * (1 - Math.Exp(-t * 1.5)); Put(art.Get("heart:" + tones[i % 4], u * 0.5), x + Math.Cos(a) * v + Math.Sin(t * 3 + i) * u * 0.1, y + Math.Sin(a) * v * 0.8 - t * u * 0.6, u * (0.2 + Rand(seed, i, 2) * 0.38) * Pop(t), Math.Sin(t * 2 + i) * 0.3, k * Math.Min(1, (3.2 - t) * 1.5)); }
            Put(art.Get("heart:F0325C", s), x, top, s, Math.Sin(age * 2.5) * 0.05, 0.93 * k * Math.Max(0, Math.Min(1, (3.4 - age) * 1.5)));
        }
    }
}
