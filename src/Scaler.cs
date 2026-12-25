// Draws part of a picture at another size, smoothly. Compiled into both Deskside and the virtual camera.
using System;
using System.Threading.Tasks;

namespace Deskside
{
    static class Scaler
    {
        // Takes the source area (x, y, areaWidth, areaHeight) of a 32-bit picture and fills the whole target with it.
        // Anything the area covers outside the source comes out black.
        public static unsafe void Draw(IntPtr from, int width, int height, double x, double y, double areaWidth, double areaHeight, IntPtr to, int toWidth, int toHeight)
        {
            var left = new int[toWidth]; var right = new int[toWidth]; var mix = new int[toWidth];
            double stepX = areaWidth / toWidth, stepY = areaHeight / toHeight;
            for (int i = 0; i < toWidth; i++)
            {
                double at = x + (i + 0.5) * stepX;
                if (at < 0 || at >= width) { left[i] = -1; continue; }
                at = Math.Max(0, Math.Min(width - 1, at - 0.5)); int whole = (int)at;
                left[i] = whole * 4; right[i] = Math.Min(width - 1, whole + 1) * 4; mix[i] = (int)((at - whole) * 256);
            }
            Parallel.For(0, toHeight, row =>
            {
                uint* target = (uint*)to + (long)row * toWidth;
                double at = y + (row + 0.5) * stepY;
                if (at < 0 || at >= height) { for (int i = 0; i < toWidth; i++) target[i] = 0xFF000000; return; }
                at = Math.Max(0, Math.Min(height - 1, at - 0.5)); int whole = (int)at, down = (int)((at - whole) * 256), up = 256 - down;
                byte* a = (byte*)from + (long)whole * width * 4, b = (byte*)from + (long)Math.Min(height - 1, whole + 1) * width * 4;
                for (int i = 0; i < toWidth; i++)
                {
                    int l = left[i]; if (l < 0) { target[i] = 0xFF000000; continue; }
                    int r = right[i], m = mix[i], n = 256 - m, k0 = n * up, k1 = m * up, k2 = n * down, k3 = m * down;
                    target[i] = 0xFF000000
                        | (uint)((a[l] * k0 + a[r] * k1 + b[l] * k2 + b[r] * k3) >> 16)
                        | (uint)((a[l + 1] * k0 + a[r + 1] * k1 + b[l + 1] * k2 + b[r + 1] * k3) >> 16) << 8
                        | (uint)((a[l + 2] * k0 + a[r + 2] * k1 + b[l + 2] * k2 + b[r + 2] * k3) >> 16) << 16;
                }
            });
        }
    }
}
