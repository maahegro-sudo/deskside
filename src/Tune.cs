// The advanced camera settings Deskside works out itself, so they do the same on every webcam: straightening, turning, shape, noise and light.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Deskside
{
    // Only the amounts that differ from zero, like a filter.
    class Tune
    {
        public Dictionary<string, int> Amounts = new Dictionary<string, int>();
        public static readonly string[] Turns = { "None", "90\u00B0", "180\u00B0", "270\u00B0" }, Shapes = { "Full", "4:3", "Square", "4:5", "9:16" };
        static readonly double[] shapes = { 0, 4 / 3.0, 1, 4 / 5.0, 9 / 16.0 };

        public static readonly KeyValuePair<string, Tune>[] Ready = {
            Make("Off"), Make("Dim room", "autolight", 1, "noise", 65, "shadows", 20), Make("Window behind me", "shadows", 60, "highlights", 55, "noise", 25), Make("Crisp", "sharpen", 50, "noise", 25), Make("Wide-angle lens", "bend", 45, "sharpen", 15),
        };
        static KeyValuePair<string, Tune> Make(string name, params object[] pairs) { var t = new Tune(); for (int i = 0; i < pairs.Length; i += 2) t.Amounts[(string)pairs[i]] = (int)pairs[i + 1]; return new KeyValuePair<string, Tune>(name, t); }

        public int Get(string key) { int v; return Amounts.TryGetValue(key, out v) ? v : 0; }
        public Tune With(string key, int value) { var t = new Tune { Amounts = new Dictionary<string, int>(Amounts) }; if (value == 0) t.Amounts.Remove(key); else t.Amounts[key] = value; return t; }
        public bool Same(Tune other) { return Amounts.Count == other.Amounts.Count && Amounts.All(p => other.Get(p.Key) == p.Value); }
        public bool Moves { get { return Get("straighten") != 0 || Get("bend") != 0 || Get("rotate") != 0 || Get("shape") != 0; } }
        public double Shape { get { return shapes[Math.Max(0, Math.Min(shapes.Length - 1, Get("shape")))]; } }
        // The parts the filter engine already knows how to do.
        public Filter Light { get { var f = new Filter(); if (Get("shadows") != 0) f.Amounts["shadows"] = Get("shadows"); if (Get("highlights") != 0) f.Amounts["highlights"] = -Get("highlights"); if (Get("sharpen") != 0) f.Amounts["sharpen"] = Get("sharpen"); return f; } }
    }

    class TuneEngine
    {
        // Where each pixel comes from, worked out once for each setting: the place in the picture, and how far towards the next pixel across and down.
        int[] from; ushort[] part; string mapped; ushort[] before; readonly FilterEngine light = new FilterEngine(); Tune last; Filter lastLight; double bend = 1; readonly byte[] curve = new byte[256];

        // Straightens, turns and shapes. Returns false when there's nothing to do.
        public unsafe bool Move(byte[] px, byte[] to, int w, int h, Tune t)
        {
            if (!t.Moves) { from = null; part = null; mapped = null; return false; }
            string key = w + "x" + h + " " + t.Get("straighten") + " " + t.Get("bend") + " " + t.Get("rotate") + " " + t.Get("shape"); if (key != mapped) { Map(w, h, t); mapped = key; }
            int[] f = from; ushort[] p = part;
            Parallel.For(0, h, y =>
            {
                fixed (byte* a = px, o = to) fixed (int* at = f) fixed (ushort* k = p)
                {
                    int row = w * 4;
                    for (int n = y * w, end = n + w; n < end; n++)
                    {
                        byte* q = o + (long)n * 4; int s = at[n]; if (s < 0) { *(uint*)q = 0xFF000000; continue; }
                        byte* u = a + (long)s * 4, d = u + row; int fx = k[n] >> 8, fy = k[n] & 255, k11 = fx * fy, k10 = fx * (256 - fy), k01 = (256 - fx) * fy, k00 = (256 - fx) * (256 - fy);
                        q[0] = (byte)((u[0] * k00 + u[4] * k10 + d[0] * k01 + d[4] * k11) >> 16); q[1] = (byte)((u[1] * k00 + u[5] * k10 + d[1] * k01 + d[5] * k11) >> 16); q[2] = (byte)((u[2] * k00 + u[6] * k10 + d[2] * k01 + d[6] * k11) >> 16); q[3] = 255;
                    }
                }
            });
            return true;
        }

        void Map(int w, int h, Tune t)
        {
            if (from == null || from.Length != w * h) { from = new int[w * h]; part = new ushort[w * h]; }
            int turn = t.Get("rotate") & 3; bool sideways = turn % 2 == 1; double fit = sideways ? h / (double)w : 1, bw = sideways ? h * fit : w, bh = sideways ? w * fit : h;
            // The part of the picture that's kept. Everything outside it is black.
            double shape = t.Shape, kw = bw, kh = bh; if (shape > 0) { if (kw / kh > shape) kw = kh * shape; else kh = kw / shape; }
            // Zooms in just enough to leave no empty corners.
            double lean = t.Get("straighten") * 0.5 * Math.PI / 180, c = Math.Cos(lean), s = Math.Sin(lean), zoom = Math.Max(1, Math.Max((kw * Math.Abs(c) + kh * Math.Abs(s)) / bw, (kw * Math.Abs(s) + kh * Math.Abs(c)) / bh)), k = t.Get("bend") * 0.0032, half = (w * w + h * h) / 4.0, edge = 1 - k * w * w / (4 * half);
            Parallel.For(0, h, y =>
            {
                for (int x = 0, n = y * w; x < w; x++, n++)
                {
                    double X = x + 0.5 - w / 2.0, Y = y + 0.5 - h / 2.0; if (Math.Abs(X) > kw / 2 || Math.Abs(Y) > kh / 2) { from[n] = -1; continue; }
                    double u = (X * c + Y * s) * zoom / fit, v = (Y * c - X * s) * zoom / fit, m;
                    if (turn == 1) { m = u; u = v; v = -m; } else if (turn == 2) { u = -u; v = -v; } else if (turn == 3) { m = u; u = -v; v = m; }
                    if (k > 0) { m = (1 - k * (u * u + v * v) / half) / edge; u *= m; v *= m; }
                    u += w / 2.0 - 0.5; v += h / 2.0 - 0.5; u = Math.Max(0, Math.Min(w - 1.004, u)); v = Math.Max(0, Math.Min(h - 1.004, v));
                    int iu = (int)u, iv = (int)v; from[n] = iv * w + iu; part[n] = (ushort)((int)((u - iu) * 256) << 8 | (int)((v - iv) * 256));
                }
            });
        }

        // Mixes each pixel with what was there before, unless it really changed. Webcam noise flickers, so it evens out, while anything that moves stays sharp.
        public unsafe void Calm(byte[] px, int w, int h, int amount)
        {
            if (amount <= 0) { before = null; return; }
            bool first = before == null || before.Length != px.Length; if (first) before = new ushort[px.Length]; int most = 110 + amount * 110 / 100, still = 10 + amount * 14 / 100, moves = still + 14 + amount * 12 / 100; ushort[] old = before;
            Parallel.For(0, h, y =>
            {
                fixed (byte* a = px) fixed (ushort* b = old)
                {
                    byte* p = a + (long)y * w * 4; ushort* q = b + (long)y * w * 4;
                    for (int x = 0; x < w; x++, p += 4, q += 4)
                    {
                        if (!first)
                        {
                            int d = Math.Abs(p[0] - (q[0] >> 8)) + Math.Abs(p[1] - (q[1] >> 8)) * 2 + Math.Abs(p[2] - (q[2] >> 8)) >> 1;
                            // The pixels on either side count too, so the edge of something moving isn't smeared.
                            if (x > 0 && x < w - 1) d = Math.Max(d, (Math.Abs(p[-3] - (q[-3] >> 8)) + Math.Abs(p[5] - (q[5] >> 8))) * 3 >> 2);
                            int k = d <= still ? most : d >= moves ? 0 : most * (moves - d) / (moves - still);
                            if (k > 0) { q[0] = (ushort)((q[0] * k + (p[0] << 8) * (256 - k)) >> 8); q[1] = (ushort)((q[1] * k + (p[1] << 8) * (256 - k)) >> 8); q[2] = (ushort)((q[2] * k + (p[2] << 8) * (256 - k)) >> 8); p[0] = (byte)Math.Min(255, q[0] + 128 >> 8); p[1] = (byte)Math.Min(255, q[1] + 128 >> 8); p[2] = (byte)Math.Min(255, q[2] + 128 >> 8); continue; }
                        }
                        q[0] = (ushort)(p[0] << 8); q[1] = (ushort)(p[1] << 8); q[2] = (ushort)(p[2] << 8);
                    }
                }
            });
        }

        public void Light(byte[] px, int w, int h, Tune t, double seconds)
        {
            if (t.Get("autolight") > 0) Even(px, w, h, seconds); else bend = 1;
            if (t != last) { last = t; lastLight = t.Light; } if (lastLight.Amounts.Count > 0) light.Apply(px, w, h, lastLight);
        }

        // Slowly brings the picture to a pleasant lightness, looking mostly at the middle, where people are.
        unsafe void Even(byte[] px, int w, int h, double seconds)
        {
            double sum = 0, weight = 0; int by = Math.Max(1, w / 96);
            for (int y = by / 2; y < h; y += by) for (int x = by / 2; x < w; x += by)
            {
                int i = (y * w + x) * 4, l = px[i] * 29 + px[i + 1] * 150 + px[i + 2] * 77 >> 8; if (l == 0 && px[i + 1] == 0) continue;
                double dx = (x - w / 2.0) / w, dy = (y - h / 2.0) / h, k = Math.Max(0.15, 1 - (dx * dx + dy * dy) * 4); sum += l * k; weight += k;
            }
            if (weight == 0) return; double mean = Math.Max(4, Math.Min(250, sum / weight)) / 255, want = Math.Max(0.5, Math.Min(1.35, Math.Log(0.46) / Math.Log(mean))); bend += (want - bend) * (1 - Math.Exp(-Math.Min(0.2, seconds) * 1.6)); if (Math.Abs(bend - 1) < 0.01) return;
            for (int i = 0; i < 256; i++) curve[i] = (byte)(255 * Math.Pow(i / 255.0, bend) + 0.5); byte[] c = curve;
            Parallel.For(0, h, y => { fixed (byte* a = px, m = c) { byte* p = a + (long)y * w * 4; for (int x = 0; x < w; x++, p += 4) { p[0] = m[p[0]]; p[1] = m[p[1]]; p[2] = m[p[2]]; } } });
        }
    }
}
