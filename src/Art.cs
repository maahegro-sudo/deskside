// Draws the pictures the effects use (flakes, leaves, hats and so on) with code, at the size they're needed. No image files.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace Deskside
{
    // Colours are stored already multiplied by how solid they are, which blends cleanly at the edges.
    class Sprite { public int W, H; public int[] Px; }

    partial class Art
    {
        readonly Dictionary<string, Sprite> made = new Dictionary<string, Sprite>();

        // A picture at least as sharp as the width asked for, reused for similar widths.
        public Sprite Get(string name, double width)
        {
            int size = (int)Math.Ceiling(Math.Pow(1.25, Math.Ceiling(Math.Log(Math.Max(6, width), 1.25))));
            string key = name + size; Sprite s;
            if (!made.TryGetValue(key, out s)) made[key] = s = Make(name, size);
            return s;
        }

        // A picture as big as the whole frame, drawn once.
        public Sprite Layer(string name, int w, int h, Action<Graphics> draw)
        {
            string key = name + w + "x" + h; Sprite s;
            if (!made.TryGetValue(key, out s)) made[key] = s = Paint(w, h, draw);
            return s;
        }

        static Sprite Paint(int w, int h, Action<Graphics> draw)
        {
            var s = new Sprite { W = w, H = h, Px = new int[w * h] };
            using (var b = new Bitmap(w, h, PixelFormat.Format32bppPArgb))
            {
                using (var g = Graphics.FromImage(b)) { g.SmoothingMode = SmoothingMode.AntiAlias; g.PixelOffsetMode = PixelOffsetMode.HighQuality; g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias; draw(g); }
                var d = b.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb);
                for (int y = 0; y < h; y++) Marshal.Copy(d.Scan0 + y * d.Stride, s.Px, y * w, w);
                b.UnlockBits(d);
            }
            return s;
        }

        // Everything below is drawn on a sheet 100 across; "tall" is how high that sheet is.
        static Sprite Make(string name, int size)
        {
            var part = name.Split(':'); int colour = part.Length > 1 ? Convert.ToInt32(part[1], 16) : 0xFFFFFF;
            double tall = part[0] == "sleigh" ? 26 : part[0] == "hat" ? 82 : part[0] == "antlers" ? 62 : part[0] == "crown" ? 62 : part[0] == "balloon" ? 130 : part[0] == "bulb" ? 170 : part[0] == "bauble" ? 122 : Tall(part[0]);
            return Paint(size, Math.Max(2, (int)Math.Round(size * tall / 100)), delegate(Graphics g) { g.ScaleTransform(size / 100f, size / 100f); Draw(g, part[0], colour); });
        }

        static Color C(int rgb, int alpha = 255) { return Color.FromArgb(alpha, rgb >> 16 & 255, rgb >> 8 & 255, rgb & 255); }
        // Lighter for positive amounts, darker for negative.
        static int Shade(int rgb, double by)
        {
            int to = by > 0 ? 255 : 0; by = Math.Abs(by); int o = 0;
            foreach (int k in new[] { 16, 8, 0 }) { int v = rgb >> k & 255; o |= (int)(v + (to - v) * by) << k; }
            return o;
        }
        static Pen Round(Color c, float width) { return new Pen(c, width) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round }; }
        static void Fill(Graphics g, Color c, params float[] p) { using (var b = new SolidBrush(c)) using (var path = Curve(p)) g.FillPath(b, path); }
        // A closed smooth outline: a start point, then groups of three points per curve.
        static GraphicsPath Curve(float[] p)
        {
            var path = new GraphicsPath(); float x = p[0], y = p[1];
            for (int i = 2; i + 5 < p.Length; i += 6) { path.AddBezier(x, y, p[i], p[i + 1], p[i + 2], p[i + 3], p[i + 4], p[i + 5]); x = p[i + 4]; y = p[i + 5]; }
            path.CloseFigure(); return path;
        }
        static void Ball(Graphics g, float x, float y, float r, int colour)
        {
            using (var path = new GraphicsPath())
            {
                path.AddEllipse(x - r, y - r, r * 2, r * 2);
                using (var b = new PathGradientBrush(path) { CenterPoint = new PointF(x - r * 0.35f, y - r * 0.4f), CenterColor = C(Shade(colour, 0.45)), SurroundColors = new[] { C(Shade(colour, -0.4)) } }) { b.SetSigmaBellShape(1f); g.FillPath(b, path); }
            }
            using (var b = new SolidBrush(C(0xFFFFFF, 170))) g.FillEllipse(b, x - r * 0.55f, y - r * 0.62f, r * 0.42f, r * 0.3f);
        }

        static void Draw(Graphics g, string name, int colour)
        {
            switch (name)
            {
                case "flake":
                    using (var p = Round(C(0xFFFFFF, 245), 5)) using (var thin = Round(C(0xE8F4FF, 235), 3.6f))
                        for (int i = 0; i < 6; i++)
                        {
                            var was = g.Transform; g.TranslateTransform(50, 50); g.RotateTransform(i * 60);
                            g.DrawLine(p, 0, 0, 0, -44); foreach (int at in new[] { 16, 27, 37 }) { float n = at == 27 ? 13 : 8; g.DrawLine(thin, 0, -at, -n, -at - n * 0.75f); g.DrawLine(thin, 0, -at, n, -at - n * 0.75f); }
                            g.Transform = was;
                        }
                    break;
                case "leaf":
                    using (var path = Curve(new float[] { 50, 4, 78, 18, 92, 46, 54, 88, 50, 92, 50, 92, 46, 88, 8, 46, 22, 18, 50, 4 }))
                    using (var b = new LinearGradientBrush(new Rectangle(0, 0, 100, 100), C(Shade(colour, 0.25)), C(Shade(colour, -0.35)), 60f)) g.FillPath(b, path);
                    using (var p = Round(C(Shade(colour, -0.5), 190), 2.4f)) { g.DrawLine(p, 50, 14, 50, 98); foreach (int y in new[] { 34, 50, 66 }) { g.DrawLine(p, 50, y + 8, 68, y - 6); g.DrawLine(p, 50, y + 8, 32, y - 6); } }
                    break;
                case "petal":
                    using (var path = Curve(new float[] { 50, 94, 14, 78, 8, 34, 34, 8, 40, 6, 46, 10, 50, 18, 54, 10, 60, 6, 66, 8, 92, 34, 86, 78, 50, 94 }))
                    using (var b = new LinearGradientBrush(new Rectangle(0, 0, 100, 100), C(Shade(colour, 0.55)), C(colour), 90f)) g.FillPath(b, path);
                    using (var p = Round(C(Shade(colour, -0.15), 120), 2)) { g.DrawLine(p, 50, 84, 50, 40); g.DrawLine(p, 48, 80, 34, 44); g.DrawLine(p, 52, 80, 66, 44); }
                    break;
                case "butterfly":
                    for (int side = -1; side <= 1; side += 2)
                    {
                        var was = g.Transform; g.TranslateTransform(50, 0); g.ScaleTransform(side, 1);
                        foreach (var wing in new[] { new float[] { 2, 48, 6, 10, 40, 0, 47, 14, 50, 32, 28, 52, 2, 52 }, new float[] { 2, 50, 26, 50, 42, 62, 36, 80, 28, 96, 8, 84, 2, 56 } })
                        {
                            Fill(g, C(Shade(colour, -0.75)), wing);
                            var inner = g.Transform; g.TranslateTransform(3.5f, 5.5f); g.ScaleTransform(0.83f, 0.88f);
                            using (var path = Curve(wing)) using (var b = new LinearGradientBrush(new Rectangle(0, 0, 50, 100), C(Shade(colour, 0.35)), C(colour), 45f)) g.FillPath(b, path);
                            g.Transform = inner;
                        }
                        using (var b = new SolidBrush(C(0xFFFFFF, 200))) { g.FillEllipse(b, 36, 14, 6, 6); g.FillEllipse(b, 30, 74, 5, 5); }
                        using (var p = Round(C(0x20180F), 1.6f)) g.DrawBezier(p, 1, 34, 4, 24, 10, 20, 13, 18);
                        g.Transform = was;
                    }
                    using (var b = new SolidBrush(C(0x20180F))) g.FillEllipse(b, 46.5f, 32, 7, 44);
                    break;
                case "bauble":
                    using (var b = new LinearGradientBrush(new Rectangle(38, 4, 24, 20), C(0xFFE9A8), C(0xA87420), 0f)) g.FillRectangle(b, 40, 10, 20, 14);
                    using (var p = new Pen(C(0xE8C46A), 3)) g.DrawEllipse(p, 45, 2, 10, 10);
                    Ball(g, 50, 70, 47, colour);
                    using (var p = Round(C(0xFFF3CF, 150), 3.4f)) { g.DrawArc(p, 6, 50, 88, 26, 18, 144); g.DrawArc(p, 8, 64, 84, 26, 18, 144); }
                    break;
                case "bulb":
                    Fill(g, C(colour), 50, 164, 14, 128, 4, 88, 28, 48, 28, 48, 72, 48, 72, 48, 96, 88, 86, 128, 50, 164);
                    Fill(g, C(0xFFFFFF, 150), 40, 132, 26, 110, 24, 84, 38, 60, 44, 84, 42, 110, 40, 132);
                    using (var b = new SolidBrush(C(0x1C3A28))) g.FillRectangle(b, 28, 14, 44, 38);
                    break;
                case "gift":
                    using (var b = new LinearGradientBrush(new Rectangle(8, 30, 84, 66), C(Shade(colour, 0.15)), C(Shade(colour, -0.3)), 25f)) { g.FillRectangle(b, 12, 46, 76, 50); g.FillRectangle(b, 6, 32, 88, 18); }
                    using (var b = new SolidBrush(C(0, 45))) g.FillRectangle(b, 12, 50, 76, 4);
                    using (var b = new LinearGradientBrush(new Rectangle(40, 0, 22, 100), C(0xFFF1C4), C(0xE0A93A), 0f)) g.FillRectangle(b, 42, 32, 16, 64);
                    using (var p = Round(C(0xF3C65B), 7)) { g.DrawBezier(p, 50, 32, 20, 26, 14, 2, 34, 8); g.DrawBezier(p, 34, 8, 44, 12, 48, 24, 50, 32); g.DrawBezier(p, 50, 32, 80, 26, 86, 2, 66, 8); g.DrawBezier(p, 66, 8, 56, 12, 52, 24, 50, 32); }
                    break;
                case "hat":
                    using (var path = Curve(new float[] { 15, 62, 16, 26, 38, 2, 62, 6, 82, 10, 92, 30, 91, 50, 82, 42, 78, 36, 74, 36, 80, 46, 84, 54, 85, 62, 60, 56, 40, 56, 15, 62 }))
                    using (var b = new LinearGradientBrush(new Rectangle(10, 0, 84, 66), C(0xF0323C), C(0x930C17), 50f)) g.FillPath(b, path);
                    using (var p = Round(C(0x6D0710, 110), 2.4f)) { g.DrawBezier(p, 72, 36, 62, 30, 52, 30, 42, 36); g.DrawBezier(p, 78, 48, 70, 42, 62, 42, 54, 46); }
                    var fluff = new Random(5);
                    foreach (int tone in new[] { 0xD5DCE4, 0xFFFFFF })
                        using (var b = new SolidBrush(C(tone, tone == 0xFFFFFF ? 245 : 255)))
                        {
                            float lift = tone == 0xFFFFFF ? 1.6f : 0;
                            for (int i = 0; i < 30; i++) { float a = i / 29f, x = 9 + a * 82, y = 69 - (float)Math.Sin(a * Math.PI) * 6 - lift, r = 7.4f + (float)fluff.NextDouble() * 1.6f; g.FillEllipse(b, x - r, y - r, r * 2, r * 2); }
                            for (int i = 0; i < 12; i++) { double a = i * Math.PI / 6; float r = 5; g.FillEllipse(b, 91 + (float)Math.Cos(a) * 4 - r, 54 + (float)Math.Sin(a) * 4 - r - lift, r * 2, r * 2); }
                        }
                    break;
                case "antlers":
                    foreach (int pass in new[] { 0, 1 })
                        for (int side = -1; side <= 1; side += 2)
                            using (var p = Round(C(pass == 0 ? 0x4A2C17 : 0x9A6A3F), pass == 0 ? 7.4f : 4.4f))
                            {
                                var was = g.Transform; g.TranslateTransform(50, 0); g.ScaleTransform(side, 1);
                                g.DrawBezier(p, 15, 57, 18, 42, 40, 40, 40, 8); g.DrawBezier(p, 22, 44, 22, 32, 18, 24, 20, 14); g.DrawBezier(p, 35, 33, 44, 32, 46, 24, 46, 18); g.DrawBezier(p, 32, 37, 32, 28, 30, 24, 31, 17);
                                g.Transform = was;
                            }
                    for (int side = -1; side <= 1; side += 2)
                    {
                        var was = g.Transform; g.TranslateTransform(50, 0); g.ScaleTransform(side, 1);
                        Fill(g, C(0x7A4D2A), 22, 60, 26, 46, 42, 44, 47, 50, 44, 60, 32, 62, 22, 60); Fill(g, C(0xE7B79B), 28, 58, 31, 50, 39, 49, 43, 52, 40, 58, 34, 59, 28, 58);
                        g.Transform = was;
                    }
                    break;
                case "crown":
                    using (var path = new GraphicsPath())
                    {
                        path.AddPolygon(new[] { new PointF(8, 56), new PointF(4, 18), new PointF(27, 36), new PointF(50, 6), new PointF(73, 36), new PointF(96, 18), new PointF(92, 56) });
                        using (var b = new LinearGradientBrush(new Rectangle(0, 0, 100, 62), C(0xFFE58A), C(0xC98613), 60f)) g.FillPath(b, path);
                        using (var p = Round(C(0x8F5C08), 1.6f)) g.DrawPath(p, path);
                    }
                    Ball(g, 50, 7, 5, 0xE63956); Ball(g, 5, 18, 4, 0x3A86FF); Ball(g, 95, 18, 4, 0x3A86FF); Ball(g, 50, 44, 6, 0xE63956); Ball(g, 27, 46, 4.5f, 0x3BB273); Ball(g, 73, 46, 4.5f, 0x3BB273);
                    using (var b = new SolidBrush(C(0xFFF0B0, 150))) g.FillRectangle(b, 9, 52, 82, 2);
                    break;
                case "balloon":
                    using (var p = Round(C(0xFFFFFF, 170), 1.6f)) g.DrawBezier(p, 50, 104, 58, 112, 42, 120, 50, 129);
                    using (var path = Curve(new float[] { 50, 100, 12, 82, 2, 48, 14, 24, 28, -4, 72, -4, 86, 24, 98, 48, 88, 82, 50, 100 }))
                    using (var b = new PathGradientBrush(path) { CenterPoint = new PointF(36, 30), CenterColor = C(Shade(colour, 0.5), 245), SurroundColors = new[] { C(Shade(colour, -0.2), 235) } }) g.FillPath(b, path);
                    Fill(g, C(Shade(colour, -0.3)), 50, 97, 46, 100, 44, 104, 43, 107, 47, 105, 53, 105, 57, 107, 56, 104, 54, 100, 50, 97);
                    using (var b = new SolidBrush(C(0xFFFFFF, 150))) g.FillEllipse(b, 26, 18, 13, 22);
                    break;
                case "coin":
                    Ball(g, 50, 50, 47, 0xE8AE2C); using (var p = new Pen(C(0xFFE796, 230), 4)) g.DrawEllipse(p, 14, 14, 72, 72);
                    using (var b = new SolidBrush(C(0xFFF0B0))) g.FillPolygon(b, Star(50, 51, 24, 10)); break;
                case "star":
                    using (var path = new GraphicsPath()) { path.AddPolygon(Star(50, 53, 47, 20)); using (var b = new LinearGradientBrush(new Rectangle(0, 0, 100, 100), C(colour == 0xFFFFFF ? 0xFFF6C8 : Shade(colour, 0.5)), C(colour == 0xFFFFFF ? 0xF7B538 : colour), 70f)) g.FillPath(b, path); }
                    break;
                case "heart":
                    using (var path = Curve(new float[] { 50, 92, 12, 62, 2, 42, 6, 26, 12, 4, 40, 2, 50, 26, 60, 2, 88, 4, 94, 26, 98, 42, 88, 62, 50, 92 }))
                    using (var b = new PathGradientBrush(path) { CenterPoint = new PointF(34, 30), CenterColor = C(Shade(colour, 0.4)), SurroundColors = new[] { C(Shade(colour, -0.15)) } }) g.FillPath(b, path);
                    using (var b = new SolidBrush(C(0xFFFFFF, 130))) g.FillEllipse(b, 18, 18, 16, 11);
                    break;
                case "note":
                    using (var b = new SolidBrush(C(colour))) using (var p = Round(C(colour), 7)) { g.FillEllipse(b, 10, 68, 30, 23); g.FillEllipse(b, 60, 58, 30, 23); g.DrawLine(p, 36, 78, 36, 18); g.DrawLine(p, 86, 68, 86, 8); g.FillPolygon(b, new[] { new PointF(33, 14), new PointF(89, 4), new PointF(89, 20), new PointF(33, 30) }); }
                    break;
                case "splat":
                    var bits = new Random(3); Ball(g, 50, 50, 30, 0xF3F8FF);
                    using (var b = new SolidBrush(C(0xF6FAFF)))
                        for (int i = 0; i < 46; i++) { double a = bits.NextDouble() * 6.283, d = 24 + bits.NextDouble() * 20; float r = (float)(9 * (1 - (d - 24) / 26)) + 1; g.FillEllipse(b, 50 + (float)(Math.Cos(a) * d) - r, 50 + (float)(Math.Sin(a) * d) - r, r * 2, r * 2); }
                    using (var b = new SolidBrush(C(0xC9DBEE, 120))) for (int i = 0; i < 16; i++) { float r = 2 + (float)bits.NextDouble() * 5; g.FillEllipse(b, 30 + (float)bits.NextDouble() * 38, 30 + (float)bits.NextDouble() * 38, r * 2, r); }
                    break;
                case "sleigh":
                    using (var b = new SolidBrush(C(0x10131C))) using (var p = Round(C(0x10131C), 0.8f)) using (var thin = Round(C(0x10131C), 0.45f))
                    {
                        // Santa and the sleigh at the left, three reindeer pulling to the right.
                        using (var path = Curve(new float[] { 3, 9, 5, 14, 8, 15, 14, 14.5f, 19, 14, 21, 12, 22, 9, 24, 13, 23, 19, 18, 20, 12, 21, 6, 20.5f, 4.5f, 17, 3, 14, 1.5f, 11, 3, 9 })) g.FillPath(b, path);
                        g.DrawBezier(p, 3, 22.5f, 12, 24.5f, 22, 24.5f, 27, 19); g.DrawLine(p, 8, 20, 8, 23); g.DrawLine(p, 18, 20, 18, 23);
                        g.FillEllipse(b, 10, 8, 7, 9); g.FillEllipse(b, 12, 4.5f, 4.4f, 4.6f); g.FillPolygon(b, new[] { new PointF(12, 6), new PointF(16.5f, 6), new PointF(10.5f, 1.5f) }); g.FillEllipse(b, 9.4f, 1, 1.8f, 1.8f); g.FillEllipse(b, 3.5f, 5, 7.5f, 10);
                        g.DrawLine(p, 15.5f, 11, 20, 10.5f); g.DrawBezier(thin, 20, 10.5f, 45, 15, 70, 12, 90, 8.5f);
                        for (int i = 0; i < 3; i++)
                        {
                            float x = 32 + i * 21, y = 12.5f - i * 1.6f;
                            g.FillEllipse(b, x, y, 12, 5); g.FillPolygon(b, new[] { new PointF(x + 9, y + 3), new PointF(x + 12, y + 3.4f), new PointF(x + 15.4f, y - 2.6f), new PointF(x + 13, y - 3.6f) }); g.FillEllipse(b, x + 12.8f, y - 4.4f, 4.6f, 2.4f);
                            g.DrawLine(p, x + 2, y + 3.5f, x - 1.5f, y + 8); g.DrawLine(p, x - 1.5f, y + 8, x - 3, y + 10); g.DrawLine(p, x + 3, y + 4, x + 1.5f, y + 9.5f); g.DrawLine(p, x + 10, y + 4, x + 14, y + 6.5f); g.DrawLine(p, x + 14, y + 6.5f, x + 13, y + 9.4f); g.DrawLine(p, x + 11, y + 3.5f, x + 16, y + 5); g.DrawLine(p, x + 16, y + 5, x + 17, y + 7.6f);
                            g.DrawBezier(thin, x + 13.6f, y - 4, x + 12.6f, y - 6, x + 10.4f, y - 6, x + 10.6f, y - 9); g.DrawLine(thin, x + 12.2f, y - 6, x + 13.2f, y - 9); g.DrawBezier(thin, x + 14.4f, y - 4, x + 14.6f, y - 6, x + 13.8f, y - 7, x + 15.4f, y - 9.4f); g.DrawLine(p, x + 0.6f, y + 1.4f, x - 1, y + 0.6f);
                        }
                    }
                    break;
                default: DrawMore(g, name, colour); break;
            }
        }

        static PointF[] Star(float x, float y, float r, float inner)
        {
            var p = new PointF[10];
            for (int i = 0; i < 10; i++) { double a = i * Math.PI / 5 - Math.PI / 2, d = i % 2 == 0 ? r : inner; p[i] = new PointF(x + (float)(Math.Cos(a) * d), y + (float)(Math.Sin(a) * d)); }
            return p;
        }

        // ---- whole-frame pictures

        // Ice ferns growing in from the edges.
        public Sprite Frost(int w, int h)
        {
            return Layer("frost", w, h, delegate(Graphics g)
            {
                var r = new Random(11); float deep = h * 0.2f;
                for (int i = 0; i < 26; i++)
                    using (var p = new Pen(C(0xDDEFFF, 15), deep * (1 - i / 26f) * 1.5f)) g.DrawRectangle(p, 0, 0, w, h);
                Action<double, double, double, double, int> grow = null;
                grow = delegate(double x, double y, double turn, double length, int level)
                {
                    int bits = 9; double step = length / bits;
                    using (var p = Round(C(0xF4FAFF, level == 0 ? 150 : 105), (float)Math.Max(0.7, h / 720.0 * (level == 0 ? 1.9 : 1.1))))
                        for (int i = 0; i < bits; i++)
                        {
                            double nx = x + Math.Cos(turn) * step, ny = y + Math.Sin(turn) * step; g.DrawLine(p, (float)x, (float)y, (float)nx, (float)ny); x = nx; y = ny; turn += (r.NextDouble() - 0.5) * 0.16;
                            if (level < 2 && i > 0) { double n = length * (0.42 - i * 0.032); grow(x, y, turn + 0.95, n, level + 1); grow(x, y, turn - 0.95, n, level + 1); }
                        }
                };
                int around = 34;
                for (int i = 0; i < around; i++)
                {
                    double at = (i + r.NextDouble() * 0.7) / around * 2 * (w + h), x, y, inward;
                    if (at < w) { x = at; y = 0; inward = Math.PI / 2; } else if (at < w + h) { x = w; y = at - w; inward = Math.PI; } else if (at < 2 * w + h) { x = at - w - h; y = h; inward = -Math.PI / 2; } else { x = 0; y = at - 2 * w - h; inward = 0; }
                    double corner = Math.Max(Math.Abs(x / w - 0.5), 0) + Math.Abs(y / h - 0.5);   // longest in the corners
                    grow(x, y, inward + (r.NextDouble() - 0.5) * 0.9, h * (0.1 + 0.2 * Math.Max(0, corner - 0.5) * 2 + r.NextDouble() * 0.05), 0);
                }
            });
        }

        // Where the hanging decorations bend: gentle loops across the top, in shares of the height.
        public static double Sag(double x, double loops, double top, double depth) { double k = x * loops % 1.0; return top + depth * 4 * k * (1 - k); }

        public Sprite Garland(int w, int h)
        {
            return Layer("garland", w, h, delegate(Graphics g)
            {
                var r = new Random(4); float s = h / 720f; int count = (int)(w / s * 1.5); int[] greens = { 0x0F3D22, 0x17582F, 0x1F7440, 0x2E8F50 };
                for (int layer = 0; layer < 4; layer++)
                    using (var p = Round(C(greens[layer], 245), 2.5f * s))
                        for (int i = 0; i < count; i++)
                        {
                            double x = r.NextDouble(), y = Sag(x, 3, 0.005, 0.085) * h, turn = r.NextDouble() * Math.PI * 2, n = (15 + r.NextDouble() * 21) * s * (1.1 - layer * 0.12);
                            g.DrawLine(p, (float)(x * w), (float)y, (float)(x * w + Math.Cos(turn) * n), (float)(y + Math.Sin(turn) * n * 0.9));
                        }
                int[] balls = { 0xD42A3A, 0xE3B23C, 0xC9D3DE, 0xD42A3A, 0xE3B23C };
                for (int i = 0; i < 19; i++) { double x = (i + 0.5) / 19; float size = (13 + i * 7 % 5) * s; Ball(g, (float)(x * w), (float)(Sag(x, 3, 0.02, 0.085) * h) + (i % 2 == 0 ? 12 : -4) * s, size, balls[i % 5]); }
                // A bow where the loops meet.
                for (int k = 1; k < 3; k++)
                {
                    float x = w * k / 3f, y = 0.03f * h; var was = g.Transform; g.TranslateTransform(x, y); g.ScaleTransform(s * 1.15f, s * 1.15f);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        var here = g.Transform; g.ScaleTransform(side, 1);
                        Fill(g, C(0xA3121F), 0, 4, 10, 20, 14, 44, 22, 66, 30, 62, 30, 62, 36, 58, 28, 40, 16, 18, 0, 4); Fill(g, C(0xD8263A), 0, 2, 18, -26, 52, -26, 50, 0, 50, 24, 20, 20, 0, 2); Fill(g, C(0x8E0F1A, 190), 8, 1, 20, -12, 38, -12, 38, 0, 36, 10, 18, 8, 8, 1);
                        g.Transform = here;
                    }
                    Ball(g, 0, 2, 9, 0xD8263A); g.Transform = was;
                }
            });
        }

        const string signs = "0123456789<>[]{}+=*#%&$?/\\|~:;HEGRODSKI";
        public static int Signs { get { return signs.Length; } }
        public Sprite Sign(int i, int size)
        {
            return Layer("sign" + i, size, size, delegate(Graphics g)
            {
                using (var f = new Font("Consolas", size * 0.86f, FontStyle.Bold, GraphicsUnit.Pixel)) using (var b = new SolidBrush(Color.White)) using (var mid = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center }) g.DrawString(signs[i].ToString(), f, b, new RectangleF(0, 0, size, size), mid);
            });
        }
    }
}
