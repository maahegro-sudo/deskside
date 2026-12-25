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
        public class Face { public double X, Y, Size; public double Seen; }   // middle and width as shares of the picture; when, in seconds

        const int Across = 480, Fine = 960; const double Every = 0.12;
        readonly AutoResetEvent work = new AutoResetEvent(false); readonly Thread thread;
        byte[] grey; int width, height; double taken = -1, last = -1; volatile bool busy, closed; bool closer; volatile Face face; volatile string problem;

        public Face Latest { get { return face; } }
        public string Problem { get { return problem; } }

        public FaceFinder() { thread = new Thread(Look) { IsBackground = true, Name = "Face finder", Priority = ThreadPriority.BelowNormal }; thread.Start(); }

        // Called for every picture; takes a small grey copy when the finder is ready for another.
        public void Offer(byte[] px, int w, int h, double t)
        {
            if (busy || problem != null || t - last < Every) return;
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
                if (found.Count > 0) face = before != null && taken - before.Seen < 2 ? found.OrderBy(f => Math.Abs(f.X - before.X) + Math.Abs(f.Y - before.Y)).First() : found.OrderByDescending(f => f.Size).First();
                busy = false;
            }
        }

        public void Dispose() { closed = true; work.Set(); }
    }

    // Decides where to point, the way a calm camera operator would: ignore small movements, then glide.
    class Operator
    {
        public const double LostAfter = 3;
        double x = 0.5, y = 0.5, zoom = 1, vx, vy, vz, aimX = 0.5, aimY = 0.5, before = -1; bool moving;

        public Operator(Framing from) { x = aimX = from.X; y = aimY = from.Y; zoom = from.Zoom; }

        // A spring that settles without overshooting, whatever the frame rate.
        static double Glide(double at, double to, ref double speed, double settle, double dt)
        {
            double w = 2 / settle, k = w * dt, decay = 1 / (1 + k + 0.48 * k * k + 0.235 * k * k * k), off = at - to, step = (speed + w * off) * dt;
            speed = (speed - w * step) * decay;
            return to + (off + step) * decay;
        }

        // With the zoom locked it stays where it is when the face is lost, for example too far away to make out.
        public Framing Next(FaceFinder.Face face, double wantedZoom, double t, bool locked)
        {
            double dt = before < 0 ? 0 : Math.Min(0.2, t - before); before = t;
            // Otherwise ease back to the whole picture until someone returns.
            bool seen = face != null && t - face.Seen < LostAfter;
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
