// Tells you apart from the room behind you, and puts something else there. A model (see src/person) works out how much of each dot is the person,
// down to single hairs, on the graphics card where there's one. Then the old room's colour is taken out of the soft edges. All of it happens on this PC.
using System;
using System.IO;
using System.Reflection;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Runtime.CompilerServices;
using Windows.AI.MachineLearning;
using Windows.Foundation;
using Windows.Storage.Streams;

namespace Deskside
{
    // A picture of any size, to be stretched over the camera's. Its shape is already right.
    class Pic { public readonly byte[] Px; public readonly int W, H; public Pic(int w, int h, byte[] px = null) { W = w; H = h; Px = px ?? new byte[w * h * 4]; } }

    [ComImport, Guid("5b0d3235-4dba-4d44-865e-8f1d0e4fd04d"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    unsafe interface IMemory { void GetBuffer(out byte* at, out uint size); }

    // The best model this PC can run in time: the finest on the graphics card, else a lighter one there, else that one on the processor.
    class PersonModel : IDisposable
    {
        public const int W = 1280, H = 720, Who = 256; const int Last = 2;
        static int level;   // what worked before is where the next one starts
        LearningModel model; LearningModelSession session; LearningModelBinding binding; TensorUInt8Bit into; double usual;
        public readonly byte[] Mask = new byte[W * H], Rough = new byte[Who * Who];   // Rough is a second opinion on who is there at all
        public static int Force = -1;   // for tests
        public string Name { get { return level == 0 ? "fine, graphics card" : level == 1 ? "light, graphics card" : "light, processor"; } }
        // How long a look usually takes, in thousandths of a second.
        public double Usual { get { return usual; } }

        // Kept out of line, so older versions of Windows only fail here, where it's caught.
        [MethodImpl(MethodImplOptions.NoInlining)]
        public PersonModel() { if (Force >= 0) level = Force; Ready(); Models.Tidy(); }

        void Ready()
        {
            for (; ; level++)
                try
                {
                    Open(); if (Force >= 0) return;
                    // The first looks are slow while the graphics card gets ready.
                    if (level == Last) { usual = 0; return; }
                    double best = 1e9; for (int i = 0; i < 6; i++) { double took = Run(); if (i > 1) best = Math.Min(best, took); }
                    if (best < 15) { usual = best; return; } Close();
                }
                catch (Exception) { Close(); if (level == Last) throw; }
        }

        void Open()
        {
            byte[] bytes; using (var res = Assembly.GetExecutingAssembly().GetManifestResourceStream(level == 0 ? "person.onnx" : "person-light.onnx")) using (var to = new MemoryStream((int)res.Length)) { res.CopyTo(to); bytes = to.GetBuffer(); }
            var store = new InMemoryRandomAccessStream(); var writer = new DataWriter(store); writer.WriteBytes(bytes); FaceFinder.Wait(writer.StoreAsync()); writer.DetachStream(); store.Seek(0);
            model = LearningModel.LoadFromStream(RandomAccessStreamReference.CreateFromStream(store));
            session = level == Last ? Models.Start(model, 3) : new LearningModelSession(model, new LearningModelDevice(LearningModelDeviceKind.DirectXHighPerformance)); binding = new LearningModelBinding(session);
            into = TensorUInt8Bit.CreateFromArray(new long[] { 1, H, W, 4 }, new byte[W * H * 4]);
        }

        void Close()
        {
            if (into != null) into.Dispose(); if (session != null) session.Dispose(); if (model != null) model.Dispose(); into = null; session = null; model = null; binding = null;
        }

        // The memory behind a tensor. It has to be let go of again before the model can use it, and closing it isn't enough for that.
        unsafe static void With(TensorUInt8Bit tensor, Action<IntPtr> use)
        {
            var hold = tensor.CreateReference(); try { byte* at; uint size; ((IMemory)hold).GetBuffer(out at, out size); use((IntPtr)at); } finally { Marshal.FinalReleaseComObject(hold); }
        }

        double Run()
        {
            var clock = Stopwatch.StartNew(); binding.Bind("px", into);
            var found = session.Evaluate(binding, "").Outputs; using (var made = (TensorUInt8Bit)found["person"]) With(made, at => Marshal.Copy(at, Mask, 0, Mask.Length)); using (var made = (TensorUInt8Bit)found["who"]) With(made, at => Marshal.Copy(at, Rough, 0, Rough.Length));
            return clock.Elapsed.TotalMilliseconds;
        }

        // Fills Mask: 0 for the room, 255 for a person. "fill" writes the picture, W by H, as blue, green, red and a spare.
        public void Look(Action<IntPtr> fill)
        {
            for (; ; )
            {
                // The graphics card can go away, or be busy with a game. Then the next lighter way takes over.
                try { With(into, fill); double took = Run(); usual = usual == 0 ? took : usual + (took - usual) * 0.03; if (level == Last || usual < 24 || Force >= 0) return; }
                catch (Exception) { if (level == Last || Force >= 0) throw; }
                Close(); level++; Ready();
            }
        }
        public void Dispose() { Close(); }
    }

    // Works out who is in front, picture after picture.
    class CutOut : IDisposable
    {
        const int Small = 384, MW = PersonModel.W, MH = PersonModel.H;
        PersonModel model; int w, h, sw, sh; bool fresh = true;
        readonly byte[] map = new byte[MW * MH];   // how much of each dot is the person
        byte[] little; float[] mask; float[][] blur, near; Pic blurred, front, room;
        public string Problem;
        // Getting the model ready takes a while, so it happens on the side. The camera asks here first and carries on until it's true.
        System.Threading.Tasks.Task<IDisposable> coming;
        public bool Ready { get { if (model != null || Problem != null) return true; if (coming == null) coming = System.Threading.Tasks.Task.Run(() => (IDisposable)new PersonModel()); return coming.IsCompleted; } }
        public string Way { get { return model == null ? "" : model.Name; } }

        void Size(int width, int height)
        {
            if (w == width && h == height) return; w = width; h = height; sw = Math.Min(Small, w); sh = Math.Max(16, (int)Math.Round(sw * (double)h / w));
            little = new byte[sw * sh * 4]; mask = new float[sw * sh]; blurred = null; front = new Pic(sw / 2, sh / 2); room = new Pic(sw / 2, sh / 2); near = new float[9][]; for (int c = 0; c < 9; c++) near[c] = new float[(sw / 2) * (sh / 2)]; fresh = true;
        }

        // Forgets the last picture, for when the next one has nothing to do with it.
        public void Restart() { fresh = true; }

        // Looks at the picture. Afterwards Put can draw something behind the person. With a quick camera on a slower PC, every other picture can do with the last answer.
        public void Look(byte[] px, int width, int height, bool quick = false)
        {
            Size(width, height); Shrink(px);
            if (Problem == null)
                try { if (model == null) { if (coming == null) model = new PersonModel(); else { var made = coming; coming = null; model = (PersonModel)made.GetAwaiter().GetResult(); } } if (!quick || fresh || model.Usual < 9) { model.Look(at => Feed(px, at)); bool anew = fresh; Steady(); Tidy(anew); } }
                catch (Exception e) { Problem = "This version of Windows couldn't tell you apart from your background, so the whole picture is covered. Turn off Remove my background to show it again. (" + e.Message.Trim() + ")"; }
            if (Problem != null) { Array.Clear(map, 0, map.Length); Array.Clear(mask, 0, mask.Length); return; }
            Near();
        }

        // Waking other threads for a small picture costs several times what it saves.
        static void Share(bool large, int count, Action<int, int> rows) { if (large) Rows.Blocks(0, count, rows); else rows(0, count); }
        static void Each(int count, Action<int> row) { for (int y = 0; y < count; y++) row(y); }

        unsafe void Shrink(byte[] px)
        {
            fixed (byte* from0 = px) fixed (byte* to0 = little)
            {
                byte* from = from0, to = to0; int stride = w * 4; int near = Math.Max(1, Math.Min(4, w / sw));
                Each(sh, y =>
                {
                    int top = Math.Min(h - near, (int)((long)y * h / sh)); byte* o = to + y * sw * 4; float share = 1f / (near * near);
                    for (int x = 0; x < sw; x++, o += 4)
                    {
                        byte* p = from + (long)top * stride + Math.Min(w - near, (int)((long)x * w / sw)) * 4; int b = 0, gr = 0, r = 0;
                        for (int v = 0; v < near; v++, p += stride) for (int u = 0; u < near * 4; u += 4) { b += p[u]; gr += p[u + 1]; r += p[u + 2]; }
                        o[0] = (byte)(b * share); o[1] = (byte)(gr * share); o[2] = (byte)(r * share); o[3] = 255;
                    }
                });
            }
        }

        // The camera's picture at the size the model takes.
        unsafe void Feed(byte[] px, IntPtr into)
        {
            fixed (byte* from0 = px)
            {
                byte* from = from0; uint* to = (uint*)into; int near = Math.Min(w / MW, h / MH);
                if (w == MW && h == MH) { Marshal.Copy(px, 0, into, MW * MH * 4); return; }
                Share(h > 800, MH, (first, last) =>
                {
                    if (near < 2) { var mix = new ulong[w + 1]; fixed (ulong* m = mix) for (int y = first; y < last; y++) { Between(from, w, h, y, MH, m); Stretch(m, w, MW, 0, MW, to + y * MW); } return; }
                    int share = 65536 / (near * near), stride = w * 4;
                    for (int y = first; y < last; y++)
                    {
                        byte* row = from + (long)((long)y * h / MH) * stride, o = (byte*)(to + y * MW);
                        for (int x = 0; x < MW; x++, o += 4) { byte* p = row + (long)x * w / MW * 4; int b = 0, g = 0, r = 0; for (int v = 0; v < near; v++, p += stride) for (int u = 0; u < near * 4; u += 4) { b += p[u]; g += p[u + 1]; r += p[u + 2]; } o[0] = (byte)(b * share >> 16); o[1] = (byte)(g * share >> 16); o[2] = (byte)(r * share >> 16); }
                    }
                });
            }
        }

        // Nearly sure counts as sure.
        static readonly byte[] sure = Table(i => (i - 10) * 255 / 235.0);
        // Small changes are eased in, so the edge doesn't shimmer; large ones, from moving, show at once.
        static readonly byte[] step = Table(i => i == 0 ? 0 : Math.Max(1, i * Math.Min(1, 0.32 + i * 0.011)));
        static byte[] Table(Func<int, double> of) { var t = new byte[256]; for (int i = 0; i < 256; i++) t[i] = (byte)Math.Max(0, Math.Min(255, Math.Round(of(i)))); return t; }

        unsafe void Steady()
        {
            fixed (byte* now = model.Mask) fixed (byte* was = map) fixed (byte* s = sure) fixed (byte* by = step)
                for (int i = 0; i < MW * MH; i += 8)
                {
                    ulong n = *(ulong*)(now + i); if (n == *(ulong*)(was + i) && (n == 0 || n == ulong.MaxValue)) continue;
                    for (int k = i; k < i + 8; k++) { int a = s[now[k]], b = was[k]; was[k] = fresh ? (byte)a : a > b ? (byte)(b + by[a - b]) : (byte)(b - by[b - a]); }
                }
            fresh = false;
        }

        // The fine model draws the best edge but can take a lamp or a poster for someone; the rough one hardly ever does, but misses bits of clothes and hands.
        // So what only the fine one sees is left out when it's loose, or when it's large and mostly just leans on the person. The rest stays.
        // And what the rough one is certain of, well inside its edges, is put back if the fine one missed it.
        const int Cell = 8, CW = MW / Cell, CH = MH / Cell; const int Trust = 110; const byte Room = 0, Sure = 1, Unsure = 2;
        readonly byte[] kind = new byte[CW * CH], seen = new byte[CW * CH], wide = new byte[CW * CH]; readonly int[] wait = new int[CW * CH]; readonly bool[] done = new bool[CW * CH], wrong = new bool[CW * CH], gone = new bool[CW * CH], back = new bool[CW * CH]; readonly float[] doubt = new float[CW * CH], miss = new float[CW * CH], less = new float[CW * CH + 1], more = new float[CW * CH + 1], spare = new float[CW * CH]; readonly bool[] thin = new bool[CW * CH]; readonly byte[] full = new byte[CW * CH];
        unsafe void Tidy(bool anew)
        {
            const int rw = PersonModel.Who; var rough = model.Rough; int cells = CW * CH;
            fixed (byte* m = map)
            {
                for (int y = 0, i = 0; y < CH; y++) for (int x = 0; x < CW; x++, i++)
                {
                    byte* p = m + (y * MW + x) * Cell + MW * 2; int most = 0, all = 0; for (int v = 0; v < 2; v++, p += MW * 4) for (int u = 1; u < 8; u += 3) { all += p[u]; if (p[u] > most) most = p[u]; } kind[i] = most > 60 ? Unsure : Room; thin[i] = all < 6 * 100;
                    int at = (int)((y + 0.5f) * rw / CH) * rw + (int)((x + 0.5f) * rw / CW), a = rough[at], b = rough[at == 0 ? 0 : at - 1], c = rough[Math.Max(0, at - rw)], d = rough[Math.Min(rw * rw - 1, at + rw)]; seen[i] = (byte)Math.Max(Math.Max(a, b), Math.Max(c, d)); full[i] = (byte)Math.Min(Math.Min(a, b), Math.Min(c, d));
                }
                // A little room around what the rough one saw, as it's not exact.
                for (int y = 0, i = 0; y < CH; y++) for (int x = 0; x < CW; x++, i++) { int most = 0; for (int u = Math.Max(0, x - 2); u <= x + 2 && u < CW; u++) most = Math.Max(most, seen[y * CW + u]); wide[i] = (byte)most; }
                for (int y = 0, i = 0; y < CH; y++) for (int x = 0; x < CW; x++, i++) { if (kind[i] == Room) continue; int most = 0; for (int v = Math.Max(0, y - 2); v <= y + 2 && v < CH; v++) most = Math.Max(most, wide[v * CW + x]); if (most > Trust) kind[i] = Sure; }

                Array.Clear(done, 0, cells); Array.Clear(wrong, 0, cells); int sure = 0; for (int i = 0; i < cells; i++) if (kind[i] == Sure) sure++;
                for (int i = 0; i < cells; i++)
                {
                    if (kind[i] == Room || done[i]) continue; byte of = kind[i]; int many = 0, next = 0, on = 0, open = 0; done[i] = true; wait[many++] = i;
                    while (next < many)
                    {
                        int at = wait[next++], cx = at % CW, cy = at / CW;
                        for (int k = 0; k < 4; k++)
                        {
                            int x = cx + (k == 0 ? 1 : k == 1 ? -1 : 0), y = cy + (k == 2 ? 1 : k == 3 ? -1 : 0); if (x < 0 || y < 0 || x >= CW || y >= CH) continue; int to = y * CW + x;
                            if (kind[to] == Room) open++; else if (kind[to] != of) on++; else if (!done[to]) { done[to] = true; wait[many++] = to; }
                        }
                    }
                    // With nobody the rough one is sure of, there's nothing to compare with.
                    bool bad = of == Sure ? on == 0 && many < Math.Max(3, sure / 60) && full[i] < 200 : sure >= 60 && (on == 0 || many > cells / 40 && on < (on + open) * 0.35f);
                    if (bad) for (int k = 0; k < many; k++) wrong[wait[k]] = true;
                }
                // It takes a moment to change its mind, so nothing blinks.
                bool any = false; for (int i = 0; i < cells; i++) { doubt[i] = anew ? (wrong[i] ? 1 : 0) : doubt[i] + ((wrong[i] ? 1 : 0) - doubt[i]) * 0.2f; any |= gone[i] = doubt[i] > 0.5f && kind[i] != Room; }
                for (int y = 0, i = 0; y < CH; y++) for (int x = 0; x < CW; x++, i++)
                {
                    bool lost = thin[i] && full[i] > 225; if (lost) for (int v = Math.Max(0, y - 2); v <= y + 2 && v < CH && lost; v++) for (int u = Math.Max(0, x - 2); u <= x + 2 && u < CW; u++) if (full[v * CW + u] < 225) { lost = false; break; }
                    miss[i] = anew ? (lost ? 1 : 0) : miss[i] + ((lost ? 1 : 0) - miss[i]) * 0.3f; any |= back[i] = miss[i] > 0.5f && full[i] > 200;
                }
                if (!any) return;
                // Both changes fade in over a few cells, so they leave no corners.
                Spread(gone, less); Spread(back, more);
                for (int y = 0, i = 0; y < CH; y++) for (int x = 0; x < CW; x++, i++)
                {
                    int x0 = x > 0 ? i - 1 : i, x1 = x < CW - 1 ? i + 1 : i, up = y > 0 ? CW : 0, down = y < CH - 1 ? CW : 0;
                    if (less[i] + less[x0] + less[x1] + less[i - up] + less[i + down] + less[x0 - up] + less[x1 - up] + less[x0 + down] + less[x1 + down] + more[i] + more[x0] + more[x1] + more[i - up] + more[i + down] + more[x0 - up] + more[x1 - up] + more[x0 + down] + more[x1 + down] <= 0) continue;
                    byte* p = m + (y * MW + x) * Cell;
                    for (int v = 0; v < Cell; v++, p += MW)
                    {
                        float ry = Math.Max(0, Math.Min(rw - 1.01f, (y * Cell + v + 0.5f) * rw / MH - 0.5f)); int iy = (int)ry; ry -= iy; float cy = (v + 0.5f) / Cell - 0.5f; int ny = cy < 0 ? -up : down; if (cy < 0) cy = -cy;
                        for (int u = 0; u < Cell; u++)
                        {
                            float cx = (u + 0.5f) / Cell - 0.5f; int nx = cx < 0 ? x0 : x1; if (cx < 0) cx = -cx;
                            float take = (less[i] * (1 - cx) + less[nx] * cx) * (1 - cy) + (less[i + ny] * (1 - cx) + less[nx + ny] * cx) * cy, give = (more[i] * (1 - cx) + more[nx] * cx) * (1 - cy) + (more[i + ny] * (1 - cx) + more[nx + ny] * cx) * cy;
                            // Where it leans on the person, the rough one's edge is all there is to go by.
                            float rx = Math.Max(0, Math.Min(rw - 1.01f, (x * Cell + u + 0.5f) * rw / MW - 0.5f)); int ix = (int)rx; rx -= ix; int at = iy * rw + ix;
                            float a = (rough[at] * (1 - rx) + rough[at + 1] * rx) * (1 - ry) + (rough[at + rw] * (1 - rx) + rough[at + rw + 1] * rx) * ry; a = Math.Max(0, Math.Min(255, (a - Trust) * 2.4f));
                            float now = p[u]; if (a < now) now += (a - now) * take; else now += (a - now) * give; p[u] = (byte)(now + 0.5f);
                        }
                    }
                }
            }
        }

        // Full at the marked cells and next to them, then fading out.
        void Spread(bool[] from, float[] to)
        {
            for (int i = 0; i < from.Length; i++) to[i] = from[i] ? 1 : 0;
            Box(to, CW, CH, 2, spare); Box(to, CW, CH, 2, spare); for (int i = 0; i < from.Length; i++) to[i] = Math.Min(1, to[i] * 4);
        }

        // The colours of the person and of the room around each spot, each without the other's.
        void Near()
        {
            for (int y = 0, i = 0; y < sh; y++) { int row = (int)((y + 0.5) * MH / sh) * MW; for (int x = 0; x < sw; x++, i++) mask[i] = map[row + (int)((x + 0.5f) * MW / sw)] * (1 / 255f); }
            int nw = sw / 2, nh = sh / 2, n = nw * nh; float[] fk = near[3], bk = near[7];
            for (int y = 0, i = 0; y < nh; y++) for (int x = 0; x < nw; x++, i++)
            {
                int at = y * 2 * sw + x * 2; float a = (mask[at] + mask[at + 1] + mask[at + sw] + mask[at + sw + 1]) * 0.25f, f = a * a * a + 0.00002f, b = (1 - a) * (1 - a) * (1 - a) + 0.00002f; fk[i] = f; bk[i] = b; at *= 4;
                for (int c = 0; c < 3; c++) { float v = (little[at + c] + little[at + c + 4] + little[at + sw * 4 + c] + little[at + sw * 4 + c + 4]) * 0.25f; near[c][i] = v * f; near[4 + c][i] = v * b; }
            }
            for (int pass = 0; pass < 2; pass++) for (int c = 0; c < 8; c++) Box(near[c], nw, nh, 2, near[8]);
            for (int i = 0; i < n; i++) { float f = 1 / Math.Max(1e-7f, fk[i]), b = 1 / Math.Max(1e-7f, bk[i]); for (int c = 0; c < 3; c++) { front.Px[i * 4 + c] = Byte(near[c][i] * f); room.Px[i * 4 + c] = Byte(near[4 + c][i] * b); } }
        }
        static byte Byte(float v) { v += 0.5f; return v > 255 ? (byte)255 : v < 0 ? (byte)0 : (byte)v; }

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
            fixed (byte* p0 = px) fixed (byte* b0 = behind.Px) fixed (byte* m0 = map) fixed (byte* f0 = front.Px) fixed (byte* r0 = room.Px)
            {
                byte* all = p0, back = b0, maps = m0, fronts = f0, rooms = r0; int bw = behind.W, bh = behind.H, nw = front.W, nh = front.H; bool same = bw == w && bh == h, exact = w == MW && h == MH;
                // Between two rows of the map everything is sorted once, eight dots at a time: room, person, and the edge in between, which is all that takes real work.
                Share(h > 800, MH, (first, last) =>
                {
                    var mix = new ulong[bw + 1]; var mixF = new ulong[nw + 1]; var mixR = new ulong[nw + 1]; var rows = new uint[w * 3]; var runs = new int[MW / 8 + 1]; var kinds = new byte[MW / 8 + 1]; float down = MH / (float)h, step = MW / (float)w; int stepX = (int)(65536L * MW / w);
                    fixed (ulong* m = mix) fixed (ulong* mf = mixF) fixed (ulong* mr = mixR) fixed (uint* made = rows)
                    for (int iy = first; iy < last; iy++)
                    {
                        int top = iy == 0 ? 0 : Start(iy, down, h), end = iy == MH - 1 ? h : Start(iy + 1, down, h); if (top >= end) continue;
                        byte* l0 = maps + iy * MW, l1 = iy + 1 < MH && !exact ? l0 + MW : l0; int many = 0;
                        for (int x = 0; x < MW; x += 8)
                        {
                            ulong a = *(ulong*)(l0 + x), b = *(ulong*)(l1 + x); int edge = x + 8 < MW ? x + 8 : MW - 1; byte kind = 2;
                            if (a == 0 && b == 0 && l0[edge] == 0 && l1[edge] == 0) kind = 0; else if ((a & b) == ulong.MaxValue && (l0[edge] & l1[edge]) == 255) kind = 1;
                            if (many == 0 || kinds[many - 1] != kind) { runs[many] = x; kinds[many++] = kind; }
                        }
                        for (int y = top; y < end; y++)
                        {
                            int v = (int)(256 * Math.Max(0, Math.Min(1, (y + 0.5f) * down - 0.5f - iy))); uint* o = (uint*)all + (long)y * w, b = same ? (uint*)back + (long)y * w : made, fr = made + w, rm = made + w * 2; bool mixed = same, sides = false;
                            for (int n = 0; n < many; n++)
                            {
                                int kind = kinds[n]; if (kind == 1) continue; int ix = runs[n], stop = n + 1 < many ? runs[n + 1] : MW, x = ix == 0 ? 0 : exact ? ix : Start(ix, step, w), xEnd = stop == MW ? w : exact ? stop : Start(stop, step, w); if (x >= xEnd) continue;
                                if (!mixed) { Between(back, bw, bh, y, h, m); mixed = true; }
                                if (kind == 0) { if (same) Copy(b + x, o + x, xEnd - x); else Stretch(m, bw, w, x, xEnd, o); continue; }
                                if (!sides) { Between(fronts, nw, nh, y, h, mf); Between(rooms, nw, nh, y, h, mr); sides = true; }
                                if (!same) Stretch(m, bw, w, x, xEnd, made); Stretch(mf, nw, w, x, xEnd, fr); Stretch(mr, nw, w, x, xEnd, rm);
                                for (; x < xEnd; x++)
                                {
                                    int a; if (exact) a = l0[x];
                                    else { long at = (long)stepX * x + (stepX >> 1) - 32768; if (at < 0) at = 0; int q = (int)(at >> 16), f = (int)(at >> 8) & 255; if (q >= MW - 1) { q = MW - 2; f = 256; } a = ((l0[q] * (256 - f) + l0[q + 1] * f) * (256 - v) + (l1[q] * (256 - f) + l1[q + 1] * f) * v + 32768) >> 16; }
                                    if (a == 255) continue; if (a == 0) { o[x] = b[x]; continue; }
                                    // What the camera saw here is some person and some room. Taking the room's part away leaves the person's own colour, which goes over the new picture.
                                    a += a >> 7; byte* i = (byte*)(o + x), g = (byte*)(b + x), pf = (byte*)(fr + x), pr = (byte*)(rm + x);
                                    // Where the two differ enough, the colour itself tells how much of each it is, strand by strand. The model has the say where it's nearly certain.
                                    int d0 = pf[0] - pr[0], d1 = pf[1] - pr[1], d2 = pf[2] - pr[2], far = d0 * d0 + d1 * d1 * 2 + d2 * d2;
                                    if (far > 1600)
                                    {
                                        int by = ((i[0] - pr[0]) * d0 + (i[1] - pr[1]) * d1 * 2 + (i[2] - pr[2]) * d2) * 64 / (far >> 2); by = by < 0 ? 0 : by > 256 ? 256 : by;
                                        int say = a * (256 - a) >> 6; if (far < 9600) say = say * (far - 1600) / 8000; a += (by - a) * say >> 8;
                                    }
                                    int z = 256 - a;
                                    for (int c = 0; c < 3; c++) { int own = pf[c] + ((i[c] - (pf[c] * a + pr[c] * z >> 8)) * a >> 8); own = own < 0 ? 0 : own > 255 ? 255 : own; i[c] = (byte)(own * a + g[c] * z + 128 >> 8); }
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

        // One row of a picture stretched to "tall" rows, from the two rows it lies between. The four colours of a dot sit apart in one number and are worked out together.
        const ulong Lanes = 0x00FF00FF00FF00FF, Half = 0x0080008000800080;
        static unsafe void Between(byte* back, int bw, int bh, int y, int tall, ulong* m)
        {
            long at = Math.Max(0, Math.Min((long)(bh - 1) << 16, ((2L * y + 1) * bh << 15) / tall - 32768)); int iy = (int)(at >> 16); ulong f = (ulong)(at & 65535) >> 8, g = 256 - f; uint* p = (uint*)back + (long)iy * bw, q = iy + 1 < bh ? p + bw : p;
            for (int x = 0; x < bw; x++) { ulong a = p[x], b = q[x]; a = (a | a << 24) & Lanes; b = (b | b << 24) & Lanes; m[x] = a * g + b * f + Half >> 8 & Lanes; } m[bw] = m[bw - 1];
        }
        static unsafe void Stretch(ulong* m, int bw, int wide, int from, int to, uint* o)
        {
            long step = ((long)bw << 16) / wide, u = step / 2 - 32768 + from * step, most = (long)(bw - 1) << 16;
            for (int x = from; x < to; x++, u += step) { long c = u < 0 ? 0 : u > most ? most : u; ulong* n = m + (c >> 16); ulong g = (ulong)(c & 65535) >> 8, v = n[0] * (256 - g) + n[1] * g + Half >> 8 & Lanes; o[x] = (uint)(v | v >> 24) | 0xFF000000; }
        }

        public void Dispose() { if (coming != null) coming.ContinueWith(t => { if (t.Exception == null) t.Result.Dispose(); }); coming = null; if (model != null) model.Dispose(); model = null; }
    }
}
