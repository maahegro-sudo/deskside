// Drawings for the seasons and holidays, shared by the effects and the backgrounds. Each sits on a sheet 100 across.
using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Deskside
{
    partial class Art
    {
        static double TallSeason(string name)
        {
            switch (name)
            {
                case "pumpkin": case "gourd": return 92;
                case "witchhat": return 98;
                case "bat": return 52;
                case "ghost": return 118;
                case "spider": return 80;
                case "candy": return 50;
                case "candycorn": return 112;
                case "witch": return 74;
                case "maple": return 102;
                case "acorn": return 118;
                case "corn": return 170;
                case "pilgrim": return 74;
                case "turkeyhat": return 72;
                case "treehat": return 128;
                case "bell": return 108;
                case "bottle": return 300;
                case "flute": return 260;
                case "packet": return 140;
                case "cracker": return 210;
                case "redlantern": return 150;
                case "dragon": return 84;
                case "year": return 58;
                case "collar": return 66;
                case "glitterhat": return 84;
                case "letter": return 68;
                case "arrow": return 22;
                case "heartband": return 58;
                case "clover": case "luckyclover": return 108;
                case "lephat": return 84;
                case "cloverspecs": return 50;
                case "pot": return 98;
                case "egg": return 128;
                case "shelltop": return 72;
                case "shell": return 76;
                case "chickhat": return 108;
                case "bonnet": return 58;
                case "rabbit": return 78;
                case "sunhat": return 46;
                case "divemask": return 54;
                case "snorkel": return 330;
                case "palm": return 58;
                case "icecream": return 176;
                case "popsicle": return 196;
                case "samhat": return 100;
                case "flagspecs": return 38;
                case "pennant": return 116;
                case "cakehat": case "cake": return 98;
                case "feathermask": return 108;
                case "diya": return 60;
                case "menorah": return 92;
                case "dreidel": return 136;
                case "papel": return 84;
                case "flame": return 170;
                default: return 100;
            }
        }

        // ---- tools

        // A closed outline that passes smoothly through its points.
        static GraphicsPath Loop(float bend, params float[] p) { var path = new GraphicsPath(); path.AddClosedCurve(Dots(p), bend); return path; }
        static PointF[] Dots(float[] p) { var all = new PointF[p.Length / 2]; for (int i = 0; i < all.Length; i++) all[i] = new PointF(p[i * 2], p[i * 2 + 1]); return all; }
        static void Tone(Graphics g, GraphicsPath path, int from, int to, float angle, int alpha = 255) { using (path) { var box = path.GetBounds(); box.Inflate(1, 1); using (var b = new LinearGradientBrush(box, C(from, alpha), C(to, alpha), angle)) g.FillPath(b, path); } }
        static void Tone(Graphics g, int from, int to, float angle, float bend, params float[] p) { Tone(g, Loop(bend, p), from, to, angle); }
        static void Poly(Graphics g, Color c, params float[] p) { using (var b = new SolidBrush(c)) g.FillPolygon(b, Dots(p)); }
        static void Line(Graphics g, Color c, float width, params float[] p) { using (var pen = Round(c, width)) if (p.Length == 4) g.DrawLine(pen, p[0], p[1], p[2], p[3]); else g.DrawCurve(pen, Dots(p), 0.5f); }
        static void At(Graphics g, float x, float y, float turn, float size, Action draw) { var was = g.Transform; g.TranslateTransform(x, y); g.RotateTransform(turn); g.ScaleTransform(size, size); draw(); g.Transform = was; }
        // Draws once as given and once mirrored about the middle of the sheet.
        static void Twice(Graphics g, Action draw) { draw(); var was = g.Transform; g.TranslateTransform(100, 0); g.ScaleTransform(-1, 1); draw(); g.Transform = was; }
        static void Orb(Graphics g, float x, float y, float r, int light, int dark) { using (var path = new GraphicsPath()) { path.AddEllipse(x - r, y - r, r * 2, r * 2); using (var b = new PathGradientBrush(path) { CenterPoint = new PointF(x - r * 0.3f, y - r * 0.35f), CenterColor = C(light), SurroundColors = new[] { C(dark) } }) { b.SetSigmaBellShape(1f, 0.95f); g.FillPath(b, path); } } Soft(g, C(0xFFFFFF, 180), x - r * 0.36f, y - r * 0.44f, r * 0.34f, r * 0.24f); }
        // One drawing inside another: its middle and width on this sheet.
        static void Inside(Graphics g, string name, int colour, float x, float y, float wide, float turn = 0) { At(g, x, y, turn, wide / 100, delegate { g.TranslateTransform(-50, (float)-TallAll(name) / 2); Draw(g, name, colour); }); }
        static double TallAll(string name) { return name == "crown" ? 62 : name == "balloon" ? 130 : name == "bauble" ? 122 : Tall(name); }
        static GraphicsPath EggShape(float x, float y, float r, float high) { return Curve(new[] { x, y - high * 0.55f, x + r * 0.72f, y - high * 0.55f, x + r, y - high * 0.02f, x + r, y + high * 0.12f, x + r, y + high * 0.36f, x + r * 0.55f, y + high * 0.45f, x, y + high * 0.45f, x - r * 0.55f, y + high * 0.45f, x - r, y + high * 0.36f, x - r, y + high * 0.12f, x - r, y - high * 0.02f, x - r * 0.72f, y - high * 0.55f, x, y - high * 0.55f }); }

        // Lettering with an outline, for the few effects that say something.
        public Sprite Say(string text, int size, int top, int low, int edge)
        {
            size = (int)Math.Pow(1.25, Math.Ceiling(Math.Log(Math.Max(12, size), 1.25))); int wide = (int)(size * (text.Length * 0.66 + 0.7));
            return Layer("say " + text + top + "/" + low + "/" + edge, wide, (int)(size * 1.45), delegate(Graphics g)
            {
                using (var path = new GraphicsPath()) using (var mid = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                {
                    using (var family = Family()) path.AddString(text, family, (int)FontStyle.Bold, size, new RectangleF(-wide, 0, wide * 3, size * 1.45f), mid); var box = path.GetBounds(); if (box.Width > wide * 0.94f) using (var m = new Matrix()) { float k = wide * 0.94f / box.Width; m.Translate(wide / 2f, size * 0.72f); m.Scale(k, k); m.Translate(-wide / 2f, -size * 0.72f); path.Transform(m); box = path.GetBounds(); }
                    using (var p = new Pen(C(edge, 90), size * 0.2f) { LineJoin = LineJoin.Round }) { g.TranslateTransform(0, size * 0.05f); g.DrawPath(p, path); g.TranslateTransform(0, -size * 0.05f); }
                    using (var p = new Pen(C(edge), size * 0.13f) { LineJoin = LineJoin.Round }) g.DrawPath(p, path); box.Inflate(1, 1); using (var b = new LinearGradientBrush(box, C(top), C(low), 90f)) g.FillPath(b, path);
                }
            });
        }
        static FontFamily Family() { foreach (string name in new[] { "Segoe UI Black", "Arial Black", "Segoe UI" }) try { return new FontFamily(name); } catch (ArgumentException) { } return new FontFamily(System.Drawing.Text.GenericFontFamilies.SansSerif); }

        static void DrawSeason(Graphics g, string name, int colour)
        {
            switch (name)
            {
                // ---- Halloween
                case "pumpkin": case "gourd":
                    Tone(g, 0x7C9A3B, 0x3E5A1C, 0, 0.4f, 44, 26, 45, 14, 40, 4, 48, 1, 55, 8, 56, 18, 58, 26);
                    foreach (var r in new[] { new[] { 20f, 19 }, new[] { 80f, 19 }, new[] { 34f, 21 }, new[] { 66f, 21 }, new[] { 50f, 19 } })
                        using (var path = new GraphicsPath()) { path.AddEllipse(r[0] - r[1], 20 + Math.Abs(r[0] - 50) * 0.1f, r[1] * 2, 70 - Math.Abs(r[0] - 50) * 0.2f); using (var b = new PathGradientBrush(path) { CenterPoint = new PointF(r[0] - 4, 42), CenterColor = C(0xFFA53A), SurroundColors = new[] { C(0xC24A08) } }) { b.SetSigmaBellShape(1f, 0.95f); g.FillPath(b, path); } }
                    Soft(g, C(0xFFFFFF, 90), 34, 34, 13, 8); if (name == "gourd") break;
                    foreach (int pass in new[] { 0, 1 }) { Color c = pass == 0 ? C(0x5A1C04) : C(0xFFE45C); float i = pass * 1.7f; Both(g, delegate { Poly(g, c, 11 + i, 52 - i, 20, 36 + i * 1.7f, 31 - i, 52 - i); }); Poly(g, c, 45 + i, 60 - i * 0.6f, 50, 53 + i * 1.5f, 55 - i, 60 - i * 0.6f); Poly(g, c, 20 + i * 1.3f, 63 + i, 30, 67 + i, 34, 72 + i, 38, 68 + i, 50, 70 + i, 62, 68 + i, 66, 72 + i, 70, 67 + i, 80 - i * 1.3f, 63 + i, 74 - i, 76 - i, 63, 83 - i, 58, 78 - i, 53, 85 - i, 47, 85 - i, 42, 78 - i, 37, 83 - i, 26 + i, 76 - i); }
                    break;
                case "witchhat":
                    Oval(g, C(0x120A1C), 50, 84, 49.5f, 13); Oval(g, C(0x2A1A40), 50, 82, 48, 11.4f);
                    Tone(g, 0x4B2F72, 0x140B22, 10, 0.35f, 22, 80, 31, 56, 39, 34, 45, 18, 56, 5, 70, 4, 82, 13, 72, 13, 63, 18, 64, 34, 70, 58, 78, 80, 64, 88, 36, 88);
                    Tone(g, 0xF28A1E, 0xB4540A, 0, 0.2f, 26, 68, 38, 74, 62, 74, 74, 68, 77, 79, 63, 87, 37, 87, 23, 79);
                    using (var path = Box(42, 70, 16, 15, 2)) using (var p = new Pen(C(0xFFE07A), 3.2f)) g.DrawPath(p, path); Line(g, C(0x0B0612, 150), 1.6f, 64, 24, 56, 24, 50, 30); Line(g, C(0x0B0612, 150), 1.6f, 66, 42, 58, 42, 48, 48); Line(g, C(0x9B78D0, 120), 1.6f, 34, 58, 41, 38, 48, 20);
                    break;
                case "bat":
                    Both(g, delegate { Tone(g, Loop(0.18f, 0, 14, 7, 20, 12, 10, 26, 0, 40, 6, 50, 24, 40, 24, 34, 30, 33, 37, 25, 30, 17, 33, 13, 42, 7, 36, 0, 48), 0x3B2A4E, 0x0C0714, 80); Line(g, C(0x6A4F88, 150), 0.9f, 10, 14, 26, 2, 34, 29); Line(g, C(0x6A4F88, 150), 0.9f, 10, 16, 24, 8, 17, 32); });
                    Tone(g, 0x4A3560, 0x120A1C, 90, 0.35f, 41, 3, 45, 9, 55, 9, 59, 3, 60, 18, 57, 40, 50, 48, 43, 40, 40, 18); foreach (int at in new[] { 46, 54 }) { Oval(g, C(0xFFB52E), at, 17, 2.4f, 2.6f); Oval(g, C(0x1A0A00), at, 17.4f, 1, 1.4f); } Poly(g, C(0xFFFFFF), 47, 23, 49, 23, 48, 27); Poly(g, C(0xFFFFFF), 51, 23, 53, 23, 52, 27);
                    break;
                case "ghost":
                    Tone(g, Loop(0.45f, 50, 2, 76, 14, 86, 44, 90, 74, 97, 104, 85, 108, 76, 102, 66, 115, 56, 104, 45, 116, 36, 104, 26, 113, 16, 104, 4, 106, 11, 74, 14, 44, 24, 14), 0xFFFFFF, 0xB9C6EA, 75, 238);
                    Soft(g, C(0xFFFFFF, 230), 40, 30, 22, 22); Oval(g, C(0x1B1B2E), 37, 42, 7, 10); Oval(g, C(0x1B1B2E), 63, 42, 7, 10); Oval(g, C(0xFFFFFF), 35, 38, 2.4f, 3.2f); Oval(g, C(0xFFFFFF), 61, 38, 2.4f, 3.2f); Oval(g, C(0x1B1B2E), 50, 65, 8, 11); Oval(g, C(0xF07A9A), 50, 71, 5, 4.4f); Soft(g, C(0xFF8FB0, 150), 25, 56, 9, 6); Soft(g, C(0xFF8FB0, 150), 75, 56, 9, 6);
                    break;
                case "spider":
                    Both(g, delegate { foreach (var l in new[] { new[] { 42f, 40, 22, 14, 6, 26 }, new[] { 40f, 45, 14, 32, 2, 50 }, new[] { 41f, 50, 16, 52, 6, 74 }, new[] { 43f, 54, 26, 66, 22, 79 } }) using (var p = Round(C(0x17121F), 3.4f)) g.DrawLines(p, Dots(l)); });
                    Ball(g, 50, 50, 23, 0x2C2438); Ball(g, 50, 26, 13, 0x3A3048); foreach (int s in new[] { -1, 1 }) { Oval(g, C(0xFF4433), 50 + s * 5, 24, 3.4f, 4); Oval(g, C(0xFFE0D0), 50 + s * 5 - 1, 23, 1.1f, 1.3f); Line(g, C(0xE8E4F0), 1.8f, 50 + s * 3, 36, 50 + s * 2, 41); } Poly(g, C(0xD02030, 220), 44, 50, 56, 50, 50, 57); Poly(g, C(0xD02030, 220), 44, 66, 56, 66, 50, 59);
                    break;
                case "web":
                    foreach (int pass in new[] { 0, 1 })
                    {
                        Color c = pass == 0 ? C(0, 70) : C(0xF2F4FF, 215); float move = pass == 0 ? 0.7f : 0, wide = pass == 0 ? 1.1f : 0.62f; var ends = new[] { 97f, 82, 92, 74, 90, 80, 96 };
                        for (int i = 0; i < 7; i++) { double a = i * Math.PI / 12; Line(g, c, wide, move, move, (float)Math.Cos(a) * ends[i] + move, (float)Math.Sin(a) * ends[i] + move); }
                        for (int r = 1; r < 8; r++) for (int i = 0; i < 6; i++) { double a = i * Math.PI / 12, b = a + Math.PI / 12, m = (a + b) / 2; float q = r / 8f, w = q * q * 0.35f + q * 0.62f; Line(g, c, wide * 0.85f, (float)Math.Cos(a) * ends[i] * w + move, (float)Math.Sin(a) * ends[i] * w + move, (float)Math.Cos(m) * (ends[i] + ends[i + 1]) / 2 * w * 0.86f + move, (float)Math.Sin(m) * (ends[i] + ends[i + 1]) / 2 * w * 0.86f + move, (float)Math.Cos(b) * ends[i + 1] * w + move, (float)Math.Sin(b) * ends[i + 1] * w + move); }
                    }
                    break;
                case "candy":
                    Twice(g, delegate { Tone(g, Loop(0.15f, 30, 25, 6, 5, 9, 14, 2, 18, 8, 25, 2, 32, 9, 36, 6, 45), Shade(colour, 0.35), Shade(colour, -0.2), 0); Line(g, C(0xFFFFFF, 150), 1.4f, 27, 24, 10, 12); Line(g, C(0xFFFFFF, 150), 1.4f, 27, 26, 10, 38); });
                    Ball(g, 50, 25, 23, colour); using (var clip = new GraphicsPath()) { clip.AddEllipse(27, 2, 46, 46); g.SetClip(clip); for (int i = 0; i < 6; i++) using (var p = Round(C(0xFFFFFF, 225), 4)) { double a = i * Math.PI / 3; g.DrawBezier(p, 50, 25, 50 + (float)Math.Cos(a) * 9, 25 + (float)Math.Sin(a) * 9, 50 + (float)Math.Cos(a + 0.6) * 17, 25 + (float)Math.Sin(a + 0.6) * 17, 50 + (float)Math.Cos(a + 0.9) * 26, 25 + (float)Math.Sin(a + 0.9) * 26); } g.ResetClip(); } Soft(g, C(0xFFFFFF, 190), 42, 14, 9, 6);
                    break;
                case "candycorn":
                    using (var path = Loop(0.42f, 50, 3, 62, 16, 92, 84, 84, 106, 50, 110, 16, 106, 8, 84, 38, 16)) { g.SetClip(path); using (var b = new LinearGradientBrush(new Rectangle(0, 0, 100, 112), C(0xFFFFFF), C(0xF7A21B), 90f) { InterpolationColors = new ColorBlend { Colors = new[] { C(0xFFFFFF), C(0xFFF6E6), C(0xFF9130), C(0xF47812), C(0xFFD23A), C(0xF2B012) }, Positions = new[] { 0f, 0.33f, 0.36f, 0.68f, 0.71f, 1f } } }) g.FillRectangle(b, 0, 0, 100, 112); g.ResetClip(); }
                    Soft(g, C(0xFFFFFF, 170), 40, 52, 8, 34); break;
                case "witch":
                    Color dark = C(0x0B0714); Line(g, dark, 2.6f, 16, 50, 97, 40); Tone(g, Loop(0.2f, 22, 47, 10, 44, 0, 47, 3, 52, 0, 57, 5, 60, 12, 60, 23, 53), 0x0B0714, 0x0B0714, 0); using (var b = new SolidBrush(dark)) { using (var path = Loop(0.4f, 50, 22, 60, 26, 68, 42, 76, 50, 70, 54, 56, 50, 40, 56, 24, 66, 30, 54, 36, 42, 42, 28)) g.FillPath(b, path); using (var path = Loop(0.25f, 40, 17, 50, 14, 47, 6, 56, 0, 60, 5, 62, 12, 73, 13, 70, 17, 62, 18, 70, 23, 62, 26, 57, 29, 50, 26, 40, 34, 30, 34, 44, 24)) g.FillPath(b, path); }
                    Line(g, dark, 4, 60, 31, 72, 38, 80, 41); Line(g, dark, 4.4f, 66, 48, 76, 58, 72, 68); Line(g, dark, 3.4f, 72, 68, 80, 69);
                    break;
                // ---- autumn
                case "maple":
                    var half = new[] { 50f, 2, 57, 17, 67, 12, 64, 35, 77, 22, 80, 30, 95, 27, 89, 41, 98, 47, 75, 64, 78, 72, 52, 68 }; var leaf = new float[half.Length * 2]; for (int i = 0; i < 12; i++) { leaf[i * 2] = half[i * 2]; leaf[i * 2 + 1] = half[i * 2 + 1]; leaf[46 - i * 2] = 100 - half[i * 2]; leaf[47 - i * 2] = half[i * 2 + 1]; }
                    Tone(g, Loop(0.12f, leaf), Shade(colour, 0.28), Shade(colour, -0.3), 70); Line(g, C(Shade(colour, -0.4)), 2.8f, 50, 60, 51, 80, 47, 100);
                    foreach (var v in new[] { new[] { 50f, 66, 50, 12 }, new[] { 50f, 60, 86, 34 }, new[] { 50f, 60, 14, 34 }, new[] { 50f, 64, 72, 66 }, new[] { 50f, 64, 28, 66 } }) Line(g, C(Shade(colour, 0.5), 170), 1.5f, v); break;
                case "acorn":
                    Tone(g, 0xD79A4E, 0x7A4418, 20, 0.45f, 15, 48, 50, 42, 85, 48, 82, 78, 62, 102, 50, 114, 38, 102, 18, 78); Soft(g, C(0xFFF0D0, 150), 34, 66, 9, 18); Tone(g, 0x8A5E33, 0x4A2C14, 60, 0.45f, 6, 46, 14, 26, 36, 14, 64, 14, 86, 26, 94, 46, 74, 55, 50, 57, 26, 55); Line(g, C(0x4A2C14), 7, 50, 16, 52, 8, 58, 4);
                    using (var clip = Loop(0.45f, 6, 46, 14, 26, 36, 14, 64, 14, 86, 26, 94, 46, 74, 55, 50, 57, 26, 55)) { g.SetClip(clip); for (int i = -2; i < 14; i++) { Line(g, C(0x2E1A0A, 130), 1.6f, i * 10 - 14, 60, i * 10 + 20, 10); Line(g, C(0x2E1A0A, 130), 1.6f, i * 10 + 14, 60, i * 10 - 20, 10); } g.ResetClip(); } break;
                case "corn":
                    using (var clip = Loop(0.5f, 50, 6, 68, 34, 72, 90, 62, 140, 50, 152, 38, 140, 28, 90, 32, 34)) { using (var b = new SolidBrush(C(0xD99A12))) g.FillPath(b, clip); g.SetClip(clip); for (int r = 0; r < 24; r++) for (int c = 0; c < 6; c++) { float x = 30 + c * 8, y = 8 + r * 6.4f + (c % 2) * 3; using (var path = new GraphicsPath()) { path.AddEllipse(x - 4, y - 3.4f, 8, 6.8f); using (var b = new PathGradientBrush(path) { CenterColor = C(0xFFF0A0), SurroundColors = new[] { C(0xF2B824) } }) g.FillPath(b, path); } } g.ResetClip(); }
                    Twice(g, delegate { Tone(g, 0x8DBB4A, 0x3F6E22, 0, 0.45f, 50, 168, 26, 150, 8, 100, 5, 62, 20, 84, 32, 116, 44, 140); Line(g, C(0xC8E38C, 170), 1.6f, 44, 160, 24, 126, 10, 76); }); break;
                case "apple":
                    Tone(g, Loop(0.5f, 50, 26, 70, 18, 92, 32, 92, 62, 72, 94, 50, 90, 28, 94, 8, 62, 8, 32, 30, 18), 0xF2483C, 0x9C1420, 50); Soft(g, C(0xFFFFFF, 170), 28, 40, 10, 15); Line(g, C(0x5A3214), 4.6f, 50, 28, 51, 14, 57, 5); Tone(g, 0x8CCB4C, 0x3F7F26, 0, 0.45f, 54, 18, 68, 5, 88, 8, 76, 20); break;
                case "turkey":
                    int[] fan = { 0xB4322A, 0xE0782A, 0xF0B03A, 0x8A4A24, 0xD85A2A }; for (int ring = 0; ring < 2; ring++) for (int i = 0; i < 11; i++) { int tone = fan[(i + ring * 2) % 5]; At(g, 50, 60, -100 + i * 20, ring == 0 ? 0.86f : 0.66f, delegate { Tone(g, Loop(0.5f, 0, 0, -9, -34, -6, -52, 0, -57, 6, -52, 9, -34), Shade(tone, 0.2), Shade(tone, -0.35), 90); Oval(g, C(0xFFF1CF, 200), 0, -48, 3.2f, 4.2f); }); }
                    Line(g, C(0xE08A1E), 3.4f, 42, 84, 41, 95); Line(g, C(0xE08A1E), 3.4f, 58, 84, 59, 95); Line(g, C(0xE08A1E), 3, 35, 96, 41, 94, 47, 96); Line(g, C(0xE08A1E), 3, 53, 96, 59, 94, 65, 96); Ball(g, 50, 66, 24, 0x8A4B24); Oval(g, C(0xC68A54, 190), 50, 72, 14, 14); Tone(g, 0x9C5A2E, 0x6E3A1A, 0, 0.4f, 42, 56, 42, 34, 50, 26, 58, 34, 58, 56); Ball(g, 50, 32, 11, 0x9C5A2E);
                    Oval(g, C(0xFFFFFF), 45.6f, 29, 4, 4.6f); Oval(g, C(0xFFFFFF), 54.4f, 29, 4, 4.6f); Oval(g, C(0x15100C), 46.2f, 29.6f, 2, 2.6f); Oval(g, C(0x15100C), 53.8f, 29.6f, 2, 2.6f); Poly(g, C(0xF5B52C), 45.5f, 34, 54.5f, 34, 50, 41); Tone(g, 0xF04A3C, 0xA81820, 90, 0.5f, 51, 37, 56, 41, 55, 49, 51, 49, 50, 42); break;
                case "pilgrim":
                    Oval(g, C(0x101116), 50, 62, 49.5f, 10.6f); Oval(g, C(0x2C2F3A), 50, 60, 48, 9); Tone(g, 0x3B3F4E, 0x111319, 0, 0.1f, 28, 7, 50, 4, 72, 7, 80, 58, 66, 65, 34, 65, 20, 58); Oval(g, C(0x4C5162), 50, 7, 22, 4); Tone(g, 0xF3E7CF, 0xB9A987, 0, 0.12f, 23, 44, 50, 50, 77, 44, 79, 57, 65, 63, 35, 63, 21, 57); using (var path = Box(41, 44, 18, 19, 2)) using (var p = new Pen(C(0xD9A02C), 4)) g.DrawPath(p, path); Line(g, C(0xFFF0B8, 200), 1.2f, 41, 58, 41, 45, 57, 44); break;
                case "turkeyhat":
                    Oval(g, C(0xD7DCE4), 50, 62, 49, 9.6f); Oval(g, C(0xFFFFFF), 50, 60, 47.4f, 8.4f); foreach (float x in new[] { 12f, 24, 77, 89 }) Inside(g, "leaf", 0x5FA84A, x, 57, 17, x * 7);
                    Tone(g, Loop(0.5f, 16, 46, 26, 18, 50, 8, 74, 18, 84, 46, 70, 62, 30, 62), 0xE79A46, 0x8A3E12, 75); Twice(g, delegate { Line(g, C(0xF7EBD6), 6, 22, 38, 12, 20); Orb(g, 9, 19, 4.6f, 0xFFFFFF, 0xDCCBAA); Orb(g, 15, 15.4f, 4.6f, 0xFFFFFF, 0xDCCBAA); Tone(g, Loop(0.5f, 17, 34, 25, 29, 42, 42, 42, 58, 24, 60, 14, 48), 0xEE9A44, 0x8A3E0C, 60); }); Soft(g, C(0xFFF0D0, 190), 42, 22, 16, 8); foreach (int x in new[] { 38, 50, 62 }) Line(g, C(0x7A330C, 110), 1.6f, x, 16, x - 2, 28, x, 40); break;
                // ---- winter and New Year
                case "treehat":
                    for (int i = 3; i >= 0; i--) { float y = 22 + i * 22, r = 18 + i * 9.5f; Tone(g, Loop(0.12f, 50, y - 20, 50 + r * 0.55f, y + 10, 50 + r, y + 27, 50 + r * 0.6f, y + 25, 50 + r * 0.36f, y + 33, 50, y + 29, 50 - r * 0.36f, y + 33, 50 - r * 0.6f, y + 25, 50 - r, y + 27, 50 - r * 0.55f, y + 10), 0x49B868, 0x0E4A28, 20); }
                    int[] glass = { 0xE8313F, 0xF5C23B, 0x3E8BFF, 0xE85BD8 }; int n1 = 0; foreach (var o in new[] { new[] { 42, 40 }, new[] { 58, 47 }, new[] { 34, 66 }, new[] { 52, 70 }, new[] { 70, 72 }, new[] { 26, 90 }, new[] { 45, 95 }, new[] { 64, 93 }, new[] { 80, 95 }, new[] { 36, 114 }, new[] { 58, 116 }, new[] { 18, 109 } }) Ball(g, o[0], o[1], 4.6f, glass[n1++ % 4]);
                    using (var b = new LinearGradientBrush(new Rectangle(34, 0, 32, 32), C(0xFFF5B8), C(0xF5A91E), 60f)) g.FillPolygon(b, Star(50, 16, 16, 7)); break;
                case "bell":
                    Ball(g, 50, 95, 11, 0xB9791A); Tone(g, 0xFFE58E, 0xB9771A, 10, 0.4f, 50, 16, 66, 22, 74, 44, 78, 70, 94, 90, 50, 96, 6, 90, 22, 70, 26, 44, 34, 22); Oval(g, C(0x8A5410), 50, 90, 40, 6); Oval(g, C(0xFFD968), 50, 87, 43, 5.6f); Soft(g, C(0xFFFFFF, 210), 38, 46, 7, 22);
                    Twice(g, delegate { Tone(g, 0xF24A50, 0x9C1420, 60, 0.45f, 49, 14, 34, 1, 16, 6, 18, 24, 36, 24); Tone(g, 0xD42F3A, 0x8C101C, 60, 0.3f, 47, 16, 34, 28, 26, 42, 40, 36, 49, 22); }); Ball(g, 50, 14, 7, 0xE8313F); break;
                case "bottle":
                    Tone(g, Curve(new float[] { 38, 40, 38, 80, 36, 92, 30, 108, 16, 134, 12, 146, 12, 170, 12, 200, 12, 250, 12, 280, 12, 294, 20, 298, 50, 298, 80, 298, 88, 294, 88, 280, 88, 250, 88, 200, 88, 170, 88, 146, 84, 134, 70, 108, 64, 92, 62, 80, 62, 40, 54, 38, 46, 38, 38, 40 }), 0x4E8A4A, 0x10301A, 0); Soft(g, C(0xFFFFFF, 130), 27, 200, 6, 76);
                    Tone(g, Loop(0.12f, 36, 4, 50, 1, 64, 4, 65, 40, 66, 88, 50, 94, 34, 88, 35, 40), 0xFFE7A0, 0xB57F1C, 0); for (int y = 14; y < 86; y += 12) Line(g, C(0x9C6A12, 110), 1.2f, 35, y, 50, y + 3, 65, y); using (var path = Box(12, 176, 76, 64, 3)) using (var b = new LinearGradientBrush(new Rectangle(12, 176, 76, 64), C(0xFFF9E8), C(0xD9C594), 0f)) g.FillPath(b, path); using (var path = Box(17, 181, 66, 54, 2)) using (var p = new Pen(C(0xB98A2A), 1.6f)) g.DrawPath(p, path); using (var b = new SolidBrush(C(0xC79528))) g.FillPolygon(b, Star(50, 209, 17, 7)); break;
                case "flute":
                    Tone(g, Curve(new float[] { 22, 40, 24, 90, 30, 130, 50, 142, 70, 130, 76, 90, 78, 40, 60, 44, 40, 44, 22, 40 }), 0xFFE9A8, 0xE8A93A, 90); using (var p = Round(C(0xEAF4FF, 220), 2.6f)) { g.DrawBezier(p, 18, 6, 18, 90, 26, 134, 50, 146); g.DrawBezier(p, 82, 6, 82, 90, 74, 134, 50, 146); g.DrawEllipse(p, 18, 1, 64, 11); } Line(g, C(0xDDEBFA, 230), 5, 50, 146, 50, 244); Oval(g, C(0xDDEBFA, 230), 50, 250, 30, 7); Line(g, C(0xFFFFFF, 200), 4, 29, 20, 31, 80, 38, 120);
                    var fizz = new Random(3); for (int i = 0; i < 20; i++) Oval(g, C(0xFFFFFF, 190), 32 + fizz.Next(36), 48 + fizz.Next(74), 1.8f, 1.8f); break;
                case "packet":
                    using (var path = Box(4, 3, 92, 134, 7)) using (var b = new LinearGradientBrush(new Rectangle(3, 2, 94, 136), C(0xF0353A), C(0xA40D1C), 70f)) g.FillPath(b, path); Tone(g, Loop(0.3f, 4, 6, 96, 6, 96, 26, 50, 52, 4, 26), 0xFF5450, 0xC01A28, 90); using (var path = Box(9, 8, 82, 124, 5)) using (var p = new Pen(C(0xF7CE62), 1.8f)) g.DrawPath(p, path); Ball(g, 50, 52, 13, 0xF0B93A);
                    Words(g, "\u798F", 46, C(0xFFDD7A), 50, 96); break;
                case "cracker":
                    Line(g, C(0xC7A87A), 4, 50, 22, 48, 10, 56, 2); using (var path = Box(14, 22, 72, 184, 8)) using (var b = new LinearGradientBrush(new Rectangle(13, 20, 74, 188), C(0xFF4A44), C(0x8F0B18), 0f)) g.FillPath(b, path); foreach (int y in new[] { 34, 176 }) using (var b = new LinearGradientBrush(new Rectangle(13, y, 74, 16), C(0xFFE79A), C(0xB97E14), 0f)) g.FillRectangle(b, 14, y, 72, 15); break;
                case "redlantern":
                    Line(g, C(0xE8B53F), 2.4f, 50, 0, 50, 12); foreach (var r in new[] { new[] { 24f, 23 }, new[] { 76f, 23 }, new[] { 36f, 23 }, new[] { 64f, 23 }, new[] { 50f, 17 } }) using (var path = new GraphicsPath()) { path.AddEllipse(r[0] - r[1], 20, r[1] * 2, 78); using (var b = new PathGradientBrush(path) { CenterPoint = new PointF(r[0], 60), CenterColor = C(0xFF7A3E), SurroundColors = new[] { C(0xC01220) } }) g.FillPath(b, path); }
                    for (int i = -3; i <= 3; i++) using (var p = Round(C(0xF5C04A, 190), 1.3f)) g.DrawBezier(p, 50 + i * 6, 21, 50 + i * 17, 38, 50 + i * 17, 80, 50 + i * 6, 97); foreach (int y in new[] { 12, 94 }) using (var path = Box(27, y, 46, 12, 3)) using (var b = new LinearGradientBrush(new Rectangle(26, y, 48, 13), C(0xFFE79A), C(0xB97E14), 0f)) g.FillPath(b, path);
                    Ball(g, 50, 111, 5, 0xF0B93A); for (int i = -3; i <= 3; i++) Line(g, C(i % 2 == 0 ? 0xE02832 : 0xF5B83A), 2.2f, 50 + i * 0.8f, 115, 50 + i * 2.6f, 148); break;
                case "dragon":
                    foreach (int i in new[] { 0, 1, 2, 3, 4, 5 }) Tone(g, Loop(0.4f, 26, 34 + i * 6, 8 - i, 20 + i * 11, 1, 24 + i * 12, 10, 34 + i * 9, 28, 48 + i * 4), i % 2 == 0 ? 0xF26A1E : 0xFFD04A, 0xB4201A, 20);
                    Tone(g, Loop(0.4f, 22, 40, 30, 22, 46, 16, 62, 22, 78, 30, 95, 34, 97, 44, 84, 50, 66, 52, 80, 58, 90, 60, 84, 68, 62, 72, 40, 72, 24, 60), 0xFFD65A, 0xC8431A, 80); Tone(g, 0xB01820, 0x5E0A14, 90, 0.2f, 58, 50, 84, 49, 92, 58, 78, 59, 64, 56); foreach (int x in new[] { 66, 74, 82, 89 }) Poly(g, C(0xFFFFFF), x - 3, 49.6f, x + 3, 48.8f, x, 55); foreach (int x in new[] { 70, 79 }) Poly(g, C(0xFFFFFF), x - 2.4f, 59, x + 2.4f, 59, x, 54.6f);
                    Line(g, C(0xFFF0B0), 3.6f, 40, 20, 30, 6, 14, 2); Line(g, C(0xFFF0B0), 3, 32, 8, 28, 0); Line(g, C(0xFFF0B0), 3.6f, 50, 17, 44, 4, 32, 0.5f); Oval(g, C(0xFFFFFF), 55, 31, 7.6f, 7); Oval(g, C(0x1B7F3A), 57, 31.6f, 4.6f, 5); Oval(g, C(0x06120A), 58, 32, 2.2f, 3.4f); Line(g, C(0x9C1A18), 3.6f, 45, 23, 55, 21, 65, 26); Oval(g, C(0x7A1414), 90, 38, 2.6f, 2);
                    Line(g, C(0xF7C23E), 2, 88, 42, 97, 54, 90, 72, 97, 82); Line(g, C(0xF7C23E), 2, 78, 44, 72, 62, 80, 76, 74, 83); foreach (var o in new[] { new[] { 32, 46 }, new[] { 42, 42 }, new[] { 38, 54 }, new[] { 48, 52 }, new[] { 30, 58 } }) using (var p = Round(C(0xB0381A, 170), 1.3f)) g.DrawArc(p, o[0] - 5, o[1] - 5, 10, 10, 20, 140); break;
                case "year":
                    // The year is written in the colour's place.
                    string year = colour.ToString("X4"); foreach (int s in new[] { -1, 1 }) { float mid = 50 + s * 26; using (var path = new GraphicsPath()) using (var family = Family()) using (var m = new Matrix()) { path.AddString(s < 0 ? year.Substring(0, 2) : year.Substring(2), family, (int)FontStyle.Bold, 34, new PointF(0, 0), StringFormat.GenericTypographic); var box = path.GetBounds(); m.Translate(mid - 21, 1.6f); m.Scale(42 / box.Width, 27 / box.Height); m.Translate(-box.X, -box.Y); path.Transform(m); using (var p = Round(C(0x6B4208), 3)) g.DrawPath(p, path); using (var b = new LinearGradientBrush(new RectangleF(0, 0, 100, 30), C(0xFFF3B4), C(0xE79A16), 90f)) g.FillPath(b, path); }
                        Oval(g, C(0xFFE9A0, 40), mid, 41, 17, 15); using (var p = new Pen(C(0x7A4C0A), 6.4f)) g.DrawEllipse(p, mid - 17, 26, 34, 30); using (var b = new LinearGradientBrush(new Rectangle(0, 20, 100, 40), C(0xFFF0A8), C(0xD98C12), 90f)) using (var p = new Pen(b, 4.4f)) g.DrawEllipse(p, mid - 17, 26, 34, 30); }
                    Line(g, C(0xE8A21E), 4, 43, 38, 50, 34, 57, 38); Line(g, C(0xE8A21E), 4, 1, 36, 7, 38); Line(g, C(0xE8A21E), 4, 99, 36, 93, 38); break;
                case "glitterhat":
                    Oval(g, C(0x6B4306), 50, 72, 49, 11); Oval(g, C(0xD99A1E), 50, 70, 48, 9.6f); Tone(g, 0xFFE48A, 0xB06F0C, 0, 0.12f, 24, 9, 50, 5, 76, 9, 78, 66, 62, 76, 38, 76, 22, 66); Oval(g, C(0xFFF0B0), 50, 9, 26, 5); var shine = new Random(8);
                    using (var clip = Loop(0.12f, 24, 9, 50, 5, 76, 9, 78, 66, 62, 76, 38, 76, 22, 66)) { g.SetClip(clip); for (int i = 0; i < 520; i++) { float x = 20 + (float)shine.NextDouble() * 60, y = 4 + (float)shine.NextDouble() * 74, r = 0.5f + (float)shine.NextDouble() * 0.8f; Oval(g, C(new[] { 0xFFFFFF, 0x8A560A, 0xFFF3B8, 0xF2B62E }[i % 4], 190), x, y, r, r); } g.ResetClip(); }
                    Tone(g, 0x23252F, 0x0B0C11, 0, 0.12f, 23, 50, 50, 56, 77, 50, 77.6f, 65, 62, 74, 38, 74, 22.4f, 65); using (var b = new SolidBrush(C(0xFFE27A))) for (int i = 0; i < 5; i++) g.FillPolygon(b, Star(30 + i * 10, 62 + (i == 0 || i == 4 ? -1.6f : i == 2 ? 1 : 0), 4.4f, 1.8f)); break;
                // ---- Valentine's
                case "letter":
                    using (var path = Box(1, 1, 98, 66, 4)) using (var b = new LinearGradientBrush(new Rectangle(0, 0, 100, 68), C(0xFFF3F5), C(0xF6B9C8), 70f)) g.FillPath(b, path); Line(g, C(0xD8899C, 170), 1.4f, 3, 65, 40, 34); Line(g, C(0xD8899C, 170), 1.4f, 97, 65, 60, 34); Tone(g, Loop(0.06f, 3, 2, 97, 2, 54, 42, 46, 42), 0xFFFFFF, 0xF8CBD6, 90); using (var p = Round(C(0xDE92A6), 1.4f)) g.DrawLines(p, Dots(new float[] { 3, 3, 46, 41, 54, 41, 97, 3 })); Inside(g, "heart", 0xE11D48, 50, 38, 27); break;
                case "arrow":
                    using (var b = new LinearGradientBrush(new Rectangle(0, 8, 100, 6), C(0xF6D48A), C(0x9C6420), 90f)) g.FillRectangle(b, 8, 9.4f, 74, 3.2f); foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 3; i++) Poly(g, C(i % 2 == 0 ? 0xFF6F91 : 0xFFB3C6), 6 + i * 7, 11, i * 7, 11 + s * 9, 7 + i * 7, 11 + s * 9, 14 + i * 7, 11); At(g, 88, 11, -90, 0.21f, delegate { g.TranslateTransform(-50, -50); g.RotateTransform(180); g.TranslateTransform(-100, -100); Draw(g, "heart", 0xE11D48); }); break;
                case "rose":
                    foreach (int a in new[] { 25, 155, 270 }) At(g, 50, 52, a, 1, delegate { Tone(g, 0x5DA653, 0x24592A, 0, 0.45f, 26, 0, 38, -13, 50, 0, 38, 13); }); Ball(g, 50, 50, 37, Shade(colour, -0.25));
                    for (int ring = 0; ring < 4; ring++) { int many = 6 - ring; float d = 23 - ring * 6.5f, s = 1 - ring * 0.2f; for (int i = 0; i < many; i++) At(g, 50, 50, i * 360f / many + ring * 37, 1, delegate { Tone(g, Loop(0.55f, d - 14 * s, -15 * s, d + 10 * s, -16 * s, d + 16 * s, 0, d + 10 * s, 16 * s, d - 14 * s, 15 * s), Shade(colour, 0.32 - ring * 0.05), Shade(colour, -0.45), 180); Line(g, C(Shade(colour, 0.55), 130), 1.1f, d + 8 * s, -15 * s, d + 15 * s, 0, d + 8 * s, 15 * s); }); }
                    Oval(g, C(Shade(colour, -0.5)), 50, 50, 5, 5); Line(g, C(Shade(colour, 0.3)), 1.8f, 46, 51, 50, 46, 54, 50, 50, 54); break;
                case "heartband":
                    using (var p = Round(C(0x9C1236), 5.4f)) g.DrawArc(p, 5, 40, 90, 70, 190, 160); using (var p = Round(C(0xF04A74), 3.2f)) g.DrawArc(p, 5, 39.4f, 90, 70, 192, 156); Both(g, delegate { for (int i = 0; i < 7; i++) using (var p = Round(C(0xD9DEE8), 1.4f)) g.DrawEllipse(p, 24.5f - i * 0.4f, 43 - i * 2.8f, 7, 3); }); Inside(g, "heart", 0xF0325C, 25, 15, 31, -10); Inside(g, "heart", 0xF0325C, 75, 15, 31, 10); break;
                // ---- St Patrick's
                case "clover": case "luckyclover":
                    int leaves = name == "clover" ? 3 : 4; Line(g, C(Shade(colour, -0.35)), 5.4f, 50, 54, 52, 78, 62, 104); for (int i = 0; i < leaves; i++) At(g, 50, 50, leaves == 3 ? i * 120 : i * 90 + 45, 1, delegate { Tone(g, Curve(new float[] { 0, 1, -30, -14, -34, -46, -14, -48, -6, -48, -1, -44, 0, -38, 1, -44, 6, -48, 14, -48, 34, -46, 30, -14, 0, 1 }), Shade(colour, 0.3), Shade(colour, -0.35), 60); Line(g, C(Shade(colour, 0.6), 170), 1.5f, 0, -4, 0, -30); Line(g, C(Shade(colour, 0.6), 120), 1.1f, 0, -14, -10, -28); Line(g, C(Shade(colour, 0.6), 120), 1.1f, 0, -14, 10, -28); }); break;
                case "lephat":
                    Oval(g, C(0x06371C), 50, 72, 49.5f, 11.4f); Oval(g, C(0x1D8A47), 50, 70, 48, 10); Tone(g, 0x35B866, 0x0B4F28, 0, 0.12f, 22, 9, 50, 5, 78, 9, 76, 64, 62, 75, 38, 75, 24, 64); Oval(g, C(0x46C878), 50, 9, 28, 5.4f); Tone(g, 0x17201A, 0x07100A, 0, 0.12f, 23.6f, 48, 50, 54, 76.4f, 48, 76.4f, 65, 62, 73, 38, 73, 23.6f, 65); using (var path = Box(41, 50, 18, 21, 2.4f)) using (var p = new Pen(C(0xF2BE3A), 4.4f)) g.DrawPath(p, path); Line(g, C(0xFFF3BC, 220), 1.3f, 41, 66, 41, 51, 57, 50); Inside(g, "clover", 0x7BE08E, 70, 38, 21, 14); break;
                case "cloverspecs":
                    foreach (int s in new[] { -1, 1 }) { float mid = 50 + s * 26; foreach (int pass in new[] { 0, 1, 2 }) foreach (var o in new[] { new[] { 0f, -10 }, new[] { -10f, 6 }, new[] { 10f, 6 } }) { float r = 14.4f - pass * 1.7f; Oval(g, pass == 0 ? C(0x0B4F28) : pass == 1 ? C(0x35C06A) : C(0x0F3A22), mid + o[0], 25 + o[1], r, r); } Soft(g, C(0x9CF0B4, 120), mid - 5, 14, 9, 6); Line(g, C(0x35C06A), 3.6f, mid + s * 2, 36, mid + s * 6, 49); } Line(g, C(0x23984F), 4, 42, 25, 50, 21, 58, 25); break;
                case "pot":
                    var pile = new Random(5); for (int i = 0; i < 26; i++) { float x = 18 + pile.Next(64), y = 34 - (float)Math.Sqrt(Math.Max(0, 1 - Math.Pow((x - 50) / 36, 2))) * 26 * (float)pile.NextDouble(); At(g, x, y, pile.Next(50) - 25, 0.17f, delegate { g.TranslateTransform(-50, -50); g.ScaleTransform(1, 0.7f); Draw(g, "coin", 0xFFFFFF); }); }
                    Tone(g, Loop(0.5f, 12, 40, 88, 40, 97, 62, 82, 88, 50, 95, 18, 88, 3, 62), 0x4B5160, 0x0A0B10, 25); Oval(g, C(0x14161C), 50, 39, 43, 8); Oval(g, C(0x3B404D), 50, 37, 43, 7); Oval(g, C(0xE2A52A), 50, 36, 37, 5); for (int i = 0; i < 7; i++) At(g, 20 + i * 10, 34 - (i % 2) * 3, i * 13 - 30, 0.17f, delegate { g.TranslateTransform(-50, -50); g.ScaleTransform(1, 0.8f); Draw(g, "coin", 0xFFFFFF); }); Soft(g, C(0xFFFFFF, 130), 24, 58, 8, 14); break;
                // ---- Easter
                case "egg":
                    using (var path = EggShape(50, 70, 46, 122))
                    {
                        using (var b = new SolidBrush(C(colour))) g.FillPath(b, path); g.SetClip(path); int light = Shade(colour, 0.72), deep = Shade(colour, -0.28); int kind = (colour >> 4 ^ colour >> 11) % 3;
                        if (kind == 0) { for (int k = 0; k < 3; k++) { var z = new PointF[13]; for (int i = 0; i < 13; i++) z[i] = new PointF(i * 9 - 4, 34 + k * 32 + (i % 2) * 9); using (var p = Round(C(k == 1 ? 0xFFE07A : light), 5)) g.DrawLines(p, z); } }
                        else if (kind == 1) { foreach (int y in new[] { 26, 98 }) using (var p = new Pen(C(light), 6)) g.DrawBezier(p, -2, y, 30, y + 9, 70, y + 9, 102, y); for (int i = 0; i < 6; i++) Inside(g, "flower", i % 2 == 0 ? 0xFFFFFF : 0xFFD84F, 4 + i * 18, 62 + (i % 2) * 8, 21); }
                        else for (int r = 0; r < 6; r++) for (int i = 0; i < 6; i++) Oval(g, C(r % 2 == 0 ? light : 0xFFFFFF, 230), i * 20 + (r % 2) * 10, 16 + r * 20, 5, 5);
                        using (var shade = new PathGradientBrush(path) { CenterPoint = new PointF(38, 50), CenterColor = Color.FromArgb(0, 0, 0, 0), SurroundColors = new[] { C(deep, 190) } }) { shade.SetSigmaBellShape(1f, 0.9f); g.FillPath(shade, path); } g.ResetClip();
                    }
                    Soft(g, C(0xFFFFFF, 190), 34, 36, 11, 18); break;
                case "shell": case "shelltop":
                    {
                        bool low = name == "shell"; float edge = low ? 14 : 58; var z = new System.Collections.Generic.List<PointF>(); for (int i = 0; i <= 10; i++) z.Add(new PointF(3 + i * 9.4f, edge + (i % 2 == 0 ? -7 : 7))); if (low) { z.Add(new PointF(96, 40)); z.Add(new PointF(82, 62)); z.Add(new PointF(62, 73)); z.Add(new PointF(38, 73)); z.Add(new PointF(18, 62)); z.Add(new PointF(4, 40)); } else { z.Add(new PointF(94, 40)); z.Add(new PointF(80, 14)); z.Add(new PointF(58, 2)); z.Add(new PointF(42, 2)); z.Add(new PointF(20, 14)); z.Add(new PointF(6, 40)); }
                        using (var path = new GraphicsPath()) { var zig = z.GetRange(0, 11).ToArray(); path.AddLines(zig); path.AddCurve(new[] { zig[10], z[11], z[12], z[13], z[14], z[15], z[16], zig[0] }, 0.45f); path.CloseFigure(); using (var b = new LinearGradientBrush(new Rectangle(0, 0, 100, 78), C(Shade(colour, 0.35)), C(Shade(colour, -0.3)), 50f)) g.FillPath(b, path); g.SetClip(path); for (int r = 0; r < 4; r++) for (int i = 0; i < 6; i++) Oval(g, C(0xFFFFFF, 200), i * 20 + (r % 2) * 10, 10 + r * 19, 4.6f, 4.6f); g.ResetClip(); using (var p = Round(C(0xFFFFFF, 200), 2)) g.DrawLines(p, zig); }
                    } break;
                case "chick":
                    Line(g, C(0xF08A1E), 3.6f, 40, 86, 39, 96); Line(g, C(0xF08A1E), 3.6f, 60, 86, 61, 96); Line(g, C(0xF08A1E), 3, 32, 97, 39, 95, 46, 97); Line(g, C(0xF08A1E), 3, 54, 97, 61, 95, 68, 97); Orb(g, 50, 56, 35, 0xFFE95E, 0xF5A81C); Line(g, C(0xFFC21E), 3.4f, 50, 22, 46, 11, 40, 8); Line(g, C(0xFFC21E), 3.4f, 50, 22, 54, 9, 61, 8);
                    Tone(g, 0xFFC928, 0xE89A10, 60, 0.45f, 17, 52, 30, 56, 32, 72, 20, 74, 10, 66); Tone(g, 0xFFC928, 0xE89A10, 60, 0.45f, 83, 52, 70, 56, 68, 72, 80, 74, 90, 66); foreach (int s in new[] { -1, 1 }) { Oval(g, C(0x1A1410), 50 + s * 13, 46, 5.4f, 6.4f); Oval(g, C(0xFFFFFF), 50 + s * 13 - 1.8f, 43.4f, 2, 2.4f); Soft(g, C(0xFF7E5A, 170), 50 + s * 21, 56, 7, 5); } Tone(g, 0xFFA02E, 0xE06A10, 90, 0.2f, 42, 54, 50, 50, 58, 54, 50, 63); Line(g, C(0xB04A08), 1.2f, 43, 55, 50, 57, 57, 55); break;
                case "chickhat": Inside(g, "chick", 0, 50, 45, 74); Inside(g, "shell", 0x7CC7F2, 50, 72, 92); break;
                case "bonnet":
                    Oval(g, C(0x9A7434), 50, 44, 49.5f, 13); Oval(g, C(0xF3DDA2), 50, 42, 48.4f, 11.6f); using (var p = new Pen(C(0xC9A75E, 170), 0.9f)) for (int i = 1; i < 4; i++) g.DrawEllipse(p, 2 + i * 5, 31 + i * 1.6f, 96 - i * 10, 22 - i * 3.2f); Tone(g, 0xFFF0C4, 0xCFA85A, 15, 0.45f, 26, 42, 28, 18, 50, 5, 72, 18, 74, 42, 50, 48); Tone(g, 0xF7A8C4, 0xD96A94, 0, 0.3f, 26, 32, 50, 38, 74, 32, 75, 42, 50, 48, 25, 42);
                    int[] petals = { 0xF48FB1, 0xFFFFFF, 0xFFD54F, 0xBA9BE8, 0xFFFFFF, 0xF06292 }; for (int i = 0; i < 6; i++) { Inside(g, "leaf", 0x5FA84A, 27 + i * 9.4f, 38 + (i == 0 || i == 5 ? -1 : 2), 13, i * 60); } for (int i = 0; i < 6; i++) Inside(g, "flower", petals[i], 26 + i * 9.6f, 38 + (i == 0 || i == 5 ? -2 : 2), i % 2 == 0 ? 16 : 13, i * 20); break;
                case "rabbit":
                    Orb(g, 9.6f, 48, 9, 0xFFFFFF, 0xCDD2DE); Tone(g, 0xFFFFFF, 0xB9BECB, 80, 0.5f, 12, 46, 26, 28, 48, 28, 66, 36, 70, 52, 56, 62, 28, 64); Tone(g, 0xF4F5F9, 0xAEB4C3, 70, 0.5f, 14, 52, 28, 42, 38, 54, 30, 66, 10, 74, 2, 76, 8, 66); Tone(g, 0xF4F5F9, 0xAEB4C3, 70, 0.4f, 54, 54, 66, 54, 76, 68, 90, 74, 84, 77, 70, 74);
                    Tone(g, 0xFFFFFF, 0xC3C8D6, 60, 0.5f, 60, 36, 56, 20, 60, 2, 68, 6, 70, 28); Tone(g, 0xFFFFFF, 0xC3C8D6, 60, 0.5f, 68, 32, 72, 14, 82, 2, 86, 10, 78, 30); Tone(g, 0xFFB3C7, 0xE888A6, 60, 0.5f, 72, 28, 75, 16, 81, 8, 82, 12, 77, 28); Tone(g, 0xFFFFFF, 0xCDD2DE, 60, 0.5f, 58, 40, 68, 26, 84, 28, 95, 40, 90, 50, 74, 54, 62, 50); Oval(g, C(0x1B1420), 80, 37, 3, 3.6f); Oval(g, C(0xFFFFFF), 79, 35.8f, 1.1f, 1.3f); Oval(g, C(0xF07A9A), 95, 41, 2.6f, 2); Soft(g, C(0xFF9FB8, 150), 80, 46, 6, 4); break;
                // ---- summer
                case "sunhat":
                    Oval(g, C(0x8C672C), 50, 33, 49.6f, 12.4f); Oval(g, C(0xF2D694), 50, 31, 48.6f, 11.2f); using (var p = new Pen(C(0xB98F46, 160), 0.8f)) for (int i = 1; i < 5; i++) g.DrawEllipse(p, 1 + i * 4.6f, 20 + i * 1.3f, 98 - i * 9.2f, 22.4f - i * 2.6f); Tone(g, 0xFFEBB8, 0xC79C50, 15, 0.42f, 29, 32, 31, 12, 50, 3, 69, 12, 71, 32, 50, 38); using (var clip = Loop(0.42f, 29, 32, 31, 12, 50, 3, 69, 12, 71, 32, 50, 38)) { g.SetClip(clip); for (int i = 0; i < 9; i++) Line(g, C(0xB98F46, 120), 0.7f, 26, 4 + i * 4, 50, 8 + i * 4, 74, 4 + i * 4); g.ResetClip(); }
                    Tone(g, 0x2BB9C9, 0x0E6E86, 0, 0.3f, 29.4f, 23, 50, 28.6f, 70.6f, 23, 71, 32.6f, 50, 38.6f, 29, 32.6f); Inside(g, "hibiscus", 0xFF4F7B, 64, 27, 17); break;
                case "divemask":
                    using (var path = new GraphicsPath(FillMode.Alternate)) { var rim = new float[] { 6, 10, 8, 2, 30, 1, 50, 1, 70, 1, 92, 2, 94, 10, 99, 30, 90, 50, 72, 50, 60, 50, 60, 36, 50, 36, 40, 36, 40, 50, 28, 50, 10, 50, 1, 30, 6, 10 }; path.AddPath(Curve(rim), false); using (var b = new LinearGradientBrush(new Rectangle(0, 0, 100, 54), C(0x24C3D8), C(0x0A6E8E), 70f)) g.FillPath(b, path); }
                    using (var path = Curve(new float[] { 11, 12, 14, 7, 30, 6, 50, 6, 70, 6, 86, 7, 89, 12, 93, 28, 86, 44, 72, 44, 64, 44, 63, 30, 50, 30, 37, 30, 36, 44, 28, 44, 14, 44, 7, 28, 11, 12 })) { g.CompositingMode = CompositingMode.SourceCopy; using (var b = new SolidBrush(Color.FromArgb(70, 170, 225, 255))) g.FillPath(b, path); g.CompositingMode = CompositingMode.SourceOver; using (var p = new Pen(C(0x064A62), 1.8f)) g.DrawPath(p, path); } Fill(g, C(0xFFFFFF, 130), 18, 14, 24, 9, 36, 9, 46, 9, 34, 13, 26, 20, 22, 30, 18, 28, 16, 20, 18, 14); break;
                case "snorkel":
                    Line(g, C(0x06465C), 32, 70, 306, 80, 250, 80, 60); Line(g, C(0x1FB6CC), 25, 70, 306, 80, 250, 80, 60); Line(g, C(0xA8F0FA, 170), 5, 73, 246, 73, 70); foreach (int y in new[] { 262, 274, 286, 298 }) Line(g, C(0x06465C), 3, 62, y, 88, y - 3); Line(g, C(0xC22A0E), 32, 80, 60, 80, 22); Line(g, C(0xFF6A3D), 25, 80, 58, 80, 22); Line(g, C(0x1B2430), 20, 68, 306, 22, 312); break;
                case "palm":
                    for (int side = -1; side <= 1; side += 2) for (int i = 0; i < 22; i++) { float u = i / 21f, x = 3 + u * 84, y = 34 - (float)Math.Sin(u * 2.5) * 20 + u * u * 10, len = 27 * (float)Math.Sin(0.35 + u * 2.6) + 3; double a = (side < 0 ? -0.75 : 1.15) + u * 0.5 * (side < 0 ? 0.55 : -0.8); float tx = x + (float)Math.Cos(a) * len, ty = y + (float)Math.Sin(a) * len, nx = (float)-Math.Sin(a) * 2.5f, ny = (float)Math.Cos(a) * 2.5f; Tone(g, Loop(0.4f, x, y, (x + tx) / 2 + nx, (y + ty) / 2 + ny, tx, ty, (x + tx) / 2 - nx, (y + ty) / 2 - ny), Shade(colour, side < 0 ? 0.28 : 0.05), Shade(colour, side < 0 ? -0.15 : -0.42), 60); }
                    Line(g, C(Shade(colour, 0.35)), 1.9f, 2, 35, 24, 21, 45, 15.5f, 66, 22, 87, 41); break;
                case "hibiscus":
                    for (int i = 0; i < 5; i++) At(g, 50, 50, i * 72, 1, delegate { Tone(g, Loop(0.55f, 0, 2, -21, -18, -23, -40, -8, -48, 4, -45, 20, -42, 22, -20), Shade(colour, 0.3), Shade(colour, -0.28), 90); Line(g, C(Shade(colour, 0.6), 140), 1.2f, 0, -8, -1, -38); Line(g, C(Shade(colour, 0.6), 100), 1, -2, -8, -11, -32); Line(g, C(Shade(colour, 0.6), 100), 1, 2, -8, 10, -32); }); Soft(g, C(Shade(colour, -0.55), 230), 50, 50, 14, 14); Line(g, C(0xFFE79A), 3.4f, 50, 50, 62, 40, 76, 34); foreach (var o in new[] { new[] { 70, 33 }, new[] { 77, 30 }, new[] { 75, 38 }, new[] { 80, 35 }, new[] { 68, 40 } }) Oval(g, C(0xFFC52E), o[0], o[1], 2.6f, 2.6f); break;
                case "icecream":
                    using (var path = Loop(0.12f, 18, 76, 82, 76, 54, 172, 46, 172)) { using (var b = new LinearGradientBrush(new Rectangle(14, 74, 72, 100), C(0xF7C37A), C(0xB4702C), 20f)) g.FillPath(b, path); g.SetClip(path); for (int i = -4; i < 10; i++) { Line(g, C(0x8E5218, 150), 1.8f, i * 14, 70, i * 14 + 50, 176); Line(g, C(0x8E5218, 150), 1.8f, i * 14 + 40, 70, i * 14 - 10, 176); } g.ResetClip(); }
                    Orb(g, 50, 54, 37, Shade(colour, 0.3), Shade(colour, -0.14)); foreach (var o in new[] { new[] { 20, 78 }, new[] { 34, 84 }, new[] { 50, 81 }, new[] { 66, 85 }, new[] { 80, 78 } }) Orb(g, o[0], o[1], 10, Shade(colour, 0.25), Shade(colour, -0.16)); Orb(g, 50, 26, 24, 0xFFFDF4, 0xEAD9B4); Ball(g, 52, 4 + 4, 7, 0xE8202F); var bits = new Random(2); for (int i = 0; i < 22; i++) { float x = 22 + bits.Next(56), y = 22 + bits.Next(50); double a = bits.NextDouble() * 3; Line(g, C(party[i % 5]), 2.4f, x, y, x + (float)Math.Cos(a) * 5, y + (float)Math.Sin(a) * 5); } break;
                case "popsicle":
                    using (var path = Box(42, 130, 16, 64, 7)) using (var b = new LinearGradientBrush(new Rectangle(41, 128, 18, 68), C(0xF6DDB0), C(0xBE925A), 0f)) g.FillPath(b, path); using (var path = Box(14, 2, 72, 140, 34)) { using (var b = new LinearGradientBrush(new Rectangle(13, 0, 74, 144), Color.White, Color.White, 90f) { InterpolationColors = new ColorBlend { Colors = new[] { C(Shade(colour, 0.25)), C(colour), C(0xFFFFFF), C(0xF4F8FF), C(0x4A9DF0), C(0x2A72D0) }, Positions = new[] { 0f, 0.32f, 0.35f, 0.62f, 0.66f, 1f } } }) g.FillPath(b, path); } foreach (int x in new[] { 34, 58 }) using (var path = Box(x, 20, 8, 104, 4)) using (var b = new SolidBrush(C(0, 26))) g.FillPath(b, path); Line(g, C(0xFFFFFF, 170), 5, 24, 36, 24, 96); break;
                case "beachball":
                    int[] gores = { 0xF2454E, 0xFFFFFF, 0x2F8BEF, 0xFFFFFF, 0xFFC928, 0xFFFFFF }; using (var clip = new GraphicsPath()) { clip.AddEllipse(2, 2, 96, 96); g.SetClip(clip); for (int i = 0; i < 6; i++) { double a = i * Math.PI / 3, b1 = a + Math.PI / 3; using (var path = new GraphicsPath()) { path.AddBezier(40, 34, 40 + (float)Math.Cos(a + 0.25) * 30, 34 + (float)Math.Sin(a + 0.25) * 30, 45 + (float)Math.Cos(a) * 55, 44 + (float)Math.Sin(a) * 55, 50 + (float)Math.Cos(a) * 90, 50 + (float)Math.Sin(a) * 90); path.AddLine(50 + (float)Math.Cos(a) * 90, 50 + (float)Math.Sin(a) * 90, 50 + (float)Math.Cos(b1) * 90, 50 + (float)Math.Sin(b1) * 90); path.AddBezier(50 + (float)Math.Cos(b1) * 90, 50 + (float)Math.Sin(b1) * 90, 45 + (float)Math.Cos(b1) * 55, 44 + (float)Math.Sin(b1) * 55, 40 + (float)Math.Cos(b1 + 0.25) * 30, 34 + (float)Math.Sin(b1 + 0.25) * 30, 40, 34); using (var b = new SolidBrush(C(gores[i]))) g.FillPath(b, path); } } using (var b = new PathGradientBrush(clip) { CenterPoint = new PointF(36, 30), CenterColor = Color.FromArgb(0, 0, 20, 50), SurroundColors = new[] { C(0x0A2A5A, 95) } }) { b.SetSigmaBellShape(1f, 0.9f); g.FillPath(b, clip); } g.ResetClip(); } Oval(g, C(0xFFFFFF), 40, 34, 7, 6); Soft(g, C(0xFFFFFF, 200), 28, 22, 13, 9); break;
                // ---- 4th of July
                case "samhat":
                    Oval(g, C(0x0C1B45), 50, 88, 49.5f, 11.4f); Oval(g, C(0x24469C), 50, 86, 48, 10); using (var path = Loop(0.1f, 20, 9, 50, 5, 80, 9, 75, 80, 62, 90, 38, 90, 25, 80)) { g.SetClip(path); using (var b = new SolidBrush(C(0xFDFDFD))) g.FillRectangle(b, 0, 0, 100, 100); for (int i = 0; i < 5; i++) { float a = 20 + i * 13.4f, b1 = 25 + i * 11.2f; Poly(g, C(0xD3202E), a, 0, a + 6.8f, 0, b1 + 5.6f, 94, b1, 94); } using (var b = new LinearGradientBrush(new Rectangle(18, 0, 64, 100), C(0xFFFFFF, 60), C(0x0A1020, 85), 0f)) g.FillRectangle(b, 18, 0, 64, 100); g.ResetClip(); }
                    Oval(g, C(0xF2F4F8), 50, 9, 30, 5); Tone(g, 0x3560C8, 0x10265E, 0, 0.12f, 23.4f, 58, 50, 64, 76.6f, 58, 75.4f, 82, 62, 92, 38, 92, 24.6f, 82); using (var b = new SolidBrush(C(0xFFFFFF))) for (int i = 0; i < 5; i++) g.FillPolygon(b, Star(30.5f + i * 9.8f, 73 + (i == 0 || i == 4 ? -2 : i == 2 ? 1.4f : 0.6f), 5.2f, 2.1f)); break;
                case "flagspecs":
                    foreach (int s in new[] { 0, 1 }) { int at = s * 50 + 4; using (var path = Loop(0.3f, at, 6, at + 21, 3, at + 42, 5, at + 40, 26, at + 22, 34, at + 5, 27)) { g.SetClip(path); if (s == 0) { using (var b = new SolidBrush(C(0x1D3F94))) g.FillRectangle(b, 0, 0, 50, 40); using (var b = new SolidBrush(C(0xFFFFFF))) for (int r = 0; r < 4; r++) for (int i = 0; i < 5; i++) g.FillPolygon(b, Star(7 + i * 10 + (r % 2) * 5, 8 + r * 8, 3.3f, 1.4f)); } else for (int r = 0; r < 8; r++) using (var b = new SolidBrush(C(r % 2 == 0 ? 0xD3202E : 0xFDFDFD))) g.FillRectangle(b, 50, 2 + r * 4.3f, 50, 4.4f); Poly(g, C(0xFFFFFF, 60), at + 12, 0, at + 22, 0, at + 10, 38, at, 38); g.ResetClip(); using (var p = new Pen(C(0xF3F5FA), 4)) g.DrawPath(p, path); using (var p = new Pen(C(0x9AA6BC), 0.7f)) g.DrawPath(p, path); } } Line(g, C(0xF3F5FA), 4.4f, 45, 9, 50, 7.6f, 55, 9); break;
                case "pennant":
                    using (var path = Loop(0.03f, 1, 1, 99, 1, 54, 113, 46, 113)) { using (var b = new LinearGradientBrush(new Rectangle(0, 0, 100, 116), C(Shade(colour, 0.12)), C(Shade(colour, -0.28)), 80f)) g.FillPath(b, path); g.SetClip(path); if (colour == 0x1D3F94) using (var b = new SolidBrush(C(0xFFFFFF))) for (int r = 0; r < 4; r++) for (int i = 0; i < 5; i++) g.FillPolygon(b, Star(12 + i * 19 + (r % 2) * 9, 17 + r * 23, 7, 2.8f)); else if (colour == 0xD3202E) for (int i = 0; i < 6; i++) using (var b = new SolidBrush(C(0xFFFFFF, 235))) g.FillRectangle(b, 6 + i * 17, 0, 8, 120); using (var b = new SolidBrush(C(0, 45))) g.FillRectangle(b, 0, 0, 100, 7); g.ResetClip(); } break;
                // ---- birthdays and festivals
                case "cakehat": case "cake":
                    if (name == "cake") { Oval(g, C(0xAEB8C6), 50, 89, 49, 8.6f); Oval(g, C(0xF7F9FC), 50, 87, 48, 7.6f); } Tone(g, Loop(0.12f, 7, 58, 93, 58, 92, 84, 72, 92, 28, 92, 8, 84), 0xFFB9CF, 0xD96A92, 0); Oval(g, C(0xFFE2EC), 50, 58, 43, 8); for (int i = 0; i < 9; i++) Orb(g, 11 + i * 9.8f, 85 + (float)Math.Sin(i / 8.0 * Math.PI) * 5, 4.8f, 0xFFFFFF, 0xE9D9E6); Tone(g, Loop(0.12f, 21, 34, 79, 34, 79, 56, 64, 63, 36, 63, 21, 56), 0xFFFDF6, 0xD9C7A6, 0); Oval(g, C(0xFFFFFF), 50, 34, 29, 6);
                    for (int i = 0; i < 7; i++) Tone(g, 0xFF8DB2, 0xE05A8A, 90, 0.5f, 20 + i * 8.6f, 34, 24 + i * 8.6f, 38, 28 + i * 8.6f, 34, 27 + i * 8.6f, 44 + (i % 2) * 6, 21 + i * 8.6f, 44 + (i % 2) * 6); Oval(g, C(0xFF9DBD), 50, 34, 29.6f, 5.4f); var crumbs = new Random(4); for (int i = 0; i < 26; i++) { float x = 10 + crumbs.Next(80), y = 66 + crumbs.Next(14); Line(g, C(party[i % 6]), 1.8f, x, y, x + crumbs.Next(5) - 2, y + crumbs.Next(4) - 2); }
                    for (int i = 0; i < 5; i++) { float x = 30 + i * 10; int tone = party[(i + 2) % 6]; Line(g, C(tone), 4, x, 34, x, 17); for (int k = 0; k < 3; k++) Line(g, C(0xFFFFFF, 220), 1.3f, x - 1.6f, 31 - k * 5, x + 1.6f, 29 - k * 5); Line(g, C(0x2A2020), 0.9f, x, 15, x, 12); } break;
                case "sugarskull":
                    g.TranslateTransform(12, 17); g.ScaleTransform(0.76f, 0.76f); using (var path = Curve(new float[] { 50, -22, 88, -22, 102, 6, 98, 38, 96, 62, 86, 70, 82, 84, 74, 100, 62, 106, 50, 106, 38, 106, 26, 100, 18, 84, 14, 70, 4, 62, 2, 38, -2, 6, 12, -22, 50, -22 })) using (var b = new LinearGradientBrush(new Rectangle(-4, -24, 108, 132), C(0xFFFDF6, 236), C(0xE3DCCB, 236), 80f)) g.FillPath(b, path);
                    foreach (int at in new[] { 27, 73 }) { for (int i = 0; i < 12; i++) { double a = i * Math.PI / 6; Ball(g, at + (float)Math.Cos(a) * 18, 34 + (float)Math.Sin(a) * 17, 5.6f, i % 2 == 0 ? 0xE8357A : 0x24B6C4); } Oval(g, C(0x120E16, 240), at, 34, 15, 14); }
                    Twice(g, delegate { Fill(g, C(0x120E16, 240), 50, 52, 46, 54, 42, 62, 43, 67, 46, 69, 48, 68, 50, 65, 50, 61, 50, 56, 50, 52); foreach (var d in new[] { new[] { 14f, 70, 24, 66, 30, 72 }, new[] { 12f, 62, 20, 60, 25, 64 } }) Line(g, C(0x7B3FD0), 2.2f, d); Oval(g, C(0xF7A21B), 32, 77, 2.6f, 2.6f); Line(g, C(0x24B6C4), 2.2f, 4, 8, 14, 2, 22, 8); Line(g, C(0xE8357A), 2.2f, 8, -4, 18, -12, 28, -6); });
                    Inside(g, "marigold", 0xF7931E, 50, -3, 26); Inside(g, "leaf", 0x3BA55C, 34, 0, 13, 200); Inside(g, "leaf", 0x3BA55C, 66, 0, 13, 340); foreach (float x in new[] { 40f, 50, 60 }) Inside(g, "heart", 0xE8357A, x, 15 + Math.Abs(x - 50) * -0.3f, 7); Line(g, C(0x120E16), 2, 22, 84, 38, 90, 62, 90, 78, 84); for (int i = 0; i < 9; i++) { float x = 28 + i * 5.5f, y = 86 + (float)Math.Sin((x - 22) / 56 * Math.PI) * 4; Line(g, C(0x120E16), 1.7f, x, y - 5, x, y + 5); } Inside(g, "flower", 0xE8357A, 50, 101, 11); break;
                case "vampire":
                    g.TranslateTransform(12, 17); g.ScaleTransform(0.76f, 0.76f); using (var path = Curve(new float[] { 50, -14, 88, -14, 100, 6, 97, 38, 95, 62, 86, 72, 82, 84, 74, 100, 62, 106, 50, 106, 38, 106, 26, 100, 18, 84, 14, 72, 5, 62, 3, 38, 0, 6, 12, -14, 50, -14 })) using (var b = new PathGradientBrush(path) { CenterColor = C(0xE6ECFA, 120), SurroundColors = new[] { C(0xC6CFE6, 95) } }) g.FillPath(b, path);
                    foreach (int at in new[] { 27, 73 }) Soft(g, C(0x5A0C22, 225), at, 33, 25, 19); Twice(g, delegate { Tone(g, Loop(0.4f, 42, 22, 26, 13, 12, 18, 8, 25, 24, 20, 40, 28), 0x17111A, 0x08060A, 0); Tone(g, Loop(0.2f, 43, 82, 37, 81, 39.5f, 95), 0xFFFFFF, 0xDADFEA, 90); });
                    foreach (var drop in new[] { new[] { 39.6f, 95, 101 }, new[] { 60.4f, 95, 108 } }) { Line(g, C(0xB00E1C, 235), 2, drop[0], drop[1], drop[0], drop[2]); Oval(g, C(0xB00E1C, 235), drop[0], drop[2], 1.9f, 2.4f); } break;
                case "collar":
                    Twice(g, delegate { Tone(g, Loop(0.3f, 50, 58, 38, 50, 27, 36, 20, 18, 12, 1, 3, 12, 0, 34, 6, 54, 22, 65, 50, 65), 0x2A2430, 0x08060A, 60); Tone(g, Loop(0.3f, 49, 59, 38, 53, 26, 40, 18, 22, 12.4f, 7, 9, 20, 11, 38, 20, 53, 34, 61), 0xD01C30, 0x5A0612, 70); Line(g, C(0xFF7A80, 90), 0.8f, 16, 22, 24, 40, 38, 54); }); Orb(g, 50, 59, 4.6f, 0xFF5A60, 0x8C0A18); using (var p = new Pen(C(0xE8B53F), 1.4f)) g.DrawEllipse(p, 45, 54, 10, 10); break;
                case "zombie":
                    g.TranslateTransform(12, 17); g.ScaleTransform(0.76f, 0.76f); using (var path = Curve(new float[] { 50, -20, 88, -20, 102, 6, 98, 38, 96, 62, 86, 72, 82, 84, 74, 100, 62, 106, 50, 106, 38, 106, 26, 100, 18, 84, 14, 72, 4, 62, 2, 38, -2, 6, 12, -20, 50, -20 })) { using (var b = new LinearGradientBrush(new Rectangle(-4, -24, 108, 132), C(0x9BC26B, 175), C(0x4E7A44, 185), 80f)) g.FillPath(b, path); g.SetClip(path); var rot = new Random(12); for (int i = 0; i < 26; i++) Soft(g, C(i % 3 == 0 ? 0x5A3A5E : 0x3E5E2C, 120), rot.Next(100), rot.Next(-18, 104), 4 + rot.Next(9), 3 + rot.Next(7)); g.ResetClip(); }
                    foreach (int at in new[] { 27, 73 }) { Soft(g, C(0x1C1420, 235), at, 34, 24, 19); } Action<float, float, float, float> stitch = (x0, y0, x1, y1) => { Line(g, C(0x4A1420), 2.6f, x0, y0, x1, y1); for (int i = 0; i < 5; i++) { float q = (i + 0.5f) / 5, x = x0 + (x1 - x0) * q, y = y0 + (y1 - y0) * q, l = (float)Math.Sqrt((x1 - x0) * (x1 - x0) + (y1 - y0) * (y1 - y0)), nx = -(y1 - y0) / l * 4, ny = (x1 - x0) / l * 4; Line(g, C(0x1A0A10), 1.6f, x - nx, y - ny, x + nx, y + ny); } }; stitch(58, -12, 84, 8); stitch(10, 56, 32, 74); Line(g, C(0x2A0E16), 3, 28, 86, 44, 90, 62, 88, 78, 82); for (int i = 0; i < 8; i++) { float x = 33 + i * 5.6f; Line(g, C(0x1A0A10), 1.6f, x, 83, x + 1, 94); } break;
                case "feathermask":
                    int[] plumes = { 0x7A2BC4, 0x1FA35C, 0xF2B52A }; for (int i = 0; i < 13; i++) { int tone = plumes[i % 3]; float a = -48 + i * 8, big = 1 - Math.Abs(i - 6) * 0.06f; At(g, 50 + (i - 6) * 4.3f, 72, a, big, delegate { Tone(g, Loop(0.5f, 0, 0, -7, -26, -8, -50, 0, -68, 8, -50, 7, -26), Shade(tone, 0.3), Shade(tone, -0.35), 90); Line(g, C(Shade(tone, 0.6), 190), 1, 0, 0, 0, -60); for (int k = 0; k < 7; k++) { Line(g, C(Shade(tone, -0.4), 120), 0.7f, 0, -14 - k * 7, -6, -22 - k * 7); Line(g, C(Shade(tone, -0.4), 120), 0.7f, 0, -14 - k * 7, 6, -22 - k * 7); } }); }
                    At(g, 0, 62, 0, 1, delegate { Draw(g, "mask", 0x7A2BC4); }); for (int i = 0; i < 9; i++) Ball(g, 10 + i * 10, 66 + (float)Math.Sin(i / 8.0 * Math.PI) * 4, 2.6f, i % 2 == 0 ? 0xF7D05A : 0x2FC277); Ball(g, 50, 74, 5, 0xE8357A); break;
                case "diya":
                    Tone(g, Loop(0.45f, 2, 27, 26, 32, 50, 33, 74, 32, 98, 27, 88, 48, 64, 58, 36, 58, 12, 48), 0xD9743A, 0x7A2E12, 80); Oval(g, C(0x5A1F0A), 50, 29.5f, 46, 6.6f); Oval(g, C(0xE8A83A), 50, 30.6f, 40, 4.4f); for (int i = 0; i < 9; i++) { float x = 16 + i * 8.5f; Ball(g, x, 43 + (float)Math.Sin(i / 8.0 * Math.PI) * 5, 2.7f, i % 2 == 0 ? 0xFFD95A : 0xF04A7E); } Line(g, C(0xF7EAD0), 2.6f, 40, 31, 50, 28, 50, 19); break;
                case "menorah":
                    using (var gold = new LinearGradientBrush(new Rectangle(0, 20, 100, 72), C(0xFFE79A), C(0xB07A18), 60f)) using (var p = new Pen(gold, 3.6f) { StartCap = LineCap.Round, EndCap = LineCap.Round }) { for (int i = 1; i < 5; i++) g.DrawArc(p, 50 - i * 11, 34 - i * 9.4f + 6, i * 22, i * 18.8f, 0, 180); g.DrawLine(p, 50, 18, 50, 84); g.DrawLine(p, 30, 88, 70, 88); g.DrawLine(p, 38, 84, 62, 84); foreach (int i in new[] { -4, -3, -2, -1, 1, 2, 3, 4 }) g.DrawLine(p, 50 + i * 11, 38, 50 + i * 11, 30); } for (int i = -4; i <= 4; i++) { float x = 50 + i * 11, y = i == 0 ? 17 : 29; Oval(g, C(0xF2C14A), x, y, 4, 2); Line(g, C(i == 0 ? 0xFFFFFF : i % 2 == 0 ? 0x4A8BEF : 0xDDE9FF), 3.8f, x, y - 2, x, y - 14); } Ball(g, 50, 60, 4, 0xF2C14A); break;
                case "dreidel":
                    Line(g, C(0x8AA6D8), 8, 50, 4, 50, 34); Ball(g, 50, 6, 6, 0xBFD2F5); Poly(g, C(0x1B4FA8), 6, 40, 50, 26, 94, 40, 50, 56); Tone(g, Loop(0.02f, 6, 40, 50, 56, 50, 134, 6, 96), 0x5C97F2, 0x2E62C4, 40); Tone(g, Loop(0.02f, 94, 40, 50, 56, 50, 134, 94, 96), 0x2F66CC, 0x153C86, 40); Words(g, "\u05E0", 40, C(0xFFE79A), 28, 74); Words(g, "\u05D2", 40, C(0xF2C14A), 72, 74); break;
                case "marigold":
                    for (int ring = 0; ring < 5; ring++) { int many = 18 - ring * 3; float d = 38 - ring * 8.4f, s = 1 - ring * 0.12f; for (int i = 0; i < many; i++) At(g, 50, 50, i * 360f / many + ring * 11, 1, delegate { Tone(g, Loop(0.5f, d - 12 * s, 0, d, -9 * s, d + 9 * s, -5 * s, d + 7 * s, 0, d + 9 * s, 5 * s, d, 9 * s), Shade(colour, 0.05 + ring * 0.09), Shade(colour, -0.38 + ring * 0.05), 180); }); } break;
                case "papel":
                    using (var path = new GraphicsPath(FillMode.Alternate))
                    {
                        var edge = new System.Collections.Generic.List<PointF> { new PointF(2, 1), new PointF(98, 1) }; for (int i = 12; i >= 0; i--) edge.Add(new PointF(2 + i * 8, i % 2 == 0 ? 72 : 82)); path.AddPolygon(edge.ToArray()); path.AddEllipse(35, 16, 30, 27); path.AddRectangle(new RectangleF(42, 43, 16, 7)); foreach (int s in new[] { -1, 1 }) { path.AddPolygon(Star(50 + s * 34, 24, 9, 4)); for (int i = 0; i < 4; i++) path.AddEllipse(50 + s * (10 + i * 10) - 3, 57, 6, 8); path.AddPolygon(Dots(new[] { 50 + s * 34f, 38, 50 + s * 40f, 45, 50 + s * 34f, 52, 50 + s * 28f, 45 })); } using (var b = new LinearGradientBrush(new Rectangle(0, 0, 100, 84), C(Shade(colour, 0.15), 240), C(Shade(colour, -0.2), 240), 80f)) g.FillPath(b, path);
                    }
                    Oval(g, C(colour), 43.6f, 29, 4, 4.6f); Oval(g, C(colour), 56.4f, 29, 4, 4.6f); foreach (int x in new[] { 46, 50, 54 }) Line(g, C(colour), 1.2f, x, 43, x, 50); break;
                case "flame":
                    foreach (int k in new[] { 0, 1, 2 }) { float q = 1 - k * 0.27f, low = 164 - k * 6; Tone(g, Curve(new[] { 50, low, 50 - 46 * q, low, 50 - 52 * q, low - 62 * q, 50 - 22 * q, low - 100 * q, 50 - 8 * q, low - 122 * q, 50 + 2, low - 138 * q, 50 + 2, low - 160 * q, 50 + 14 * q, low - 130 * q, 50 + 58 * q, low - 80 * q, 50 + 44 * q, low - 36 * q, 50 + 38 * q, low - 8 * q, 50 + 22 * q, low, 50, low }), k == 0 ? 0xFFB03A : k == 1 ? 0xFFE07A : 0xFFFFFF, k == 0 ? 0xFF6A12 : k == 1 ? 0xFFA82E : 0xFFF0B0, 90, k == 0 ? 225 : 240); } break;
                case "bead": Ball(g, 50, 50, 48, colour); break;
            }
        }
        static readonly int[] party = { 0xF2545B, 0xF7B538, 0x3BB273, 0x3A86FF, 0xB15EFF, 0xFF8FA3 };
    }
}
