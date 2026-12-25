// Drawings for the things worn on the head and face. Each sits on a sheet 100 across.
using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Deskside
{
    partial class Art
    {
        static double TallWorn(string name)
        {
            switch (name)
            {
                case "cowboy": return 52;
                case "tophat": return 82;
                case "pirate": return 56;
                case "wizard": return 112;
                case "cone": return 124;
                case "chef": return 92;
                case "viking": return 66;
                case "grad": return 60;
                case "beanie": return 82;
                case "cap": return 60;
                case "sombrero": return 46;
                case "headphones": return 92;
                case "elf": return 86;
                case "elfears": return 40;
                case "patch": return 60;
                case "hearts": case "stars": return 44;
                case "nerd": case "threed": return 36;
                case "goggles": return 48;
                case "disguise": return 74;
                case "mask": return 46;
                case "moustache": return 34;
                case "beard": return 92;
                case "wig": return 84;
                case "dogears": return 74;
                case "bunny": return 124;
                case "pandaears": case "mouseears": case "tigerears": case "pigears": return 50;
                case "horns": return 46;
                case "horn": return 210;
                case "whiskers": return 44;
                case "dognose": return 70;
                case "tongue": return 130;
                case "snout": return 74;
                case "carrot": return 40;
                case "capside": return 50;
                case "phoneside": return 260;
                case "lamp": return 150;
                case "lips": return 62;
                default: return TallGesture(name);
            }
        }

        // Runs a drawing twice, the second time as its mirror image.
        static void Both(Graphics g, Action draw) { foreach (int s in new[] { -1, 1 }) { var was = g.Transform; g.TranslateTransform(50, 0); g.ScaleTransform(s, 1); draw(); g.Transform = was; } }
        static void Blend(Graphics g, int from, int to, float angle, params float[] p) { using (var path = Curve(p)) { var box = path.GetBounds(); box.Inflate(1, 1); using (var b = new LinearGradientBrush(box, C(from), C(to), angle)) g.FillPath(b, path); } }
        static void Soft(Graphics g, Color c, float x, float y, float rx, float ry) { using (var path = new GraphicsPath()) { path.AddEllipse(x - rx, y - ry, rx * 2, ry * 2); using (var b = new PathGradientBrush(path) { CenterColor = c, SurroundColors = new[] { Color.FromArgb(0, c) } }) { b.SetSigmaBellShape(1f); g.FillPath(b, path); } } }

        static void DrawWorn(Graphics g, string name, int colour)
        {
            switch (name)
            {
                // ---- hats
                case "cowboy":
                    Blend(g, 0x6B3D1C, 0x3E210D, 90, 1, 28, 14, 46, 32, 50, 50, 50, 68, 50, 86, 46, 99, 28, 84, 36, 70, 38, 50, 38, 30, 38, 16, 36, 1, 28);
                    Blend(g, 0xB9783F, 0x7A4720, 80, 23, 41, 26, 20, 27, 3, 38, 2, 44, 2, 46, 7, 50, 7, 54, 7, 56, 2, 62, 2, 73, 3, 74, 20, 77, 41, 62, 45, 38, 45, 23, 41);
                    Blend(g, 0x9A5F2F, 0xC58A50, 90, 1, 28, 6, 22, 14, 30, 24, 38, 38, 44, 62, 44, 76, 38, 86, 30, 94, 22, 99, 28, 88, 42, 70, 48, 50, 48, 30, 48, 12, 42, 1, 28);
                    Fill(g, C(0x2F1A0C), 23.5f, 34, 38, 41, 62, 41, 76.5f, 34, 77, 36, 77, 38, 77, 40, 62, 46, 38, 46, 23, 40, 23, 38, 23, 36, 23.5f, 34);
                    Oval(g, C(0xE8BD52), 50, 41.6f, 4, 2.8f); using (var p = Round(C(0x5A3214, 150), 1.4f)) { g.DrawBezier(p, 50, 8, 48, 18, 48, 24, 50, 32); g.DrawBezier(p, 36, 8, 34, 18, 34, 22, 36, 30); g.DrawBezier(p, 64, 8, 66, 18, 66, 22, 64, 30); }
                    break;
                case "tophat":
                    Oval(g, C(0x08090C), 50, 70, 49, 11); Blend(g, 0x3A3F4C, 0x0E1015, 0, 22, 8, 25, 30, 26, 50, 23, 68, 38, 76, 62, 76, 77, 68, 74, 50, 75, 30, 78, 8, 62, 2, 38, 2, 22, 8);
                    Oval(g, C(0x454B5A), 50, 8, 28, 5.4f); Oval(g, C(0x23262F), 50, 8.6f, 26, 4.4f);
                    Fill(g, C(0xB2182B), 24.5f, 52, 38, 59, 62, 59, 75.5f, 52, 76, 58, 76.5f, 62, 77, 67, 62, 75, 38, 75, 23, 67, 23.5f, 62, 24, 58, 24.5f, 52);
                    using (var p = Round(C(0x565D6E), 2)) g.DrawArc(p, 2, 60, 96, 20, 20, 140); Fill(g, C(0xFFFFFF, 40), 31, 12, 34, 30, 34, 46, 32, 54, 38, 56, 38, 56, 38, 55, 39, 40, 39, 28, 37, 13, 35, 13, 33, 13, 31, 12);
                    break;
                case "pirate":
                    Blend(g, 0x2B2E38, 0x0A0B0F, 80, 2, 36, 10, 14, 30, 14, 36, 6, 42, 0, 58, 0, 64, 6, 70, 14, 90, 14, 98, 36, 88, 40, 82, 52, 50, 52, 18, 52, 12, 40, 2, 36);
                    using (var p = Round(C(0xE2B33B), 2)) { g.DrawBezier(p, 3, 35, 12, 15, 30, 16, 37, 7); g.DrawBezier(p, 37, 7, 43, 2, 57, 2, 63, 7); g.DrawBezier(p, 63, 7, 70, 16, 88, 15, 97, 35); }
                    using (var p = Round(C(0xF3F0E6), 3.4f)) { g.DrawLine(p, 38, 25, 62, 41); g.DrawLine(p, 62, 25, 38, 41); }
                    Oval(g, C(0xF7F4EA), 50, 26, 9, 8.6f); using (var path = Box(45, 31, 10, 7, 2)) using (var b = new SolidBrush(C(0xF7F4EA))) g.FillPath(b, path);
                    Oval(g, C(0x101218), 46.4f, 26, 2.6f, 3); Oval(g, C(0x101218), 53.6f, 26, 2.6f, 3); Fill(g, C(0x101218), 50, 29, 51, 31, 51, 31, 51.4f, 32, 50, 32, 50, 32, 48.6f, 32, 49, 31, 49, 31, 50, 29);
                    using (var p = new Pen(C(0x101218), 0.8f)) foreach (float x in new[] { 47.4f, 50, 52.6f }) g.DrawLine(p, x, 34, x, 38);
                    break;
                case "wizard":
                    Oval(g, C(0x241552), 50, 97, 49, 13);
                    Blend(g, 0x5C3CC4, 0x24145E, 10, 21, 95, 30, 66, 38, 40, 52, 16, 60, 4, 74, 0, 84, 10, 74, 8, 68, 14, 66, 24, 68, 50, 74, 74, 79, 95, 64, 103, 36, 103, 21, 95);
                    Fill(g, C(0xE0B040), 23.4f, 87, 38, 95, 62, 95, 77, 87, 78, 90, 78.6f, 93, 79.4f, 96, 64, 105, 36, 105, 20.6f, 96, 21.4f, 93, 22, 90, 23.4f, 87);
                    using (var b = new SolidBrush(C(0xFFE27A))) { g.FillPolygon(b, Star(44, 70, 7, 2.9f)); g.FillPolygon(b, Star(62, 54, 5.4f, 2.2f)); g.FillPolygon(b, Star(53, 34, 4.4f, 1.8f)); g.FillPolygon(b, Star(64, 80, 4.6f, 1.9f)); }
                    Oval(g, C(0xFFF3BF), 35, 84, 2, 2); Oval(g, C(0xFFF3BF), 57, 66, 1.4f, 1.4f); Oval(g, C(0xFFF3BF), 60, 22, 1.4f, 1.4f);
                    using (var p = Round(C(0x180C42, 130), 2)) { g.DrawBezier(p, 67, 26, 60, 28, 56, 26, 52, 30); g.DrawBezier(p, 68, 42, 60, 42, 54, 44, 48, 46); } using (var p = Round(C(0x7B5BE0), 1.6f)) g.DrawArc(p, 2, 85, 96, 24, 15, 150);
                    break;
                case "cone":
                    using (var path = new GraphicsPath())
                    {
                        path.AddPolygon(new[] { new PointF(50, 14), new PointF(92, 112), new PointF(72, 119), new PointF(50, 121), new PointF(28, 119), new PointF(8, 112) });
                        using (var b = new LinearGradientBrush(new Rectangle(6, 10, 90, 112), C(0xFF6FA8), C(0xB51E63), 0f)) g.FillPath(b, path); g.SetClip(path);
                        int[] stripes = { 0xFFD23F, 0x3BCEAC, 0x4D9DE0 }; for (int i = 0; i < 6; i++) using (var p = new Pen(C(stripes[i % 3], 235), 7)) g.DrawBezier(p, -10, 34 + i * 19, 30, 52 + i * 19, 60, 42 + i * 17, 110, 16 + i * 17);
                        using (var b = new LinearGradientBrush(new Rectangle(6, 10, 90, 112), C(0xFFFFFF, 50), C(0, 90), 0f)) g.FillPath(b, path); g.ResetClip();
                    }
                    var pom = new Random(2); foreach (int tone in new[] { 0xD8A21E, 0xFFE27A }) using (var p = Round(C(tone), 2.4f)) for (int i = 0; i < 34; i++) { double a = pom.NextDouble() * 6.283, d = 8 + pom.NextDouble() * 5; g.DrawLine(p, 50, 14, 50 + (float)(Math.Cos(a) * d), 14 + (float)(Math.Sin(a) * d)); }
                    using (var p = Round(C(0xFFFFFF, 230), 5)) g.DrawBezier(p, 9, 112, 30, 121, 70, 121, 91, 112);
                    break;
                case "chef":
                    foreach (int pass in new[] { 0, 1 }) { int tone = pass == 0 ? 0xC5CDD6 : 0xFBFCFD; float k = pass * 1.6f; Oval(g, C(tone), 24, 34, 22 - k, 22 - k); Oval(g, C(tone), 76, 34, 22 - k, 22 - k); Oval(g, C(tone), 50, 25, 26 - k, 24 - k); Oval(g, C(tone), 50, 44, 34 - k, 20 - k); }
                    Blend(g, 0xFFFFFF, 0xC3CCD6, 0, 20, 52, 22, 64, 22, 74, 21, 85, 38, 93, 62, 93, 79, 85, 78, 74, 78, 64, 80, 52, 62, 60, 38, 60, 20, 52);
                    using (var p = Round(C(0xAEB9C5, 170), 1.6f)) { g.DrawBezier(p, 36, 54, 35, 44, 30, 38, 28, 32); g.DrawBezier(p, 50, 56, 50, 46, 48, 38, 50, 28); g.DrawBezier(p, 64, 54, 65, 44, 70, 38, 72, 32); g.DrawBezier(p, 21, 66, 38, 74, 62, 74, 79, 66); }
                    break;
                case "viking":
                    Both(g, delegate { Blend(g, 0xF8EED6, 0xA98A58, 20, 27, 44, 38, 46, 47, 34, 44, 6, 46, 5, 47, 5, 47, 6, 52, 34, 44, 58, 28, 58, 27, 54, 27, 48, 27, 44); using (var p = Round(C(0x7A5F36, 150), 1.2f)) { g.DrawBezier(p, 33, 45, 35, 49, 35, 53, 34, 57); g.DrawBezier(p, 39, 41, 42, 45, 42, 49, 41, 53); } });
                    Blend(g, 0xD5DCE4, 0x5E6976, 20, 18, 60, 16, 26, 32, 12, 50, 12, 68, 12, 84, 26, 82, 60, 62, 65, 38, 65, 18, 60);
                    using (var b = new LinearGradientBrush(new Rectangle(44, 8, 12, 56), C(0xF1D07A), C(0x94661C), 0f)) g.FillRectangle(b, 45.5f, 11, 9, 50);
                    Blend(g, 0xF1D07A, 0x94661C, 90, 16, 53, 38, 59, 62, 59, 84, 53, 84, 56, 84, 60, 83, 63, 62, 68, 38, 68, 17, 63, 16, 60, 16, 56, 16, 53);
                    foreach (float x in new[] { 24f, 34, 66, 76 }) Ball(g, x, x < 30 || x > 70 ? 58.6f : 60.6f, 2, 0xF6E0A0); Ball(g, 50, 61.4f, 2.4f, 0xF6E0A0);
                    break;
                case "grad":
                    Blend(g, 0x2B2F3A, 0x0C0D12, 0, 22, 28, 22, 40, 22, 48, 22, 55, 38, 61, 62, 61, 78, 55, 78, 48, 78, 40, 78, 28, 60, 34, 40, 34, 22, 28);
                    using (var b = new LinearGradientBrush(new Rectangle(0, 0, 100, 44), C(0x4A5061), C(0x15171E), 60f)) g.FillPolygon(b, new[] { new PointF(50, 3), new PointF(99, 21), new PointF(50, 41), new PointF(1, 21) });
                    using (var b = new SolidBrush(C(0x07080B))) g.FillPolygon(b, new[] { new PointF(1, 21), new PointF(50, 41), new PointF(99, 21), new PointF(99, 23.4f), new PointF(50, 43.6f), new PointF(1, 23.4f) });
                    using (var p = Round(C(0xE8B53F), 1.8f)) { g.DrawBezier(p, 50, 21, 66, 22, 80, 26, 85, 30); g.DrawLine(p, 85, 30, 85, 43); } Oval(g, C(0xE8B53F), 50, 21, 2.8f, 1.8f); Blend(g, 0xFFDD7A, 0xB57A16, 90, 83, 42, 87, 42, 87, 42, 87, 42, 89, 48, 89, 53, 90, 57, 86, 58, 84, 58, 80, 57, 81, 53, 81, 48, 83, 42);
                    break;
                case "beanie":
                    Ball(g, 50, 13, 12, 0xF2F4F7); var wool = new Random(4); using (var p = Round(C(0xFFFFFF, 200), 1.3f)) for (int i = 0; i < 40; i++) { double a = wool.NextDouble() * 6.283, d = 9 + wool.NextDouble() * 5; g.DrawLine(p, 50 + (float)(Math.Cos(a) * d * 0.6), 13 + (float)(Math.Sin(a) * d * 0.6), 50 + (float)(Math.Cos(a) * d), 13 + (float)(Math.Sin(a) * d)); }
                    using (var path = Curve(new float[] { 10, 66, 8, 34, 28, 20, 50, 20, 72, 20, 92, 34, 90, 66, 62, 72, 38, 72, 10, 66 }))
                    {
                        using (var b = new LinearGradientBrush(new Rectangle(6, 18, 88, 54), C(Shade(colour, 0.18)), C(Shade(colour, -0.4)), 25f)) g.FillPath(b, path); g.SetClip(path);
                        using (var p = new Pen(C(0xFFFFFF, 225), 5)) g.DrawBezier(p, 6, 46, 34, 54, 66, 54, 94, 46); using (var p = Round(C(Shade(colour, -0.5), 90), 1)) for (int x = 6; x < 98; x += 5) g.DrawBezier(p, x, 74, x + (50 - x) * 0.1f, 52, x + (50 - x) * 0.4f, 34, x + (50 - x) * 0.75f, 20); g.ResetClip();
                    }
                    Blend(g, Shade(colour, 0.28), Shade(colour, -0.22), 90, 7, 58, 34, 65, 66, 65, 93, 58, 95, 64, 95, 70, 93, 75, 66, 82, 34, 82, 7, 75, 5, 70, 5, 64, 7, 58);
                    using (var p = Round(C(Shade(colour, -0.5), 110), 1.2f)) for (int i = 0; i < 18; i++) { float x = 11 + i * 4.6f, y = 60 + 6 * (float)Math.Sin((x - 7) / 86 * Math.PI); g.DrawLine(p, x, y, x, y + 14); }
                    break;
                case "cap":
                    Blend(g, Shade(colour, 0.25), Shade(colour, -0.4), 25, 15, 42, 14, 14, 32, 3, 50, 3, 68, 3, 86, 14, 85, 42, 62, 46, 38, 46, 15, 42);
                    using (var p = Round(C(Shade(colour, -0.5), 150), 1)) { g.DrawBezier(p, 50, 4, 34, 12, 30, 28, 31, 43); g.DrawBezier(p, 50, 4, 66, 12, 70, 28, 69, 43); } Oval(g, C(Shade(colour, -0.2)), 50, 4, 4, 2);
                    Blend(g, Shade(colour, -0.12), Shade(colour, -0.6), 90, 10, 43, 30, 34, 70, 34, 90, 43, 97, 50, 94, 57, 88, 58, 70, 50, 30, 50, 12, 58, 6, 57, 3, 50, 10, 43); using (var p = Round(C(Shade(colour, 0.4), 130), 0.9f)) g.DrawBezier(p, 9, 53, 30, 45, 70, 45, 91, 53);
                    Oval(g, C(0xFFFFFF), 50, 24, 10, 9.4f); using (var b = new SolidBrush(C(Shade(colour, -0.15)))) g.FillPolygon(b, Star(50, 24.6f, 8, 3.4f));
                    break;
                case "sombrero":
                    Oval(g, C(0x8A5A1C), 50, 33, 49.5f, 12.6f); Oval(g, C(0xE9BE62), 50, 31.4f, 48.4f, 11.4f); using (var p = new Pen(C(0xC2263C), 2)) g.DrawEllipse(p, 6, 23, 88, 17); using (var p = new Pen(C(0x1F8A5B), 1.4f)) g.DrawEllipse(p, 11, 24.4f, 78, 14);
                    Blend(g, 0xF6D88C, 0xB57C2C, 15, 31, 32, 34, 18, 38, 2, 50, 2, 62, 2, 66, 18, 69, 32, 60, 37, 40, 37, 31, 32);
                    Fill(g, C(0xC2263C), 32.6f, 25, 42, 30, 58, 30, 67.4f, 25, 68, 27, 68.6f, 30, 69, 32, 60, 37, 40, 37, 31, 32, 31.4f, 30, 32, 27, 32.6f, 25); using (var b = new SolidBrush(C(0xFFE27A))) for (int i = 0; i < 6; i++) { float x = 36 + i * 5.6f; g.FillPolygon(b, Star(x, 31.6f + (i == 0 || i == 5 ? -1.4f : 0), 2.4f, 1)); }
                    for (int i = 0; i < 13; i++) { double a = Math.PI * (0.06 + i / 12.0 * 0.88); Ball(g, 50 + (float)Math.Cos(a) * 47, 32.4f + (float)Math.Sin(a) * 11.4f, 1.9f, i % 2 == 0 ? 0xC2263C : 0x1F8A5B); }
                    break;
                case "headphones":
                    using (var path = new GraphicsPath()) { path.AddArc(10, 4, 80, 92, 180, 180); using (var p = Round(C(0x0F1116), 9)) g.DrawPath(p, path); using (var p = Round(C(0x3C424F), 5)) g.DrawPath(p, path); using (var p = Round(C(0x8892A6, 180), 1.4f)) g.DrawArc(p, 12, 6, 76, 88, 200, 80); }
                    Both(g, delegate { using (var path = Box(30, 46, 13, 38, 6)) using (var b = new SolidBrush(C(0x15171D))) g.FillPath(b, path); using (var path = Box(37, 44, 12.4f, 42, 6)) using (var b = new LinearGradientBrush(new Rectangle(36, 44, 14, 42), C(Shade(colour, 0.3)), C(Shade(colour, -0.4)), 60f)) g.FillPath(b, path); using (var p = Round(C(0xFFFFFF, 120), 1.4f)) g.DrawLine(p, 41, 52, 41, 66); });
                    break;
                case "helmet":
                    using (var path = new GraphicsPath(FillMode.Alternate)) { path.AddEllipse(1, 1, 98, 98); path.AddEllipse(12, 13, 76, 74); using (var b = new LinearGradientBrush(new Rectangle(0, 0, 100, 100), C(0xFFFFFF), C(0x8D99AA), 60f)) g.FillPath(b, path); }
                    using (var p = new Pen(C(0xE0A93A), 2.6f)) g.DrawEllipse(p, 12, 13, 76, 74); using (var p = new Pen(C(0x5E6978), 1)) { g.DrawEllipse(p, 14, 15, 72, 70); g.DrawEllipse(p, 1.4f, 1.4f, 97, 97); }
                    using (var path = new GraphicsPath()) { path.AddEllipse(13, 14, 74, 72); using (var b = new LinearGradientBrush(new Rectangle(12, 12, 76, 76), C(0x9FD4FF, 80), C(0x9FD4FF, 6), 60f)) g.FillPath(b, path); }
                    Fill(g, C(0xFFFFFF, 105), 22, 44, 24, 30, 34, 21, 46, 19, 38, 26, 30, 34, 28, 48, 26, 48, 24, 46, 22, 44); Oval(g, C(0xFFFFFF, 110), 73, 72, 3, 4);
                    using (var path = Box(3, 44, 9, 16, 3)) using (var b = new SolidBrush(C(0xC2263C))) g.FillPath(b, path); using (var path = Box(88, 44, 9, 16, 3)) using (var b = new SolidBrush(C(0x2E6FD0))) g.FillPath(b, path);
                    break;
                case "elf":
                    Blend(g, 0x3BB067, 0x0F5B30, 40, 17, 64, 20, 38, 34, 16, 60, 8, 74, 4, 86, 12, 90, 26, 80, 22, 72, 24, 74, 34, 80, 46, 82, 54, 83, 64, 62, 58, 38, 58, 17, 64);
                    using (var p = Round(C(0x0A3F20, 130), 1.6f)) { g.DrawBezier(p, 74, 30, 64, 28, 56, 30, 48, 34); g.DrawBezier(p, 76, 42, 68, 40, 62, 42, 56, 44); } Ball(g, 90, 29, 5, 0xE8B53F);
                    using (var b = new LinearGradientBrush(new Rectangle(10, 54, 80, 24), C(0xF04A55), C(0xA31625), 90f)) { var zig = new System.Collections.Generic.List<PointF>(); for (int i = 0; i <= 12; i++) zig.Add(new PointF(14 + i * 6, (i % 2 == 0 ? 72 : 80) - (float)Math.Sin(i / 12.0 * Math.PI) * 5)); zig.Add(new PointF(86, 60)); zig.Add(new PointF(66, 55)); zig.Add(new PointF(34, 55)); zig.Add(new PointF(14, 60)); g.FillPolygon(b, zig.ToArray()); }
                    break;
                case "elfears": Both(g, delegate { Blend(g, 0xF6CDAE, 0xC98A66, 20, 33, 34, 36, 20, 42, 9, 49.6f, 1, 49, 14, 46, 28, 38, 36, 36, 37, 34, 36, 33, 34); Blend(g, 0xD98F74, 0xB56A50, 20, 37, 28, 39, 20, 43, 13, 47, 7, 46, 16, 43, 26, 39, 31, 38, 31, 37, 30, 37, 28); }); break;
                // ---- glasses, masks and beards
                case "hearts": case "stars":
                    using (var p = Round(C(Shade(colour, -0.35)), 3)) { g.DrawBezier(p, 44, 16, 47, 12, 53, 12, 56, 16); g.DrawLine(p, 1, 12, 8, 14); g.DrawLine(p, 99, 12, 92, 14); }
                    foreach (int at in new[] { 26, 74 })
                        using (var path = new GraphicsPath())
                        {
                            if (name == "stars") path.AddPolygon(Star(at, 24, 24, 12)); else path.AddPath(Curve(new float[] { at, 42, at - 14, 30, at - 23, 22, at - 21, 11, at - 18, 0, at - 5, 0, at, 10, at + 5, 0, at + 18, 0, at + 21, 11, at + 23, 22, at + 14, 30, at, 42 }), false);
                            using (var b = new LinearGradientBrush(new Rectangle(0, 0, 100, 46), C(Shade(colour, 0.2), 215), C(Shade(colour, -0.3), 225), 60f)) g.FillPath(b, path);
                            using (var p = Round(C(Shade(colour, -0.25)), 3.4f)) g.DrawPath(p, path); using (var p = Round(C(Shade(colour, 0.6), 200), 0.9f)) g.DrawPath(p, path); Fill(g, C(0xFFFFFF, 95), at - 14, 12, at - 13, 7, at - 9, 5, at - 5, 7, at - 9, 11, at - 11, 15, at - 12, 20, at - 14, 18, at - 14, 15, at - 14, 12);
                        }
                    break;
                case "nerd":
                    using (var p = Round(C(0x14161C), 4.6f)) { g.DrawBezier(p, 43, 15, 46, 10, 54, 10, 57, 15); g.DrawLine(p, 2, 11, 8, 12); g.DrawLine(p, 98, 11, 92, 12); }
                    foreach (int at in new[] { 7, 56 }) using (var path = Box(at, 4, 37, 28, 8)) { using (var b = new LinearGradientBrush(new Rectangle(at, 3, 38, 30), C(0xDFF0FF, 70), C(0xDFF0FF, 18), 50f)) g.FillPath(b, path); using (var p = new Pen(C(0x14161C), 5)) g.DrawPath(p, path); using (var p = Round(C(0xFFFFFF, 130), 2)) { g.DrawLine(p, at + 8, 20, at + 16, 9); g.DrawLine(p, at + 13, 23, at + 23, 9); } }
                    using (var b = new SolidBrush(C(0xF5F6F4))) { g.FillRectangle(b, 46, 8.4f, 8, 6.4f); } break;
                case "threed":
                    using (var path = new GraphicsPath(FillMode.Alternate)) { path.AddPath(Box(1, 2, 98, 32, 3), false); path.AddPath(Box(10, 8, 32, 20, 3), false); path.AddPath(Box(58, 8, 32, 20, 3), false); path.AddPolygon(new[] { new PointF(50, 22), new PointF(57, 35), new PointF(43, 35) }); using (var b = new LinearGradientBrush(new Rectangle(0, 0, 100, 36), C(0xFFFFFF), C(0xCFD5DC), 90f)) g.FillPath(b, path); using (var p = new Pen(C(0x9AA3AE), 0.8f)) g.DrawPath(p, path); }
                    using (var path = Box(10, 8, 32, 20, 3)) using (var b = new SolidBrush(C(0xE0202E, 165))) g.FillPath(b, path); using (var path = Box(58, 8, 32, 20, 3)) using (var b = new SolidBrush(C(0x1E78F0, 165))) g.FillPath(b, path);
                    using (var b = new SolidBrush(C(0xFFFFFF, 70))) foreach (int x in new[] { 14, 62 }) g.FillPolygon(b, new[] { new PointF(x + 6, 9), new PointF(x + 13, 9), new PointF(x + 6, 27), new PointF(x, 27) });
                    break;
                case "goggles":
                    using (var b = new LinearGradientBrush(new Rectangle(0, 14, 100, 18), C(0x3A4050), C(0x14161C), 90f)) g.FillRectangle(b, 0, 14, 100, 17);
                    var lens = new float[] { 7, 14, 10, 2, 34, 1, 50, 1, 66, 1, 90, 2, 93, 14, 97, 34, 84, 46, 68, 46, 58, 46, 58, 36, 50, 36, 42, 36, 42, 46, 32, 46, 16, 46, 3, 34, 7, 14 };
                    Fill(g, C(0x14161C), lens); { var was = g.Transform; g.TranslateTransform(4.2f, 3.4f); g.ScaleTransform(0.916f, 0.86f); using (var path = Curve(lens)) using (var b = new LinearGradientBrush(new Rectangle(0, 0, 100, 48), Color.White, Color.White, 20f) { InterpolationColors = new ColorBlend { Colors = new[] { C(0x5B2BD9), C(0xE0408F), C(0xFF9A3D), C(0xFFE27A) }, Positions = new[] { 0f, 0.4f, 0.75f, 1f } } }) g.FillPath(b, path); g.Transform = was; }
                    Fill(g, C(0xFFFFFF, 110), 16, 12, 24, 7, 40, 6, 48, 7, 38, 10, 28, 13, 20, 22, 17, 20, 15, 16, 16, 12); break;
                case "disguise":
                    Blend(g, 0xF1BD98, 0xBD7B57, 60, 50, 6, 57, 12, 58, 26, 65, 36, 72, 46, 62, 55, 50, 54, 38, 55, 28, 46, 35, 36, 42, 26, 43, 12, 50, 6); Soft(g, C(0xFFFFFF, 130), 46, 38, 8, 7); Oval(g, C(0x6B3A24, 170), 44, 50, 3, 1.8f); Oval(g, C(0x6B3A24, 170), 56, 50, 3, 1.8f);
                    foreach (int at in new[] { 24, 76 }) { Oval(g, C(0xDFF0FF, 45), at, 21, 18, 17); using (var p = new Pen(C(0x101217), 4.6f)) g.DrawEllipse(p, at - 18, 4, 36, 34); } using (var p = Round(C(0x101217), 4.6f)) { g.DrawBezier(p, 42, 17, 46, 11, 54, 11, 58, 17); g.DrawLine(p, 1, 17, 6, 18); g.DrawLine(p, 99, 17, 94, 18); }
                    Both(g, delegate { Blend(g, 0x3A2A20, 0x120B07, 80, 0, 53, 12, 50, 26, 54, 34, 62, 28, 70, 14, 74, 0, 68, 0, 64, 0, 58, 0, 53); using (var p = Round(C(0x6B5342, 150), 0.9f)) for (int i = 0; i < 7; i++) g.DrawBezier(p, 2 + i * 3.6f, 55, 4 + i * 3.6f, 60, 5 + i * 3.7f, 64, 5 + i * 3.8f, 68 - i * 0.6f); });
                    Both(g, delegate { Fill(g, C(0x1B120C), 10, 4, 20, -3, 34, -2, 42, 5, 32, 3, 20, 5, 11, 8, 10, 7, 10, 5, 10, 4); }); break;
                case "mask":
                    using (var path = new GraphicsPath(FillMode.Alternate))
                    {
                        path.AddPath(Curve(new float[] { 50, 9, 60, 3, 82, 0, 99, 8, 96, 26, 86, 40, 70, 40, 60, 40, 55, 32, 50, 31, 45, 32, 40, 40, 30, 40, 14, 40, 4, 26, 1, 8, 18, 0, 40, 3, 50, 9 }), false);
                        path.AddPath(Curve(new float[] { 17, 20, 22, 13, 34, 13, 41, 23, 34, 30, 22, 30, 17, 20 }), false); path.AddPath(Curve(new float[] { 83, 20, 78, 13, 66, 13, 59, 23, 66, 30, 78, 30, 83, 20 }), false);
                        using (var b = new LinearGradientBrush(new Rectangle(0, 0, 100, 44), C(Shade(colour, 0.2)), C(Shade(colour, -0.5)), 70f)) g.FillPath(b, path); using (var p = Round(C(0xFFD25A), 1.6f)) g.DrawPath(p, path);
                    }
                    break;
                case "moustache":
                    Both(g, delegate { Blend(g, Shade(colour, 0.25), Shade(colour, -0.4), 70, 0, 9, 8, 0, 24, 2, 32, 11, 38, 18, 45, 16, 49, 6, 51, 20, 42, 32, 28, 31, 14, 30, 6, 24, 0, 19, 0, 15, 0, 12, 0, 9); using (var p = Round(C(Shade(colour, 0.5), 95), 0.9f)) for (int i = 0; i < 5; i++) g.DrawBezier(p, 3, 9 + i * 2.2f, 14, 7 + i * 3.4f, 26, 14 + i * 3, 38, 22 + i * 1.2f); });
                    break;
                case "beard":
                    using (var path = new GraphicsPath(FillMode.Alternate))
                    {
                        path.AddPath(Curve(new float[] { 2, 2, 8, 18, 16, 26, 28, 24, 38, 15, 62, 15, 72, 24, 84, 26, 92, 18, 98, 2, 100, 34, 96, 58, 82, 74, 72, 86, 60, 91, 50, 91, 40, 91, 28, 86, 18, 74, 4, 58, 0, 34, 2, 2 }), false); path.AddPath(Curve(new float[] { 34, 34, 42, 29, 58, 29, 66, 34, 62, 47, 38, 47, 34, 34 }), false);
                        using (var b = new LinearGradientBrush(new Rectangle(0, 0, 100, 92), C(Shade(colour, 0.2)), C(Shade(colour, -0.35)), 80f)) g.FillPath(b, path); g.SetClip(path);
                        var hair = new Random(6); for (int i = 0; i < 260; i++) { float x = (float)hair.NextDouble() * 100, y = 10 + (float)hair.NextDouble() * 76, bend = (x - 50) * 0.08f; using (var p = Round(C(Shade(colour, i % 2 == 0 ? 0.4 : -0.45), 85), 0.9f)) g.DrawBezier(p, x, y, x - bend, y + 4, x + 1.4f, y + 8, x - bend * 1.6f, y + 13); } g.ResetClip();
                    }
                    break;
                // ---- faces
                case "clown":
                    foreach (int at in new[] { 28, 72 }) { Fill(g, C(0x2E7BE0, 215), at, 0, at + 5, 12, at + 6, 16, at + 7, 20, at + 3, 23, at - 3, 23, at - 7, 20, at - 6, 16, at - 5, 12, at, 0); Fill(g, C(0x2E7BE0, 215), at - 5, 44, at - 2, 45, at + 2, 45, at + 5, 44, at + 3, 50, at + 1, 54, at, 60, at - 1, 54, at - 3, 50, at - 5, 44); }
                    foreach (int at in new[] { 14, 86 }) { Soft(g, C(0xF0384A, 235), at, 62, 13, 13); Oval(g, C(0xF0384A, 150), at, 62, 8, 8); }
                    using (var path = new GraphicsPath(FillMode.Alternate)) { path.AddPath(Curve(new float[] { 12, 71, 26, 74, 36, 69, 50, 70, 64, 69, 74, 74, 88, 71, 86, 92, 66, 99, 50, 99, 34, 99, 14, 92, 12, 71 }), false); path.AddPath(Curve(new float[] { 31, 80, 42, 79, 58, 79, 69, 80, 62, 91, 38, 91, 31, 80 }), false); using (var b = new SolidBrush(C(0xFFFFFF, 238))) g.FillPath(b, path); using (var p = Round(C(0xD81E32), 2.6f)) g.DrawPath(p, path); }
                    Ball(g, 50, 58, 13, 0xE8202F); break;
                case "wig":
                    var curls = new Random(9); int[] dyes = { 0xF2545B, 0xF7B538, 0x3BB273, 0x3A86FF, 0xB15EFF };
                    for (int i = 0; i < 120; i++) { double a = Math.PI * (0.93 + curls.NextDouble() * 1.14), d = 32 + curls.NextDouble() * 12; float x = 50 + (float)(Math.Cos(a) * d * 1.02), y = 50 + (float)(Math.Sin(a) * d) + (Math.Abs(Math.Cos(a)) > 0.8 ? (float)curls.NextDouble() * 24 : 0); int dye = dyes[(int)((a / Math.PI - 0.9) * 4.1) % 5]; Ball(g, x, y, 5 + (float)curls.NextDouble() * 3, dye); }
                    break;
                case "skeleton":
                    g.TranslateTransform(12, 17); g.ScaleTransform(0.76f, 0.76f);
                    using (var path = new GraphicsPath(FillMode.Alternate)) { path.AddPath(Curve(new float[] { 50, -22, 88, -22, 102, 6, 98, 38, 96, 62, 86, 70, 82, 84, 74, 100, 62, 106, 50, 106, 38, 106, 26, 100, 18, 84, 14, 70, 4, 62, 2, 38, -2, 6, 12, -22, 50, -22 }), false); using (var b = new LinearGradientBrush(new Rectangle(-4, -24, 108, 132), C(0xF8F5EA, 226), C(0xC9C3AE, 226), 80f)) g.FillPath(b, path); }
                    foreach (int at in new[] { 27, 73 }) { Soft(g, C(0x08080A, 255), at, 34, 24, 22); Oval(g, C(0x08080A, 205), at, 34, 15, 14); }
                    Both(g, delegate { Fill(g, C(0x08080A, 245), 0, 50, 5, 52, 8, 62, 7, 68, 4, 70, 2, 68, 0, 64, 0, 60, 0, 54, 0, 50); Soft(g, C(0x3A3630, 190), 40, 74, 12, 15); });
                    using (var p = Round(C(0x15120E, 235), 1.8f)) { g.DrawBezier(p, 20, 82, 38, 88, 62, 88, 80, 82); for (int i = 0; i < 9; i++) { float x = 26 + i * 6, y = 84 + (float)Math.Sin((x - 20) / 60 * Math.PI) * 3; g.DrawLine(p, x, y - 6, x, y + 6); } } using (var p = Round(C(0x4A4438, 150), 1)) { g.DrawLines(p, new[] { new PointF(62, -16), new PointF(66, -8), new PointF(62, -3), new PointF(68, 5) }); g.DrawLines(p, new[] { new PointF(18, 6), new PointF(22, 12), new PointF(18, 16) }); }
                    break;
                case "whiskers":
                    using (var p = Round(C(colour == 0xFFFFFF ? 0xFFFFFF : 0x15131A, 235), 1.1f)) Both(g, delegate { g.DrawBezier(p, 14, 20, 28, 14, 38, 10, 49, 11); g.DrawBezier(p, 14, 24, 28, 23, 40, 22, 49.6f, 25); g.DrawBezier(p, 14, 28, 28, 31, 38, 36, 47, 40); });
                    Blend(g, Shade(colour == 0xFFFFFF ? 0xF59BB0 : colour, 0.3), Shade(colour == 0xFFFFFF ? 0xF59BB0 : colour, -0.2), 90, 50, 18, 45, 14, 40, 8, 43, 5, 46, 3, 54, 3, 57, 5, 60, 8, 55, 14, 50, 18); using (var p = Round(C(0x2A1A20, 200), 1.2f)) { g.DrawLine(p, 50, 17, 50, 23); g.DrawBezier(p, 50, 23, 47, 28, 42, 27, 40, 24); g.DrawBezier(p, 50, 23, 53, 28, 58, 27, 60, 24); } Oval(g, C(0xFFFFFF, 150), 46.6f, 6.4f, 2, 1.2f);
                    break;
                case "dogears":
                    Both(g, delegate { Blend(g, 0xA5683A, 0x5A3216, 60, 14, 8, 26, -2, 40, 2, 45, 16, 51, 36, 50, 60, 42, 70, 34, 74, 28, 60, 27, 46, 26, 32, 22, 24, 12, 18, 11, 14, 12, 11, 14, 8); Blend(g, 0x6E4022, 0x3C200E, 80, 29, 16, 38, 14, 43, 24, 45, 38, 46, 52, 43, 62, 39, 65, 34, 62, 33, 50, 33, 40, 33, 30, 32, 22, 29, 16); using (var p = Round(C(0xD59B66, 120), 1.2f)) g.DrawBezier(p, 16, 9, 26, 2, 38, 4, 43, 16); });
                    break;
                case "dognose":
                    Soft(g, C(0xE9C9A4, 210), 50, 42, 50, 32); Blend(g, 0x3A2E2E, 0x0B0808, 90, 50, 40, 36, 38, 18, 28, 20, 14, 22, 2, 78, 2, 80, 14, 82, 28, 64, 38, 50, 40); Oval(g, C(0xFFFFFF, 165), 38, 11, 9, 4); Oval(g, C(0x000000), 35, 24, 5, 3.6f); Oval(g, C(0x000000), 65, 24, 5, 3.6f);
                    using (var p = Round(C(0x2A1812, 220), 3)) { g.DrawLine(p, 50, 40, 50, 50); g.DrawBezier(p, 50, 50, 44, 64, 28, 64, 20, 54); g.DrawBezier(p, 50, 50, 56, 64, 72, 64, 80, 54); } using (var b = new SolidBrush(C(0x4A2E20, 200))) foreach (int x in new[] { 18, 26, 22, 78, 74, 82 }) g.FillEllipse(b, x - 1.5f, 40 + x * 7 % 9, 3, 3); break;
                case "tongue":
                    Blend(g, 0xF7788C, 0xD43D58, 90, 14, 4, 34, 0, 66, 0, 86, 4, 92, 50, 96, 90, 84, 112, 72, 130, 28, 130, 16, 112, 4, 90, 8, 50, 14, 4); using (var p = Round(C(0xA82740, 170), 4)) g.DrawBezier(p, 50, 8, 48, 40, 52, 64, 50, 92); Oval(g, C(0xFFFFFF, 90), 32, 86, 8, 16); break;
                case "bunny":
                    Both(g, delegate { Blend(g, 0xFFFFFF, 0xC9CFD8, 30, 7, 120, 0, 84, 2, 30, 18, 6, 26, -4, 36, 2, 37, 20, 38, 56, 32, 96, 25, 122, 18, 124, 12, 122, 7, 120); Blend(g, 0xFFC2D0, 0xE88BA5, 80, 13, 106, 9, 80, 12, 40, 20, 20, 25, 10, 30, 14, 30, 26, 31, 56, 26, 90, 21, 108, 18, 110, 16, 109, 13, 106); }); break;
                case "pandaears": case "mouseears": case "tigerears":
                    int fur = name == "pandaears" ? 0x1C1D22 : name == "mouseears" ? 0x8E97A6 : 0xF08A24, inside = name == "pandaears" ? 0x3A3C44 : name == "mouseears" ? 0xF5A9BA : 0xFFF1DC; float big = name == "mouseears" ? 22 : 16;
                    Both(g, delegate { Ball(g, 48 - big, 3 + big, big, fur); Soft(g, C(inside, 255), 48 - big, 5 + big, big * 0.78f, big * 0.78f); Oval(g, C(inside, 150), 48 - big, 5 + big, big * 0.55f, big * 0.55f); if (name == "tigerears") using (var p = Round(C(0x1C120A), 3)) g.DrawArc(p, 50 - big * 2, 5, big * 2 - 4, big * 2 - 4, 235, 70); }); break;
                case "pigears":
                    Both(g, delegate { Blend(g, 0xFFB9C6, 0xE87F98, 60, 14, 44, 14, 22, 24, 6, 44, 2, 50, 16, 46, 36, 36, 46, 28, 42, 20, 42, 14, 44); Blend(g, 0xE8849B, 0xC65C78, 60, 21, 38, 22, 24, 30, 13, 42, 10, 44, 20, 40, 32, 34, 38, 30, 36, 26, 36, 21, 38); }); break;
                case "snout":
                    Oval(g, C(0xB9546C), 50, 38, 48, 35); Oval(g, C(0xFF9FB2), 50, 36, 46, 33); Soft(g, C(0xFFFFFF, 130), 42, 20, 30, 14); Oval(g, C(0x8E3148), 33, 38, 9, 14); Oval(g, C(0x8E3148), 67, 38, 9, 14); Oval(g, C(0x5E1B2D), 34, 40, 6, 11); Oval(g, C(0x5E1B2D), 66, 40, 6, 11); break;
                case "pandaeyes":
                    foreach (int s in new[] { -1, 1 }) { var was = g.Transform; g.TranslateTransform(50 + s * 23, 50); g.RotateTransform(s * -28); using (var path = new GraphicsPath(FillMode.Alternate)) { path.AddEllipse(-17, -22, 34, 48); path.AddEllipse(-9, -9, 18, 15); using (var b = new SolidBrush(C(0x15161A, 225))) g.FillPath(b, path); } g.Transform = was; } break;
                case "tigerface":
                    g.TranslateTransform(12, 17); g.ScaleTransform(0.76f, 0.76f);
                    foreach (int at in new[] { 14, 86 }) Soft(g, C(0xF08A24, 175), at, 62, 24, 40); Soft(g, C(0xF08A24, 190), 50, 6, 52, 30); Soft(g, C(0xFFFFFF, 190), 50, 84, 30, 18);
                    Both(g, delegate { foreach (int i in new[] { 0, 1, 2 }) { Fill(g, C(0x1C120A, 235), 50, 46 + i * 13, 42, 45 + i * 13, 34, 48 + i * 12, 27 + i * 2, 53 + i * 11, 35, 53 + i * 12, 43, 52 + i * 13, 50, 53 + i * 13, 50, 51 + i * 13, 50, 48 + i * 13, 50, 46 + i * 13); } Fill(g, C(0x1C120A, 235), 6, -8, 12, 2, 13, 9, 11, 18, 8, 10, 4, 0, 1, -6, 2, -8, 4, -9, 6, -8); Fill(g, C(0x1C120A, 235), 20, -8, 27, 0, 30, 7, 30, 15, 25, 9, 19, 2, 15, -5, 16, -8, 18, -9, 20, -8); }); break;
                case "horns":
                    Both(g, delegate { Blend(g, 0xF24B3E, 0x5E0A0C, 200, 14, 44, 22, 46, 42, 40, 44, 18, 44.6f, 10, 43, 4, 39, 1, 40, 14, 32, 24, 18, 28, 12, 30, 11, 40, 14, 44); using (var p = Round(C(0x3E0506, 170), 1.2f)) { g.DrawBezier(p, 20, 28, 22, 34, 22, 38, 21, 44); g.DrawBezier(p, 28, 25, 31, 30, 33, 35, 32, 41); g.DrawBezier(p, 35, 18, 38, 22, 41, 26, 41, 30); } }); break;
                case "horn":
                    Blend(g, 0xFFF3FA, 0xD79BE8, 0, 50, 2, 64, 70, 78, 140, 90, 196, 74, 210, 26, 210, 10, 196, 22, 140, 36, 70, 50, 2); using (var path = Curve(new float[] { 50, 2, 64, 70, 78, 140, 90, 196, 74, 210, 26, 210, 10, 196, 22, 140, 36, 70, 50, 2 })) { g.SetClip(path); int[] pearl = { 0xFF9ECF, 0xFFD98A, 0x8FE3FF, 0xC7A2FF }; for (int i = 0; i < 9; i++) using (var p = Round(C(pearl[i % 4], 230), 8)) g.DrawBezier(p, -10, 48 + i * 23, 30, 60 + i * 23, 70, 48 + i * 21, 110, 20 + i * 22); g.ResetClip(); } break;
                // ---- from the side, facing right
                case "capside":
                    Blend(g, Shade(colour, 0.25), Shade(colour, -0.42), 35, 1, 42, 1, 24, 10, 8, 30, 2, 50, 6, 60, 20, 63, 38, 62, 43, 40, 46, 16, 46, 1, 42);
                    using (var p = Round(C(Shade(colour, -0.5), 150), 1)) { g.DrawBezier(p, 31, 3, 24, 14, 22, 30, 23, 45); g.DrawBezier(p, 31, 3, 46, 10, 52, 26, 53, 44); } Oval(g, C(Shade(colour, -0.2)), 31, 3, 4, 1.8f);
                    Blend(g, Shade(colour, -0.05), Shade(colour, -0.6), 90, 56, 36, 68, 35, 84, 38, 97, 44, 99, 47, 92, 48, 76, 46, 56, 46, 52, 44, 56, 36); using (var p = Round(C(Shade(colour, 0.45), 140), 0.9f)) g.DrawBezier(p, 60, 37, 72, 36, 86, 39, 97, 45);
                    break;
                case "phoneside":
                    using (var p = Round(C(0x0F1116), 17)) g.DrawLine(p, 50, 10, 50, 190); using (var p = Round(C(0x3C424F), 11)) g.DrawLine(p, 50, 10, 50, 190); using (var p = Round(C(0x8892A6, 170), 2)) g.DrawLine(p, 47, 10, 47, 182);
                    Oval(g, C(0x101217), 50, 210, 43, 49); using (var path = new GraphicsPath()) { path.AddEllipse(13, 167, 74, 86); using (var b = new LinearGradientBrush(new Rectangle(12, 166, 76, 88), C(Shade(colour, 0.35)), C(Shade(colour, -0.45)), 60f)) g.FillPath(b, path); }
                    using (var p = Round(C(Shade(colour, -0.55), 190), 2.4f)) g.DrawEllipse(p, 28, 184, 44, 52); Soft(g, C(0xFFFFFF, 120), 36, 188, 20, 18); break;
                case "wigside":
                    var side = new Random(5); int[] shades = { 0xF2545B, 0xF7B538, 0x3BB273, 0x3A86FF, 0xB15EFF };
                    for (int i = 0; i < 230; i++) { double a = Math.PI * (0.62 + side.NextDouble() * 1.13), d = 8 + Math.Sqrt(side.NextDouble()) * 35; if (a > Math.PI * 1.45) d = 27 + side.NextDouble() * 15; float x = 50 + (float)(Math.Cos(a) * d * 1.02), y = 50 + (float)(Math.Sin(a) * d); Ball(g, x, y, 5.4f + (float)side.NextDouble() * 3, shades[Math.Max(0, Math.Min(4, (int)((a / Math.PI - 0.62) * 4.5)))]); }
                    break;
                // ---- for the special effects
                case "lamp":
                    Soft(g, C(0xFFFFFF, 90), 50, 50, 50, 50); Blend(g, Shade(colour, 0.65), Shade(colour, -0.1), 60, 50, 3, 74, 9, 90, 28, 91, 50, 80, 72, 70, 88, 67, 106, 33, 106, 30, 88, 20, 72, 9, 50, 10, 28, 26, 9, 50, 3);
                    using (var p = Round(C(Shade(colour, -0.35)), 2.6f)) { g.DrawBezier(p, 40, 104, 40, 80, 30, 66, 34, 54); g.DrawBezier(p, 60, 104, 60, 80, 70, 66, 66, 54); g.DrawBezier(p, 34, 54, 42, 66, 46, 44, 50, 56); g.DrawBezier(p, 50, 56, 54, 44, 58, 66, 66, 54); }
                    using (var path = Box(32, 104, 36, 32, 5)) using (var b = new LinearGradientBrush(new Rectangle(31, 100, 38, 40), C(0xE4E9F0), C(0x707A88), 0f)) g.FillPath(b, path); using (var p = Round(C(0x4C5562), 2.4f)) foreach (int y in new[] { 112, 120, 128 }) g.DrawLine(p, 33, y, 67, y - 2);
                    Oval(g, C(0x30363F), 50, 138, 10, 5); Soft(g, C(0xFFFFFF, 220), 32, 32, 13, 18); break;
                case "puff":
                    foreach (var at in new[] { new[] { 50, 50, 44 }, new[] { 34, 44, 30 }, new[] { 66, 42, 30 }, new[] { 42, 66, 28 }, new[] { 64, 64, 30 } }) Soft(g, C(0xF4F6FA, 190), at[0], at[1], at[2], at[2]); break;
                case "lips":
                    using (var under = Round(C(Shade(colour, -0.35), 60), 1.4f))
                    {
                        Blend(g, Shade(colour, 0.12), Shade(colour, -0.12), 90, 3, 29, 20, 14, 36, 4, 50, 11, 64, 4, 80, 14, 97, 29, 76, 27, 50, 30, 24, 27, 3, 29);
                        Blend(g, Shade(colour, 0.1), Shade(colour, -0.18), 90, 6, 33, 26, 32, 50, 35, 74, 32, 94, 33, 82, 48, 64, 58, 50, 60, 36, 58, 18, 48, 6, 33);
                        // Bare lines, as a real kiss leaves.
                        var was = g.CompositingMode; g.CompositingMode = CompositingMode.SourceCopy; using (var gap = Round(Color.FromArgb(90, C(colour)), 1.3f)) for (int i = 0; i < 11; i++) { float x = 14 + i * 7.2f, lean = (x - 50) * 0.09f; g.DrawLine(gap, x, 15 + Math.Abs(i - 5) * 1.6f, x + lean, 25); g.DrawLine(gap, x, 38, x + lean, 53 - Math.Abs(i - 5) * 2); } g.CompositingMode = was;
                    } break;
                case "carrot": Blend(g, 0xFFA645, 0xCF5A10, 80, 4, 20, 6, 4, 26, 4, 40, 8, 62, 14, 82, 22, 98, 31, 78, 33, 54, 36, 34, 37, 16, 38, 2, 34, 4, 20); using (var p = Round(C(0xA8440A, 170), 1.8f)) { g.DrawLine(p, 24, 9, 30, 14); g.DrawLine(p, 44, 31, 48, 25); g.DrawLine(p, 60, 17, 63, 22); } break;
                case "dollar": Oval(g, C(0x0F4F2A), 50, 50, 49, 49); Oval(g, C(0xF5FFF3), 50, 50, 45, 45); Words(g, "$", 78, C(0x1F9A4C), 51, 54); break;
case "patch": using (var p = Round(C(0x08090C), 2.4f)) { g.DrawLine(p, 1, 8, 20, 16); g.DrawLine(p, 99, 3, 40, 17); } Fill(g, C(0x08090C), 16, 15, 22, 11, 38, 11, 44, 15, 46, 26, 40, 36, 30, 36, 20, 36, 14, 26, 16, 15); using (var p = Round(C(0x3A3F4C), 1)) g.DrawBezier(p, 18, 17, 24, 14, 36, 14, 42, 17); break;
                default: DrawGesture(g, name, colour); break;
            }
        }
    }
}
