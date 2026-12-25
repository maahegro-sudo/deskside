// Checks gestures on hands made from numbers, so no picture of anyone is needed.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Deskside
{
    static class GestureTests
    {
        // A hand with each finger curled by so much, from 0 for straight to 1 for a fist. The thumb is out, tucked in, or meets the index finger.
        static FoundHand Pose(double[] curl, string thumb, double fan, double lean, bool mirrored, double yaw)
        {
            var p = new double[21][]; p[0] = new double[] { 0, 0, 0 }; double[] bx = { -0.27, -0.03, 0.2, 0.4 }, by = { 0.95, 1, 0.93, 0.8 }, len = { 0.95, 1.05, 0.98, 0.75 };
            for (int f = 0; f < 4; f++)
            {
                double side = (f - 1.2) * fan, x = bx[f], y = by[f], z = 0, bend = 0; p[5 + f * 4] = new[] { x, y, z }; double[] share = { 0.48, 0.29, 0.23 };
                for (int k = 0; k < 3; k++) { bend += curl[f] * (k == 0 ? 1.45 : k == 1 ? 1.75 : 1.0); double l = len[f] * share[k], up = Math.Cos(bend) * l; x += Math.Sin(side) * up; y += Math.Cos(side) * up; z -= Math.Sin(bend) * l; p[6 + f * 4 + k] = new[] { x, y, z }; }
            }
            p[1] = new[] { -0.28, 0.18, -0.05 }; p[2] = new[] { -0.5, 0.45, -0.08 };
            if (thumb == "out") { p[3] = new[] { -0.82, 0.62, -0.08 }; p[4] = new[] { -1.1, 0.78, -0.08 }; }
            else if (thumb == "ring") { p[3] = new[] { -0.55, 0.8, -0.3 }; p[4] = new[] { p[8][0], p[8][1] - 0.08, p[8][2] }; }
            else { p[3] = new[] { -0.32, 0.72, -0.28 }; p[4] = new[] { -0.05, 0.75, -0.42 }; }
            var h = new FoundHand { Sure = 1 }; double c = Math.Cos(lean), s = Math.Sin(lean), cy = Math.Cos(yaw), sy = Math.Sin(yaw);
            for (int i = 0; i < 21; i++)
            {
                double x0 = p[i][0] * cy + p[i][2] * sy, z0 = p[i][2] * cy - p[i][0] * sy, y0 = p[i][1]; if (mirrored) x0 = -x0; double l = mirrored ? -lean : lean, x1 = x0 * Math.Cos(l) + y0 * Math.Sin(l), y1 = y0 * Math.Cos(l) - x0 * Math.Sin(l);
                h.WorldX[i] = x1 * 0.09; h.WorldY[i] = -y1 * 0.09; h.WorldZ[i] = z0 * 0.09; h.X[i] = 640 + x1 * 110; h.Y[i] = 400 - y1 * 110; h.Z[i] = z0 * 110;
            }
            return h;
        }

        public static void Run(Action<string, Func<string>> check, StringBuilder log)
        {
            double[] fist = { 1, 1, 1, 1 }, open = { 0, 0, 0, 0 };
            var poses = new List<Tuple<string, Gesture, Func<double, bool, double, FoundHand>>>();
            Action<string, Gesture, double[], string, double, double> add = delegate(string name, Gesture g, double[] curl, string thumb, double fan, double lean) { poses.Add(Tuple.Create(name, g, (Func<double, bool, double, FoundHand>)delegate(double off, bool other, double yaw) { return Pose(curl, thumb, fan, lean + off, other, yaw); })); };
            add("thumbs up", Gesture.ThumbsUp, fist, "out", 0, 1.1); add("thumbs down", Gesture.ThumbsDown, fist, "out", 0, -2.0); add("peace sign", Gesture.Peace, new double[] { 0, 0, 1, 1 }, "in", 0.2, 0); add("rock on", Gesture.RockOn, new double[] { 0, 1, 1, 0 }, "in", 0.1, 0);
            add("OK sign", Gesture.Okay, new[] { 0.45, 0.02, 0, 0 }, "ring", 0.15, 0); add("high five", Gesture.OpenHand, open, "out", 0.22, 0); add("point up", Gesture.PointUp, new double[] { 0, 1, 1, 1 }, "in", 0, 0); add("call me", Gesture.CallMe, new double[] { 1, 1, 1, 0 }, "out", 0.2, 0.3);
            add("I love you sign", Gesture.LoveYou, new double[] { 0, 1, 1, 0 }, "out", 0.1, 0); add("a closed fist", Gesture.None, fist, "in", 0, 0); add("a fist held sideways", Gesture.None, fist, "in", 0, 1.4); add("a relaxed hand", Gesture.None, new[] { 0.38, 0.42, 0.45, 0.45 }, "in", 0.05, 0.2); add("a hand hanging down", Gesture.None, open, "out", 0.1, Math.PI); add("three fingers", Gesture.None, new double[] { 0, 0, 0, 1 }, "in", 0.15, 0);
            add("a thumb pointing sideways", Gesture.None, fist, "out", 0, -0.35);
            foreach (var each in poses)
            {
                var p = each; check("hand: " + p.Item1 + (p.Item2 == Gesture.None ? " plays nothing" : " is recognised"), delegate
                {
                    foreach (bool other in new[] { false, true }) foreach (double off in new[] { -0.2, 0, 0.2 }) foreach (double yaw in new[] { -0.35, 0, 0.35 }) { var h = p.Item3(off, other, yaw); var got = Gestures.Read(h); if (got != p.Item2) return "read as " + got + (other ? ", other hand" : "") + ", leaning " + off + ", turned " + yaw + ": " + Gestures.Why(h); }
                    return null;
                });
            }
            Func<double, double, Func<double, Gesture>, List<double>> film = delegate(double seconds, double speed, Func<double, Gesture> show) { var sense = new GestureSense(); var at = new List<double>(); for (double t = 0; t < seconds; t += 0.035) { var made = new List<Made>(); sense.See(0.4 + speed * 0.12 * t % 0.5, 0.5, 0.12, show(t), t, 1.78, made); foreach (var m in made) at.Add(t); } return at; };
            check("a held gesture plays once", delegate { var a = film(8, 0, t => Gesture.Peace); return a.Count == 1 && a[0] < 0.5 ? null : string.Join(" ", a); });
            check("it still plays once if a look is missed now and then", delegate { int n = 0; var a = film(6, 0, t => n++ % 7 == 6 ? Gesture.None : Gesture.ThumbsUp); return a.Count == 1 ? null : string.Join(" ", a); });
            check("letting go and doing it again plays again", delegate { var a = film(6, 0, t => t % 3 < 1.8 ? Gesture.ThumbsUp : Gesture.None); return a.Count == 2 ? null : string.Join(" ", a); });
            check("a glimpse plays nothing", delegate { var a = film(6, 0, t => t % 1 < 0.2 ? Gesture.RockOn : Gesture.None); return a.Count == 0 ? null : string.Join(" ", a); });
            check("a high five needs holding longer", delegate { var a = film(6, 0, t => t % 2 < 0.5 ? Gesture.OpenHand : Gesture.None); return a.Count == 0 ? null : string.Join(" ", a); });
            check("each gesture has an effect to play", delegate { return Gestures.All.All(g => EffectEngine.Bursts.Contains(g.Effect)) && Gestures.All.Length == Enum.GetValues(typeof(Gesture)).Length - 1 ? null : "missing"; });
            check("a hand is placed where the picture is zoomed", delegate { var g = new HandGlide(); HandSpot[] o = null; for (int i = 0; i < 40; i++) o = g.Next(new[] { new HandSpot { Id = 1, X = 0.6, Y = 0.5, Size = 0.1, Seen = i * 0.03 } }, new Framing { Zoom = 2, X = 0.5, Y = 0.5 }, i * 0.03); return Math.Abs(o[0].X - 0.7) < 0.001 && Math.Abs(o[0].Size - 0.2) < 0.001 ? null : o[0].X + " " + o[0].Size; });
            check("the hand finder starts and answers for an empty picture", delegate
            {
                using (var m = new HandModel()) { var search = new HandFinder.Search(m); var made = new List<Made>(); var px = new byte[1280 * 720 * 4]; search.Next(px, 1280, 720, 0, made); var w = System.Diagnostics.Stopwatch.StartNew(); for (int i = 1; i <= 8; i++) if (search.Next(px, 1280, 720, i, made).Length > 0) return "saw a hand"; log.AppendLine("HANDS   " + (w.ElapsedMilliseconds / 8.0).ToString("0.0") + " ms a look at 1280x720"); return w.ElapsedMilliseconds < 2400 ? null : "slow"; }
            });
        }
    }
}
