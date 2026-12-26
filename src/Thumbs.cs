// Small pictures of the backgrounds for their buttons, made one at a time out of the way, and only once somebody looks at them.
using System;
using System.Collections.Generic;
using System.Threading;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace Deskside
{
    static class Thumbs
    {
        const int W = 240, H = 135;
        static readonly Dictionary<string, BitmapSource> made = new Dictionary<string, BitmapSource>(); static readonly Queue<Action> line = new Queue<Action>(); static bool running;
        public static readonly BitmapSource Blank = Still(new Pic(W, H));
        public static bool Busy { get { lock (line) return running; } }

        // Runs something on the thread for this, after what's already waiting.
        public static void Later(Action work)
        {
            lock (line) { line.Enqueue(work); if (running) return; running = true; }
            var t = new Thread(delegate()
            {
                while (true) { Action next; lock (line) { if (line.Count == 0) { running = false; break; } next = line.Dequeue(); } next(); }
                var d = Dispatcher.FromThread(Thread.CurrentThread); if (d != null) d.InvokeShutdown();
            }) { IsBackground = true, Name = "Thumbnails", Priority = ThreadPriority.BelowNormal }; t.SetApartmentState(ApartmentState.STA); t.Start();
        }

        // Hands over the picture for a background now or later, on the thread that asks. Files that can't be opened give an empty one.
        public static void Want(string key, Action<BitmapSource> show)
        {
            BitmapSource b; lock (made) made.TryGetValue(key, out b); if (b != null) { show(b); return; }
            var back = Dispatcher.CurrentDispatcher;
            Later(delegate
            {
                BitmapSource got; lock (made) made.TryGetValue(key, out got);
                if (got == null) { try { got = Make(key); } catch (Exception) { got = Blank; } lock (made) made[key] = got; }
                back.BeginInvoke((Action)delegate { show(got); });
            });
        }
        public static void Forget(string key) { lock (made) made.Remove(key); }

        static BitmapSource Make(string key)
        {
            string own = Backdrops.Own(key); if (own != null) return Still(Backdrops.Fill(Backdrops.Look(own, 480), W, H));
            var pic = new Pic(W, H); var place = Backdrops.Built(key);
            if (place != null && place.Stage != null) place.Stage(W, H)(pic.Px, 27); else if (place != null) Places.Draw(place.Make(), pic.Px, W, H, 27, true);
            else if (key.EndsWith("blur")) { var from = Places.Still[2].Make(); Places.Draw(from, pic.Px, W, H, 0, true); Smear(pic, key == "Soft blur" ? 3 : 9); }
            else { int c = key == "Green screen" ? 0x00B140 : key == "White" ? 0xFFFFFF : key == "Slate" ? 0x2B3038 : 0; for (int i = 0; i < pic.Px.Length; i += 4) { pic.Px[i] = (byte)c; pic.Px[i + 1] = (byte)(c >> 8); pic.Px[i + 2] = (byte)(c >> 16); } }
            return Still(pic);
        }
        static void Smear(Pic p, int r)
        {
            for (int pass = 0; pass < 4; pass++)
            {
                var from = (byte[])p.Px.Clone(); int step = pass % 2 == 0 ? 1 : W;
                for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) for (int c = 0; c < 3; c++) { int sum = 0, n = 0; for (int k = -r; k <= r; k++) { int at = (step == 1 ? x : y) + k; if (at < 0 || at >= (step == 1 ? W : H)) continue; sum += from[((y * W + x) + k * step) * 4 + c]; n++; } p.Px[(y * W + x) * 4 + c] = (byte)(sum / n); }
            }
        }
        static BitmapSource Still(Pic p) { var b = BitmapSource.Create(p.W, p.H, 96, 96, PixelFormats.Bgr32, null, p.Px, p.W * 4); b.Freeze(); return b; }
    }
}
