// Finds a face with the detector built into Windows and moves the picture to keep it in the middle.
// Everything happens in memory on this PC. It only notices that a face is there, not whose it is, and nothing is saved.
using System;
using System.Linq;
using System.Threading;
using Windows.Foundation;
using Windows.Graphics.Imaging;
using Windows.Media.FaceAnalysis;
using Windows.Storage.Streams;

namespace Deskside
{
    // Looks for faces on its own thread, so the picture never waits for it.
    class FaceFinder : IDisposable
    {
        public class Face { public double X, Y, Size, Tilt; public double Seen; }   // middle and width as shares of the picture; lean in radians, clockwise; when, in seconds

        const int Across = 480, Fine = 960; const double Every = 0.12;
        readonly AutoResetEvent work = new AutoResetEvent(false); readonly Thread thread;
        byte[] grey; int width, height; double taken = -1, last = -1; volatile bool busy, closed; bool closer; volatile Face face; volatile string problem;

        public volatile bool Often;   // something is worn, so keep up closely
        public Face Latest { get { return face; } }
        public string Problem { get { return problem; } }

        public FaceFinder() { thread = new Thread(Look) { IsBackground = true, Name = "Face finder", Priority = ThreadPriority.BelowNormal }; thread.Start(); }

        // Called for every picture; takes a small grey copy when the finder is ready for another.
        public void Offer(byte[] px, int w, int h, double t)
        {
            if (busy || problem != null || t - last < (Often ? Every / 2 : Every)) return;
            // Someone far away is small, so look closer every other time until the face is large again.
            closer = !closer && (face == null || t - face.Seen > Every * 3 || face.Size < 0.13);
            int aw = Math.Min(closer ? Fine : Across, w), ah = Math.Max(1, h * aw / w);
            if (grey == null || width != aw || height != ah) { grey = new byte[aw * ah]; width = aw; height = ah; }
            for (int y = 0, o = 0; y < ah; y++)
            {
                int row = (y * h / ah) * w;
                for (int x = 0; x < aw; x++, o++) { int i = (row + x * w / aw) * 4; grey[o] = (byte)((px[i] * 29 + px[i + 1] * 150 + px[i + 2] * 77) >> 8); }
            }
            last = taken = t; busy = true; work.Set();
        }

        static T Wait<T>(IAsyncOperation<T> op) { while (op.Status == AsyncStatus.Started) Thread.Sleep(2); return op.GetResults(); }

        void Look()
        {
            try { Detect(); }
            // Older or trimmed-down versions of Windows don't have the detector.
            catch (Exception e) { problem = "Face tracking isn't available on this PC. (" + e.Message.Trim() + ")"; }
        }

        void Detect()
        {
            if (!FaceDetector.IsSupported) { problem = "Face tracking isn't available on this PC."; return; }
            var detector = Wait(FaceDetector.CreateAsync());
            while (true)
            {
                work.WaitOne(); if (closed) return;
                var writer = new DataWriter(); writer.WriteBytes(grey);
                var picture = SoftwareBitmap.CreateCopyFromBuffer(writer.DetachBuffer(), BitmapPixelFormat.Gray8, width, height);
                var found = Wait(detector.DetectFacesAsync(picture)).Select(f => new Face {
                    X = (f.FaceBox.X + f.FaceBox.Width / 2.0) / width, Y = (f.FaceBox.Y + f.FaceBox.Height / 2.0) / height, Size = f.FaceBox.Width / (double)width, Seen = taken }).ToList();
                ((IDisposable)picture).Dispose(); ((IDisposable)writer).Dispose();
                // Stay with the same person; otherwise take whoever is closest to the camera.
                var before = face;
                Face now = null; if (found.Count > 0) now = before != null && taken - before.Seen < 2 ? found.OrderBy(f => Math.Abs(f.X - before.X) + Math.Abs(f.Y - before.Y)).First() : found.OrderByDescending(f => f.Size).First();
                if (now != null) { if (Often) now.Tilt = Lean(grey, width, height, now); face = now; }
                busy = false;
            }
        }

        // The detector only gives an upright box. A face's two halves mirror each other, so this tries different leans and picks the one where they match best.
        public static double Lean(byte[] grey, int width, int height, Face f)
        {
            const int n = 64, near = 7; double size = f.Size * width, step = size * 1.5 / n, left = f.X * width - size * 0.75, top = f.Y * height - size * 0.75; if (size < 24) return 0;
            var sum = new int[(n + 1) * (n + 1)]; var detail = new double[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0, row = 0; x < n; x++)
                {
                    int px = Math.Max(0, Math.Min(width - 1, (int)(left + (x + 0.5) * step))), py = Math.Max(0, Math.Min(height - 1, (int)(top + (y + 0.5) * step)));
                    row += grey[py * width + px]; sum[(y + 1) * (n + 1) + x + 1] = sum[y * (n + 1) + x + 1] + row;
                }
            Func<int, int, int, double> mean = (x, y, r) =>
            {
                int x0 = Math.Max(0, x - r), x1 = Math.Min(n, x + r + 1), y0 = Math.Max(0, y - r) * (n + 1), y1 = Math.Min(n, y + r + 1) * (n + 1);
                return (sum[y1 + x1] - sum[y0 + x1] - sum[y1 + x0] + sum[y0 + x0]) / (double)((x1 - x0) * ((y1 - y0) / (n + 1)));
            };
            // Compared with their surroundings, so light from one side doesn't matter.
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) detail[y * n + x] = Math.Max(-40, Math.Min(40, mean(x, y, 1) - mean(x, y, near)));
            const int most = 10; const double by = 0.052; var match = new double[most * 2 + 1]; int best = most;
            for (int k = 0; k < match.Length; k++)
            {
                double a = (k - most) * by, c = Math.Cos(a), q = Math.Sin(a); match[k] = -1;
                for (int shift = -3; shift <= 3; shift++)
                {
                    double both = 0, l2 = 0, r2 = 0;
                    for (int v = -17; v <= 21; v++)
                        for (double u = 1.5; u <= 18; u += 1.5)
                        {
                            double mx = 32 + shift * c - v * q, my = 32 + shift * q + v * c;
                            double r = detail[(int)(my + u * q) * n + (int)(mx + u * c)], l = detail[(int)(my - u * q) * n + (int)(mx - u * c)]; both += r * l; l2 += l * l; r2 += r * r;
                        }
                    match[k] = Math.Max(match[k], both / Math.Sqrt(l2 * r2 + 1) - Math.Abs(a) * 0.12);
                }
                if (match[k] > match[best]) best = k;
            }
            if (match[best] < 0.35) return 0;
            double part = 0; if (best > 0 && best < match.Length - 1) { double p = match[best - 1], m = match[best], o = match[best + 1], bend = p - 2 * m + o; if (bend < -1e-6) part = 0.5 * (p - o) / bend; }
            return (best - most + part) * by;
        }

        public void Dispose() { closed = true; work.Set(); }
    }

    // Decides where to point, the way a calm camera operator would: ignore small movements, then glide.
    class Operator
    {
        public const double LostAfter = 3;
        double size, hold, held = -1, goal = 1, since, seenAt = -1;   // the face's size in the camera picture, and the size it is kept at on screen
        double x = 0.5, y = 0.5, zoom = 1, vx, vy, vz, aimX = 0.5, aimY = 0.5, before = -1; bool moving;

        public Operator(Framing from) { x = aimX = from.X; y = aimY = from.Y; zoom = from.Zoom; }

        // A spring that settles without overshooting, whatever the frame rate.
        static double Glide(double at, double to, ref double speed, double settle, double dt)
        {
            double w = 2 / settle, k = w * dt, decay = 1 / (1 + k + 0.48 * k * k + 0.235 * k * k * k), off = at - to, step = (speed + w * off) * dt;
            speed = (speed - w * step) * decay;
            return to + (off + step) * decay;
        }

        // With the zoom locked the face stays the same size on screen: moving back zooms in, moving closer zooms out.
        // If the face is lost, for example too far away to make out, everything stays where it is.
        public Framing Next(FaceFinder.Face face, double wantedZoom, double t, bool locked)
        {
            double dt = before < 0 ? 0 : Math.Min(0.2, t - before); before = t;
            // Otherwise ease back to the whole picture until someone returns.
            bool seen = face != null && t - face.Seen < LostAfter;
            if (seen && face.Seen != seenAt) { size = seenAt < 0 || face.Seen - seenAt > LostAfter ? face.Size : size + (face.Size - size) * 0.25; seenAt = face.Seen; }
            if (!locked || wantedZoom <= 1.001) held = -1;
            else if (seen)
            {
                // The zoom the user picks sets the size to keep, taken over the first second so one rough look doesn't decide it.
                if (Math.Abs(held - wantedZoom) > 0.001) { held = wantedZoom; since = t; goal = wantedZoom; }
                if (t - since < 1) hold = size * wantedZoom;
                double needed = Math.Max(1, Math.Min(Framing.MaxZoom, hold / Math.Max(0.01, size)));
                if (Math.Abs(needed / goal - 1) > 0.04) goal = needed;
            }
            wantedZoom = held > 0 ? goal : wantedZoom;
            if (seen)
            {
                double fx = face.X, fy = face.Y;   // the box starts at the brow, so this leaves room for hair
                double off = Math.Max(Math.Abs(fx - aimX), Math.Abs(fy - aimY)) * wantedZoom;
                if (off > 0.07) moving = true;
                if (moving) { aimX = fx; aimY = fy; if (Math.Max(Math.Abs(x - aimX), Math.Abs(y - aimY)) * wantedZoom < 0.015) moving = false; }
            }
            double edge = 0.5 / wantedZoom, toX = seen || locked ? Math.Max(edge, Math.Min(1 - edge, aimX)) : 0.5, toY = seen || locked ? Math.Max(edge, Math.Min(1 - edge, aimY)) : 0.5;
            if (dt > 0)
            {
                x = Glide(x, toX, ref vx, seen ? 0.45 : 1.2, dt); y = Glide(y, toY, ref vy, seen ? 0.45 : 1.2, dt); zoom = Glide(zoom, seen || locked ? wantedZoom : 1, ref vz, seen ? 0.7 : 1.2, dt);
            }
            return new Framing { Zoom = zoom, X = x, Y = y }.Checked();
        }
    }
}
