// More things that fall, float, glow and burst: money, lanterns, lightning, fire and so on.
using System;
using System.Threading.Tasks;

namespace Deskside
{
    partial class EffectEngine
    {
        // ---- money

        // A note turning over as it falls: flat, edge on, then its other side.
        void Note(int i, double t, double x, double y, double wide, double alpha)
        {
            double flip = Math.Cos(t * (1.5 + Rand(401, i, 5) * 1.7) + i * 2.1);
            Put(art.Get(flip > 0 ? "bill" : "billback", wide), x, y, wide, Math.Sin(t * (0.8 + Rand(401, i, 6) * 0.6) + i) * 0.7 + (Rand(401, i, 7) - 0.5) * 2.2, alpha, 0.12 + 0.88 * Math.Abs(flip));
        }
        void RainingMoney(double t)
        {
            Falling(402, 44, t, 0.09, 0.26, 0.05, delegate(int i, double x, double y, double depth) { Note(i, t, x, y, h * (0.075 + depth * 0.13), 0.97); });
            Falling(403, 12, t, 0.3, 0.45, 0, delegate(int i, double x, double y, double depth) { double s = h * (0.026 + depth * 0.022); Put(art.Get("coin", s), x, y, s, 0.2, 1, Math.Cos(t * 5 + i)); });
        }
        void MoneyShower(int seed, double age)
        {
            for (int i = 0; i < 105; i++)
            {
                double t = age - Rand(seed, i, 0) * 1.9; if (t < 0) continue; double depth = i / 105.0, y = -0.12 + t * (0.3 + Rand(seed, i, 1) * 0.26) + t * t * 0.045; if (y > 1.15) continue;
                Note(i, t * 1.5, (Rand(seed, i, 2) + Math.Sin(t * 1.9 + i) * 0.04) * w, y * h, h * (0.085 + depth * 0.13), Fade(age));
            }
        }
        void MoneyCannon(int seed, double age)
        {
            for (int i = 0; i < 84; i++)
            {
                double t = age - Rand(seed, i, 0) * 0.55; if (t < 0) continue; int side = i % 2; double go = 1 - Math.Exp(-t * 2.3), up = 0.75 + Rand(seed, i, 1) * 0.6, out_ = (0.12 + Rand(seed, i, 2) * 0.62) * w;
                double x = side == 0 ? go * out_ : w - go * out_, y = 1.05 - go * up + t * t * 0.105; Note(i, t * 1.9, x + Math.Sin(t * 2 + i) * h * 0.02, y * h, h * (0.085 + Rand(seed, i, 3) * 0.095), Fade(age));
            }
            foreach (int s in new[] { 0, 1 }) Glow(s * w, h, h * 0.42, 0xFFE28A, Math.Max(0, 1 - age * 2.4));
        }

        // ---- lasting

        void Treats(double t)
        {
            Falling(404, 26, t, 0.07, 0.17, 0.04, delegate(int i, double x, double y, double depth) { double s = h * (0.045 + depth * 0.06); string what = i % 3 == 0 ? "ginger" : i % 3 == 1 ? "cane" : "holly"; Put(art.Get(what, s), x, y, what == "cane" ? s * 0.72 : s, Math.Sin(t * 0.8 + i) * 0.7 + i, 1); });
        }
        void Lanterns(double t)
        {
            Darken(0.22);
            for (int i = 0; i < 22; i++)
            {
                double depth = i / 22.0, trip = Rand(405, i, 1) + t * (0.018 + depth * 0.04); int turn = (int)trip; double y = (1.18 - (trip - turn) * 1.4) * h, x = (Rand(406 + turn, i, 2) + Math.Sin(t * 0.35 + i) * 0.025) * w, s = h * (0.03 + depth * 0.085);
                Glow(x, y + s * 0.2, s * 2.1, 0xFF9A3A, 0.42 + 0.07 * Math.Sin(t * 3 + i * 2)); Put(art.Get("lantern", s), x, y, s, Math.Sin(t * 0.7 + i) * 0.09, 0.97);
            }
        }
        void Seeds(double t)
        {
            for (int i = 0; i < 26; i++)
            {
                double depth = i / 26.0, trip = Rand(407, i, 1) + t * (0.022 + depth * 0.045); int turn = (int)trip; double x = ((trip - turn) * 1.3 - 0.15) * w, y = (1.0 - (trip - turn) * 0.55 - Rand(408 + turn, i, 2) * 0.75 + Math.Sin(t * 0.8 + i) * 0.03 + 0.25) * h, s = h * (0.03 + depth * 0.075);
                Put(art.Get("seed", s), x, y, s, 0.35 + Math.Sin(t * 0.9 + i) * 0.3, 0.92);
            }
        }
        void PaperPlanes(double t)
        {
            string[] tones = { "F4F7FA", "8FD0FF", "FFB3C1", "FFE08A", "B9F0C4" };
            for (int i = 0; i < 9; i++)
            {
                double p = Rand(409, i, 1) + t * (0.07 + Rand(409, i, 2) * 0.05); int turn = (int)p; p = (p - turn) * 1.4 - 0.2; double wave = p * 6 + i, x = p * w, y = (0.14 + Rand(410 + turn, i, 3) * 0.7 + Math.Sin(wave) * 0.07) * h, s = h * (0.07 + i / 9.0 * 0.08);
                for (int k = 1; k < 9; k++) { double q = p - k * 0.016; Disc(q * w - s * 0.3, (0.14 + Rand(410 + turn, i, 3) * 0.7 + Math.Sin(q * 6 + i) * 0.07) * h, Math.Max(0.7, h * 0.0022), 0xFFFFFF, 0.7 - k * 0.07); }
                Put(art.Get("plane:" + tones[i % 5], s), x, y, s, Math.Atan2(Math.Cos(wave) * 0.42 * h, w) + 0.12, 1);
            }
        }
        void Jellyfish(double t)
        {
            Veil(16, delegate(double x, double y, float[] to, int at) { double k = 0.55 + 0.45 * Drift(x * 3, y * 2, t * 0.5); to[at] = (float)(58 * k); to[at + 1] = (float)(22 * k); to[at + 2] = 4; });
            string[] tones = { "FF7AC6", "7AB8FF", "B48CFF", "6FE8E0" };
            for (int i = 0; i < 8; i++)
            {
                double beat = t * (0.9 + Rand(411, i, 1) * 0.4) + i, trip = Rand(411, i, 2) + t * (0.022 + i * 0.003) + Math.Sin(beat) * 0.006; int turn = (int)Math.Floor(trip); double s = h * (0.075 + i * 0.015), pulse = 1 + 0.09 * Math.Sin(beat), x = (Rand(412 + turn, i, 3) + Math.Sin(t * 0.3 + i) * 0.03) * w, y = (1.25 - (trip - turn) * 1.5) * h; int tone = Convert.ToInt32(tones[i % 4], 16);
                for (int arm = 0; arm < 7; arm++)
                    for (int k = 0; k < 26; k++) { double d = k / 26.0; Disc(x + (arm - 3) * s * 0.11 * (1 + d * 0.3) + Math.Sin(beat * 1.3 - d * 5 + arm) * s * 0.09 * d, y + s * (0.24 + d * (arm % 2 == 0 ? 1.15 : 0.8)), Math.Max(0.6, s * 0.018 * (1.2 - d)), tone, 0.75 * (1 - d)); }
                Glow(x, y, s * 1.1, tone, 0.3); Put(art.Get("jelly:" + tones[i % 4], s), x, y, s, Math.Sin(t * 0.5 + i) * 0.1, 0.92, pulse);
            }
        }
        void Flowers(double t)
        {
            string[] tones = { "F48FB1", "FFFFFF", "FFB74D", "BA9BE8", "7FC8F8" };
            Falling(413, 34, t, 0.05, 0.13, 0.05, delegate(int i, double x, double y, double depth) { double s = h * (0.03 + depth * 0.055); Put(art.Get("flower:" + tones[i % 5], s), x, y, s, t * (0.3 + Rand(413, i, 6) * 0.4) + i, 0.98, 0.7 + 0.3 * Math.Cos(t * 0.8 + i)); });
        }

        // A jagged line down the picture that splits now and then. The same seed always gives the same one.
        void Bolt(int seed, double x, double y, double reach, double lean, double size, double power, int depth)
        {
            const int steps = 13; double px0 = x, py0 = y;
            for (int k = 1; k <= steps; k++)
            {
                double nx = x + lean * k / steps + (Rand(seed, k, 1) - 0.5) * reach * 0.13, ny = y + reach * k / steps, thin = 1 - 0.55 * k / steps;
                Beam(px0, py0, nx, ny, size * 7 * thin, 0x5A7BFF, power * 0.34); Beam(px0, py0, nx, ny, size * 1.5 * thin, 0xF1F5FF, power);
                if (depth > 0 && Rand(seed, k, 2) > 0.66) Bolt(seed + k * 17, nx, ny, reach * (0.22 + Rand(seed, k, 3) * 0.2), (Rand(seed, k, 4) - 0.5) * reach * 0.7, size * 0.55, power * 0.7, depth - 1);
                px0 = nx; py0 = ny;
            }
        }
        void Brighten(double by, int colour) { if (by <= 0) return; int b = (int)((colour & 255) * by), g = (int)((colour >> 8 & 255) * by), r = (int)((colour >> 16 & 255) * by); Parallel.For(0, h, y => { for (int i = y * w * 4, end = i + w * 4; i < end; i += 4) { px[i] = Top(px[i] + b); px[i + 1] = Top(px[i + 1] + g); px[i + 2] = Top(px[i + 2] + r); } }); }

        // Lightning fades gently and never comes more often than every few seconds, so nothing flickers.
        void Storm(double t)
        {
            Darken(0.34); double beat = t / 3.6; int n = (int)beat; double age = (beat - n) * 3.6, k = Math.Min(1, age * 9) * Math.Exp(-age * 2.6);
            Brighten(k * 0.13, 0x9FB4FF); if (k > 0.03) Bolt(500 + n * 31, (0.1 + Rand(501, n, 1) * 0.8) * w, -5, h * 0.92, (Rand(501, n, 2) - 0.5) * h * 0.4, h * 0.0034, k, 1);
            Falling(51, 260, t, 1.1, 2.4, 0, delegate(int i, double x, double y, double depth) { double l = h * (0.028 + depth * 0.05); Beam(x, y, x - l * 0.16, y + l, Math.Max(1, h * 0.0016), 0xB9CCE6, 0.22 + depth * 0.3); });
        }
        void Synthwave(double t)
        {
            double line = 0.6, wide = w / (double)h;
            Parallel.For((int)(h * line), h, y =>
            {
                double d = (y + 0.5) / h - line, z = 0.11 / (d + 0.012), into = Math.Min(1, d * 7), rows = z * 1.6 + t * 0.55, r = Math.Abs(rows - Math.Round(rows)) / Math.Max(0.02, z / (d + 0.012) / h * 1.6 * 2.1), row = Math.Max(0, 1 - r);
                for (int x = 0, i = y * w * 4; x < w; x++, i += 4)
                {
                    double across = ((x + 0.5) / h - wide / 2) * z * 3.4, c = Math.Abs(across - Math.Round(across)) / (z * 3.4 / h * 1.7), g = Math.Max(row, Math.Max(0, 1 - c)) * into; double keep = 1 - 0.62 * into;
                    px[i] = Top((int)(px[i] * keep + 26 * into + 230 * g)); px[i + 1] = Top((int)(px[i + 1] * keep + 50 * g)); px[i + 2] = Top((int)(px[i + 2] * keep + 18 * into + 255 * g));
                }
            });
            Beam(0, h * line, w, h * line, h * 0.03, 0xFF3FB8, 0.75); Beam(0, h * line, w, h * line, h * 0.005, 0xFFE3F6, 0.9);
            Veil(16, delegate(double x, double y, float[] to, int at) { double k = Math.Max(0, 1 - Math.Abs(y - line) * 1.7) * 0.45; to[at] = (float)(k * 120); to[at + 1] = (float)(k * 12); to[at + 2] = (float)(k * 130); });
        }
        void Lasers(double t)
        {
            Darken(0.25);
            for (int i = 0; i < 10; i++)
            {
                int side = i % 2; double x = side == 0 ? w * 0.06 : w * 0.94, a = (side == 0 ? 0.55 : Math.PI - 0.55) + Math.Sin(t * (0.5 + (i / 2) * 0.07) + i * 1.3) * 0.62, far_ = w * 1.3; int tone = party[(i / 2 + side * 2) % 6];
                Beam(x, h * 1.02, x + Math.Cos(a) * far_, h * 1.02 - Math.Sin(a) * far_, h * 0.016, tone, 0.6); Beam(x, h * 1.02, x + Math.Cos(a) * far_, h * 1.02 - Math.Sin(a) * far_, h * 0.0038, 0xFFFFFF, 0.6);
            }
            foreach (double x in new[] { 0.06, 0.94 }) Glow(x * w, h * 1.02, h * 0.2, 0xFFFFFF, 0.6);
        }
        void FireFrame(double t)
        {
            double wide = w / (double)h;
            Veil(Math.Max(2, h / 180), delegate(double x, double y, float[] to, int at)
            {
                double side = Math.Min(x, wide - x), up = 1 - y, n = 0.5 + 0.25 * Math.Sin(x * 13 + Math.Sin(y * 9 + t * 5) * 1.3) + 0.16 * Math.Sin(x * 29 - y * 7 - t * 6) + 0.12 * Math.Sin(x * 47 + (y + t * 1.5) * 21) + 0.1 * Math.Sin((y + t * 0.9) * 33 + x * 11);
                double floor = 1 - up / (0.1 + 0.24 * n), wall = 1 - side / (0.02 + 0.13 * n * Math.Max(0.25, y)), k = Math.Max(0, Math.Max(floor, wall));
                to[at] = (float)(Math.Max(0, k - 0.62) * 330); to[at + 1] = (float)(Math.Max(0, k - 0.2) * 260); to[at + 2] = (float)(Math.Min(1, k * 2.1) * 255);
            });
            for (int i = 0; i < 40; i++) { double p = (Rand(415, i, 1) + t * (0.2 + Rand(415, i, 2) * 0.25)) % 1.0; Glow((Rand(415, i, 3) + Math.Sin(t * 2 + i) * 0.015) * w, (1 - p * 0.85) * h, h * 0.009, 0xFFA040, 1.2 * (1 - p)); }
        }
        void BubblesUp(double t)
        {
            for (int i = 0; i < 26; i++)
            {
                double trip = Rand(416, i, 1) + t * (0.05 + Rand(416, i, 2) * 0.06); int turn = (int)trip; double r = h * (0.016 + Rand(416, i, 3) * 0.045), x = (Rand(417 + turn, i, 4) + Math.Sin(t * 0.9 + i) * 0.025) * w, y = (1.12 - (trip - turn) * 1.25) * h; int hue = i;
                Glow(x, y, r, 0xBFE9FF, 0.12); double wob = 1 + 0.04 * Math.Sin(t * 3 + i);
                for (int k = 0; k < 3; k++) { int tone = party[(hue + k * 2) % 6]; Shape(x, y, r * 1.1 + 1, k == 0 ? 0xEAFBFF : tone, k == 0 ? 0.75 : 0.35, (dx, dy) => Math.Max(0.8, r * 0.05) - Math.Abs(Math.Sqrt(dx * dx * wob + dy * dy / wob) - r * (0.96 - k * 0.07))); }
                Disc(x - r * 0.38, y - r * 0.4, r * 0.15, 0xFFFFFF, 0.9); Disc(x + r * 0.42, y + r * 0.42, r * 0.07, 0xFFFFFF, 0.6);
            }
        }

        // ---- bursts

        void Rocket(int seed, double age)
        {
            double p = Math.Max(0, age - 0.35), y = (0.86 - p * p * 0.42) * h, x = (0.25 + Rand(seed, 0, 1) * 0.5) * w, s = h * 0.13, shake = age < 1.4 ? Math.Sin(age * 60) * h * 0.002 : 0;
            for (int i = 0; i < 110; i++)
            {
                double born = i / 110.0 * 3.0, t = age - born; if (t < 0 || t > 2.2) continue; double q = Math.Max(0, born - 0.35), from = (0.86 - q * q * 0.42) * h + s * 1.05; if (from < -s) continue; from = Math.Min(h * 1.02, from + t * h * 0.16);
                double r = h * (0.018 + t * 0.05), spread = (Rand(seed, i, 2) - 0.5) * t * h * 0.3; int tone = t < 0.25 ? 0xFFC46B : (int)(150 + Rand(seed, i, 3) * 70) * 0x010101; Shape(x + spread, from, r + 1, tone, 0.5 * (1 - t / 2.2) * Fade(age), (dx, dy) => (r - Math.Sqrt(dx * dx + dy * dy)) * 0.12);
            }
            double jet = s * (0.75 + 0.12 * Math.Sin(age * 47)); Glow(x, y + s * 1.15, s * 1.5, 0xFF8A2A, 0.8); Beam(x, y + s * 0.8, x, y + s * 0.85 + jet, s * 0.2, 0xFF7A1A, 1); Beam(x, y + s * 0.8, x, y + s * 0.8 + jet * 0.6, s * 0.11, 0xFFF3C0, 1);
            if (y > -s * 2) Put(art.Get("rocket", s), x + shake, y, s, 0, 1);
        }
        void Laughing(int seed, double age)
        {
            for (int i = 0; i < 24; i++) { double t = age - Rand(seed, i, 0) * 1.5; if (t < 0) continue; double s = h * (0.07 + Rand(seed, i, 1) * 0.08) * Math.Min(1, t * 4), y = 1.1 - t * (0.32 + Rand(seed, i, 2) * 0.2); Put(art.Get("smiley", h * 0.15), (Rand(seed, i, 3) + Math.Sin(t * 1.8 + i) * 0.03) * w, (y + Math.Abs(Math.Sin(t * 7 + i)) * 0.012) * h, s, Math.Sin(t * 7 + i) * 0.22, Fade(age)); }
        }
        void Winner(int seed, double age)
        {
            double pop = age < 0.55 ? 1 - Math.Pow(1 - age / 0.55, 3) * Math.Cos(age * 14) : 1, s = h * 0.34 * pop, x = w / 2.0, y = h * 0.66, k = Fade(age);
            for (int i = 0; i < 14; i++) { double a = i * Math.PI / 7 + age * 0.35, r = h * 0.75; Beam(x, y, x + Math.Cos(a) * r, y + Math.Sin(a) * r, h * 0.045, 0xFFC23A, 0.24 * k * pop); }
            Glow(x, y, h * 0.42, 0xFFD877, 0.5 * k * pop); Confetti(seed, age); Put(art.Get("trophy", h * 0.34), x, y, s, Math.Sin(age * 2) * 0.03, k);
            for (int i = 0; i < 6; i++) Sparkle(x + (Rand(seed, i, 1) - 0.5) * s, y + (Rand(seed, i, 2) - 0.6) * s, h * 0.045, 0xFFF3C8, k * Math.Pow(Math.Max(0, Math.Sin(age * 3 + i * 1.7)), 3));
        }

        int[] pieces; int piecesW, piecesH;
        void Smash(int seed, double age)
        {
            const double hit = 0.12; double cx = w * 0.5, cy = h * 0.42; if (age < hit) return;
            if (pieces == null || piecesW != w || piecesH != h) { pieces = Art.Pieces(w, h, cx, cy); piecesW = w; piecesH = h; }
            // First it cracks, then the pieces drop out one after another and the picture behind shows again.
            double t = age - hit; Buffer.BlockCopy(px, 0, copy, 0, px.Length); int most = 1; foreach (int p in new[] { pieces[0], pieces[w - 1], pieces[pieces.Length - 1], pieces[(h - 1) * w] }) most = Math.Max(most, p); most = Math.Max(most, 120);
            var ox = new int[most + 1]; var oy = new int[most + 1]; var lit = new int[most + 1];
            for (int i = 0; i <= most; i++)
            {
                double fall = Math.Max(0, t - 1.5 - Rand(seed, i, 1) * 0.9), jolt = Math.Min(1, t * 12) * h * 0.008; ox[i] = (int)((Rand(seed, i, 2) - 0.5) * 2 * jolt + (Rand(seed, i, 3) - 0.5) * fall * h * 0.25); oy[i] = (int)((Rand(seed, i, 4) - 0.5) * 2 * jolt + fall * fall * h * 1.9); lit[i] = (int)((Rand(seed, i, 5) - 0.45) * 46 * Math.Min(1, t * 12));
            }
            var cracks = art.Cracks(w, h, cx, cy); double left = Fade(age, 3);
            Parallel.For(0, h, y =>
            {
                for (int x = 0, i = y * w * 4; x < w; x++, i += 4)
                {
                    // Look for a piece that has moved to here, starting with the one that belongs here.
                    int own = pieces[y * w + x], sx = x - ox[own], sy = y - oy[own], p = own; bool here = sx >= 0 && sy >= 0 && sx < w && sy < h && pieces[sy * w + sx] == own;
                    for (int up = 1; !here && up <= 6; up++) { int at = y - up * h / 7; if (at < 0) break; p = pieces[at * w + x]; sx = x - ox[p]; sy = y - oy[p]; here = sx >= 0 && sy >= 0 && sx < w && sy < h && pieces[sy * w + sx] == p; }
                    if (!here) { if (t < 1.4) { px[i] = (byte)(copy[i] >> 1); px[i + 1] = (byte)(copy[i + 1] >> 1); px[i + 2] = (byte)(copy[i + 2] >> 1); } continue; }
                    int s = (sy * w + sx) * 4, c = cracks.Px[sy * w + sx], keep = 255 - (c >> 24 & 255), l = lit[p];
                    for (int k = 0; k < 3; k++) { int v = (Math.Max(0, Math.Min(255, copy[s + k] + l)) * keep >> 8) + (c >> k * 8 & 255); px[i + k] = Top((int)(copy[i + k] + (v - copy[i + k]) * left)); }
                }
            });
        }
        void Strike(int seed, double age)
        {
            for (int k = 0; k < 3; k++) { double t = age - k * 1.05; if (t < 0) continue; double p = Math.Min(1, t * 12) * Math.Exp(-t * 2.8); if (p < 0.02) continue; Brighten(p * 0.16, 0xAFC0FF); double x = (0.2 + 0.3 * k + (Rand(seed, k, 1) - 0.5) * 0.16) * w; Bolt(seed + k * 101, x, -5, h * 1.02, (Rand(seed, k, 2) - 0.5) * h * 0.35, h * 0.0046, p * 1.2, 2); }
        }
        void Shockwave(int seed, double age)
        {
            double x0, y0, s; Around(0.5, out x0, out y0, out s); Buffer.BlockCopy(px, 0, copy, 0, px.Length);
            Parallel.For(0, h, y =>
            {
                for (int x = 0, i = y * w * 4; x < w; x++, i += 4)
                {
                    double dx = x - x0, dy = y - y0, d = Math.Sqrt(dx * dx + dy * dy) / h, push = 0;
                    for (int k = 0; k < 3; k++) { double t = age - k * 0.75; if (t < 0) continue; double off = (d - t * 0.75) / 0.085; if (off > -1 && off < 1) push += Math.Sin(off * Math.PI) * (1 - off * off) * Math.Max(0, 1 - t / 2.1); }
                    if (push == 0) continue; double m = push * 0.055 * h / Math.Max(1e-3, d * h); int sx = Math.Max(0, Math.Min(w - 1, (int)(x - dx * m))), sy = Math.Max(0, Math.Min(h - 1, (int)(y - dy * m))), from = (sy * w + sx) * 4, light = (int)(push * 60);
                    px[i] = Low(copy[from] + light + (int)(Math.Abs(push) * 34)); px[i + 1] = Low(copy[from + 1] + light + (int)(Math.Abs(push) * 14)); px[i + 2] = Low(copy[from + 2] + light);
                }
            });
        }
        static byte Low(int v) { return (byte)(v < 0 ? 0 : v > 255 ? 255 : v); }
        void Warp(int seed, double age)
        {
            double k = Math.Min(1, age * 2) * Fade(age, 1.2), cx = w / 2.0, cy = h / 2.0;
            for (int i = 0; i < 210; i++)
            {
                double p = (Rand(seed, i, 1) + age * (0.55 + Rand(seed, i, 2) * 0.5) * (0.6 + age * 0.35)) % 1.0, a = Rand(seed, i, 3) * Math.PI * 2, r = (0.13 + p * p * 1.05) * h, len = (0.02 + p * p * 0.3) * h;
                Beam(cx + Math.Cos(a) * r, cy + Math.Sin(a) * r, cx + Math.Cos(a) * (r + len), cy + Math.Sin(a) * (r + len), h * (0.0018 + p * 0.0036), i % 4 == 0 ? 0x8FB8FF : 0xFFFFFF, k * Math.Min(1, p * 3));
            }
        }
        void FlowerBurst(int seed, double age)
        {
            string[] tones = { "F48FB1", "FFFFFF", "FFB74D", "BA9BE8", "7FC8F8" }; double x0, y0, wide; Around(0.5, out x0, out y0, out wide);
            for (int i = 0; i < 70; i++) { double t = age - Rand(seed, i, 0) * 0.35; if (t < 0) continue; double a = Rand(seed, i, 1) * Math.PI * 2, go = (1 - Math.Exp(-t * 2.6)) * (0.18 + Rand(seed, i, 2) * 0.8), s = h * (0.04 + Rand(seed, i, 3) * 0.065) * Math.Min(1, t * 5); Put(art.Get("flower:" + tones[i % 5], h * 0.1), x0 + Math.Cos(a) * go * h, y0 + h * t * t * 0.045 + Math.Sin(a) * go * h * 0.75, s, t * (Rand(seed, i, 4) - 0.5) * 4 + i, Fade(age)); }
        }

        // ---- around the head

        // A lamp lights up over the head.
        void Idea(int seed, double age)
        {
            double x, y, size; Around(0.5, out x, out y, out size); double pop = age < 0.5 ? 1 - Math.Pow(1 - age / 0.5, 3) * Math.Cos(age * 15) : 1, lit = Math.Max(0, Math.Min(1, (age - 0.45) * 6)) * (age < 0.75 && age > 0.62 ? 0.35 : 1), k = Fade(age, 3), bx, by; Above(-1.42 + Math.Sin(age * 2.4) * 0.03, x, y, size, out bx, out by);
            Glow(bx, by - size * 0.06, size * 1.5, 0xFFDF80, 0.55 * lit * k); for (int i = 0; i < 12; i++) { double a = i * Math.PI / 6 + age * 0.3, near = size * 0.52, far = size * (0.68 + 0.08 * Math.Sin(age * 7 + i * 2)); Beam(bx + Math.Cos(a) * near, by - size * 0.08 + Math.Sin(a) * near, bx + Math.Cos(a) * far, by - size * 0.08 + Math.Sin(a) * far, size * 0.03, 0xFFD45A, 0.9 * lit * k); }
            Put(art.Get(lit > 0.5 ? "lamp:FFD84A" : "lamp:C9D3DE", size * 0.62), bx, by, size * 0.62 * pop, Math.Sin(age * 2) * 0.05, k);
        }
        // Puffs from both ears.
        void Steam(int seed, double age)
        {
            double x, y, size; Around(0.5, out x, out y, out size); double shake = Math.Sin(age * 40) * size * 0.01; var f = Face; double turn = f == null ? 0 : f.Turn, nod = f == null ? 0 : f.Nod, tilt = f == null ? 0 : f.Tilt;
            foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 26; i++)
            {
                double t = (age - i * 0.13) ; if (t < 0 || t > 1.25) continue; double p = t / 1.25, ex, ey, near; Pose.Place(turn, nod, tilt, s * (0.5 + (1 - Math.Exp(-t * 3)) * 0.85), -0.05 - p * p * 0.75 + (Rand(seed, i, s + 1) - 0.5) * 0.3 * p, -0.45, out ex, out ey, out near);
                Put(art.Get("puff", size * 0.6), x + ex * size + shake, y + ey * size, size * (0.2 + p * 0.7), i * 1.7, 1.3 * (1 - p) * Math.Min(1, t * 12) * Math.Max(0.25, Math.Min(1, 1 + near)));
            }
            Glow(x, y, size * 0.75, 0xFF2A10, 0.2 * Math.Min(1, age * 2) * Fade(age));
        }
        // The top of the head goes off in light, smoke and stars.
        void MindBlown(int seed, double age)
        {
            double x, y, size, bx, by; Around(0.5, out x, out y, out size); Above(-0.8, x, y, size, out bx, out by); double k = Fade(age);
            if (age < 0.5) { Glow(bx, by, size * (0.3 + age * 1.2), 0xFFF0B0, age * 1.6); for (int i = 0; i < 10; i++) { double a = Rand(seed, i, 9) * 6.28, d = size * (1 - age * 2) * 0.9; Glow(bx + Math.Cos(a) * d, by + Math.Sin(a) * d, size * 0.07, 0xFFD060, 0.9); } return; }
            double t0 = age - 0.5; Brighten(Math.Max(0, 0.3 - t0) * 0.9, 0xFFE9C0);
            for (int i = 0; i < 34; i++) { double t = t0 - Rand(seed, i, 1) * 0.5; if (t < 0) continue; double a = -Math.PI / 2 + (Rand(seed, i, 2) - 0.5) * 2.5, go = (1 - Math.Exp(-t * 2.4)) * size * (0.5 + Rand(seed, i, 3) * 1.4), p = t / 3; if (p > 1) continue; Put(art.Get("puff", size * 0.6), bx + Math.Cos(a) * go, by + Math.Sin(a) * go - t * size * 0.12, size * (0.3 + p * 0.75), i, 0.6 * (1 - p) * (1 - p) * k); if (t < 0.7) Glow(bx + Math.Cos(a) * go * 0.7, by + Math.Sin(a) * go * 0.7, size * 0.3, 0xFF7A22, (0.7 - t) * 0.8); }
            string[] tones = { "FFD84A", "FF7AB8", "7FC8F8", "9CF09A" };
            for (int i = 0; i < 40; i++) { double t = t0 - Rand(seed, i, 4) * 0.25; if (t < 0) continue; double a = -Math.PI / 2 + (Rand(seed, i, 5) - 0.5) * 2.7, v = size * (1.6 + Rand(seed, i, 6) * 2.6); Put(art.Get("star", size * 0.2), bx + Math.Cos(a) * v * (1 - Math.Exp(-t * 1.5)), by + Math.Sin(a) * v * (1 - Math.Exp(-t * 1.5)) + t * t * size * 0.55, size * (0.1 + Rand(seed, i, 7) * 0.13), t * 4 + i, k); }
        }
        // Lipstick marks land on the cheeks and forehead, and stay on the face as it turns.
        void Kisses(int seed, double age)
        {
            if (!Found()) { Hearts(seed, age); return; } double[] at = { -0.3, 0.16, 0.3, 0.2, 0.08, -0.45, -0.24, -0.36, 0.33, -0.08, -0.12, 0.5 };
            for (int i = 0; i < 6; i++)
            {
                double t = age - 0.15 - i * 0.42; if (t < 0) continue; double big = 0.27 * (t < 0.16 ? 2.3 - t / 0.16 * 1.3 : 1), was = ha, x, y; ha *= Fade(age, 1.6) * Math.Min(1, t * 9); Lay("lips:D9143F", big, at[i * 2], at[i * 2 + 1], Skin); ha = was;
                for (int j = 0; j < 3; j++) { double p = t / 1.5 - j * 0.12; if (p <= 0 || p >= 1) continue; Spot(at[i * 2] + Math.Sin(p * 6 + i + j * 2) * 0.12 + (j - 1) * 0.12, at[i * 2 + 1] - p * 0.9, Skin(at[i * 2]) + 0.1, out x, out y); double s = hs * 0.15 * Math.Sin(p * Math.PI); if (s > 1) Put(art.Get("heart:F0506E", s), x, y, s, ht + Math.Sin(p * 5) * 0.3, ha * Fade(age) * 0.95); }
            }
        }
        // A spot over the crown of the head, wherever that is when it's turned or leaning.
        void Above(double v, double x, double y, double size, out double ox, out double oy)
        {
            var f = Face; double near, k = f == null ? 0 : f.Alpha; Pose.Place(f == null ? 0 : f.Turn * k, f == null ? 0 : f.Nod * k * 0.6, f == null ? 0 : f.Tilt * k, 0, v, -0.5, out ox, out oy, out near); ox = x + ox * size; oy = y + oy * size;
        }
    }
}
