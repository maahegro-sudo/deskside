// Things that follow the face: hats, glasses, animal faces and so on. Everything leans with the head.
using System;
using System.Threading.Tasks;

namespace Deskside
{
    partial class EffectEngine
    {
        // Where the face is, and what is needed to place things on it. Sizes are in face widths, from the middle of the face.
        double hx, hy, hs, ha, hc, hn, ht;
        bool Found()
        {
            if (!Head(out hx, out hy, out hs, out ha)) return false;
            ht = Face.Tilt; hc = Math.Cos(ht); hn = Math.Sin(ht); return true;
        }
        void Spot(double u, double v, out double x, out double y) { x = hx + (u * hc - v * hn) * hs; y = hy + (u * hn + v * hc) * hs; }

        // On puts the middle of a drawing at a place on the face; Top stands it there.
        void Wear(string name, double wide, double u, double v, double turn = 0, double squeeze = 1) { double x, y; Spot(u, v, out x, out y); Put(art.Get(name, wide * hs), x, y, wide * hs, ht + turn, ha, squeeze); }
        void Top(string name, double wide, double v, double turn = 0) { var s = art.Get(name, wide * hs); Wear(name, wide, 0, v - wide * s.H / s.W / 2, turn); }

        Action<double> Hat(string name, double wide, double v) { return delegate(double t) { if (Found()) Top(name, wide, v); }; }
        Action<double> OnFace(string name, double wide, double v) { return delegate(double t) { if (Found()) Wear(name, wide, 0, v); }; }

        // ---- animals

        void Cat(double t) { if (!Found()) return; Top("ears:2B2730", 1.18, -0.5, Twitch(t, 1)); Wear("whiskers:F0728F", 1.22, 0, 0.24); }
        void Dog(double t) { if (!Found()) return; Wear("dogears", 1.6, 0, -0.26, Math.Sin(t * 1.6) * 0.012); double pant = 0.5 + 0.5 * Math.Sin(t * 5); Wear("tongue", 0.19 + pant * 0.012, 0, 0.53 + pant * 0.02, Math.Sin(t * 1.3) * 0.05); Wear("dognose", 0.52, 0, 0.17); }
        void Bunny(double t) { if (!Found()) return; Top("bunny", 0.95, -0.58, Twitch(t, 2)); Wear("whiskers:FFFFFF", 1.1, 0, 0.22); }
        void Panda(double t) { if (!Found()) return; Top("pandaears", 1.3, -0.5); Wear("pandaeyes", 1.02, 0, -0.16); Wear("whiskers:2B2B33", 0.8, 0, 0.17); }
        void Mouse(double t) { if (!Found()) return; Top("mouseears", 1.5, -0.42, Twitch(t, 3)); Wear("whiskers:F0728F", 1.22, 0, 0.24); }
        void Tiger(double t) { if (!Found()) return; Top("tigerears", 1.3, -0.5); Wear("tigerface", 1.45, 0, -0.056); Wear("whiskers:D9667E", 1.22, 0, 0.24); }
        void Pig(double t) { if (!Found()) return; Top("pigears", 1.25, -0.48, Twitch(t, 4)); Wear("snout", 0.42, 0, 0.1); }
        // A small movement every few seconds.
        static double Twitch(double t, int seed) { double p = (t + seed * 1.3) % 4.2; return p > 0.5 ? 0 : Math.Sin(p * Math.PI * 8) * 0.03 * (1 - p * 2); }

        // ---- characters

        void Clown(double t) { if (!Found()) return; Wear("wig", 1.8, 0, -0.36); Wear("clown", 1.1, 0, 0.016); }
        void Skeleton(double t) { if (Found()) Wear("skeleton", 1.447, 0, -0.056); }
        void Pirate(double t) { if (!Found()) return; Wear("patch", 1.1, 0, -0.05); Top("pirate", 1.75, -0.38); }
        void Elf(double t) { if (!Found()) return; Wear("elfears", 1.42, 0, -0.1); Top("elf", 1.3, -0.36); }
        void Snowman(double t) { if (!Found()) return; Top("tophat", 1.4, -0.4); Wear("carrot", 0.5, 0.2, 0.12); }
        void Unicorn(double t)
        {
            if (!Found()) return; Top("ears:FFFFFF", 1.15, -0.5, Twitch(t, 5)); Top("horn", 0.25, -0.44); double x, y;
            for (int i = 0; i < 7; i++) { double p = (t * 0.5 + Rand(301, i, 1)) % 1.0; Spot((Rand(301, i, 2) - 0.5) * 0.75, -0.55 - Rand(301, i, 3) * 0.55, out x, out y); Sparkle(x, y, hs * 0.09, party[(i + 3) % 6], ha * Math.Pow(Math.Sin(p * Math.PI), 2)); }
        }
        void Devil(double t)
        {
            if (!Found()) return; double x, y;
            for (int i = 0; i < 16; i++) { double p = (t * (0.5 + Rand(302, i, 1) * 0.4) + Rand(302, i, 2)) % 1.0; Spot((Rand(302, i, 3) - 0.5) * 1.3 + Math.Sin(t * 2 + i) * 0.03, -0.55 - p * 0.75, out x, out y); Glow(x, y, hs * 0.06 * (1.3 - p), 0xFF5A1A, ha * Math.Sin(p * Math.PI) * 0.8); }
            Top("horns", 1.1, -0.55);
        }
        void Angel(double t)
        {
            if (!Found()) return; double lift = -1.12 + Math.Sin(t * 1.5) * 0.02, x, y; Spot(0, lift, out x, out y); Glow(x, y, hs * 0.75, 0xFFE9A8, ha * 0.3);
            for (int i = 0; i < 72; i++) { double a = i * Math.PI / 36; Spot(Math.Cos(a) * 0.42, lift + Math.Sin(a) * 0.1, out x, out y); Glow(x, y, hs * 0.075, 0xFFC94A, ha * 0.34); }
            for (int i = 0; i < 90; i++) { double a = i * Math.PI / 45; Spot(Math.Cos(a) * 0.42, lift + Math.Sin(a) * 0.1, out x, out y); Disc(x, y, Math.Max(0.7, hs * 0.017), 0xFFF6D2, ha * 0.9); }
        }

        // ---- others

        void MoneyEyes(double t) { if (!Found()) return; double beat = 0.31 + 0.02 * Math.Sin(t * 5); foreach (int s in new[] { -1, 1 }) Wear("dollar", beat, s * 0.225, -0.16, 0, Math.Cos(Math.Max(0, t % 3.5 - 2.9) * Math.PI / 0.3)); }
        void LaserEyes(double t)
        {
            if (!Found()) return;
            foreach (int s in new[] { -1, 1 })
            {
                double x, y, tx, ty; Spot(s * 0.225, -0.16, out x, out y); Spot(s * (0.3 + 0.16 * Math.Sin(t * 0.9)), 3.2, out tx, out ty); double k = ha * (0.85 + 0.15 * Math.Sin(t * 9));
                Beam(x, y, tx, ty, hs * 0.07, 0xFF1E28, k); Beam(x, y, tx, ty, hs * 0.018, 0xFFD0C8, k); Glow(x, y, hs * 0.26, 0xFF2A2A, k); Glow(x, y, hs * 0.09, 0xFFFFFF, k);
            }
        }
        void FlowerCrown(double t)
        {
            if (!Found()) return; int[] tones = { 0xF48FB1, 0xFFFFFF, 0xFFB74D, 0xBA9BE8, 0xF06292 };
            for (int pass = 0; pass < 2; pass++)
                for (int i = 0; i < 11; i++)
                {
                    if (i % 2 != pass) continue; double p = (i - 5) / 5.0, u = p * 0.62, v = -0.72 + p * p * 0.26, big = pass == 0 ? 0.24 : 0.3 - Math.Abs(p) * 0.06;
                    if (pass == 0) Wear("leaf:4E9A57", 0.24, u, v - 0.04, p * 1.2); Wear("flower:" + tones[i % 5].ToString("X6"), big, u, v, i + Math.Sin(t * 0.8 + i) * 0.06);
                }
        }
        void DizzyStars(double t)
        {
            if (!Found()) return;
            for (int i = 0; i < 6; i++) { double a = t * 2.2 + i * Math.PI / 3, near = 0.5 + 0.5 * Math.Sin(a); Wear("star", 0.17 + near * 0.09, Math.Cos(a) * 0.72, -0.92 + Math.Sin(a) * 0.16, t * 2 + i); }
        }
        void HeartHalo(double t)
        {
            if (!Found()) return; double x, y;
            for (int i = 0; i < 9; i++) { double p = (t * 0.32 + i / 9.0) % 1.0, k = Math.Sin(p * Math.PI); Spot((Rand(303, i, 1) - 0.5) * 1.7 + Math.Sin(t * 1.4 + i) * 0.07, -0.35 - p * 1.0, out x, out y); double s = hs * (0.1 + 0.13 * Rand(303, i, 2)) * (0.6 + 0.4 * k); Put(art.Get("heart:F0506E", s), x, y, s, ht + Math.Sin(t + i) * 0.25, ha * k); }
            foreach (int s in new[] { -1, 1 }) { Spot(s * 0.33, 0.13, out x, out y); Glow(x, y, hs * 0.19, 0xFF4F6E, ha * 0.4); }
        }

        // A straight line of light.
        void Beam(double x0, double y0, double x1, double y1, double r, int colour, double power)
        {
            if (power <= 0 || r <= 0) return; r = Math.Max(1, r);
            double dx = x1 - x0, dy = y1 - y0, len = dx * dx + dy * dy; if (len < 1) return;
            int top = Math.Max(0, (int)(Math.Min(y0, y1) - r)), end = Math.Min(h, (int)(Math.Max(y0, y1) + r) + 2); int cr = colour >> 16 & 255, cg = colour >> 8 & 255, cb = colour & 255; if (end <= top) return;
            Action<int> line = y =>
            {
                // Only the part of the row that the line passes through.
                double from = Math.Min(x0, x1) - r, to = Math.Max(x0, x1) + r;
                if (Math.Abs(dy) > 1e-6) { double at = x0 + (y - y0) / dy * dx, half = r * Math.Sqrt(len) / Math.Abs(dy) + 1; from = Math.Max(from, at - half); to = Math.Min(to, at + half); }
                for (int x = Math.Max(0, (int)from), last = Math.Min(w - 1, (int)to + 1), i = (y * w + x) * 4; x <= last; x++, i += 4)
                {
                    double k = Math.Max(0, Math.Min(1, ((x - x0) * dx + (y - y0) * dy) / len)), ex = x - x0 - k * dx, ey = y - y0 - k * dy, d = 1 - (ex * ex + ey * ey) / (r * r); if (d <= 0) continue;
                    int p = (int)(d * d * power * 256); px[i] = Top(px[i] + (cb * p >> 8)); px[i + 1] = Top(px[i + 1] + (cg * p >> 8)); px[i + 2] = Top(px[i + 2] + (cr * p >> 8));
                }
            };
            if (end - top > 64) Parallel.For(top, end, line); else for (int y = top; y < end; y++) line(y);
        }
    }
}
