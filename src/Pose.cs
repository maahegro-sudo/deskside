// Works out how a head is turned from five points on the face, and where any spot on that head lands in the picture.
using System;
using System.Linq;

namespace Deskside
{
    // Which way a head points and how big it is, however it's turned. Lengths are in face widths, from the middle of the face: right, down, and towards the camera.
    class Pose
    {
        public double X, Y, Size, Turn, Nod, Tilt, Off;   // the middle and width in pixels; radians: to the right as seen, down, clockwise; how badly the points fit

        // Eyes, nose and mouth on an average head.
        static readonly double[,] spots = { { -0.225, -0.16, 0 }, { 0.225, -0.16, 0 }, { 0, 0.11, 0.28 }, { -0.176, 0.34, 0.09 }, { 0.176, 0.34, 0.09 } };

        // Where a spot on the head lands, relative to the middle of the face, in face widths.
        public static void Place(double turn, double nod, double tilt, double u, double v, double d, out double x, out double y, out double near)
        {
            double cn = Math.Cos(nod), sn = Math.Sin(nod), ct = Math.Cos(turn), st = Math.Sin(turn), cl = Math.Cos(tilt), sl = Math.Sin(tilt);
            double v1 = v * cn + d * sn, d1 = d * cn - v * sn, u2 = u * ct + d1 * st; near = d1 * ct - u * st;
            x = u2 * cl - v1 * sl; y = u2 * sl + v1 * cl;
        }

        // Turns the model head until its points match the ones found. Started from several sides, because a wrong start can settle on the mirror image.
        public static Pose From(double[] px, double[] py, Pose before)
        {
            double mx = px.Average(), my = py.Average(), spread = 0; for (int i = 0; i < 5; i++) spread += (px[i] - mx) * (px[i] - mx) + (py[i] - my) * (py[i] - my); spread = Math.Sqrt(spread / 5); if (spread < 1) return null;
            // Straight lines give a good first lean: along the eyes, and from the eyes to the mouth.
            double ex = px[1] - px[0], ey = py[1] - py[0], dx = (px[3] + px[4] - px[0] - px[1]) / 2, dy = (py[3] + py[4] - py[0] - py[1]) / 2, lean = Math.Atan2(ey - dx, ex + dy);
            Pose best = null;
            foreach (double start in before == null ? new[] { 0, -0.9, 0.9 } : new[] { 0, -0.9, 0.9, before.Turn })
            {
                // turn, nod, lean, size, middle
                var a = new[] { start, 0.0, lean, spread * 3.4, mx, my }; double off = 0;
                for (int round = 0; round < 14; round++)
                {
                    double[] e = Errors(a, px, py, spread); var g = new double[6, 7];
                    var slopes = new double[6][];
                    for (int k = 0; k < 6; k++) { double by = k < 3 ? 1e-4 : spread * 1e-3; var b = (double[])a.Clone(); b[k] += by; var e2 = Errors(b, px, py, spread); slopes[k] = new double[e.Length]; for (int i = 0; i < e.Length; i++) slopes[k][i] = (e2[i] - e[i]) / by; }
                    for (int r = 0; r < 6; r++) { for (int c = 0; c < 6; c++) for (int i = 0; i < e.Length; i++) g[r, c] += slopes[r][i] * slopes[c][i]; g[r, r] *= 1.01; g[r, r] += 1e-9; for (int i = 0; i < e.Length; i++) g[r, 6] -= slopes[r][i] * e[i]; }
                    if (!Solve(g)) break; double most = 0;
                    for (int k = 0; k < 6; k++) { double by = g[k, 6]; if (k < 3) { by = Math.Max(-0.5, Math.Min(0.5, by)); most = Math.Max(most, Math.Abs(by)); } a[k] += by; }
                    a[0] = Math.Max(-1.6, Math.Min(1.6, a[0])); a[1] = Math.Max(-0.9, Math.Min(0.9, a[1])); a[3] = Math.Max(spread, a[3]); if (most < 1e-3) break;
                }
                foreach (double v in Errors(a, px, py, spread)) off += v * v;
                if (double.IsNaN(off) || best != null && off >= best.Off) continue;
                best = new Pose { Turn = a[0], Nod = a[1], Tilt = Math.Atan2(Math.Sin(a[2]), Math.Cos(a[2])), Size = a[3], X = a[4], Y = a[5], Off = off };
            }
            return best;
        }

        static double[] Errors(double[] a, double[] px, double[] py, double spread)
        {
            var e = new double[12];
            for (int i = 0; i < 5; i++) { double x, y, near; Place(a[0], a[1], a[2], spots[i, 0], spots[i, 1], spots[i, 2], out x, out y, out near); e[i * 2] = (a[4] + x * a[3] - px[i]) / spread; e[i * 2 + 1] = (a[5] + y * a[3] - py[i]) / spread; }
            // Heads mostly turn, and only nod a little; without this a long nose and a nod look the same.
            // Side on, nodding and leaning look the same, so there it all counts as leaning.
            double side = Math.Sin(a[0]); e[10] = a[1] * (0.12 + 0.9 * side * side * side * side); e[11] = a[0] * 0.02; return e;
        }

        static bool Solve(double[,] g)
        {
            for (int c = 0; c < 6; c++)
            {
                int p = c; for (int r = c + 1; r < 6; r++) if (Math.Abs(g[r, c]) > Math.Abs(g[p, c])) p = r; if (Math.Abs(g[p, c]) < 1e-14) return false;
                for (int k = 0; k < 7; k++) { double t = g[c, k]; g[c, k] = g[p, k]; g[p, k] = t; }
                for (int r = 0; r < 6; r++) { if (r == c) continue; double m = g[r, c] / g[c, c]; for (int k = c; k < 7; k++) g[r, k] -= m * g[c, k]; }
            }
            for (int r = 0; r < 6; r++) g[r, 6] /= g[r, r]; return true;
        }
    }

    // Moves what's worn from one look at the face to the next. It's calm while the head is still, quick when it moves, and looks a little ahead,
    // because a look at the face is always slightly older than the picture being shown.
    class HeadGlide
    {
        double x, y, size, tilt, turn, nod, vx, vy, seenX, seenY, seenAt = -9, before, alpha;

        public FaceSpot Next(FaceFinder.Face face, Framing f, double t, double shape)
        {
            double dt = Math.Max(0, Math.Min(0.2, t - before)); before = t; if (face == null) return null;
            bool seen = t - face.Seen < 0.9;
            if (alpha <= 0 && seen) { x = face.X; y = face.Y; size = face.Size; tilt = face.Tilt; turn = face.Turn; nod = face.Nod; vx = vy = 0; seenX = x; seenY = y; seenAt = face.Seen; }
            else if (face.Seen != seenAt)
            {
                double gap = Math.Max(0.01, face.Seen - seenAt), k = 1 - Math.Exp(-gap * 14); if (gap > 0.5) vx = vy = 0;
                else { vx += ((face.X - seenX) / gap - vx) * k; vy += ((face.Y - seenY) / gap - vy) * k; }
                seenX = face.X; seenY = face.Y; seenAt = face.Seen;
            }
            if (size <= 0) return null;
            // Speed in face widths a second; tiny wobbles don't count as moving.
            double speed = Math.Sqrt(vx * vx + vy * vy / (shape * shape)) / size, sure = Math.Max(0, Math.Min(1, (speed - 0.15) / 0.5)), ahead = Math.Min(0.09, t - face.Seen) * sure * Math.Max(0, 1 - (t - face.Seen) * 4);
            double toX = face.X + vx * ahead, toY = face.Y + vy * ahead, offX = (toX - x) / size, offY = (toY - y) / size / shape, off = Math.Sqrt(offX * offX + offY * offY);
            double fast = 1 - Math.Exp(-dt * (9 + 60 * Math.Min(1, off * 3) + 25 * sure));
            x += (toX - x) * fast; y += (toY - y) * fast;
            size += (face.Size - size) * (1 - Math.Exp(-dt * (5 + 60 * Math.Min(0.4, Math.Abs(face.Size / size - 1)))));
            tilt = Ease(tilt, face.Tilt, dt, 6, 30); turn = Ease(turn, face.Turn, dt, 4, 24); nod = Ease(nod, face.Nod, dt, 3, 14);
            alpha = Math.Max(0, Math.Min(1, alpha + (seen ? dt * 5 : -dt * 3)));
            return new FaceSpot { X = (x - f.X) * f.Zoom + 0.5, Y = (y - f.Y) * f.Zoom + 0.5, Size = size * f.Zoom, Tilt = tilt, Turn = turn, Nod = nod, Alpha = alpha };
        }

        // Small differences are mostly the detector's doubt, large ones are the head really moving. Goes the short way round.
        static double Ease(double at, double to, double dt, double calm, double more)
        {
            double off = Math.Atan2(Math.Sin(to - at), Math.Cos(to - at)); return at + off * (1 - Math.Exp(-dt * (calm + more * Math.Min(1, Math.Abs(off) * 1.6))));
        }
    }
}
