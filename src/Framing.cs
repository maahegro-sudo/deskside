// Which part of the picture is shown: how far zoomed in, and where the middle is (0 to 1 across and down).
using System;
using System.Runtime.InteropServices;

namespace Deskside
{
    class Framing
    {
        public const double MaxZoom = 4, StartZoom = 1.3;
        public double Zoom = 1, X = 0.5, Y = 0.5;

        public bool IsWhole() { return !(Zoom > 1.001); }

        static Framing At(double zoom, double x, double y)
        {
            zoom = Math.Max(1, Math.Min(MaxZoom, zoom)); double edge = 0.5 / zoom;
            return new Framing { Zoom = zoom, X = Math.Max(edge, Math.Min(1 - edge, x)), Y = Math.Max(edge, Math.Min(1 - edge, y)) };
        }

        // Moves the picture with the pointer; right and down are shares of the shown picture.
        // At full size there is nothing to move to, so the first drag zooms in a little.
        public Framing Drag(double right, double down)
        {
            double zoom = IsWhole() ? StartZoom : Zoom;
            return At(zoom, X - right / zoom, Y - down / zoom);
        }

        // Zooms while keeping one point of the shown picture where it is (0.5, 0.5 is the middle).
        public Framing ZoomTo(double zoom, double atX = 0.5, double atY = 0.5)
        {
            zoom = Math.Max(1, Math.Min(MaxZoom, zoom));
            return At(zoom, X + (atX - 0.5) * (1 / Zoom - 1 / zoom), Y + (atY - 0.5) * (1 / Zoom - 1 / zoom));
        }

        public Framing Checked() { return double.IsNaN(Zoom + X + Y) ? new Framing() : At(Zoom, X, Y); }

        public void Apply(byte[] from, byte[] to, int width, int height)
        {
            var a = GCHandle.Alloc(from, GCHandleType.Pinned); var b = GCHandle.Alloc(to, GCHandleType.Pinned);
            try { Scaler.Draw(a.AddrOfPinnedObject(), width, height, (X - 0.5 / Zoom) * width, (Y - 0.5 / Zoom) * height, width / Zoom, height / Zoom, b.AddrOfPinnedObject(), width, height); }
            finally { a.Free(); b.Free(); }
        }
    }
}
