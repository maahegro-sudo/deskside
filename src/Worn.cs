// Things that follow the head: hats, glasses, animal faces and so on. Everything grows, leans, nods and turns with it, also side on.
using System;

namespace Deskside
{
    partial class EffectEngine
    {
        // Where the head is and how it's turned. Places on it are in face widths from the middle of the face: right, down, and towards the camera.
        // The ears are about half a face back and the top of the nose 0.25 forward, so things move the right way as the head turns.
        const double Back = -0.5;
        double hx, hy, hs, ha, ht, turned, nodded, st, ct, sn, cn;
        bool Found()
        {
            if (!Head(out hx, out hy, out hs, out ha)) return false;
            ht = Face.Tilt; turned = Math.Max(-1.5, Math.Min(1.5, Face.Turn)); nodded = Math.Max(-0.5, Math.Min(0.5, Face.Nod * 0.7)); st = Math.Sin(turned); ct = Math.Cos(turned); sn = Math.Sin(nodded); cn = Math.Cos(nodded); return true;
        }
        // Where a spot lands in the picture. Returns how near it is to the camera; below zero is the far side.
        double Spot(double u, double v, double d, out double x, out double y) { double near; Pose.Place(turned, nodded, ht, u, v, d, out x, out y, out near); x = hx + x * hs; y = hy + y * hs; return near; }

        // How far forward the skin is at each place across the face, the upper lip, a pair of glasses, and whiskers that start at the nose.
        static double Skin(double u) { double k = Math.Min(0.94, Math.Abs(u) / 0.56), past = Math.Max(0, Math.Abs(u) - 0.526); return 0.07 - 0.7 * (1 - Math.Sqrt(1 - k * k)) - past * 0.9; }
        static double Lip(double u) { return Skin(u) + 0.08; }
        static double Lens(double u) { return 0.13 - 0.75 * u * u; }
        static double Whisk(double u) { return 0.15 * Math.Exp(-u * u / 0.012) + 0.02 - 0.42 * u * u; }

        // ---- ways of putting a drawing on the head

        // Flat, facing the way the head does: noses, coins. It never gets thinner than "least".
        void Wear(string name, double wide, double u, double v, double d = 0.1, double turn = 0, double least = 0.3, double squeeze = 1)
        {
            double x, y, thin = Math.Max(least, ct); Spot(u, v, d, out x, out y); Put(art.Get(name, wide * hs), x, y, wide * hs, ht + turn, ha * Sees(u), thin * squeeze);
        }
        // Whether a place on the front of the face can be seen, or is round the corner.
        double Sees(double u) { double lean = Math.Asin(Math.Max(-1, Math.Min(1, u / 0.62))); return Math.Max(0, Math.Min(1, (Math.Cos(turned + lean) - 0.12) * 5)); }

        // Round things that look much the same from every side, such as hats: always facing the camera, on the middle of the head. "Thin" is how much is left of the width side on.
        void Around(string name, double wide, double u, double v, double turn = 0, double thin = 1.16, double d = Back - 0.07, double alpha = 1, bool flip = false)
        {
            double x, y; Spot(0, v, d, out x, out y); double c = Math.Cos(ht), n = Math.Sin(ht), k = 1 + (thin - 1) * Math.Abs(st); x += u * k * c * hs * (flip ? -1 : 1); y += u * k * n * hs * (flip ? -1 : 1);
            Put(art.Get(name, wide * hs), x, y, wide * hs, ht + turn, ha * alpha, flip ? -k : k);
        }
        void Top(string name, double wide, double v, double turn = 0, double thin = 1.16) { Around(name, wide, 0, v - High(name, wide) / 2, turn, thin); }
        double High(string name, double wide) { var s = art.Get(name, wide * hs); return wide * s.H / s.W; }
        // From one drawing to the other as the head turns away from the front.
        double Side { get { return Math.Max(0, Math.Min(1, (Math.Abs(turned) - 0.55) / 0.2)); } }

        // Wrapped round the face: paint, masks, glasses and beards. The far side disappears behind the nose, as it does on a real face.
        void Lay(string name, double wide, double u, double v, Func<double, double> depth) { Bend(art.Get(name, wide * hs), wide, v, 1, k => u + k * wide, depth, null); }

        // Two of a kind on either side of the head, cut from one drawing. The near one is in front. With "behind", the far one ends up behind the head.
        void Pair(string name, double wide, double v, double d, double turn = 0, bool behind = false, double least = 0.62)
        {
            var s = art.Get(name, wide * hs); double was = ht; ht += turn; int first = st > 0 ? 1 : -1;   // turned to the right as seen, the right one is the far one
            foreach (int side in new[] { first, -first })
            {
                double mid = side * wide / 4, x = mid * ct + d * cn * st, sq = Math.Max(least, ct), show = behind && side == first ? Math.Max(0, Math.Min(1, (0.55 - Math.Abs(st)) / 0.25)) : 1; int part = side;
                Bend(s, wide, v, show, null, null, k => k * part < 0 ? double.NaN : x + (k * wide - mid) * sq, d * sn);
            }
            ht = was;
        }

        // Draws a picture column by column, each at its own place across and height. Where columns overlap, the one nearest to the camera wins.
        float[] bendCol = new float[0], bendDown, bendAlpha, bendNear;
        void Bend(Sprite s, double wide, double v, double alpha, Func<double, double> across, Func<double, double> depth, Func<double, double> flat, double drop = 0)
        {
            const int n = 72; var X = new double[n + 1]; var D = new double[n + 1]; var N = new double[n + 1]; double least = 1e9, most = -1e9;
            for (int i = 0; i <= n; i++)
            {
                double k = i / (double)n - 0.5; if (flat != null) { X[i] = flat(k); D[i] = drop; N[i] = 0; }
                else { double u = across(k), d = depth(u); X[i] = u * ct + d * cn * st; D[i] = d * sn; N[i] = d * cn * ct - u * st; }
                if (double.IsNaN(X[i])) continue; least = Math.Min(least, X[i]); most = Math.Max(most, X[i]);
            }
            int len = (int)Math.Ceiling((most - least) * hs) + 2; if (len < 3 || len > 20000) return;
            if (bendCol.Length < len) { bendCol = new float[len]; bendDown = new float[len]; bendAlpha = new float[len]; bendNear = new float[len]; }
            float[] col = bendCol, down = bendDown, show = bendAlpha, front = bendNear; for (int i = 0; i < len; i++) { show[i] = 0; front[i] = -1e9f; }
            for (int i = 0; i < n; i++)
            {
                double x0 = (X[i] - least) * hs, x1 = (X[i + 1] - least) * hs; if (!(x1 > x0 + 1e-6)) continue;   // facing away
                double face = flat != null ? 1 : Math.Max(0, Math.Min(1, (x1 - x0) / hs / wide * n / 0.3));
                for (int x = (int)Math.Ceiling(x0 - 0.5); x <= x1 - 0.5 + 1e-3 && x < len; x++)
                {
                    if (x < 0) continue; double p = Math.Max(0, (x + 0.5 - x0) / (x1 - x0)), near = N[i] + (N[i + 1] - N[i]) * p; if (near < front[x]) continue;
                    front[x] = (float)near; col[x] = (float)((i + p) / n * s.W - 0.5); down[x] = (float)((D[i] + (D[i + 1] - D[i]) * p) * hs); show[x] = (float)face;
                }
            }
            double c = Math.Cos(ht), q = Math.Sin(ht), high = wide * s.H / s.W * hs, midY = v * cn * hs, scale = s.W / (wide * hs), half = high / 2 * cn + 2, slant = flat != null ? 0 : sn * st, lift = 0; foreach (double d in D) if (!double.IsNaN(d)) lift = Math.Max(lift, Math.Abs(d) * hs);
            double left = least * hs, reachX = Math.Max(Math.Abs(left), Math.Abs(left + len)) + Math.Abs(slant) * (Math.Abs(v) * hs + high), top = midY - half - lift, bottom = midY + half + lift, x2 = 1e9, y2 = 1e9, x3 = -1e9, y3 = -1e9;
            foreach (double a in new[] { left - Math.Abs(slant) * (Math.Abs(v) * hs + high), left + len + Math.Abs(slant) * (Math.Abs(v) * hs + high) }) foreach (double b in new[] { top, bottom }) { double px0 = hx + a * c - b * q, py0 = hy + a * q + b * c; x2 = Math.Min(x2, px0); x3 = Math.Max(x3, px0); y2 = Math.Min(y2, py0); y3 = Math.Max(y3, py0); }
            int ax = Math.Max(0, (int)x2), bx = Math.Min(w - 1, (int)x3 + 1), ay = Math.Max(0, (int)y2), by = Math.Min(h - 1, (int)y3 + 1); if (ax > bx || ay > by) return; double solid = alpha * ha; if (solid <= 0) return;
            // Each column's place in the drawing and how solid it is are the same for the whole height.
            var into = px; int width = w; double cx = hx, cy = hy, tall = cn; var from = s.Px; int sw = s.W, sh = s.H; if (bendSolid.Length < len) bendSolid = new int[len]; var solids = bendSolid; for (int i = 0; i < len; i++) solids[i] = show[i] > 0 ? (int)(solid * show[i] * 256) : -1;
            Action<int> line = delegate(int y) { BendRow(into, y * width, ax, bx, y + 0.5 - cy, cx, c, q, slant, left, len, solids, down, col, midY, tall, high / 2, scale, from, sw, sh, s); };
            if ((long)(bx - ax) * (by - ay) > 20000) Rows.For(ay, by + 1, line); else for (int y = ay; y <= by; y++) line(y);
        }
        int[] bendSolid = new int[0];
        static unsafe void BendRow(byte[] px, int row0, int ax, int bx, double dy, double hx, double c, double q, double slant, double left, int len, int[] solids, float[] down, float[] col, double midY, double tall, double half, double scale, int[] from, int sw, int sh, Sprite s)
        {
            fixed (byte* p0 = px) fixed (int* f0 = from, solid = solids) fixed (float* drop = down, cols = col)
            {
                uint* f = (uint*)f0; byte* o = p0 + (long)(row0 + ax) * 4; double dyq = dy * q, dyc = dy * c;
                for (int x = ax; x <= bx; x++, o += 4)
                {
                    double dx = x + 0.5 - hx, X1 = dx * c + dyq, Y1 = dyc - dx * q; X1 += Y1 * slant; double at = X1 - left; if (at < 0 || at >= len) continue; int cell = (int)at, k = solid[cell]; if (k < 0) continue;
                    double row = ((Y1 - drop[cell] - midY) / tall + half) * scale - 0.5; if (row < -1 || row >= sh) continue;
                    // Squeezed columns are averaged, so thin lines don't break up.
                    double here = cols[cell], next = cell + 1 < len && solid[cell + 1] >= 0 ? cols[cell + 1] : here, wideStep = Math.Abs(next - here); if (wideStep < 6) here += (at - cell - 0.5) * (next - here);
                    if (wideStep >= 1.5 && wideStep < 6)
                    {
                        int many = (int)Math.Ceiling(wideStep), a = 0, r = 0, g = 0, b = 0; for (int m = 0; m < many; m++) Pick(s, here + (m + 0.5) / many * wideStep - wideStep / 2, row, ref a, ref r, ref g, ref b);
                        a /= many; r /= many; g /= many; b /= many; if (a >= 128) Over(o, (uint)(r << 16 | b), (uint)(a << 16 | g), k); continue;
                    }
                    int iu = (int)(here + 2) - 2, iv = (int)(row + 2) - 2; if (iu < -1 || iu >= sw) continue; uint p, p1, p2, p3;
                    if ((uint)iu < (uint)(sw - 1) && (uint)iv < (uint)(sh - 1)) { uint* t = f + iv * sw + iu; p = t[0]; p1 = t[1]; p2 = t[sw]; p3 = t[sw + 1]; }
                    else { bool l = iu >= 0, r = iu + 1 < sw; uint* t = f + iv * sw + iu; p = iv >= 0 && l ? t[0] : 0; p1 = iv >= 0 && r ? t[1] : 0; p2 = iv + 1 < sh && l ? t[sw] : 0; p3 = iv + 1 < sh && r ? t[sw + 1] : 0; }
                    if ((p | p1 | p2 | p3) >> 24 == 0) continue;
                    uint fu = (uint)((here - iu) * 256), fv = (uint)((row - iv) * 256), k11 = fu * fv >> 8, k10 = fu - k11, k01 = fv - k11, k00 = 256 - fu - fv + k11;
                    uint ag = (p >> 8 & Two) * k00 + (p1 >> 8 & Two) * k10 + (p2 >> 8 & Two) * k01 + (p3 >> 8 & Two) * k11; if (ag >> 16 < 128) continue;
                    Over(o, (p & Two) * k00 + (p1 & Two) * k10 + (p2 & Two) * k01 + (p3 & Two) * k11, ag, k);
                }
            }
        }
        // One smoothly read spot of a drawing, added to the sums.
        static void Pick(Sprite s, double u, double v, ref int a, ref int r, ref int g, ref int b)
        {
            int iu = (int)Math.Floor(u), iv = (int)Math.Floor(v), fu = (int)((u - iu) * 256), fv = (int)((v - iv) * 256), k11 = fu * fv >> 8, k10 = fu - k11, k01 = fv - k11, k00 = 256 - fu - fv + k11; if (iu < -1 || iu >= s.W) return;
            if (iv >= 0) { int o = iv * s.W + iu; if (iu >= 0) Mix(s.Px[o], k00, ref a, ref r, ref g, ref b); if (iu + 1 < s.W) Mix(s.Px[o + 1], k10, ref a, ref r, ref g, ref b); }
            if (iv + 1 < s.H) { int o = (iv + 1) * s.W + iu; if (iu >= 0) Mix(s.Px[o], k01, ref a, ref r, ref g, ref b); if (iu + 1 < s.W) Mix(s.Px[o + 1], k11, ref a, ref r, ref g, ref b); }
        }

        Action<double> Hat(string name, double wide, double v, double thin = 1.16) { return delegate(double t) { if (Found()) Top(name, wide, v, 0, thin); }; }
        Action<double> OnFace(string name, double wide, double v, Func<double, double> depth) { return delegate(double t) { if (Found()) Lay(name, wide, 0, v, depth); }; }
        // Glasses, with the arm that shows as the head turns.
        Action<double> Specs(string name, double wide, double v, int arm, double thick = 0.022, double at = -0.19)
        {
            return delegate(double t)
            {
                if (!Found()) return;
                foreach (int s in new[] { -1, 1 })
                {
                    double k = Math.Max(0, Math.Min(1, (-s * st - 0.12) * 6)); if (k <= 0) continue; double x0, y0, x1, y1; Spot(s * wide * 0.485, at, Lens(wide * 0.485), out x0, out y0); Spot(s * 0.55, at + 0.02, -0.5, out x1, out y1);
                    Rod(x0, y0, x1, y1, hs * thick, arm, ha * k);
                }
                Lay(name, wide, 0, v, Lens);
            };
        }
        // A solid straight line with round ends.
        void Rod(double x0, double y0, double x1, double y1, double r, int colour, double alpha)
        {
            double dx = x1 - x0, dy = y1 - y0, len = Math.Max(1e-6, dx * dx + dy * dy); r = Math.Max(0.6, r);
            for (int y = (int)(Math.Min(y0, y1) - r - 1); y <= Math.Max(y0, y1) + r + 1; y++) for (int x = (int)(Math.Min(x0, x1) - r - 1); x <= Math.Max(x0, x1) + r + 1; x++)
            {
                double k = Math.Max(0, Math.Min(1, ((x - x0) * dx + (y - y0) * dy) / len)), ex = x - x0 - k * dx, ey = y - y0 - k * dy; Dot(x, y, colour, alpha * Math.Max(0, Math.Min(1, r - Math.Sqrt(ex * ex + ey * ey) + 0.5)));
            }
        }

        // ---- hats that look different from the side

        void Cap(double t)
        {
            if (!Found()) return; double k = Side; if (k < 1) Around("cap:2F6FE0", 1.3, 0, -0.32 - High("cap:2F6FE0", 1.3) / 2, 0, 1, -0.16);
            if (k > 0) Around("capside:2F6FE0", 1.95, 0.36, -0.36 - High("capside:2F6FE0", 1.95) / 2, 0.03 * Math.Sign(st), 1, Back, k, st < 0);
        }
        void Headphones(double t)
        {
            if (!Found()) return; double k = Side, x, y; if (k < 1) Pair("headphones:3A86FF", 1.5, -0.33, Back, 0, true, 0.35); if (k <= 0) return;
            Spot(st > 0 ? -0.5 : 0.5, -0.02, Back, out x, out y); double wide = 0.46, c = Math.Cos(ht), n = Math.Sin(ht), up = High("phoneside:3A86FF", wide) * 0.31; Put(art.Get("phoneside:3A86FF", wide * hs), x + up * n * hs, y - up * c * hs, wide * hs, ht, ha * k);
        }
        void Helmet(double t) { if (Found()) Around("helmet", 2.2, 0, -0.16, 0, 1, -0.25, 1, st < 0); }
        void SantaHat(double t) { if (!Found()) return; double k = Side, sway = Math.Sin(t * 1.3) * 0.015; if (st <= 0 || k < 1) Around("hat", 1.55, 0.05, -0.98, sway); if (st > 0 && k > 0) Around("hat", 1.55, 0.05, -0.98, -sway, 1.16, Back, k, true); }
        void Crown(double t) { if (!Found()) return; Around("crown", 1.02, 0, -0.95); double x, y; for (int i = 0; i < 5; i++) { Spot((i - 2) * 0.23 * ct, -0.95 - (i % 2 == 0 ? 0.24 : 0.02), Back - (i - 2) * 0.23 * st, out x, out y); Sparkle(x, y, hs * 0.17, 0xFFFFFF, ha * Math.Pow(Math.Max(0, Math.Sin(t * 1.3 + i * 1.9)), 6)); } }
        void Reindeer(double t)
        {
            if (!Found()) return; Pair("antlers", 1.75, -1.03, Back, Math.Sin(t * 1.1) * 0.012);
            double r = hs * 0.115, x, y; Spot(0, 0.1, 0.19, out x, out y); Glow(x, y, r * 3.4, 0xFF3020, (0.5 + 0.18 * Math.Sin(t * 2)) * ha); Disc(x, y, r, 0xD9201F, ha); Disc(x + r * 0.1, y + r * 0.14, r * 0.8, 0xEE3A33, ha * 0.6); Disc(x - r * 0.32, y - r * 0.38, r * 0.24, 0xFFFFFF, ha * 0.85);
        }

        // Ears that stand on the head.
        void Ears(string name, double wide, double v, double turn = 0, double d = Back) { Pair(name, wide, v - High(name, wide) / 2, d, turn); }

        // ---- animals

        void Cat(double t) { if (!Found()) return; Ears("ears:2B2730", 1.18, -0.5, Twitch(t, 1)); Lay("whiskers:F0728F", 1.22, 0, 0.24, Whisk); }
        void Dog(double t) { if (!Found()) return; Pair("dogears", 1.6, -0.26, Back, Math.Sin(t * 1.6) * 0.012, true); double pant = 0.5 + 0.5 * Math.Sin(t * 5); Wear("tongue", 0.19 + pant * 0.012, 0, 0.53 + pant * 0.02, 0.04, Math.Sin(t * 1.3) * 0.05, 0.55); Wear("dognose", 0.52, 0, 0.17, 0.12, 0, 0.6); }
        void Bunny(double t) { if (!Found()) return; Ears("bunny", 0.95, -0.58, Twitch(t, 2)); Lay("whiskers:FFFFFF", 1.1, 0, 0.22, Whisk); }
        void Panda(double t) { if (!Found()) return; Ears("pandaears", 1.3, -0.5); Lay("pandaeyes", 1.02, 0, -0.16, Skin); Lay("whiskers:2B2B33", 0.8, 0, 0.17, Whisk); }
        void Mouse(double t) { if (!Found()) return; Ears("mouseears", 1.5, -0.42, Twitch(t, 3)); Lay("whiskers:F0728F", 1.22, 0, 0.24, Whisk); }
        void Tiger(double t) { if (!Found()) return; Ears("tigerears", 1.3, -0.5); Lay("tigerface", 1.45, 0, -0.056, Skin); Lay("whiskers:D9667E", 1.22, 0, 0.24, Whisk); }
        void Pig(double t) { if (!Found()) return; Ears("pigears", 1.25, -0.48, Twitch(t, 4)); Wear("snout", 0.42, 0, 0.1, 0.17, 0, 0.5); }
        // A small movement every few seconds.
        static double Twitch(double t, int seed) { double p = (t + seed * 1.3) % 4.2; return p > 0.5 ? 0 : Math.Sin(p * Math.PI * 8) * 0.03 * (1 - p * 2); }

        // ---- characters

        void Clown(double t)
        {
            if (!Found()) return; double k = Side; if (k < 1) Around("wig", 1.8, 0, -0.36, 0, 1, Back * 0.6); if (k > 0) Around("wigside", 1.85, 0, -0.32, 0, 1, Back, k, st < 0);
            Lay("clown", 1.1, 0, 0.016, Skin); if (Math.Abs(st) < 0.15) return; double x, y, r = hs * 0.143; Spot(0, 0.105, 0.15, out x, out y); double a = ha * Math.Min(1, (Math.Abs(st) - 0.15) * 6);
            Disc(x, y, r, 0xC4161F, a); Disc(x - r * 0.08, y - r * 0.1, r * 0.82, 0xE8202F, a * 0.9); Disc(x - r * 0.34, y - r * 0.38, r * 0.24, 0xFFFFFF, a * 0.7);
        }
        void Skeleton(double t) { if (Found()) Lay("skeleton", 1.447, 0, -0.056, Skin); }
        void Pirate(double t) { if (!Found()) return; Lay("patch", 1.1, 0, -0.05, Lens); Top("pirate", 1.75, -0.38, 0, 0.88); }
        void Elf(double t) { if (!Found()) return; Pair("elfears", 1.42, -0.1, Back, 0, true); Top("elf", 1.3, -0.36); }
        void Snowman(double t) { if (!Found()) return; Top("tophat", 1.4, -0.4); double x, y, x1, y1; Spot(0, 0.12, 0.18, out x, out y); Spot(0.36, 0.13, 0.68, out x1, out y1); if (st < -0.1) Spot(0, 0.13, 0.75, out x1, out y1); double lean = Math.Atan2(y1 - y, x1 - x), far = Math.Sqrt((x1 - x) * (x1 - x) + (y1 - y) * (y1 - y)); Put(art.Get("carrot", 0.5 * hs), (x + x1) / 2, (y + y1) / 2, Math.Max(0.5 * hs, far), lean, ha); }
        void Unicorn(double t)
        {
            if (!Found()) return; Ears("ears:FFFFFF", 1.15, -0.5, Twitch(t, 5)); double x, y, x1, y1, high = High("horn", 0.25); Spot(0, -0.44, 0.02, out x, out y); Spot(0, -0.44 - high * 0.95, 0.02 + high * 0.45, out x1, out y1);
            double len = Math.Sqrt((x1 - x) * (x1 - x) + (y1 - y) * (y1 - y)); Put(art.Get("horn", 0.25 * hs), (x + x1) / 2, (y + y1) / 2, 0.25 * hs * len / (high * hs), Math.Atan2(x1 - x, y - y1), ha);
            for (int i = 0; i < 7; i++) { double p = (t * 0.5 + Rand(301, i, 1)) % 1.0; Spot((Rand(301, i, 2) - 0.5) * 0.75, -0.55 - Rand(301, i, 3) * 0.55, (Rand(301, i, 4) - 0.4) * 0.5, out x, out y); Sparkle(x, y, hs * 0.09, party[(i + 3) % 6], ha * Math.Pow(Math.Sin(p * Math.PI), 2)); }
        }
        void Devil(double t)
        {
            if (!Found()) return; double x, y;
            for (int i = 0; i < 16; i++) { double p = (t * (0.5 + Rand(302, i, 1) * 0.4) + Rand(302, i, 2)) % 1.0; Spot((Rand(302, i, 3) - 0.5) * 1.3 + Math.Sin(t * 2 + i) * 0.03, -0.55 - p * 0.75, Back + (Rand(302, i, 4) - 0.5) * 0.9, out x, out y); Glow(x, y, hs * 0.06 * (1.3 - p), 0xFF5A1A, ha * Math.Sin(p * Math.PI) * 0.8); }
            Ears("horns", 1.1, -0.55, 0, -0.2);
        }
        void Angel(double t)
        {
            if (!Found()) return; double lift = -1.12 + Math.Sin(t * 1.5) * 0.02, x, y; Spot(0, lift, Back, out x, out y); Glow(x, y, hs * 0.75, 0xFFE9A8, ha * 0.3);
            // A ring lying over the head, tipped a little so it always shows.
            for (int pass = 0; pass < 2; pass++) for (int i = 0, n = pass == 0 ? 72 : 90; i < n; i++) { double a = i * Math.PI * 2 / n; Spot(Math.Cos(a) * 0.42, lift + Math.Sin(a) * 0.1, Back + Math.Sin(a) * 0.42, out x, out y); if (pass == 0) Glow(x, y, hs * 0.075, 0xFFC94A, ha * 0.34); else Disc(x, y, Math.Max(0.7, hs * 0.017), 0xFFF6D2, ha * 0.9); }
        }

        // ---- others

        void MoneyEyes(double t) { if (!Found()) return; double beat = 0.31 + 0.02 * Math.Sin(t * 5); foreach (int s in new[] { -1, 1 }) Wear("dollar", beat, s * 0.225, -0.16, 0.05, 0, 0.4, Math.Cos(Math.Max(0, t % 3.5 - 2.9) * Math.PI / 0.3)); }
        void LaserEyes(double t)
        {
            if (!Found()) return;
            foreach (int s in new[] { -1, 1 })
            {
                // Down to the desk when you face the camera, and off to the side you look to.
                double x, y, tx, ty, sees = Sees(s * 0.225); Spot(s * 0.225, -0.16, 0.03, out x, out y); Spot(s * (0.3 + 0.16 * Math.Sin(t * 0.9)), 3.2 - 2.4 * Math.Abs(st), 6 * Math.Abs(st), out tx, out ty); double k = ha * (0.85 + 0.15 * Math.Sin(t * 9)) * sees;
                Beam(x, y, tx, ty, hs * 0.07, 0xFF1E28, k); Beam(x, y, tx, ty, hs * 0.018, 0xFFD0C8, k); Glow(x, y, hs * 0.26, 0xFF2A2A, k); Glow(x, y, hs * 0.09, 0xFFFFFF, k);
            }
        }
        void FlowerCrown(double t)
        {
            if (!Found()) return; int[] tones = { 0xF48FB1, 0xFFFFFF, 0xFFB74D, 0xBA9BE8, 0xF06292 }; const int all = 20;
            // All the way round the head; only the near half shows. The furthest are drawn first.
            var order = new int[all]; var near = new double[all]; for (int i = 0; i < all; i++) { double a = i * Math.PI * 2 / all; order[i] = i; near[i] = Math.Cos(a + turned) + (i % 2) * 0.12; } Array.Sort(near, order);
            foreach (int i in order)
            {
                double a = i * Math.PI * 2 / all, u = Math.Sin(a) * 0.62, d = Back + Math.Cos(a) * 0.56, v = -0.72 + 0.26 * Math.Sin(a) * Math.Sin(a) + (Math.Cos(a) < 0 ? 0.06 : 0), show = Math.Max(0, Math.Min(1, Math.Cos(a + turned) * 5 + 0.5)), x, y; if (show <= 0) continue; Spot(u, v, d, out x, out y);
                double thin = Math.Max(0.55, Math.Cos(a + turned)), big = i % 2 == 0 ? 0.24 : 0.29; if (i % 2 == 0) Put(art.Get("leaf:4E9A57", 0.24 * hs), x, y - 0.04 * hs, 0.24 * hs, ht + Math.Sin(a + turned) * 1.2, ha * show); Put(art.Get("flower:" + tones[i % 5].ToString("X6"), big * hs), x, y, big * hs, ht + i + Math.Sin(t * 0.8 + i) * 0.06, ha * show, 0.5 + thin / 2);
            }
        }
        void DizzyStars(double t)
        {
            if (!Found()) return; double x, y;
            // Circling the head: those behind it go first, then those in front.
            for (int i = 0; i < 6; i++) { double a = t * 2.2 + i * Math.PI / 3, near = 0.5 + 0.5 * Math.Sin(a); Spot(0, -0.92, Back, out x, out y); double c = Math.Cos(ht), n = Math.Sin(ht), u = Math.Cos(a) * 0.72 * hs, v = Math.Sin(a) * 0.16 * hs, s = (0.17 + near * 0.09) * hs; Put(art.Get("star", s), x + u * c - v * n, y + u * n + v * c, s, ht + t * 2 + i, ha); }
        }
        void HeartHalo(double t)
        {
            if (!Found()) return; double x, y;
            for (int i = 0; i < 9; i++) { double p = (t * 0.32 + i / 9.0) % 1.0, k = Math.Sin(p * Math.PI); Spot((Rand(303, i, 1) - 0.5) * 1.7 + Math.Sin(t * 1.4 + i) * 0.07, -0.35 - p * 1.0, Back + (Rand(303, i, 5) - 0.5) * 1.2, out x, out y); double s = hs * (0.1 + 0.13 * Rand(303, i, 2)) * (0.6 + 0.4 * k); Put(art.Get("heart:F0506E", s), x, y, s, ht + Math.Sin(t + i) * 0.25, ha * k); }
            foreach (int s in new[] { -1, 1 }) { Spot(s * 0.33, 0.13, Skin(0.33), out x, out y); Glow(x, y, hs * 0.19, 0xFF4F6E, ha * 0.4 * Sees(s * 0.33)); }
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
            if (end - top > 64) Rows.For(top, end, line); else for (int y = top; y < end; y++) line(y);
        }
    }
}
