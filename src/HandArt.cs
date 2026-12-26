// Drawings for the effects that play from a hand. Each sits on a sheet 100 across.
using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Deskside
{
    partial class Art
    {
        static double TallGesture(string name) { switch (name) { case "cloud": return 66; case "highfive": case "rockhand": return 120; default: return TallSeason(name); } }

        static void Coin(Graphics g, int colour)
        {
            Oval(g, C(Shade(colour, -0.45)), 50, 50, 49, 49); using (var path = new GraphicsPath()) { path.AddEllipse(4, 3, 92, 92); using (var b = new LinearGradientBrush(new Rectangle(3, 2, 94, 94), C(Shade(colour, 0.35)), C(Shade(colour, -0.18)), 65f)) g.FillPath(b, path); }
            using (var p = Round(C(0xFFFFFF, 120), 2)) g.DrawArc(p, 9, 8, 82, 82, 195, 95);
        }
        // Fingers as rounded bars with a darker edge: x, y, x, y, how thick.
        static void Limbs(Graphics g, int colour, params float[][] all)
        {
            foreach (var l in all) using (var p = Round(C(Shade(colour, -0.5)), l[4] + 5)) g.DrawLine(p, l[0], l[1], l[2], l[3]);
            foreach (var l in all) using (var p = Round(C(colour), l[4])) g.DrawLine(p, l[0], l[1], l[2], l[3]);
            foreach (var l in all) using (var p = Round(C(Shade(colour, 0.4), 150), l[4] * 0.22f)) g.DrawLine(p, l[0] - l[4] * 0.2f, l[1] - l[4] * 0.1f, l[2] - l[4] * 0.2f, l[3] + l[4] * 0.1f);
        }

        static void DrawGesture(Graphics g, string name, int colour)
        {
            switch (name)
            {
                case "like":
                    Coin(g, colour); using (var white = new SolidBrush(Color.White))
                    {
                        using (var p = Box(22, 46, 12, 32, 3)) g.FillPath(white, p); using (var p = Box(38, 45, 24, 34, 7)) g.FillPath(white, p);
                        using (var p = Round(Color.White, 13)) { g.DrawLine(p, 45, 50, 54, 27); } using (var p = Round(Color.White, 8.4f)) { g.DrawLine(p, 52, 49, 74, 49); g.DrawLine(p, 52, 58, 75, 58); g.DrawLine(p, 52, 67, 73, 67); g.DrawLine(p, 50, 75, 69, 75); }
                        using (var p = Round(C(Shade(colour, -0.05), 190), 1.5f)) { g.DrawLine(p, 58, 53.5f, 76, 53.5f); g.DrawLine(p, 58, 62.5f, 76, 62.5f); g.DrawLine(p, 58, 71, 72, 71); }
                    } break;
                case "peacesign":
                    Coin(g, colour); using (var p = new Pen(Color.White, 8)) { g.DrawEllipse(p, 20, 20, 60, 60); g.DrawLine(p, 50, 20, 50, 80); g.DrawLine(p, 50, 50, 29, 71); g.DrawLine(p, 50, 50, 71, 71); } break;
                case "tick":
                    Coin(g, colour); using (var p = Round(C(Shade(colour, -0.55), 120), 12)) g.DrawLines(p, new[] { new PointF(28, 54), new PointF(44, 70), new PointF(74, 36) }); using (var p = Round(Color.White, 11)) g.DrawLines(p, new[] { new PointF(27, 51), new PointF(43, 67), new PointF(73, 33) }); break;
                case "handset":
                    Coin(g, colour); var was = g.Transform; g.TranslateTransform(50, 50); g.RotateTransform(-45);
                    using (var p = Round(Color.White, 11)) g.DrawArc(p, -31, -15, 62, 46, 200, 140); using (var white = new SolidBrush(Color.White)) { using (var p = Box(-37, -9, 19, 19, 6)) g.FillPath(white, p); using (var p = Box(18, -9, 19, 19, 6)) g.FillPath(white, p); } g.Transform = was; break;
                case "boom":
                    for (int k = 0; k < 3; k++)
                    {
                        var at = new PointF[28]; double[] reach = { 49, 44, 31 }; for (int i = 0; i < 28; i++) { double a = i * Math.PI / 14, r = reach[k] * (i % 2 == 0 ? 0.86 + 0.14 * ((i * 7 % 5) / 4.0) : 0.62); at[i] = new PointF(50 + (float)(Math.Cos(a) * r), 50 + (float)(Math.Sin(a) * r)); }
                        using (var b = new SolidBrush(C(k == 0 ? Shade(colour, -0.35) : k == 1 ? colour : Shade(colour, 0.75)))) g.FillPolygon(b, at);
                    } break;
                case "highfive":
                    Limbs(g, colour, new[] { 50f, 88, 50, 78, 50 }, new[] { 34f, 66, 28, 30, 13 }, new[] { 46f, 62, 45, 17, 13.5f }, new[] { 59f, 62, 63, 20, 13 }, new[] { 70f, 70, 80, 36, 11.5f }, new[] { 32f, 88, 12, 66, 13.5f }); break;
                case "rockhand":
                    Limbs(g, colour, new[] { 50f, 90, 50, 80, 48 }, new[] { 33f, 68, 28, 24, 13.5f }, new[] { 69f, 70, 78, 32, 12 }, new[] { 46f, 62, 46, 74, 13 }, new[] { 59f, 63, 59, 75, 12.5f }, new[] { 34f, 90, 56, 84, 12.5f }); break;
                case "cloud":
                    foreach (int k in new[] { 0, 1 })
                    {
                        float up = k * -2.5f; int from = Shade(colour, k == 0 ? -0.35 : 0.12); foreach (var o in new[] { new[] { 24, 45, 21, 17 }, new[] { 42, 28, 23, 23 }, new[] { 63, 32, 21, 21 }, new[] { 79, 46, 18, 16 }, new[] { 50, 48, 36, 15 } }) Oval(g, C(from), o[0], o[1] + up, o[2], o[3]);
                    }
                    Soft(g, C(Shade(colour, 0.6), 170), 38, 20, 20, 14); Soft(g, C(Shade(colour, 0.5), 120), 62, 24, 16, 12); break;
                default: DrawSeason(g, name, colour); break;
            }
        }
    }
}
