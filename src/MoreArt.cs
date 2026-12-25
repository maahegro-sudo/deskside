// More drawings for the effects: play money, sweets, lanterns, things to wear and so on.
using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Deskside
{
    partial class Art
    {
        // How high a drawing's sheet is, for those that aren't square.
        static double Tall(string name)
        {
            switch (name)
            {
                case "bill": case "billback": return 46;
                case "lantern": return 124;
                case "ears": return 56;
                case "glasses": return 36;
                case "plane": return 62;
                case "rocket": return 190;
                case "trophy": return 116;
                case "jelly": return 74;
                case "cane": return 150;
                default: return TallWorn(name);
            }
        }

        static GraphicsPath Box(float x, float y, float width, float height, float r)
        {
            var p = new GraphicsPath(); r *= 2;
            p.AddArc(x, y, r, r, 180, 90); p.AddArc(x + width - r, y, r, r, 270, 90); p.AddArc(x + width - r, y + height - r, r, r, 0, 90); p.AddArc(x, y + height - r, r, r, 90, 90); p.CloseFigure(); return p;
        }
        static void Words(Graphics g, string text, float size, Color c, float x, float y)
        {
            using (var f = new Font("Georgia", size, FontStyle.Bold, GraphicsUnit.Pixel)) using (var b = new SolidBrush(c)) using (var mid = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center }) g.DrawString(text, f, b, x, y, mid);
        }
        static void Oval(Graphics g, Color c, float x, float y, float rx, float ry) { using (var b = new SolidBrush(c)) g.FillEllipse(b, x - rx, y - ry, rx * 2, ry * 2); }

        static void DrawMore(Graphics g, string name, int colour)
        {
            switch (name)
            {
                case "bill": case "billback":
                    bool front = name == "bill";
                    using (var path = Box(1, 1, 98, 44, 2.4f))
                    {
                        using (var b = new LinearGradientBrush(new Rectangle(0, 0, 100, 46), C(front ? 0xDDEBCB : 0xCDE3BC), C(front ? 0xA9CC98 : 0x93BD86), 25f)) g.FillPath(b, path);
                        g.SetClip(path);
                        // Fine crossing curves, as on printed notes.
                        using (var p = new Pen(C(0x4E8A55, 70), 0.45f)) for (int i = -2; i < 14; i++) { g.DrawBezier(p, i * 9 - 8, 46, i * 9 + 6, 28, i * 9 - 6, 16, i * 9 + 10, 0); g.DrawBezier(p, i * 9 + 10, 46, i * 9 - 6, 28, i * 9 + 6, 16, i * 9 - 8, 0); }
                        g.ResetClip();
                        using (var p = new Pen(C(0x3F7A49), 0.8f)) g.DrawPath(p, path);
                    }
                    using (var path = Box(5, 5, 90, 36, 2)) using (var p = new Pen(C(0x2F6B3C), 1.3f)) g.DrawPath(p, path);
                    if (front)
                    {
                        Oval(g, C(0x2F6B3C), 50, 23, 15.5f, 16.5f); Oval(g, C(0xEAF4DC), 50, 23, 14, 15); Oval(g, C(0x9CC58C), 50, 23, 12.4f, 13.4f);
                        Words(g, "$", 25, C(0x1E5530), 50.4f, 24);
                        using (var p = Round(C(0x2F6B3C, 190), 1.1f)) foreach (int y in new[] { 17, 21, 25, 29 }) { g.DrawLine(p, 20, y, 31, y); g.DrawLine(p, 69, y, 80, y); }
                        Oval(g, C(0xD8A83A), 75.5f, 34, 3.6f, 3.6f); Oval(g, C(0xF3D47C), 75, 33.5f, 2, 2);
                    }
                    else
                    {
                        using (var path = Box(22, 11, 56, 24, 11)) { using (var b = new SolidBrush(C(0xE3F0D4))) g.FillPath(b, path); using (var p = new Pen(C(0x2F6B3C), 1.3f)) g.DrawPath(p, path); }
                        using (var b = new SolidBrush(C(0x3F7A49))) { g.FillPolygon(b, Star(50, 23.5f, 10, 4.3f)); g.FillPolygon(b, Star(33, 23.5f, 5, 2.1f)); g.FillPolygon(b, Star(67, 23.5f, 5, 2.1f)); }
                    }
                    foreach (int x in new[] { 12, 88 }) foreach (int y in new[] { 12, 35 }) Words(g, "$", 9.5f, C(0x1E5530), x, y);
                    break;
                case "cane":
                    using (var path = new GraphicsPath())
                    {
                        path.AddLine(72, 140, 72, 42); path.AddArc(20, 14, 52, 56, 0, -180); path.AddLine(20, 42, 20, 54);
                        using (var p = Round(C(0xB9C2CC), 21)) g.DrawPath(p, path);
                        using (var p = Round(C(0xFFFFFF), 18)) g.DrawPath(p, path);
                        using (var p = new Pen(C(0xD9202F), 18) { DashPattern = new[] { 0.62f, 0.62f } }) g.DrawPath(p, path);
                        var was = g.Transform; g.TranslateTransform(-4, -1); using (var p = Round(C(0xFFFFFF, 130), 3.4f)) g.DrawPath(p, path); g.Transform = was;
                    }
                    break;
                case "ginger":
                    foreach (int pass in new[] { 0, 1 })
                    {
                        int tone = pass == 0 ? 0x7A431C : 0xC47B3A; float less = pass * 2.2f;
                        using (var p = Round(C(tone), 19 - less * 2)) { g.DrawLine(p, 14, 48, 86, 48); g.DrawLine(p, 44, 60, 32, 86); g.DrawLine(p, 56, 60, 68, 86); }
                        Oval(g, C(tone), 50, 54, 17 - less, 21 - less); Oval(g, C(tone), 50, 24, 21 - less, 20 - less);
                    }
                    Oval(g, C(0xE0A262, 110), 45, 17, 11, 7);
                    using (var p = Round(C(0xFFF8EC), 2.4f)) { g.DrawArc(p, 40, 20, 20, 14, 20, 140); foreach (int s in new[] { -1, 1 }) { g.DrawLines(p, new[] { new PointF(50 + s * 30, 41), new PointF(50 + s * 33, 46), new PointF(50 + s * 30, 50), new PointF(50 + s * 33, 55) }); g.DrawLines(p, new[] { new PointF(50 + s * 10, 78), new PointF(50 + s * 15, 81), new PointF(50 + s * 18, 77), new PointF(50 + s * 24, 80) }); } }
                    Oval(g, C(0x2E1A0D), 43, 20, 2.6f, 3); Oval(g, C(0x2E1A0D), 57, 20, 2.6f, 3);
                    Ball(g, 50, 47, 3.6f, 0xD9202F); Ball(g, 50, 57, 3.6f, 0x2F9A52); Ball(g, 50, 67, 3.6f, 0xD9202F);
                    break;
                case "holly":
                    foreach (int s in new[] { -1, 1 })
                    {
                        var was = g.Transform; g.TranslateTransform(50, 60); g.ScaleTransform(s, 1); g.RotateTransform(-24);
                        using (var path = Curve(new float[] { 0, 0, 8, -14, 10, -16, 14, -20, 16, -12, 22, -14, 28, -20, 30, -12, 34, -10, 48, -6, 34, 2, 32, 6, 30, 14, 24, 8, 18, 8, 13, 15, 10, 8, 6, 6, 0, 0 }))
                        using (var b = new LinearGradientBrush(new Rectangle(-2, -22, 54, 42), C(0x3FA05E), C(0x0F4F2A), 60f)) g.FillPath(b, path);
                        using (var p = Round(C(0x0B3D20, 170), 1.4f)) g.DrawLine(p, 2, -1, 42, -5);
                        g.Transform = was;
                    }
                    Ball(g, 43, 58, 9, 0xD9202F); Ball(g, 58, 60, 9, 0xD9202F); Ball(g, 50, 70, 9, 0xD9202F);
                    break;
                case "seed":
                    using (var p = Round(C(0xFFFFFF, 210), 1.5f)) using (var thin = Round(C(0xFFFFFF, 165), 0.8f))
                    {
                        g.DrawBezier(p, 50, 40, 52, 58, 49, 72, 51, 88);
                        for (int i = 0; i < 23; i++) { double a = Math.PI * (1.06 + i / 22.0 * 0.88), n = 33 + i * 7 % 5; float x = 50 + (float)(Math.Cos(a) * n * 1.25), y = 40 + (float)(Math.Sin(a) * n); g.DrawBezier(thin, 50, 40, 50 + (x - 50) * 0.3f, 40 + (y - 40) * 0.6f, 50 + (x - 50) * 0.7f, 40 + (y - 40) * 0.9f, x, y); Oval(g, C(0xFFFFFF, 190), x, y, 1.4f, 1.4f); }
                    }
                    Oval(g, C(0x8A6438), 51, 90, 2.8f, 7);
                    break;
                case "lantern":
                    using (var path = Curve(new float[] { 22, 108, 10, 70, 2, 44, 10, 20, 16, 2, 84, 2, 90, 20, 98, 44, 90, 70, 78, 108, 60, 113, 40, 113, 22, 108 }))
                    {
                        using (var b = new LinearGradientBrush(new Rectangle(0, 0, 100, 116), C(0xE0561C, 240), C(0xFFE49A, 250), 90f)) g.FillPath(b, path);
                        g.SetClip(path); using (var glow = new GraphicsPath()) { glow.AddEllipse(8, 48, 84, 90); using (var b = new PathGradientBrush(glow) { CenterColor = C(0xFFFBE0, 250), SurroundColors = new[] { C(0xFFD070, 0) } }) g.FillPath(b, glow); }
                        using (var p = new Pen(C(0x9C3510, 80), 1.4f)) { g.DrawBezier(p, 36, 4, 28, 40, 32, 80, 38, 112); g.DrawBezier(p, 64, 4, 72, 40, 68, 80, 62, 112); }
                        g.ResetClip();
                    }
                    using (var p = Round(C(0x6B2A0E, 220), 2.6f)) g.DrawBezier(p, 22, 108, 40, 114, 60, 114, 78, 108);
                    break;
                case "flower":
                    for (int i = 0; i < 6; i++)
                    {
                        var was = g.Transform; g.TranslateTransform(50, 50); g.RotateTransform(i * 60);
                        using (var path = Curve(new float[] { 0, -6, -24, -18, -22, -46, -5, -47, -2, -45, 2, -45, 5, -47, 22, -46, 24, -18, 0, -6 })) { using (var b = new LinearGradientBrush(new Rectangle(-24, -48, 48, 48), C(Shade(colour, 0.35)), C(Shade(colour, -0.18)), 90f)) g.FillPath(b, path); using (var p = Round(C(Shade(colour, -0.35), 90), 1)) g.DrawPath(p, path); }
                        g.Transform = was;
                    }
                    Ball(g, 50, 50, 12, 0xF4B92F); for (int i = 0; i < 8; i++) { double a = i * Math.PI / 4; Oval(g, C(0xB87413, 200), 50 + (float)Math.Cos(a) * 7, 50 + (float)Math.Sin(a) * 7, 1.6f, 1.6f); }
                    break;
                case "ears":
                    foreach (int s in new[] { -1, 1 })
                    {
                        var was = g.Transform; g.TranslateTransform(50, 0); g.ScaleTransform(s, 1);
                        using (var path = Curve(new float[] { 10, 50, 16, 28, 26, 10, 37, 3, 41, 1, 44, 4, 44.5f, 9, 48, 26, 47, 42, 43, 55, 32, 46, 20, 46, 10, 50 })) using (var b = new LinearGradientBrush(new Rectangle(8, 0, 42, 58), C(colour == 0xFFFFFF ? 0xFFFFFF : 0x4A4450), C(colour == 0xFFFFFF ? 0xC9CFDC : 0x17141B), 70f)) g.FillPath(b, path);
                        Fill(g, C(0xF2A3B5), 20, 44, 23, 28, 30, 17, 38, 11, 42, 24, 42, 36, 39, 46, 32, 42, 26, 42, 20, 44);
                        using (var p = Round(C(colour == 0xFFFFFF ? 0xE3E6EE : 0x2A252F), 1.2f)) for (int i = 0; i < 8; i++) g.DrawLine(p, 17 + i * 3, 49 - i * 0.2f, 22 + i * 2.6f, 36 - i % 3 * 3);
                        using (var p = Round(C(0x8A8296, 150), 1)) g.DrawBezier(p, 12, 45, 18, 28, 26, 12, 37, 5);
                        g.Transform = was;
                    }
                    break;
                case "glasses":
                    using (var p = Round(C(0x0B0C10), 4.6f)) { g.DrawBezier(p, 42, 10, 46, 6, 54, 6, 58, 10); g.DrawLine(p, 4, 8, 96, 8); }
                    foreach (int s in new[] { -1, 1 })
                    {
                        var was = g.Transform; g.TranslateTransform(50, 0); g.ScaleTransform(s, 1);
                        using (var path = Curve(new float[] { 5, 6, 18, 4, 34, 4, 47, 6, 49, 18, 44, 33, 28, 34, 13, 34, 6, 22, 5, 6 }))
                        {
                            using (var b = new LinearGradientBrush(new Rectangle(4, 3, 46, 33), C(0x12141C, 252), C(0x3A4568, 238), 90f)) g.FillPath(b, path);
                            using (var pen = Round(C(0x0B0C10), 2.4f)) g.DrawPath(pen, path);
                        }
                        g.Transform = was;
                        // The shine falls the same way on both.
                        float left = s < 0 ? 6 : 59; using (var b = new SolidBrush(C(0xFFFFFF, 60))) { g.FillPolygon(b, new[] { new PointF(left + 9, 7), new PointF(left + 17, 7), new PointF(left + 9, 24), new PointF(left + 3, 20) }); g.FillPolygon(b, new[] { new PointF(left + 21, 7), new PointF(left + 24, 7), new PointF(left + 14, 28), new PointF(left + 12, 26) }); }
                    }
                    break;
                case "plane":
                    using (var b = new SolidBrush(C(Shade(colour, -0.32)))) g.FillPolygon(b, new[] { new PointF(98, 22), new PointF(30, 34), new PointF(38, 60) });
                    using (var b = new LinearGradientBrush(new Rectangle(0, 0, 100, 62), C(Shade(colour, 0.5)), C(colour), 20f)) g.FillPolygon(b, new[] { new PointF(98, 22), new PointF(2, 6), new PointF(24, 28) });
                    using (var b = new LinearGradientBrush(new Rectangle(0, 0, 100, 62), C(colour), C(Shade(colour, -0.18)), 60f)) g.FillPolygon(b, new[] { new PointF(98, 22), new PointF(34, 32), new PointF(58, 56) });
                    using (var p = Round(C(Shade(colour, -0.45), 120), 0.9f)) g.DrawLine(p, 24, 28, 97, 22);
                    break;
                case "rocket":
                    foreach (int s in new[] { -1, 1 }) { var was = g.Transform; g.TranslateTransform(50, 0); g.ScaleTransform(s, 1); Fill(g, C(0xC22334), 24, 108, 42, 120, 50, 142, 48, 172, 40, 160, 32, 154, 20, 152, 22, 136, 24, 122, 24, 108); g.Transform = was; }
                    using (var path = Curve(new float[] { 50, 4, 76, 32, 82, 78, 74, 120, 72, 136, 70, 146, 66, 158, 56, 160, 44, 160, 34, 158, 30, 146, 28, 136, 26, 120, 18, 78, 24, 32, 50, 4 }))
                    {
                        using (var b = new LinearGradientBrush(new Rectangle(18, 0, 64, 160), C(0xFFFFFF), C(0x9BA8B8), 0f)) g.FillPath(b, path);
                        g.SetClip(path); using (var b = new LinearGradientBrush(new Rectangle(18, 0, 64, 160), C(0xF04A55), C(0xA31625), 0f)) { g.FillRectangle(b, 0, 0, 100, 40); g.FillRectangle(b, 0, 128, 100, 12); } g.ResetClip();
                    }
                    Oval(g, C(0x5B6878), 50, 76, 15, 15); Ball(g, 50, 76, 11.5f, 0x4AA8E8); Oval(g, C(0x5B6878), 50, 110, 7, 7); Ball(g, 50, 110, 4.8f, 0x4AA8E8);
                    Fill(g, C(0x4C5664), 36, 158, 45, 161, 55, 161, 64, 158, 66, 164, 68, 168, 69, 172, 55, 175, 45, 175, 31, 172, 32, 168, 34, 164, 36, 158);
                    break;
                case "smiley":
                    Ball(g, 50, 50, 47, 0xFFC928);
                    using (var p = Round(C(0x5A3410), 5)) { g.DrawArc(p, 20, 32, 20, 18, 200, 140); g.DrawArc(p, 60, 32, 20, 18, 200, 140); }
                    using (var path = Curve(new float[] { 22, 54, 40, 58, 60, 58, 78, 54, 78, 92, 22, 92, 22, 54 })) { using (var b = new SolidBrush(C(0x6B2217))) g.FillPath(b, path); g.SetClip(path); Oval(g, C(0xF0606B), 50, 86, 17, 12); using (var b = new SolidBrush(Color.White)) g.FillRectangle(b, 20, 50, 60, 11); g.ResetClip(); }
                    foreach (int s in new[] { -1, 1 }) { var was = g.Transform; g.TranslateTransform(50 + s * 38, 50); g.RotateTransform(s * -28); Fill(g, C(0x4DB4F5, 235), 0, -11, 9, 2, 9, 13, 0, 14, -9, 13, -9, 2, 0, -11); Oval(g, C(0xFFFFFF, 170), -2.5f, 5, 2, 3.4f); g.Transform = was; }
                    break;
                case "trophy":
                    foreach (int s in new[] { -1, 1 }) { var was = g.Transform; g.TranslateTransform(50, 0); g.ScaleTransform(s, 1); using (var p = Round(C(0x9A6410), 8)) g.DrawBezier(p, 28, 16, 56, 10, 48, 46, 20, 50); using (var p = Round(C(0xF2C24B), 5)) g.DrawBezier(p, 28, 16, 56, 10, 48, 46, 20, 50); g.Transform = was; }
                    using (var b = new LinearGradientBrush(new Rectangle(18, 0, 64, 118), C(0xFFE993), C(0xB57712), 10f))
                    {
                        using (var path = Curve(new float[] { 20, 6, 40, 9, 60, 9, 80, 6, 80, 36, 72, 58, 55, 64, 54, 74, 56, 82, 64, 88, 55, 90, 45, 90, 36, 88, 44, 82, 46, 74, 45, 64, 28, 58, 20, 36, 20, 6 })) g.FillPath(b, path);
                    }
                    Oval(g, C(0x8F5C08), 50, 7, 30, 4.6f); Oval(g, C(0xD99A2B), 50, 8, 27, 3);
                    using (var b = new LinearGradientBrush(new Rectangle(24, 86, 52, 30), C(0x5A3A22), C(0x25160C), 0f)) { using (var path = Box(31, 88, 38, 12, 2)) g.FillPath(b, path); using (var path = Box(24, 99, 52, 15, 2)) g.FillPath(b, path); }
                    using (var path = Box(37, 102, 26, 8, 1)) using (var b = new SolidBrush(C(0xE8B53F))) g.FillPath(b, path);
                    using (var b = new SolidBrush(C(0xFFF6CF))) g.FillPolygon(b, Star(50, 34, 13, 5.6f)); Fill(g, C(0xFFFFFF, 110), 27, 14, 26, 32, 30, 44, 36, 52, 31, 38, 31, 26, 32, 15, 30, 14, 28, 14, 27, 14);
                    break;
                case "jelly":
                    using (var path = Curve(new float[] { 6, 64, 0, 18, 26, 2, 50, 2, 74, 2, 100, 18, 94, 64, 86, 56, 78, 70, 70, 62, 62, 56, 56, 72, 50, 64, 44, 56, 38, 72, 30, 62, 22, 56, 14, 72, 6, 64 }))
                    {
                        using (var b = new PathGradientBrush(path) { CenterPoint = new PointF(50, 44), CenterColor = C(Shade(colour, 0.5), 95), SurroundColors = new[] { C(Shade(colour, 0.2), 215) } }) g.FillPath(b, path);
                        using (var p = Round(C(Shade(colour, 0.7), 190), 1.6f)) g.DrawPath(p, path);
                    }
                    using (var p = Round(C(Shade(colour, 0.75), 95), 1.8f)) { g.DrawBezier(p, 50, 6, 34, 20, 26, 40, 28, 58); g.DrawBezier(p, 50, 6, 66, 20, 74, 40, 72, 58); g.DrawLine(p, 50, 6, 50, 60); }
                    for (int i = 0; i < 4; i++) Oval(g, C(Shade(colour, 0.6), 130), 32 + i * 12, 32 + (i % 3 == 0 ? 3 : 0), 5, 6.4f);
                    Oval(g, C(0xFFFFFF, 130), 30, 15, 9, 4);
                    break;
                default: DrawWorn(g, name, colour); break;
            }
        }

        // ---- broken glass: cracks run from the middle, and straight breaks join them up

        const int Rays = 17, Breaks = 5;
        static double Jitter(int i, int k) { double v = Math.Sin(i * 127.1 + k * 311.7) * 43758.5453; return v - Math.Floor(v); }
        // A corner of the glass, measured in picture heights from where it was hit.
        public static void Corner(int ray, int at, out double x, out double y)
        {
            ray = (ray + Rays) % Rays; double a = (ray + 0.5 * Jitter(ray, 1)) / Rays * Math.PI * 2, r = at == 0 ? 0 : 0.035 * Math.Pow(2.35, at - 1) * (0.75 + 0.55 * Jitter(ray, at + 5)); if (at > Breaks) r = 3;
            a += at == 0 ? 0 : (Jitter(ray, at + 20) - 0.5) * 0.1; x = Math.Cos(a) * r; y = Math.Sin(a) * r;
        }

        // Which piece each point belongs to.
        public static int[] Pieces(int w, int h, double hitX, double hitY)
        {
            // Each piece only looks at the points inside its own box. Lower pieces win, so they are filled in last.
            const int all = (Breaks + 1) * Rays; var at = new double[all, 8]; var box = new int[all, 4];
            for (int n = 0; n < all; n++)
            {
                int ring = n / Rays, ray = n % Rays; double x0 = 9e9, y0 = 9e9, x1 = -9e9, y1 = -9e9;
                Corner(ray, ring, out at[n, 0], out at[n, 1]); Corner(ray + 1, ring, out at[n, 2], out at[n, 3]); Corner(ray + 1, ring + 1, out at[n, 4], out at[n, 5]); Corner(ray, ring + 1, out at[n, 6], out at[n, 7]);
                for (int k = 0; k < 8; k += 2) { x0 = Math.Min(x0, at[n, k]); x1 = Math.Max(x1, at[n, k]); y0 = Math.Min(y0, at[n, k + 1]); y1 = Math.Max(y1, at[n, k + 1]); }
                box[n, 0] = (int)Math.Max(0, x0 * h + hitX - 2); box[n, 1] = (int)Math.Max(0, y0 * h + hitY - 2); box[n, 2] = (int)Math.Min(w - 1, x1 * h + hitX + 2); box[n, 3] = (int)Math.Min(h - 1, y1 * h + hitY + 2);
            }
            var map = new int[w * h];
            System.Threading.Tasks.Parallel.For(0, h, py =>
            {
                for (int n = all - 1; n >= 0; n--)
                {
                    if (py < box[n, 1] || py > box[n, 3]) continue;
                    double ax = at[n, 0], ay = at[n, 1], bx = at[n, 2], by = at[n, 3], cx = at[n, 4], cy = at[n, 5], dx = at[n, 6], dy = at[n, 7], y = (py + 0.5 - hitY) / h; int end = box[n, 2];
                    for (int px = box[n, 0]; px <= end; px++)
                    {
                        double x = (px + 0.5 - hitX) / h;
                        if (Side(ax, ay, bx, by, x, y) <= 0 && Side(bx, by, cx, cy, x, y) <= 0 && Side(cx, cy, dx, dy, x, y) <= 0 && Side(dx, dy, ax, ay, x, y) <= 0) map[py * w + px] = n + 1;
                    }
                }
            });
            return map;
        }
        static double Side(double ax, double ay, double bx, double by, double x, double y) { return (bx - ax) * (y - ay) - (by - ay) * (x - ax); }

        public Sprite Cracks(int w, int h, double hitX, double hitY)
        {
            return Layer("cracks", w, h, delegate(Graphics g)
            {
                float s = h / 720f; g.TranslateTransform((float)hitX, (float)hitY);
                foreach (int pass in new[] { 0, 1 })
                {
                    if (pass == 1) g.TranslateTransform(1.3f * s, 1.3f * s);
                    using (var p = Round(pass == 0 ? C(0xF6FBFF, 235) : C(0x0A1018, 120), (pass == 0 ? 1.7f : 1.3f) * s))
                        for (int ray = 0; ray < Rays; ray++)
                            for (int at = 0; at <= Breaks; at++)
                            {
                                double ax, ay, bx, by; Corner(ray, at, out ax, out ay); Corner(ray, at + 1, out bx, out by); g.DrawLine(p, (float)(ax * h), (float)(ay * h), (float)(bx * h), (float)(by * h));
                                if (at > 0) { Corner(ray + 1, at, out bx, out by); g.DrawLine(p, (float)(ax * h), (float)(ay * h), (float)(bx * h), (float)(by * h)); }
                            }
                }
                using (var b = new SolidBrush(C(0xFFFFFF, 150))) g.FillEllipse(b, -7 * s, -7 * s, 14 * s, 14 * s);
            });
        }
    }
}
