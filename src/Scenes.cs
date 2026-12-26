// The decorations and picture styles among the special effects. Drawn over each picture, from artwork made in Art.cs.
using System;
using System.Collections.Generic;

namespace Deskside
{
    // Where the face is in the picture being shown: middle and width as shares of it, its lean, how far it is turned to the right and nodding down, and how solid to draw (0 to 1).
    // One hand from picture to picture. Places are shares of the picture; Size is a palm's length as a share of its height.
    class HandSpot { public int Id; public double X, Y, Size, Seen; }
    class FaceSpot { public double X, Y, Size, Tilt, Alpha, Turn, Nod; }

    partial class EffectEngine
    {
        readonly Art art = new Art();
        public volatile FaceSpot Face;

        // ---- drawing

        // Puts a picture down: middle, width in pixels, turn, how solid, and how squeezed sideways (for flapping and tumbling).
        void Put(Sprite s, double cx, double cy, double width, double turn = 0, double alpha = 1, double squeeze = 1)
        {
            if (alpha <= 0 || width < 1) return;
            double scale = width / s.W; if (Math.Abs(squeeze) < 0.04) squeeze = 0.04;
            double c = Math.Cos(turn), n = Math.Sin(turn), hw = width / 2 * Math.Abs(squeeze), hh = s.H * scale / 2, ex = Math.Abs(c) * hw + Math.Abs(n) * hh, ey = Math.Abs(n) * hw + Math.Abs(c) * hh;
            int x0 = Math.Max(0, (int)(cx - ex)), x1 = Math.Min(w - 1, (int)(cx + ex) + 1), y0 = Math.Max(0, (int)(cy - ey)), y1 = Math.Min(h - 1, (int)(cy + ey) + 1); if (x1 < x0 || y1 < y0) return;
            int solid = (int)(Math.Min(1, alpha) * 256), ux = (int)(c / scale / squeeze * 65536), uy = (int)(n / scale / squeeze * 65536), vx = (int)(-n / scale * 65536), vy = (int)(c / scale * 65536);
            var into = px; int wide = w, sw = s.W, sh = s.H; var from = s.Px;
            Action<int> line = delegate(int y)
            {
                double dx = x0 + 0.5 - cx, dy = y + 0.5 - cy;
                long u = (long)(((dx * c + dy * n) / scale / squeeze + sw / 2.0 - 0.5) * 65536), v = (long)(((dy * c - dx * n) / scale + sh / 2.0 - 0.5) * 65536);
                Strip(into, y * wide + x0, x1 - x0 + 1, from, sw, sh, u, v, ux, vx, solid);
            };
            if ((long)(x1 - x0) * (y1 - y0) > 30000) Rows.For(y0, y1 + 1, line); else for (int y = y0; y <= y1; y++) line(y);
        }

        // One row of it. Two colours fit in one number, so blending four dots of the drawing takes half the sums.
        const uint Two = 0xFF00FF;
        static unsafe void Strip(byte[] px, int first, int many, int[] from, int sw, int sh, long u, long v, int ux, int vx, int solid)
        {
            fixed (byte* p0 = px) fixed (int* f0 = from)
            {
                uint* f = (uint*)f0; byte* o = p0 + (long)first * 4; uint lastX = (uint)(sw - 1), lastY = (uint)(sh - 1);
                for (; many > 0; many--, o += 4, u += ux, v += vx)
                {
                    int iu = (int)(u >> 16), iv = (int)(v >> 16); uint p, q, r, s;
                    if ((uint)iu < lastX && (uint)iv < lastY) { uint* at = f + iv * sw + iu; p = at[0]; q = at[1]; r = at[sw]; s = at[sw + 1]; }
                    else
                    {
                        if (iu < -1 || iv < -1 || iu >= sw || iv >= sh) continue;
                        bool left = iu >= 0, right = iu + 1 < sw; uint* at = f + iv * sw + iu; p = iv >= 0 && left ? at[0] : 0; q = iv >= 0 && right ? at[1] : 0; r = iv + 1 < sh && left ? at[sw] : 0; s = iv + 1 < sh && right ? at[sw + 1] : 0;
                    }
                    if ((p | q | r | s) >> 24 == 0) continue;
                    uint fu = (uint)(u >> 8) & 255, fv = (uint)(v >> 8) & 255, k11 = fu * fv >> 8, k10 = fu - k11, k01 = fv - k11, k00 = 256 - fu - fv + k11;
                    uint ag = (p >> 8 & Two) * k00 + (q >> 8 & Two) * k10 + (r >> 8 & Two) * k01 + (s >> 8 & Two) * k11; if (ag >> 16 < 128) continue;
                    uint rb = (p & Two) * k00 + (q & Two) * k10 + (r & Two) * k01 + (s & Two) * k11; Over(o, rb, ag, solid);
                }
            }
        }
        static unsafe void Over(byte* o, uint rb, uint ag, int solid)
        {
            int keep = 65536 - (int)(ag >> 24) * solid, b = (o[0] * keep >> 16) + ((int)(rb >> 8 & 255) * solid >> 8), g = (o[1] * keep >> 16) + ((int)(ag >> 8 & 255) * solid >> 8), r = (o[2] * keep >> 16) + ((int)(rb >> 24) * solid >> 8);
            o[0] = (byte)(b > 255 ? 255 : b); o[1] = (byte)(g > 255 ? 255 : g); o[2] = (byte)(r > 255 ? 255 : r);
        }

        static void Mix(int p, int k, ref int a, ref int r, ref int g, ref int b) { a += (int)((uint)p >> 24) * k; r += (p >> 16 & 255) * k; g += (p >> 8 & 255) * k; b += (p & 255) * k; }
        static byte Top(int v) { return (byte)(v > 255 ? 255 : v); }

        // A picture as big as the frame.
        unsafe void Cover(Sprite s, double alpha = 1)
        {
            int solid = (int)(alpha * 256);
            Rows.For(0, h, y =>
            {
                fixed (byte* a = px) fixed (int* from = s.Px)
                {
                    byte* q = a + (long)y * w * 4; int many = solid;
                    for (int* at = from + (long)y * w, end = at + w; at < end; at++, q += 4)
                    {
                        int p = *at; if (p == 0) continue;
                        int keep = 65536 - (int)((uint)p >> 24) * many * 257 / 256;
                        q[0] = Top((q[0] * keep >> 16) + ((p & 255) * many >> 8)); q[1] = Top((q[1] * keep >> 16) + ((p >> 8 & 255) * many >> 8)); q[2] = Top((q[2] * keep >> 16) + ((p >> 16 & 255) * many >> 8));
                    }
                }
            });
        }

        // Light that brightens what's behind it, strongest in the middle. "Flat" gives an even disc with a soft edge, like an out-of-focus lamp.
        void Glow(double cx, double cy, double r, int colour, double power, bool flat = false)
        {
            if (power <= 0 || r < 0.5) return;
            int x0 = Math.Max(0, (int)(cx - r)), x1 = Math.Min(w - 1, (int)(cx + r) + 1), y0 = Math.Max(0, (int)(cy - r)), y1 = Math.Min(h - 1, (int)(cy + r) + 1);
            int cr = colour >> 16 & 255, cg = colour >> 8 & 255, cb = colour & 255; float top = (float)(power * 256), over = (float)(1 / (r * r));
            var into = px; int wide = w;
            Action<int> line = delegate(int y) { Shine(into, y * wide + x0, x1 - x0 + 1, (float)(x0 + 0.5 - cx), (float)(y + 0.5 - cy), over, top, cr, cg, cb, flat); };
            if ((long)(x1 - x0) * (y1 - y0) > 30000) Rows.For(y0, y1 + 1, line); else for (int y = y0; y <= y1; y++) line(y);
        }
        static unsafe void Shine(byte[] px, int first, int many, float dx, float dy, float over, float top, int cr, int cg, int cb, bool flat)
        {
            dy *= dy; if (1 - dy * over <= 0) return;
            fixed (byte* p0 = px)
            {
                byte* o = p0 + (long)first * 4;
                for (; many > 0; many--, o += 4, dx++)
                {
                    float f = 1 - (dx * dx + dy) * over; if (f <= 0) { if (dx > 0) return; continue; }
                    f = flat ? Math.Min(1, f * 7) * (1.25f - f * 0.5f) : f * f * f; int k = (int)(f * top); if (k == 0) continue;
                    int b = 255 - o[0], g = 255 - o[1], r = 255 - o[2], tb = b * (cb * k >> 8) / 255, tg = g * (cg * k >> 8) / 255, tr = r * (cr * k >> 8) / 255;
                    o[0] += (byte)(tb > b ? b : tb); o[1] += (byte)(tg > g ? g : tg); o[2] += (byte)(tr > r ? r : tr);
                }
            }
        }

        // Large soft light, worked out on a coarse grid and smoothed. x runs to the picture's width over its height, y to 1; the result is blue, green, red from 0 to 255.
        delegate void Tint(double x, double y, float[] to, int at);
        float[] veil, along;
        unsafe void Veil(int cell, Tint tint)
        {
            int gw = w / cell + 2, gh = h / cell + 2; if (veil == null || veil.Length < gw * gh * 3) veil = new float[gw * gh * 3]; var v = veil;
            Rows.For(0, gh, y => { for (int x = 0; x < gw; x++) tint(x * cell / (double)h, y * cell / (double)h, v, (y * gw + x) * 3); });
            // How far along its square of the grid each pixel is.
            if (along == null || along.Length != cell) { along = new float[cell]; for (int i = 0; i < cell; i++) along[i] = i / (float)cell; } var steps = along; var into = px; int wide = w;
            Rows.For(0, h, y =>
            {
                int gy = y / cell; float fy = (y % cell) / (float)cell;
                fixed (byte* first = into) fixed (float* grid = v, step = steps)
                {
                    float* up = grid + gy * gw * 3, low = up + gw * 3; byte* o = first + (long)y * wide * 4;
                    for (int x = 0; x < wide; x += cell, up += 3, low += 3)
                    {
                        int many = Math.Min(cell, wide - x);
                        for (int c = 0; c < 3; c++)
                        {
                            float p0 = up[c], p1 = up[c + 3], q0 = low[c], q1 = low[c + 3]; if (p0 < 1 && p1 < 1 && q0 < 1 && q1 < 1) continue;   // too dark to show
                            byte* q = o + x * 4 + c;
                            for (int k = 0; k < many; k++, q += 4) { float a = p0 + (p1 - p0) * step[k], b = q0 + (q1 - q0) * step[k]; int light = (int)(a + (b - a) * fy); if (light <= 0) continue; if (light > 255) light = 255; *q = (byte)(*q + (255 - *q) * light / 255); }
                        }
                    }
                }
            });
        }

        // Smooth, wandering values from 0 to 1.
        static double Drift(double x, double y, double t) { return 0.5 + 0.25 * (Math.Sin(x * 1.7 + t) + Math.Sin(y * 2.3 - t * 0.8 + 1.7) * 0.6 + Math.Sin((x + y) * 1.1 + t * 0.6) * 0.4); }

        unsafe void Darken(double by) { int k = (int)((1 - by) * 256); Rows.For(0, h, y => { fixed (byte* a = px) for (byte* p = a + (long)y * w * 4, end = p + w * 4; p < end; p++) *p = (byte)(*p * k >> 8); }); }

        // Things that fall, drift and come round again. Calls draw with number, x, y (in pixels) and depth (0 far, 1 near).
        void Falling(int seed, int count, double t, double slow, double quick, double sway, Action<int, double, double, double> draw)
        {
            for (int i = 0; i < count; i++)
            {
                double depth = i / (double)count, speed = slow + (quick - slow) * depth, trip = Rand(seed, i, 1) + t * speed / 1.3; int turn = (int)Math.Floor(trip);
                double x = Rand(seed + turn, i, 2) * 1.2 - 0.1 + Math.Sin(t * (0.6 + Rand(seed, i, 3) * 0.7) + i) * sway;
                draw(i, x * w, ((trip - turn) * 1.3 - 0.15) * h, depth);
            }
        }

        // ---- Christmas

        static readonly int[] festive = { 0xFF3B30, 0xFFC03A, 0x35C46A, 0x3F9BFF, 0xE85BD8 };

        void Snow(double t)
        {
            Falling(1, 150, t, 0.06, 0.24, 0.025, delegate(int i, double x, double y, double depth)
            {
                double size = h * (0.008 + depth * depth * 0.034);
                if (depth < 0.55) Disc(x, y, Math.Max(0.8, size * 0.3), 0xFFFFFF, 0.5 + depth * 0.5);
                else if (i % 3 == 0) Put(art.Get("flake", size * 1.25), x, y, size * 1.25, t * (0.3 + Rand(1, i, 5)) + i, 0.92);
                else Glow(x, y, size * 0.62, 0xFFFFFF, 1.15);
            });
        }

        void ChristmasLights(double t)
        {
            const int count = 27; double loops = 3, top = 0.012, deep = 0.075, thick = Math.Max(1, h / 420.0);
            for (int x = 0; x < w; x++) { double y = Art.Sag(x / (double)w, loops, top, deep) * h; for (int k = -(int)thick - 1; k <= thick + 1; k++) Dot(x, (int)y + k, 0x12301F, Math.Min(1, thick + 0.5 - Math.Abs(k + (int)y - y))); }
            for (int i = 0; i < count; i++)
            {
                double x = (i + 0.5) / count, y = Art.Sag(x, loops, top, deep) * h, size = h * 0.021, on = 0.5 + 0.5 * Math.Sin(t * 1.7 + i * 2 * Math.PI / 3), lean = Math.Cos(x * loops % 1.0 * Math.PI) * 0.35 + Math.Sin(t * 0.9 + i) * 0.05; int colour = festive[i % festive.Length];
                double bx = x * w - Math.Sin(lean) * size * 0.75, by = y + Math.Cos(lean) * size * 0.75;
                Glow(bx, by + size * 0.25, size * 4.2, colour, 0.18 + on * 0.62);
                Put(art.Get("bulb:" + colour.ToString("X6"), size), bx, by, size, lean); Glow(bx, by + size * 0.25, size * 0.75, 0xFFFFFF, 0.15 + on * 0.6);
            }
        }

        void Garland(double t)
        {
            Cover(art.Garland(w, h));
            for (int i = 0; i < 44; i++)
            {
                double x = (i + 0.5) / 44, y = Art.Sag(x, 3, 0.012, 0.085) * h + (Rand(8, i, 1) - 0.5) * h * 0.034, on = 0.5 + 0.5 * Math.Sin(t * (0.9 + Rand(8, i, 2)) + i * 1.9);
                Glow(x * w, y, h * 0.024, 0xFFC766, 0.25 + on * 0.6); Glow(x * w, y, h * 0.005, 0xFFF6DC, 0.6 + on * 0.6);
            }
        }

        void Baubles(double t)
        {
            int[] colours = { 0xC81E32, 0xE0B040, 0x1F8A4C, 0xC9D3DE, 0x2E6FD0 };
            for (int i = 0; i < 9; i++)
            {
                double x = (i + 0.5) / 9 * w, drop = h * (0.06 + Rand(21, i, 1) * 0.17), size = h * (0.062 + Rand(21, i, 2) * 0.034), swing = Math.Sin(t * (0.8 + Rand(21, i, 3) * 0.5) + i * 1.3) * 0.07;
                double ex = x + Math.Sin(swing) * drop, ey = Math.Cos(swing) * drop; int steps = (int)drop;
                for (int k = 0; k <= steps; k++) { double f = k / (double)steps; Disc(x + (ex - x) * f, ey * f, Math.Max(0.6, h / 1100.0), 0xE8C46A, 0.8); }
                Put(art.Get("bauble:" + colours[i % 5].ToString("X6"), size), ex + Math.Sin(swing) * size * 0.55, ey + size * 0.55, size, -swing);
                Sparkle(ex - size * 0.2, ey + size * 0.42, size * 0.42, 0xFFFFFF, Math.Pow(Math.Max(0, Math.Sin(t * 0.9 + i * 2.1)), 6));
            }
        }

        // Crosses the sky, rests, and comes back.
        void Sleigh(double t)
        {
            double trip = (t + 1.5) % 16 / 11; if (trip > 1) return;
            double size = h * 0.62, x = (trip * 1.0) * (w + size * 1.5) - size * 0.6, y = h * (0.17 - Math.Sin(trip * Math.PI) * 0.045) + Math.Sin(t * 1.9) * h * 0.007, lean = -Math.Cos(trip * Math.PI) * 0.09;
            for (int i = 0; i < 90; i++)
            {
                double age = (Rand(31, i, 1) + t * 0.42) % 1.0, back = age * h * 0.62, tx = x - size * 0.45 - back + Rand(31, i, 2) * h * 0.03, ty = y + h * 0.03 + (Rand(31, i, 3) - 0.5) * h * (0.03 + age * 0.09) + age * age * h * 0.06;
                Glow(tx, ty, h * (0.004 + Rand(31, i, 4) * 0.012), i % 3 == 0 ? 0xFFFFFF : 0xFFD27A, (1 - age) * (0.7 + 0.5 * Math.Sin(t * 5 + i)));
            }
            for (int i = 0; i < 5; i++) Glow(x + (i - 2) * size * 0.2, y, h * 0.13, 0xBFD4F2, 0.34);
            Put(art.Get("sleigh", size), x, y, size, lean);
        }

        void Frost(double t)
        {
            Cover(art.Frost(w, h));
            for (int i = 0; i < 26; i++)
            {
                double a = Rand(41, i, 1), b = Rand(41, i, 2) * 0.13; bool side = i % 2 == 0; double x = side ? (i % 4 == 0 ? b * 0.6 : 1 - b * 0.6) : a, y = side ? a : (i % 4 == 1 ? b : 1 - b);
                Sparkle(x * w, y * h, h * 0.022, 0xFFFFFF, Math.Pow(Math.Max(0, Math.Sin(t * (0.6 + a * 0.7) + i * 2.4)), 5));
            }
        }

        // The detector's box runs from the brow to the chin and is about as wide as the head.
        bool Head(out double x, out double y, out double size, out double alpha)
        {
            var f = Face; x = y = size = alpha = 0; if (f == null || f.Alpha <= 0) return false;
            x = f.X * w; y = f.Y * h; size = f.Size * w; alpha = f.Alpha; return true;
        }
        // The head, or the usual place when nobody can be seen, moving smoothly from one to the other.
        void Around(double height, out double x, out double y, out double size)
        {
            double a; if (!Head(out x, out y, out size, out a)) { x = w / 2.0; y = h * height; size = h * 0.3; return; }
            x = w / 2.0 + (x - w / 2.0) * a; y = h * height + (y - h * height) * a; size = h * 0.3 + (size - h * 0.3) * a;
        }
        // ---- nature

        void Rain(double t)
        {
            Darken(0.12);
            Falling(51, 260, t, 0.9, 2.1, 0, delegate(int i, double x, double y, double depth)
            {
                double length = h * (0.025 + depth * 0.075), thick = Math.Max(0.6, h / 720.0 * (0.4 + depth * 0.9)); int steps = (int)(length / Math.Max(1, thick));
                for (int k = 0; k < steps; k++) { double f = k / (double)steps; Disc(x - f * length * 0.12, y + f * length, thick * 0.7, 0xDCEBFA, (0.16 + depth * 0.3) * f); }
            });
            for (int i = 0; i < 46; i++)
            {
                double beat = t * (1.2 + Rand(52, i, 1)) + Rand(52, i, 2), age = beat % 1.0; int hit = (int)beat; double x = Rand(53 + hit, i, 1) * w, y = h * (0.9 + Rand(53 + hit, i, 2) * 0.1), r = age * h * 0.022;
                Shape(x, y, r + 2, 0xE4F1FF, (1 - age) * 0.5, (dx, dy) => Math.Max(0.7, h / 900.0) - Math.Abs(Math.Sqrt(dx * dx + dy * dy * 9) - r));
            }
        }

        void Leaves(double t)
        {
            int[] colours = { 0xD9541E, 0xE8932A, 0xB7351F, 0xE2B33B, 0x9A5A24 };
            Falling(61, 46, t, 0.07, 0.17, 0.06, delegate(int i, double x, double y, double depth) { double s = h * (0.026 + depth * 0.05); Put(art.Get("leaf:" + colours[i % 5].ToString("X6"), s), x, y, s, Math.Sin(t * 0.9 + i) * 1.1 + i, 0.96, Math.Cos(t * (0.8 + Rand(61, i, 6)) + i * 2)); });
        }

        void Blossom(double t)
        {
            Falling(71, 75, t, 0.06, 0.15, 0.07, delegate(int i, double x, double y, double depth) { double s = h * (0.014 + depth * 0.027); Put(art.Get(i % 3 == 0 ? "petal:FFB7CF" : "petal:F78FB3", s), x, y, s, t * (0.5 + Rand(71, i, 6)) + i, 0.94, 0.35 + 0.65 * Math.Cos(t * 1.4 + i * 3)); });
        }

        void Butterflies(double t)
        {
            int[] colours = { 0x3F8CFF, 0xFF8A3D, 0xB45BFF, 0xFFCF3D, 0x2EC4B6 };
            for (int i = 0; i < 11; i++)
            {
                double k = t * (0.13 + Rand(81, i, 1) * 0.09) + i * 1.7, x = 0.5 + 0.55 * Math.Sin(k * 1.3 + i) + 0.05 * Math.Sin(t * 1.6 + i), y = 0.48 + 0.42 * Math.Sin(k * 1.9 + i * 2.3) + 0.03 * Math.Sin(t * 2.7 + i), way = Math.Cos(k * 1.3 + i);
                double s = h * (0.055 + Rand(81, i, 2) * 0.05), flap = Math.Abs(Math.Cos(t * (6 + Rand(81, i, 3) * 3) + i)); Put(art.Get("butterfly:" + colours[i % 5].ToString("X6"), s), x * w, y * h, s, way * 0.5, 0.97, 0.22 + 0.78 * flap);
            }
        }

        void Fireflies(double t)
        {
            Darken(0.18);
            for (int i = 0; i < 48; i++)
            {
                double k = t * (0.12 + Rand(91, i, 1) * 0.16) + i * 2.4, x = Rand(91, i, 2) + 0.09 * Math.Sin(k * 2.1) + 0.05 * Math.Sin(k * 3.7 + i), y = Rand(91, i, 3) + 0.08 * Math.Cos(k * 1.7 + i), on = Math.Pow(0.5 + 0.5 * Math.Sin(t * (0.8 + Rand(91, i, 4)) + i * 1.3), 2), r = h * (0.012 + Rand(91, i, 5) * 0.022);
                Glow(x * w, y * h, r * 2.2, 0xD8F25A, on * 0.75); Glow(x * w, y * h, r * 0.5, 0xFFFFE0, on * 1.3);
            }
        }

        void Underwater(double t)
        {
            // Everything turns blue-green, red most of all, as it does under water.
            Rows.For(0, h, y => { int r = 150 - 60 * y / h; for (int i = y * w * 4, end = i + w * 4; i < end; i += 4) { px[i] = (byte)(px[i] * 7 / 8 + 26); px[i + 1] = (byte)(px[i + 1] * 7 / 8 + 14); px[i + 2] = (byte)(px[i + 2] * r >> 8); } });
            Veil(4, delegate(double x, double y, float[] to, int at)
            {
                // Bright lines where several slow waves meet.
                double u = x * 7, v = y * 7, c = 0; for (int n = 0; n < 3; n++) { double a = u + Quick.Sin(v * (1 + n * 0.45) + t * (0.7 + n * 0.2) + n * 2), b = v + Quick.Cos(u * (1 + n * 0.4) - t * (0.6 + n * 0.17) + n); c += Math.Abs(Quick.Sin(a) + Quick.Sin(b)); u = a; v = b; }
                double dim = Math.Max(0, 1 - c / 3.1), light = dim * dim * dim * (1.15 - y * 0.7), ray = Math.Max(0, Math.Sin(x * 5 + y * 1.6 + Math.Sin(t * 0.3) * 1.5)) * (1 - y) * 0.2; light = light * 0.95 + ray;
                to[at] = (float)(light * 230); to[at + 1] = (float)(light * 245); to[at + 2] = (float)(light * 170);
            });
            for (int i = 0; i < 34; i++)
            {
                double up = (Rand(101, i, 1) + t * (0.09 + Rand(101, i, 2) * 0.1)) % 1.0, r = h * (0.005 + Rand(101, i, 3) * 0.017), x = (Rand(101, i, 4) + Math.Sin(t * 1.5 + i) * 0.012) * w, y = (1.08 - up * 1.16) * h;
                Disc(x, y, r, 0xCFF3FF, 0.16); Shape(x, y, r + 1, 0xF0FDFF, 0.75, (dx, dy) => Math.Max(0.8, r * 0.12) - Math.Abs(Math.Sqrt(dx * dx + dy * dy) - r * 0.92)); Disc(x - r * 0.35, y - r * 0.4, r * 0.2, 0xFFFFFF, 0.9);
            }
        }

        void Aurora(double t)
        {
            Darken(0.22);
            Veil(8, delegate(double x, double y, float[] to, int at)
            {
                double b = 0, g = 0, r = 0;
                for (int n = 0; n < 3; n++)
                {
                    double foot = 0.34 + n * 0.09 + 0.07 * Math.Sin(x * (1.9 + n * 0.6) + t * (0.22 + n * 0.07) + n * 2) + 0.03 * Math.Sin(x * 5.3 - t * 0.4 + n), up = foot - y; if (up < -0.05) continue;
                    double body = up < 0 ? 1 + up / 0.05 : Math.Exp(-up * 5.2), folds = 0.55 + 0.45 * Math.Sin(x * (17 + n * 6) + Math.Sin(x * 6 + t * 0.5) * 2.2 + t * (0.5 + n * 0.2)), k = body * folds * (0.62 + 0.38 * Math.Sin(x * 1.3 - t * 0.27 + n)), high = Math.Min(1, Math.Max(0, up * 3.2));
                    g += k * (1 - high * 0.75) * 215; b += k * (0.45 + high * 0.6) * 190; r += k * high * 180;
                }
                to[at] = (float)b; to[at + 1] = (float)g; to[at + 2] = (float)r;
            });
            for (int i = 0; i < 60; i++) Glow(Rand(111, i, 1) * w, Rand(111, i, 2) * h * 0.5, h * (0.002 + Rand(111, i, 3) * 0.004), 0xFFFFFF, 0.4 + 0.5 * Math.Sin(t * (0.7 + Rand(111, i, 4)) + i));
        }

        void Fog(double t)
        {
            Veil(10, delegate(double x, double y, float[] to, int at)
            {
                double n = Drift(x * 2.2 - t * 0.16, y * 3, t * 0.12) * 0.55 + Drift(x * 5.1 - t * 0.3 + 4, y * 6.3 + 2, t * 0.2) * 0.3 + Drift(x * 11 - t * 0.45, y * 13, t * 0.3) * 0.15, k = Math.Max(0, n - 0.22) * (0.2 + y * y * 1.25) * 290;
                to[at] = (float)k; to[at + 1] = (float)(k * 0.97); to[at + 2] = (float)(k * 0.93);
            });
        }

        // ---- light

        // A four-pointed glint.
        void Sparkle(double x, double y, double r, int colour, double power)
        {
            if (power < 0.02) return; Glow(x, y, r * 0.55, colour, power * 0.9);
            for (int k = 0, n = Math.Max(3, (int)r); k <= n; k++) { double f = 1 - k / (double)n, d = r * k / n, thick = Math.Max(0.55, r * 0.055 * f); foreach (int s in new[] { -1, 1 }) { Disc(x + d * s, y, thick, 0xFFFFFF, power * f * f); Disc(x, y + d * s, thick, 0xFFFFFF, power * f * f); } }
        }

        void Bokeh(double t)
        {
            int[] colours = { 0xFFB25C, 0xFF7E6B, 0xFFD98A, 0x7CC4FF, 0xC48BFF };
            for (int i = 0; i < 26; i++)
            {
                double x = Rand(121, i, 1) + 0.05 * Math.Sin(t * 0.21 + i), y = (Rand(121, i, 2) - t * (0.008 + Rand(121, i, 3) * 0.014)) % 1.0; if (y < 0) y += 1; y = y * 1.3 - 0.15;
                // Kept faint in the middle, where the person is.
                double middle = Math.Min(1, Math.Abs(x - 0.5) * 3.2 + 0.15); Glow(x * w, y * h, h * (0.03 + Rand(121, i, 4) * 0.075), colours[i % 5], (0.22 + 0.16 * Math.Sin(t * 0.7 + i * 2)) * middle * 1.5, true);
            }
        }

        void Sparkles(double t)
        {
            for (int i = 0; i < 38; i++)
            {
                double beat = t * (0.35 + Rand(131, i, 1) * 0.35) + Rand(131, i, 2), age = beat % 1.0; int n = (int)beat;
                Sparkle(Rand(132 + n, i, 1) * w, Rand(132 + n, i, 2) * h, h * (0.014 + Rand(132 + n, i, 3) * 0.032), i % 2 == 0 ? 0xFFE6A8 : 0xDDEBFF, Math.Pow(Math.Sin(age * Math.PI), 2));
            }
        }

        void Embers(double t)
        {
            Veil(16, delegate(double x, double y, float[] to, int at) { double k = Math.Pow(Math.Max(0, y - 0.45) / 0.55, 2) * (0.75 + 0.25 * Drift(x * 4, y * 3, t * 1.4)); to[at] = (float)(k * 14); to[at + 1] = (float)(k * 72); to[at + 2] = (float)(k * 165); });
            for (int i = 0; i < 95; i++)
            {
                double up = (Rand(141, i, 1) + t * (0.09 + Rand(141, i, 2) * 0.17)) % 1.0, x = Rand(141, i, 3) + 0.045 * Math.Sin(t * (0.8 + Rand(141, i, 4)) + i) + up * 0.05, y = 1.05 - up * 1.05, k = Math.Pow(1 - up, 0.8) * (0.7 + 0.3 * Math.Sin(t * 4 + i * 3)), r = h * (0.004 + Rand(141, i, 5) * 0.007);
                Glow(x * w, y * h, r * 3, 0xFF6A1A, k * 0.8); Glow(x * w, y * h, r, 0xFFE0A0, k * 1.5);
            }
        }

        void Leaks(double t)
        {
            Veil(16, delegate(double x, double y, float[] to, int at)
            {
                double wide = w / (double)h, left = Math.Exp(-Math.Pow((x - 0.05 - 0.13 * Math.Sin(t * 0.23)) * 2.6 + (y - 0.5) * 0.7, 2) * 2.2) * (0.65 + 0.35 * Math.Sin(t * 0.41 + y * 2)), right = Math.Exp(-Math.Pow((wide - x + 0.05 - 0.15 * Math.Sin(t * 0.19 + 2)) * 2.2 - (y - 0.4) * 0.8, 2) * 2) * (0.65 + 0.35 * Math.Sin(t * 0.33 + 1 + y * 3));
                to[at] = (float)(left * 40 + right * 95); to[at + 1] = (float)(left * 105 + right * 48); to[at + 2] = (float)(left * 235 + right * 215);
            });
        }

        void Disco(double t)
        {
            Darken(0.3); double wide = w / (double)h;
            for (int i = 0; i < 46; i++)
            {
                // Spots from a slowly turning mirror ball, stretched as they reach the sides.
                double a = i * 2.39996 + t * 0.32, ring = 0.16 + 0.75 * Math.Sqrt((i + 0.5) / 46), x = wide / 2 + Math.Cos(a) * ring * wide * 0.62, y = 0.42 + Math.Sin(a) * ring * 0.68; Glow(x * h, y * h, h * (0.028 + ring * 0.05), party[i % party.Length], 0.72, true);
            }
            for (int i = 0; i < 3; i++) { double x = wide * (0.5 + 0.42 * Math.Sin(t * 0.5 + i * 2.1)), y = 0.5 + 0.35 * Math.Cos(t * 0.37 + i * 1.7); Glow(x * h, y * h, h * 0.5, party[(i * 2 + 1) % 6], 0.36); }
        }

        void NeonFrame(double t)
        {
            double inset = h * 0.035, round = h * 0.06, line = h * 0.0042, soft = h * 0.05;
            Rows.For(0, h, y =>
            {
                double ey = Math.Min(y, h - 1 - y); bool all = ey < inset + round + soft;
                for (int x = 0, i = y * w * 4; x < w; x++, i += 4)
                {
                    double ex = Math.Min(x, w - 1 - x); if (!all && ex > inset + round + soft) { int jump = w - 2 * x; if (jump > 1) { x += jump - 1; i += (jump - 1) * 4; } continue; }
                    double qx = inset + round - ex, qy = inset + round - ey, d = (qx > 0 && qy > 0 ? Math.Sqrt(qx * qx + qy * qy) : Math.Max(qx, qy)) - round, away = Math.Abs(d); if (away > soft) continue;
                    double p = Math.Atan2(y - h / 2.0, x - w / 2.0) + t * 0.7, near = 1 - away / soft, g = near * near * near * 0.75, core = Math.Min(1, Math.Max(0, line - away + 0.5));
                    double r0 = 0.5 + 0.5 * Quick.Sin(p), g0 = 0.35 + 0.35 * Quick.Sin(p + 2.4), b0 = 0.75 + 0.25 * Quick.Sin(p + 4);
                    px[i] = Top((int)(px[i] + (255 - px[i]) * Math.Min(1, b0 * g + core))); px[i + 1] = Top((int)(px[i + 1] + (255 - px[i + 1]) * Math.Min(1, g0 * g + core * 0.9))); px[i + 2] = Top((int)(px[i + 2] + (255 - px[i + 2]) * Math.Min(1, r0 * g + core * 0.95)));
                }
            });
        }

        void Starfield(double t)
        {
            Darken(0.35);
            for (int i = 0; i < 240; i++)
            {
                double trip = Rand(151, i, 1) + t * 0.13, near = trip % 1.0; int n = (int)trip; double a = Rand(152 + n, i, 1) * Math.PI * 2, far = 0.12 + Rand(152 + n, i, 2) * 0.9;
                for (int k = 0; k < 4; k++) { double z = 1.02 - (near - k * 0.006), d = far * 0.22 / Math.Max(0.02, z); Glow(w / 2.0 + Math.Cos(a) * d * h, h / 2.0 + Math.Sin(a) * d * h, h * (0.0022 + near * near * 0.007), i % 5 == 0 ? 0xBBD6FF : 0xFFFFFF, Math.Min(1, near * 3) * (1.2 - k * 0.3)); }
            }
        }

        // ---- fun

        void FloatingHearts(double t)
        {
            string[] kinds = { "heart:E63956", "heart:FF8FA3", "heart:FF5D8F" };
            for (int i = 0; i < 26; i++) { double up = (Rand(161, i, 1) + t * (0.05 + Rand(161, i, 2) * 0.07)) % 1.0, s = h * (0.022 + Rand(161, i, 3) * 0.045), x = Rand(161, i, 4) + 0.03 * Math.Sin(t * 1.1 + i); Put(art.Get(kinds[i % 3], s), x * w, (1.08 - up * 1.18) * h, s, Math.Sin(t * 0.9 + i) * 0.25, Math.Min(1, (1 - up) * 2.5) * 0.92); }
        }

        void Notes(double t)
        {
            int[] colours = { 0xFFFFFF, 0x7CC4FF, 0xFFD166, 0xFF8FA3, 0xA0E8AF };
            for (int i = 0; i < 22; i++) { double up = (Rand(171, i, 1) + t * (0.06 + Rand(171, i, 2) * 0.07)) % 1.0, s = h * (0.032 + Rand(171, i, 3) * 0.035), side = i % 2 == 0 ? 0.13 : 0.87, x = side + (Rand(171, i, 4) - 0.5) * 0.24 + 0.03 * Math.Sin(t * 1.4 + i); Put(art.Get("note:" + colours[i % 5].ToString("X6"), s), x * w, (1.08 - up * 1.18) * h, s, Math.Sin(t * 1.7 + i) * 0.3, Math.Sin(up * Math.PI) * 0.95); }
        }

        void CodeRain(double t)
        {
            Rows.For(0, h, y => { for (int i = y * w * 4, end = i + w * 4; i < end; i += 4) { int g = (px[i] * 29 + px[i + 1] * 150 + px[i + 2] * 77) >> 8; px[i] = (byte)(g * 60 >> 8); px[i + 1] = (byte)(g * 120 >> 8); px[i + 2] = (byte)(g * 45 >> 8); } });
            int cell = Math.Max(4, h / 34), rows = h / cell + 1, columns = w / cell + 1; var signs = new Sprite[Art.Signs]; for (int i = 0; i < signs.Length; i++) signs[i] = art.Sign(i, cell);
            Rows.For(0, columns, c =>
            {
                double speed = 5 + Rand(181, c, 1) * 9; int length = 8 + (int)(Rand(181, c, 2) * 16), gap = rows + length + (int)(Rand(181, c, 3) * 14); int head = (int)(t * speed + Rand(181, c, 4) * gap) % gap;
                for (int k = 0; k < length; k++)
                {
                    int row = head - k; if (row < 0 || row >= rows) continue;
                    var s = signs[(int)(Rand(182 + (int)(t * 1.5 + row * 0.37), c, row) * signs.Length) % signs.Length]; int fade = k == 0 ? 256 : 235 * (length - k) / length, cr = k == 0 ? 225 : 40, cg = 255, cb = k == 0 ? 225 : 90;
                    for (int y = 0; y < cell && row * cell + y < h; y++) for (int x = 0; x < cell && c * cell + x < w; x++) { int a = (int)((uint)s.Px[y * cell + x] >> 24) * fade >> 8; if (a == 0) continue; int i = ((row * cell + y) * w + c * cell + x) * 4; px[i] = (byte)(px[i] + (cb - px[i]) * a / 255); px[i + 1] = (byte)(px[i + 1] + (cg - px[i + 1]) * a / 255); px[i + 2] = (byte)(px[i + 2] + (cr - px[i + 2]) * a / 255); }
                }
            });
        }

        // ---- picture styles

        static int Grey(byte[] p, int i) { return (p[i] * 29 + p[i + 1] * 150 + p[i + 2] * 77) >> 8; }

        // Colours looked up by brightness, from evenly spaced stops.
        static int[] Ramp(params int[] stops)
        {
            var o = new int[256];
            for (int i = 0; i < 256; i++) { double at = i / 255.0 * (stops.Length - 1); int k = Math.Min(stops.Length - 2, (int)at); double f = at - k; foreach (int s in new[] { 0, 8, 16 }) { int a = stops[k] >> s & 255, b = stops[k + 1] >> s & 255; o[i] |= (int)(a + (b - a) * f) << s; } }
            return o;
        }
        static readonly int[] heat = Ramp(0x06051F, 0x2A0A66, 0x8A1383, 0xD8343F, 0xF98A1C, 0xFFD84A, 0xFFFFE8), holo = Ramp(0x020A1C, 0x0B3C78, 0x1E9BD8, 0x7DE6FF, 0xE6FDFF), night = Ramp(0x000A02, 0x0A4A18, 0x2FBF45, 0x9BFF9E, 0xEFFFEA);

        void Recolour(int[] ramp, double gain) { int k = (int)(gain * 256); Rows.For(0, h, y => { for (int i = y * w * 4, end = i + w * 4; i < end; i += 4) { int c = ramp[Math.Min(255, Grey(px, i) * k >> 8)]; px[i] = (byte)c; px[i + 1] = (byte)(c >> 8); px[i + 2] = (byte)(c >> 16); } }); }

        void Thermal(double t) { Recolour(heat, 1.08); }

        void NightVision(double t)
        {
            Recolour(night, 1.35); uint now = (uint)(t * 24) * 2654435761; double rx = w * 0.5, ry = h * 0.5, reach = h * 0.66;
            Rows.For(0, h, y =>
            {
                uint noise = now ^ (uint)(y + 1) * 1664525; double dy = y - ry; int line = y / Math.Max(1, h / 360) % 2 == 0 ? 256 : 226;
                for (int x = 0, i = y * w * 4; x < w; x++, i += 4)
                {
                    noise ^= noise << 13; noise ^= noise >> 17; noise ^= noise << 5; double dx = x - rx, d = Math.Sqrt(dx * dx * 0.55 + dy * dy) / reach; int k = (int)(line * Math.Min(1, Math.Max(0, (1.08 - d) * 4))), n = (int)(noise & 31) - 15;
                    for (int c = 0; c < 3; c++) { int v = (px[i + c] + n) * k >> 8; px[i + c] = (byte)(v < 0 ? 0 : v > 255 ? 255 : v); }
                }
            });
        }

        void Hologram(double t)
        {
            Buffer.BlockCopy(px, 0, copy, 0, px.Length); int split = Math.Max(1, w / 260), line = Math.Max(2, h / 240); double sweep = t * 0.17 % 1.3 - 0.15;
            Rows.For(0, h, y =>
            {
                double near = Math.Max(0, 1 - Math.Abs(y / (double)h - sweep) * 9); int slip = (int)(Math.Sin(y * 0.02 + t * 2) * split * 0.8 + near * split * 3), k = (y / line % 2 == 0 ? 256 : 172) + (int)(near * 90);
                for (int x = 0, i = y * w * 4; x < w; x++, i += 4)
                {
                    int a = (y * w + Math.Max(0, Math.Min(w - 1, x + slip))) * 4, b = (y * w + Math.Max(0, Math.Min(w - 1, x + slip + split * 2))) * 4, ga = Grey(copy, a), gb = Grey(copy, b), c = holo[Math.Min(255, ga + Math.Abs(ga - gb) * 2)];
                    px[i] = Top((c & 255) * k >> 8); px[i + 1] = Top((c >> 8 & 255) * k >> 8); px[i + 2] = Top((c >> 16) * k >> 8);
                }
            });
        }

        void Vhs(double t)
        {
            Buffer.BlockCopy(px, 0, copy, 0, px.Length); int step = (int)(t * 15), smear = Math.Max(2, w / 150); double roll = 1.15 - t * 0.09 % 1.3; uint now = (uint)step * 2654435761;
            Rows.For(0, h, y =>
            {
                double v = y / (double)h, near = Math.Max(0, 1 - Math.Abs(v - roll) * 16), foot = Math.Max(0, v - 0.955) * 22; int wob = (int)(Math.Sin(y * 0.013 + t * 1.7) * w / 900.0 + (Rand(step, y / 3, 1) - 0.5) * (near * w * 0.018 + foot * w * 0.05)); uint noise = now ^ (uint)(y + 7) * 1664525;
                for (int x = 0, i = y * w * 4; x < w; x++, i += 4)
                {
                    int m = Math.Max(0, Math.Min(w - 1, x + wob)), l = Math.Max(0, m - smear), l2 = Math.Max(0, m - smear * 2); noise ^= noise << 13; noise ^= noise >> 17; noise ^= noise << 5;
                    int o = (y * w + m) * 4, p = (y * w + l) * 4, q = (y * w + l2) * 4, g = Grey(copy, o), n = (int)(noise & 31) - 15 + ((noise >> 8 & 255) > 252 - near * 40 ? (int)(near * 150) : 0);
                    // The brightness stays put while the colour drags behind it, as on worn tape.
                    int b = g + (copy[p] - Grey(copy, p)) * 5 / 4, gr = g + (copy[p + 1] - Grey(copy, p)) * 9 / 8, r = g + (copy[q + 2] - Grey(copy, q)) * 11 / 8;
                    b = (b * 226 >> 8) + 18 + n; gr = (gr * 226 >> 8) + 12 + n; r = (r * 230 >> 8) + 18 + n; px[i] = (byte)(b < 0 ? 0 : b > 255 ? 255 : b); px[i + 1] = (byte)(gr < 0 ? 0 : gr > 255 ? 255 : gr); px[i + 2] = (byte)(r < 0 ? 0 : r > 255 ? 255 : r);
                }
            });
        }

        unsafe void Sketch(double t)
        {
            int far = Math.Max(1, h / 720), hatch = Math.Max(5, h / 110), wide = w, high = h; var into = px; var light = Greys();
            Rows.Blocks(0, h, (from, until) =>
            {
                fixed (byte* p0 = into, l0 = light)
                    for (int y = from; y < until; y++)
                    {
                        byte* o = p0 + (long)y * wide * 4, l = l0 + (long)y * wide, up = l0 + (long)Math.Max(0, y - far) * wide, low = l0 + (long)Math.Min(high - 1, y + far) * wide; int grain = 0;
                        for (int x = 0; x < wide; x++, o += 4)
                        {
                            int g = l[x], a = l[x < far ? 0 : x - far] - l[x + far < wide ? x + far : wide - 1], b = up[x] - low[x], sa = a >> 31, sb = b >> 31, e = (a ^ sa) - sa + (b ^ sb) - sb, v = 246 - Math.Min(215, Math.Max(0, e - 7) * 6);
                            if (g < 105 && (x + y) % hatch < 1 + hatch / 5) v -= 58; if (g < 62 && (x - y + high * 8) % hatch < 1 + hatch / 5) v -= 58; if ((x & 1) == 0) grain = (int)((Rand(7, x / 2, y / 2) - 0.5) * 12); v -= grain;
                            v = Math.Max(24, Math.Min(252, v)); o[0] = (byte)(v * 236 / 255); o[1] = (byte)(v * 248 / 255); o[2] = (byte)v;
                        }
                    }
            });
        }
        // How light each dot is.
        byte[] greys;
        unsafe byte[] Greys()
        {
            if (greys == null || greys.Length != w * h) greys = new byte[w * h]; var to = greys; var from = px; int wide = w;
            Rows.Blocks(0, h, (a, b) => { fixed (byte* p0 = from, o = to) { uint* p = (uint*)p0; for (int i = a * wide, end = b * wide; i < end; i++) { uint v = p[i]; o[i] = (byte)((v & 255) * 29 + (v >> 8 & 255) * 150 + (v >> 16 & 255) * 77 >> 8); } } }); return to;
        }

        unsafe void ComicDots(double t)
        {
            int cell = Math.Max(4, h / 100), far = Math.Max(1, h / 540), wide = w, high = h; var into = px; var light = Greys();
            // How far a spot is from the middle of its dot depends on the two diagonals it's on, and the dot's size on how light it is. Both are worked out ahead.
            var one = new double[w + h]; var two = new double[w + h]; for (int i = 0; i < w + h; i++) { double a = i * 0.7071 / cell, b = (i - h) * 0.7071 / cell; a -= Math.Floor(a) + 0.5; b -= Math.Floor(b) + 0.5; one[i] = a * a; two[i] = b * b; }
            var dots = new double[256]; var full = new double[256]; for (int g = 0; g < 256; g++) { dots[g] = Math.Sqrt(1 - Math.Min(1, g / 215.0)) * 0.72; double past = dots[g] + 0.51 / (cell * 0.9); full[g] = past * past; } var ladder = new int[1024]; for (int i = 0; i < 1024; i++) { int v = i - 512; ladder[i] = v < 40 ? 0 : v < 110 ? 90 : v < 175 ? 165 : 255; }
            Rows.Blocks(0, h, (from, until) =>
            {
                fixed (byte* p0 = into, l0 = light) fixed (double* first = one, second = two, size = dots, reach = full) fixed (int* steps = ladder)
                    for (int y = from; y < until; y++)
                    {
                        byte* o = p0 + (long)y * wide * 4, l = l0 + (long)y * wide, up = l0 + (long)Math.Max(0, y - far) * wide, low = l0 + (long)Math.Min(high - 1, y + far) * wide; double* da = first + y, db = second + high - y;
                        for (int x = 0; x < wide; x++, o += 4)
                        {
                            int g = l[x], a = l[x < far ? 0 : x - far] - l[x + far < wide ? x + far : wide - 1], b = up[x] - low[x], sa = a >> 31, sb = b >> 31, e = (a ^ sa) - sa + (b ^ sb) - sb; double d = da[x] + db[x], ink = d > reach[g] ? 0 : Math.Min(1, Math.Max(0, (size[g] - Math.Sqrt(d)) * cell * 0.9 + 0.5)); int line = 256 - Math.Min(256, Math.Max(0, e - 46) * 7);
                            // Few colours, each a step brighter than it was.
                            int b0 = steps[g + (o[0] - g) * 9 / 5 + 512], g0 = steps[g + (o[1] - g) * 9 / 5 + 512], r0 = steps[g + (o[2] - g) * 9 / 5 + 512]; if (ink > 0) { double keep = 1 - ink * 0.42; b0 = (int)(b0 * keep); g0 = (int)(g0 * keep); r0 = (int)(r0 * keep); }
                            o[0] = (byte)(b0 * line >> 8); o[1] = (byte)(g0 * line >> 8); o[2] = (byte)(r0 * line >> 8);
                        }
                    }
            });
        }

        void MirrorHalves(double t) { Rows.For(0, h, y => { for (int x = (w + 1) / 2, i = (y * w + x) * 4, o = (y * w + w - 1 - x) * 4; x < w; x++, i += 4, o -= 4) { px[i] = px[o]; px[i + 1] = px[o + 1]; px[i + 2] = px[o + 2]; } }); }

        int[] bulge; int bulgeWidth;
        void Fisheye(double t)
        {
            Buffer.BlockCopy(px, 0, copy, 0, px.Length);
            if (bulge == null || bulgeWidth != w || bulge.Length != w * h)
            {
                var map = new int[w * h]; double reach = h * 0.62;
                Rows.For(0, h, y => { for (int x = 0; x < w; x++) { double dx = (x - w / 2.0) / reach, dy = (y - h / 2.0) / reach, d = Math.Min(1, Math.Sqrt(dx * dx + dy * dy)), k = 0.45 + 0.55 * d * d; map[y * w + x] = Math.Max(0, Math.Min(h - 1, (int)(h / 2.0 + dy * k * reach))) * w + Math.Max(0, Math.Min(w - 1, (int)(w / 2.0 + dx * k * reach))); } });
                bulge = map; bulgeWidth = w;
            }
            Rows.For(0, h, y => { for (int n = y * w, i = n * 4, end = n + w; n < end; n++, i += 4) { int s = bulge[n] * 4; px[i] = copy[s]; px[i + 1] = copy[s + 1]; px[i + 2] = copy[s + 2]; } });
        }

        // ---- more that play once

        double Fade(double age, double quick = 2) { return Math.Min(1, (BurstLength - age) * quick); }

        void Snowball(int seed, double age)
        {
            double x = (0.42 + Rand(seed, 0, 1) * 0.16) * w, y = (0.4 + Rand(seed, 0, 2) * 0.12) * h, fly = 0.55;
            if (age < fly) { double f = age / fly, s = h * (0.03 + f * f * 0.5); Put(art.Get("splat", s), x, y + Math.Pow(1 - f, 2) * h * 0.5, s, age * 9); return; }
            double after = age - fly, slide = after * after * h * 0.012, size = h * 0.95 * (0.86 + 0.14 * Math.Min(1, after * 12));
            Put(art.Get("splat", size), x, y + slide, size, seed, Fade(age, 1.1));
            for (int i = 0; i < 46; i++) { double a = Rand(seed, i, 3) * 6.283, v = 0.35 + Rand(seed, i, 4) * 0.8; Disc(x + Math.Cos(a) * v * after * h, y + (Math.Sin(a) * v * after + after * after * 0.9) * h, h * (0.004 + Rand(seed, i, 5) * 0.012), 0xFFFFFF, Math.Max(0, 1 - after * 0.7)); }
            for (int i = 0; i < 7; i++) { double drip = Math.Max(0, after - 0.3) * (0.03 + Rand(seed, i, 6) * 0.07) * h, dx = x + (Rand(seed, i, 7) - 0.5) * h * 0.42; for (double k = 0; k < drip; k += Math.Max(1, h / 300.0)) Disc(dx, y + slide + h * 0.16 + k, h * 0.007, 0xF3F8FF, 0.85 * Fade(age, 1.1)); }
        }

        void Gifts(int seed, double age)
        {
            for (int i = 0; i < 20; i++)
            {
                double t = age - Rand(seed, i, 0) * 1.5; if (t < 0) continue;
                double s = h * (0.06 + Rand(seed, i, 1) * 0.055), floor = 1 - s / h * 0.45 + 0.01, y = -0.1 + 0.95 * t * t, hit = Math.Sqrt((floor + 0.1) / 0.95), turn = (Rand(seed, i, 3) - 0.5) * 3 * Math.Min(t, hit); if (t > hit) { double b = (t - hit) / 0.42; y = b < 1 ? floor - 0.14 * 4 * b * (1 - b) : floor; turn *= Math.Max(0, 1 - b); }
                Put(art.Get("gift:" + festive[i % 5].ToString("X6"), s), (0.04 + 0.92 * ((i + Rand(seed, i, 2)) / 20)) * w, y * h, s, turn, Fade(age));
            }
        }

        void ShootingStars(int seed, double age)
        {
            for (int i = 0; i < 9; i++)
            {
                double t = (age - i * 0.36) / 1.1; if (t < 0 || t > 1.25) continue; double x0 = 0.05 + Rand(seed, i, 1) * 0.65, y0 = -0.05 + Rand(seed, i, 2) * 0.35, x = (x0 + t * 0.5) * w, y = y0 * h + t * 0.27 * w, k = Math.Sin(Math.Min(1, t / 1.25) * Math.PI);
                for (int n = 0; n < 60; n++) { double f = n / 60.0; Glow(x - f * 0.21 * w, y - f * 0.113 * w, h * 0.012 * (1 - f) + 1, n < 10 ? 0xFFFFFF : 0xFFD98A, k * (1 - f) * 0.55); }
                double s = h * 0.055; Glow(x, y, s * 1.7, 0xFFE9B0, k * 0.8); Put(art.Get("star", s), x, y, s, age * 2 + i, k);
            }
        }

        void Balloons(int seed, double age)
        {
            for (int i = 0; i < 18; i++) { double t = age - Rand(seed, i, 0) * 1.3; if (t < 0) continue; double s = h * (0.085 + Rand(seed, i, 1) * 0.06), x = (0.03 + 0.94 * ((i * 7 % 18 + Rand(seed, i, 2)) / 18)) * w + Math.Sin(t * 1.3 + i) * h * 0.02; Put(art.Get("balloon:" + party[i % 6].ToString("X6"), s), x, (1.15 - t * (0.34 + Rand(seed, i, 3) * 0.14)) * h, s, Math.Sin(t * 1.5 + i) * 0.09, Fade(age) * 0.96); }
        }

        void Coins(int seed, double age)
        {
            for (int i = 0; i < 46; i++) { double t = age - Rand(seed, i, 0) * 1.9; if (t < 0) continue; double s = h * (0.034 + Rand(seed, i, 1) * 0.026), y = -0.06 + t * 0.16 + t * t * 0.33, flip = Math.Cos(t * (4 + Rand(seed, i, 3) * 4) + i); Put(art.Get("coin", s), Rand(seed, i, 2) * w, y * h, s, 0.2, Fade(age), flip); if (Math.Abs(flip) > 0.97) Sparkle(Rand(seed, i, 2) * w - s * 0.2, y * h - s * 0.2, s * 0.8, 0xFFFFFF, 0.8 * Fade(age)); }
        }

        void Poppers(int seed, double age)
        {
            for (int side = 0; side < 2; side++)
                for (int i = 0; i < 90; i++)
                {
                    double t = age - side * 0.25; if (t < 0) continue; double a = 0.55 + Rand(seed + side, i, 1) * 0.8, v = 0.75 + Rand(seed + side, i, 2) * 0.95, slow = (1 - Math.Exp(-t * 1.6)) / 1.6, x = (side == 0 ? 0 : w) + (side == 0 ? 1 : -1) * Math.Cos(a) * v * slow * h * 1.35, y = h * (1.02 - Math.Sin(a) * v * slow * 1.35 + t * t * 0.055 + t * 0.02);
                    int colour = party[i % 6]; double k = Fade(age);
                    if (i % 5 == 0) for (int n = 0; n < 22; n++) { double f = n / 22.0; Disc(x + Math.Sin(f * 9 + t * 5 + i) * h * 0.011, y + f * h * 0.085, Math.Max(0.8, h * 0.003), colour, k); }   // streamers
                    else { double turn = t * (3 + Rand(seed, i, 3) * 5) + i, c = Math.Cos(turn), n = Math.Sin(turn), p = h / 95.0, q = p * (0.2 + 0.6 * Math.Abs(Math.Sin(t * 6 + i))); Shape(x, y, p * 1.4 + 1, colour, k, (dx, dy) => Math.Min(p - Math.Abs(dx * c + dy * n), q - Math.Abs(dy * c - dx * n))); }
                }
        }

        void RosePetals(int seed, double age)
        {
            for (int i = 0; i < 64; i++) { double t = age - Rand(seed, i, 0) * 1.7; if (t < 0) continue; double s = h * (0.03 + Rand(seed, i, 1) * 0.03), x = Rand(seed, i, 2) + 0.05 * Math.Sin(t * 1.6 + i), y = -0.06 + t * (0.27 + Rand(seed, i, 3) * 0.17); Put(art.Get(i % 2 == 0 ? "petal:B3122E" : "petal:D92546", s), x * w, y * h, s, t * (0.8 + Rand(seed, i, 4)) + i, Fade(age), 0.3 + 0.7 * Math.Cos(t * 1.8 + i)); }
        }

        void Spotlight(int seed, double age)
        {
            double x, y, size; Around(0.45, out x, out y, out size); double k = Math.Min(1, age * 2.5) * Fade(age), sweep = Math.Max(0, 1 - age / 1.2), cx = x + Math.Sin(age * 5) * sweep * w * 0.3, cy = y + size * 0.25, r = Math.Max(size * 1.35, h * 0.3);
            Rows.For(0, h, yy => { for (int xx = 0, i = yy * w * 4; xx < w; xx++, i += 4) { double dx = xx - cx, dy = (yy - cy) * 0.86, d = Math.Sqrt(dx * dx + dy * dy), lit = Math.Min(1, Math.Max(0, (r - d) / (h * 0.07) + 0.5)), beam = yy < cy ? Math.Min(1, Math.Max(0, (r * (0.12 + 0.88 * yy / Math.Max(1, cy)) - Math.Abs(xx - cx * yy / Math.Max(1, cy) - w * 0.5 * (1 - yy / Math.Max(1, cy)))) / (h * 0.06) + 0.5)) * 0.13 : 0; double m = 1 + (0.16 + lit * 0.96 - 1) * k; int add = (int)(beam * 150 * k * (1 - lit)); for (int c = 0; c < 3; c++) px[i + c] = Top((int)(px[i + c] * m) + add); } });
        }
    }
}
