// Which part of the picture is shown: how far zoomed in, and where the middle is (0 to 1 across and down).
using System;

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

        // Fills the whole picture with the part that's shown. The same as Scaler, but that part is never outside the picture, which saves checks on every frame.
        public unsafe void Apply(byte[] from, byte[] to, int width, int height)
        {
            double left = (X - 0.5 / Zoom) * width, top = (Y - 0.5 / Zoom) * height, step = width / Zoom / width, down = height / Zoom / height; var near = new int[width]; var share = new int[width];
            for (int i = 0; i < width; i++) { double at = Math.Max(0, Math.Min(width - 1, left + (i + 0.5) * step - 0.5)); int whole = (int)at, mix = (int)((at - whole) * 256); if (whole >= width - 1) { whole = width - 2; mix = 256; } near[i] = whole; share[i] = mix; }
            Rows.For(0, height, y =>
            {
                double at = Math.Max(0, Math.Min(height - 1, top + (y + 0.5) * down - 0.5)); int whole = (int)at;
                fixed (byte* source = from, target = to) fixed (int* place = near, mix = share)
                    Line((uint*)source + (long)whole * width, (uint*)source + (long)Math.Min(height - 1, whole + 1) * width, (uint*)target + (long)y * width, place, mix, width, (uint)((at - whole) * 256));
            });
        }

        // Blue and red are worked out together, far enough apart in one large number not to touch.
        static unsafe void Line(uint* a, uint* b, uint* to, int* place, int* mix, int width, uint low)
        {
            uint up = 256 - low; const ulong Sides = 0x000000FF000000FF; int last = -1; ulong s0 = 0, s1 = 0; uint g0 = 0, g1 = 0;
            for (int i = 0; i < width; i++)
            {
                int x = place[i];
                if (x != last)
                {
                    // Zoomed in, several pixels in a row come from the same two, so those are mixed from top to bottom only once.
                    uint c = a[x], d = b[x], e = a[x + 1], f = b[x + 1]; last = x;
                    s0 = ((c | (ulong)c << 16) & Sides) * up + ((d | (ulong)d << 16) & Sides) * low; g0 = (c >> 8 & 255) * up + (d >> 8 & 255) * low; s1 = ((e | (ulong)e << 16) & Sides) * up + ((f | (ulong)f << 16) & Sides) * low; g1 = (e >> 8 & 255) * up + (f >> 8 & 255) * low;
                }
                uint m = (uint)mix[i], n = 256 - m; ulong s = s0 * n + s1 * m; uint g = g0 * n + g1 * m;
                to[i] = 0xFF000000 | (uint)(s >> 16) & 255 | g >> 8 & 0xFF00 | (uint)(s >> 32) & 0xFF0000;
            }
        }
    }
}
