// Sine, cosine and powers of e that are off by less than anyone can see, for formulas worked out for every dot of a picture. The exact ones take several times as long.
using System;
using System.Runtime.CompilerServices;

namespace Deskside
{
    static class Quick
    {
        // Off by less than 0.00001.
        public static double Sin(double x)
        {
            x = x * 0.15915494309189535 + 0.5; long whole = (long)x; if (x < whole) whole--; x -= whole + 0.5; if (x > 0.25) x = 0.5 - x; else if (x < -0.25) x = -0.5 - x;
            double z = x * x; return x * (6.283185307 + z * (-41.34170224 + z * (81.60524928 + z * (-76.70585975 + z * 42.05869394))));
        }
        public static double Cos(double x) { return Sin(x + 1.5707963267948966); }
        // Off by less than 1 part in 50,000, from -80 to 80.
        [MethodImpl(MethodImplOptions.AggressiveInlining)] public static unsafe float Exp(float x)
        {
            x *= 1.44269504f; int whole = (int)x; if (x < whole) whole--; x -= whole; int bits = whole + 127 << 23;
            return *(float*)&bits * (1 + x * (0.69315308f + x * (0.24015361f + x * (0.05582631f + x * (0.00898934f + x * 0.00187757f)))));
        }
    }
}
