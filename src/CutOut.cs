// Tells you apart from the room behind you, and puts something else there. A small model (see src/person) marks roughly where a person is,
// then the edge is drawn along the hair and shoulders in the full picture. All of it happens on this PC.
using System;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Collections.Generic;
using Windows.AI.MachineLearning;
using Windows.Storage.Streams;

namespace Deskside
{
    // A picture of any size, to be stretched over the camera's. Its shape is already right.
    class Pic { public readonly byte[] Px; public readonly int W, H; public Pic(int w, int h, byte[] px = null) { W = w; H = h; Px = px ?? new byte[w * h * 4]; } }

    class PersonModel : IDisposable
    {
        public const int Side = 256;
        readonly LearningModel model; readonly LearningModelSession session; readonly LearningModelBinding binding; readonly long[] shape = { 1, 3, Side, Side }; readonly string into, from;
        public readonly float[] Input = new float[3 * Side * Side], Mask = new float[Side * Side];
        // Kept out of line, so older versions of Windows only fail here, where it's caught.
        [MethodImpl(MethodImplOptions.NoInlining)]
        public PersonModel()
        {
            byte[] bytes; using (var res = Assembly.GetExecutingAssembly().GetManifestResourceStream("person.onnx")) using (var to = new MemoryStream()) { res.CopyTo(to); bytes = to.ToArray(); }
            var store = new InMemoryRandomAccessStream(); var writer = new DataWriter(store); writer.WriteBytes(bytes); FaceFinder.Wait(writer.StoreAsync()); writer.DetachStream(); store.Seek(0);
            model = LearningModel.LoadFromStream(RandomAccessStreamReference.CreateFromStream(store)); session = Models.Start(model, 1); binding = new LearningModelBinding(session); into = model.InputFeatures[0].Name; from = model.OutputFeatures[0].Name;
        }
        // Fills Mask from Input: 0 for the room, 1 for a person.
        public void Look()
        {
            using (var tensor = TensorFloat.CreateFromArray(shape, Input))
            {
                binding.Bind(into, tensor); var result = session.Evaluate(binding, "");
                using (var made = (TensorFloat)result.Outputs[from]) { var list = made.GetAsVectorView(); var many = list as IList<float>; if (many != null) many.CopyTo(Mask, 0); else { int i = 0; foreach (float v in list) Mask[i++] = v; } }
                binding.Clear();
            }
        }
        public void Dispose() { binding.Clear(); session.Dispose(); model.Dispose(); }
    }

    // Works out who is in front, picture after picture.
    class CutOut : IDisposable
    {
        const int Small = 384;   // the edge is worked out on a picture this wide, then drawn at full size
        const float Low = 0.30f, High = 0.72f;   // below: all room, above: all person
        PersonModel model; int w, h, sw, sh; float[] steady; bool fresh = true;
        byte[] little; float[] grey, mask, lean, rest, a1, a2, a3, a4; float[][] blur; Pic blurred;
        public string Problem;

        void Size(int width, int height)
        {
            if (w == width && h == height) return; w = width; h = height; sw = Math.Min(Small, w); sh = Math.Max(16, (int)Math.Round(sw * (double)h / w)); int n = sw * sh;
            little = new byte[n * 4]; grey = new float[n]; mask = new float[n]; lean = new float[n]; rest = new float[n]; a1 = new float[n]; a2 = new float[n]; a3 = new float[n]; a4 = new float[n]; blurred = null; fresh = true;
        }

        // Forgets the last picture, for when the next one has nothing to do with it.
        public void Restart() { fresh = true; }

        // Looks at the picture. With a quick camera every other one can do with the last answer, drawn along the edges it has now. Afterwards Put can draw something behind the person.
        public void Look(byte[] px, int width, int height, bool quick = false)
        {
            Size(width, height); Shrink(px);
            if (Problem == null)
                try { if (model == null) model = new PersonModel(); if (!quick || fresh) { Feed(); model.Look(); } }
                catch (Exception e) { Problem = "This version of Windows couldn't tell you apart from your background, so the whole picture is covered. Turn off Remove my background to show it again. (" + e.Message.Trim() + ")"; }
            if (Problem != null) { Array.Clear(lean, 0, lean.Length); Array.Clear(rest, 0, rest.Length); Array.Clear(mask, 0, mask.Length); return; }
            Steady(); Edge();
        }

        // Waking other threads for a small picture costs several times what it saves.
        static void Share(bool large, int count, Action<int, int> rows) { if (large) Rows.Blocks(0, count, rows); else rows(0, count); }
        static void Each(int count, Action<int> row) { for (int y = 0; y < count; y++) row(y); }

        unsafe void Shrink(byte[] px)
        {
            fixed (byte* from0 = px) fixed (byte* to0 = little) fixed (float* g0 = grey)
            {
                byte* from = from0, to = to0; float* g = g0; int stride = w * 4; int near = Math.Max(1, Math.Min(4, w / sw));
                Each(sh, y =>
                {
                    int top = Math.Min(h - near, (int)((long)y * h / sh)); byte* o = to + y * sw * 4; float share = 1f / (near * near);
                    for (int x = 0; x < sw; x++, o += 4)
                    {
                        byte* p = from + (long)top * stride + Math.Min(w - near, (int)((long)x * w / sw)) * 4; int b = 0, gr = 0, r = 0;
                        for (int v = 0; v < near; v++, p += stride) for (int u = 0; u < near * 4; u += 4) { b += p[u]; gr += p[u + 1]; r += p[u + 2]; }
                        o[0] = (byte)(b * share); o[1] = (byte)(gr * share); o[2] = (byte)(r * share); o[3] = 255; g[y * sw + x] = (b * 0.114f + gr * 0.587f + r * 0.299f) * share / 255f;
                    }
                });
            }
        }

        unsafe void Feed()
        {
            const int n = PersonModel.Side; fixed (byte* from = little) fixed (float* to = model.Input)
                for (int y = 0; y < n; y++)
                {
                    float v = Math.Max(0, Math.Min(sh - 1.001f, (y + 0.5f) * sh / n - 0.5f)); int iy = (int)v; v -= iy; float* o = to + y * n;
                    for (int x = 0; x < n; x++, o++)
                    {
                        float u = Math.Max(0, Math.Min(sw - 1.001f, (x + 0.5f) * sw / n - 0.5f)); int ix = (int)u; u -= ix; byte* p = from + (iy * sw + ix) * 4, q = p + sw * 4;
                        float k00 = (1 - u) * (1 - v) / 255f, k10 = u * (1 - v) / 255f, k01 = (1 - u) * v / 255f, k11 = u * v / 255f;
                        o[0] = p[2] * k00 + p[6] * k10 + q[2] * k01 + q[6] * k11; o[n * n] = p[1] * k00 + p[5] * k10 + q[1] * k01 + q[5] * k11; o[n * n * 2] = p[0] * k00 + p[4] * k10 + q[0] * k01 + q[4] * k11;
                    }
                }
        }

        // Nearly sure counts as sure, which leaves only the edge to work out.
        // Small changes are eased in, so the edge doesn't shimmer; large ones, from moving, show at once.
        void Steady()
        {
            var now = model.Mask; if (steady == null) steady = new float[now.Length];
            if (fresh) { Array.Copy(now, steady, now.Length); fresh = false; } else for (int i = 0; i < now.Length; i++) { float d = now[i] - steady[i], far = d < 0 ? -d : d; steady[i] += d * Math.Min(1, 0.3f + far * 2.4f); }
            const int n = PersonModel.Side;
            for (int y = 0, i = 0; y < sh; y++)
            {
                float v = Math.Max(0, Math.Min(n - 1.001f, (y + 0.5f) * n / sh - 0.5f)); int iy = (int)v; v -= iy;
                for (int x = 0; x < sw; x++, i++) { float u = Math.Max(0, Math.Min(n - 1.001f, (x + 0.5f) * n / sw - 0.5f)); int ix = (int)u; u -= ix; int k = iy * n + ix; float a = steady[k], b = steady[k + 1], c = steady[k + n], d = steady[k + n + 1]; float m = (a + (b - a) * u + (c - a + (a - b - c + d) * u) * v - 0.08f) * (1 / 0.84f); mask[i] = m < 0 ? 0 : m > 1 ? 1 : m; }
            }
        }

        // The guided filter (He, Sun and Tang): near each spot the mask becomes a straight line through how bright the picture is, so it bends along real edges.
        void Edge()
        {
            int n = sw * sh; const int reach = 5; const float ease = 0.0006f;
            for (int i = 0; i < n; i++) { a1[i] = grey[i]; a2[i] = mask[i]; a3[i] = grey[i] * mask[i]; a4[i] = grey[i] * grey[i]; }
            System.Threading.Tasks.Parallel.Invoke(delegate { Box(a1, sw, sh, reach, lean); Box(a2, sw, sh, reach, lean); }, delegate { Box(a3, sw, sh, reach, rest); Box(a4, sw, sh, reach, rest); });
            for (int i = 0; i < n; i++) { float spread = a4[i] - a1[i] * a1[i], k = (a3[i] - a1[i] * a2[i]) / (spread + ease); a3[i] = k; a4[i] = a2[i] - k * a1[i]; }
            System.Threading.Tasks.Parallel.Invoke(delegate { Box(a3, sw, sh, reach, lean); }, delegate { Box(a4, sw, sh, reach, rest); });
            Array.Copy(a3, lean, n); Array.Copy(a4, rest, n);
        }

        // The average of the square around each spot, in place.
        static unsafe void Box(float[] all, int sw, int sh, int r, float[] temp)
        {
            fixed (float* a = all) fixed (float* t = temp)
            {
                float share = 1f / (2 * r + 1);
                for (int y = 0; y < sh; y++)
                {
                    float* p = a + y * sw, o = t + y * sw; float sum = p[0] * (r + 1); for (int x = 1; x <= r; x++) sum += p[Math.Min(x, sw - 1)];
                    for (int x = 0; x < sw; x++) { o[x] = sum * share; sum += p[x + r + 1 < sw ? x + r + 1 : sw - 1] - p[x - r > 0 ? x - r : 0]; }
                }
                var sums = new float[sw]; fixed (float* s = sums)
                {
                    for (int x = 0; x < sw; x++) s[x] = t[x] * (r + 1); for (int y = 1; y <= r; y++) { float* p = t + Math.Min(y, sh - 1) * sw; for (int x = 0; x < sw; x++) s[x] += p[x]; }
                    for (int y = 0; y < sh; y++)
                    {
                        float* o = a + y * sw, more = t + Math.Min(y + r + 1, sh - 1) * sw, less = t + Math.Max(y - r, 0) * sw;
                        for (int x = 0; x < sw; x++) { o[x] = s[x] * share; s[x] += more[x] - less[x]; }
                    }
                }
            }
        }

        // The room itself, out of focus, without the person smeared into it. The reach is in spots of a picture 192 wide.
        public Pic Blur(int reach)
        {
            // Worked out at half the size, which nobody can tell once it's out of focus.
            int bw = sw / 2, bh = sh / 2, n = bw * bh; if (blurred == null) { blurred = new Pic(bw, bh); blur = new float[5][]; for (int c = 0; c < 5; c++) blur[c] = new float[n]; } var weigh = blur[3];
            for (int y = 0, i = 0; y < bh; y++) for (int x = 0; x < bw; x++, i++)
            {
                int at = y * 2 * sw + x * 2; float k = 1 - Math.Min(1, (mask[at] + mask[at + 1] + mask[at + sw] + mask[at + sw + 1]) * 0.4f); k = k * k + 0.0005f; weigh[i] = k; k *= 0.25f; at *= 4;
                for (int c = 0; c < 3; c++) blur[c][i] = (little[at + c] + little[at + c + 4] + little[at + sw * 4 + c] + little[at + sw * 4 + c + 4]) * k;
            }
            for (int pass = 0; pass < 3; pass++) for (int c = 0; c < 4; c++) Box(blur[c], bw, bh, reach, blur[4]);
            for (int i = 0; i < n; i++) { float k = 1 / Math.Max(1e-7f, weigh[i]); for (int c = 0; c < 3; c++) { float v = blur[c][i] * k + 0.5f; blurred.Px[i * 4 + c] = (byte)(v > 255 ? 255 : v < 0 ? 0 : v); } blurred.Px[i * 4 + 3] = 255; }
            return blurred;
        }

        // Draws the picture behind the person, in place.
        public unsafe void Put(byte[] px, Pic behind)
        {
            fixed (byte* p0 = px) fixed (byte* b0 = behind.Px) fixed (float* lean0 = lean) fixed (float* rest0 = rest)
            {
                byte* all = p0, back = b0; float* ln = lean0, rs = rest0; int bw = behind.W, bh = behind.H; bool same = bw == w && bh == h;
                // Between two rows of small spots everything is sorted once: runs of room, runs of person, and the edge in between, which is all that takes real work.
                Share(h > 800, sh, (first, last) =>
                {
                    var hold = new float[sw * 2 + 2]; var mix = new ulong[bw + 1]; var rowOf = new uint[same ? 1 : w]; var runs = new int[sw + 1]; var kinds = new byte[sw + 1]; float down = sh / (float)h, step = sw / (float)w;
                    fixed (float* k = hold) fixed (ulong* m = mix) fixed (uint* made = rowOf)
                    for (int iy = first; iy < last; iy++)
                    {
                        int top = iy == 0 ? 0 : Start(iy, down, h), end = iy == sh - 1 ? h : Start(iy + 1, down, h); if (top >= end) continue;
                        float* l0 = ln + iy * sw, r0 = rs + iy * sw, l1 = iy + 1 < sh ? l0 + sw : l0, r1 = iy + 1 < sh ? r0 + sw : r0, kl = k, kr = k + sw + 1; int many = 0; float lowWas = 0, topWas = 0;
                        for (int x = 0; x <= sw; x++)
                        {
                            float low, high; if (x < sw) { float a = l0[x], b = r0[x], c = l1[x], d = r1[x], one = a + b, two = c + d; low = b < d ? b : d; high = b > d ? b : d; if (one < low) low = one; if (two < low) low = two; if (one > high) high = one; if (two > high) high = two; } else { low = lowWas; high = topWas; }
                            if (x > 0) { byte kind = low >= High && lowWas >= High ? (byte)1 : high <= Low && topWas <= Low ? (byte)0 : (byte)2; if (many == 0 || kinds[many - 1] != kind) { runs[many] = x - 1; kinds[many++] = kind; } }
                            lowWas = low; topWas = high;
                        }
                        for (int y = top; y < end; y++)
                        {
                            float v = Math.Max(0, Math.Min(1, (y + 0.5f) * down - 0.5f - iy)); uint* o = (uint*)all + (long)y * w, b = same ? (uint*)back + (long)y * w : made; bool mixedRow = same;
                            for (int n = 0; n < many; n++)
                            {
                                int kind = kinds[n]; if (kind == 1) continue; int ix = runs[n], stop = n + 1 < many ? runs[n + 1] : sw, x = ix == 0 ? 0 : Start(ix, step, w), xEnd = stop == sw ? w : Start(stop, step, w); if (x >= xEnd) continue;
                                if (!mixedRow) { Between(back, bw, bh, y, m); mixedRow = true; }
                                if (kind == 0) { if (same) Copy(b + x, o + x, xEnd - x); else Stretch(m, bw, x, xEnd, o); continue; }
                                if (!same) Stretch(m, bw, x, xEnd, made); int far = Math.Min(sw - 1, stop); for (int q = ix; q <= far; q++) { kl[q] = l0[q] + (l1[q] - l0[q]) * v; kr[q] = r0[q] + (r1[q] - r0[q]) * v; }
                                for (; x < xEnd; x++)
                                {
                                    float f = x * step + 0.5f * step - 0.5f; int at = f <= 0 ? 0 : (int)f, next = at + 1 <= far ? at + 1 : at; f -= at; if (f < 0) f = 0; byte* q = (byte*)(o + x), z = (byte*)(b + x);
                                    float bright = (q[0] * 0.114f + q[1] * 0.587f + q[2] * 0.299f) * (1 / 255f), a = (kl[at] + (kl[next] - kl[at]) * f) * bright + kr[at] + (kr[next] - kr[at]) * f;
                                    if (a >= High) continue; if (a <= Low) { o[x] = b[x]; continue; }
                                    a = (a - Low) * (1 / (High - Low)); a = a * a * (3 - 2 * a); int s = (int)(a * 256); q[0] = (byte)(z[0] + ((q[0] - z[0]) * s >> 8)); q[1] = (byte)(z[1] + ((q[1] - z[1]) * s >> 8)); q[2] = (byte)(z[2] + ((q[2] - z[2]) * s >> 8));
                                }
                            }
                        }
                    }
                });
            }
        }
        // The first dot whose middle is at or past the middle of a small spot.
        static int Start(int spot, float step, int most) { int x = Math.Max(0, (int)Math.Ceiling((spot + 0.5f) / step - 0.5f)); while (x > 0 && (x - 1 + 0.5f) * step - 0.5f >= spot) x--; while (x < most && (x + 0.5f) * step - 0.5f < spot) x++; return Math.Min(x, most); }

        static unsafe void Copy(uint* from, uint* to, int count) { int i = 0; for (; i + 1 < count; i += 2) *(ulong*)(to + i) = *(ulong*)(from + i); if (i < count) to[i] = from[i]; }

        // One row of the picture behind, from the two rows of the smaller one it lies between. The four colours of a dot sit apart in one number and are worked out together.
        const ulong Lanes = 0x00FF00FF00FF00FF, Half = 0x0080008000800080;
        unsafe void Between(byte* back, int bw, int bh, int y, ulong* m)
        {
            long at = Math.Max(0, Math.Min((long)(bh - 1) << 16, ((2L * y + 1) * bh << 15) / h - 32768)); int iy = (int)(at >> 16); ulong f = (ulong)(at & 65535) >> 8, g = 256 - f; uint* p = (uint*)back + (long)iy * bw, q = iy + 1 < bh ? p + bw : p;
            for (int x = 0; x < bw; x++) { ulong a = p[x], b = q[x]; a = (a | a << 24) & Lanes; b = (b | b << 24) & Lanes; m[x] = a * g + b * f + Half >> 8 & Lanes; } m[bw] = m[bw - 1];
        }
        unsafe void Stretch(ulong* m, int bw, int from, int to, uint* o)
        {
            long step = ((long)bw << 16) / w, u = step / 2 - 32768 + from * step, most = (long)(bw - 1) << 16;
            for (int x = from; x < to; x++, u += step) { long c = u < 0 ? 0 : u > most ? most : u; ulong* n = m + (c >> 16); ulong g = (ulong)(c & 65535) >> 8, v = n[0] * (256 - g) + n[1] * g + Half >> 8 & Lanes; o[x] = (uint)(v | v >> 24) | 0xFF000000; }
        }

        public void Dispose() { if (model != null) model.Dispose(); model = null; }
    }
}
