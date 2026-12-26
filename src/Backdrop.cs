// What's shown behind you: the ones that come with Deskside, and the user's own pictures, GIFs and videos.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace Deskside
{
    // The names backgrounds are saved under, and the folder with the user's own.
    static class Backdrops
    {
        public static readonly string[] Simple = { "Soft blur", "Strong blur", "Green screen", "Black", "White", "Slate" };
        static readonly string[] pictures = { ".png", ".jpg", ".jpeg", ".bmp", ".tif", ".tiff", ".webp", ".heic", ".jfif" }, videos = { ".mp4", ".m4v", ".mov", ".wmv", ".avi", ".mkv", ".webm", ".mpg", ".mpeg" };
        public static readonly string Folder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "backgrounds");
        public static string Choice { get { Func<IEnumerable<string>, string> list = all => string.Join(";", all.Select(e => "*" + e)); return "Pictures, GIFs and videos|" + list(pictures.Concat(new[] { ".gif" }).Concat(videos)); } }
        public static bool Fits(string file) { string e = Path.GetExtension(file).ToLowerInvariant(); return e == ".gif" || pictures.Contains(e) || videos.Contains(e); }
        public static bool IsVideo(string file) { return videos.Contains(Path.GetExtension(file).ToLowerInvariant()); }
        public static bool IsGif(string file) { return Path.GetExtension(file).ToLowerInvariant() == ".gif"; }
        public static List<string> Mine() { return Directory.Exists(Folder) ? new DirectoryInfo(Folder).GetFiles().Where(f => Fits(f.Name) && !f.Name.EndsWith(".part.mp4")).OrderByDescending(f => f.CreationTimeUtc).Select(f => f.Name).ToList() : new List<string>(); }
        // Deletes what was removed earlier and can no longer be brought back.
        public static void Tidy() { if (Directory.Exists(Folder)) foreach (string f in Directory.GetFiles(Folder).Where(f => f.EndsWith(".removed") || f.EndsWith(".part.mp4"))) try { File.Delete(f); } catch (IOException) { } catch (UnauthorizedAccessException) { } }
        // The file for one of the user's own; null when it's gone, or isn't just a name.
        public static string Own(string key) { if (key == null || !key.StartsWith("mine:")) return null; string name = key.Substring(5); if (name == "" || name != Path.GetFileName(name)) return null; string f = Path.Combine(Folder, name); return File.Exists(f) && Fits(f) ? f : null; }
        public static Place Built(string key) { return Places.Still.Concat(Places.Moving).FirstOrDefault(p => p.Name == key); }
        // Null for no background, also when the saved one no longer exists.
        public static string Known(string key) { return key != null && (Simple.Contains(key) || Built(key) != null || Own(key) != null) ? key : null; }

        // Copies a file into the folder, so moving or deleting the original does no harm. Returns the name it has there.
        public static string Add(string file)
        {
            if (!Fits(file)) throw new IOException("Deskside can't use this kind of file."); Look(file, 64);   // refuses what it can't show before copying it
            Directory.CreateDirectory(Folder); string name = Path.GetFileNameWithoutExtension(file), light = Guid.NewGuid().ToString("N") + ".part.mp4"; bool lighter = false;
            if (IsVideo(file)) try { lighter = VideoFile.Lighten(file, Folder, light); } catch (Exception) { }
            string end = lighter ? ".mp4" : Path.GetExtension(file).ToLowerInvariant(), to = name + end, part = Path.Combine(Folder, light);
            for (int n = 2; File.Exists(Path.Combine(Folder, to)); n++) to = name + " (" + n + ")" + end;
            try { if (!lighter) { File.Copy(file, part, true); File.SetAttributes(part, FileAttributes.Normal); } File.SetCreationTimeUtc(part, DateTime.UtcNow); File.Move(part, Path.Combine(Folder, to)); } finally { if (File.Exists(part)) File.Delete(part); }
            return to;
        }

        // A small picture of a file, for its button.
        public static BitmapSource Look(string file, int wide)
        {
            BitmapSource b;
            if (IsVideo(file)) using (var v = new VideoFile(file, wide, 0)) { byte[] px = null; if (v.Length > 3) v.Seek(1); v.Read(ref px); b = BitmapSource.Create(v.W, v.H, 96, 96, PixelFormats.Bgr32, null, px, v.W * 4); }
            else b = Picture(File.ReadAllBytes(file), wide);
            var copy = new FormatConvertedBitmap(b, PixelFormats.Bgr32, null, 0); var still = new WriteableBitmap(copy); still.Freeze(); return still;
        }
        internal static BitmapSource Turn(BitmapSource b, int degrees) { degrees = (degrees % 360 + 360) % 360; return degrees % 90 != 0 || degrees == 0 ? b : new TransformedBitmap(b, new RotateTransform(degrees)); }

        // A picture the right way up, however the camera was held, no wider or higher than needed.
        internal static BitmapSource Picture(byte[] file, int most)
        {
            using (var from = new MemoryStream(file))
            {
                BitmapFrame head; try { head = BitmapDecoder.Create(from, BitmapCreateOptions.DelayCreation | BitmapCreateOptions.IgnoreColorProfile, BitmapCacheOption.None).Frames[0]; }
                catch (Exception e) { if (e is NotSupportedException || e is FileFormatException || e is ArgumentException || e is OverflowException || e is System.Runtime.InteropServices.COMException) throw new IOException("Windows can't open this picture.", e); throw; }
                int w = head.PixelWidth, h = head.PixelHeight, turn = 0; bool flip = false;
                try { var about = head.Metadata as BitmapMetadata; object o = about == null ? null : about.GetQuery("System.Photo.Orientation"); int n = o is ushort ? (ushort)o : 1; turn = n == 3 || n == 4 ? 180 : n == 5 || n == 6 ? 90 : n == 7 || n == 8 ? 270 : 0; flip = n == 2 || n == 4 || n == 5 || n == 7; } catch (Exception) { }
                from.Position = 0; var b = new BitmapImage(); b.BeginInit(); b.CacheOption = BitmapCacheOption.OnLoad; b.CreateOptions = BitmapCreateOptions.IgnoreColorProfile; b.StreamSource = from; if (Math.Max(w, h) > most) { if (w >= h) b.DecodePixelWidth = most; else b.DecodePixelHeight = most; } b.EndInit();
                BitmapSource got = b; if (flip) got = new TransformedBitmap(got, new ScaleTransform(-1, 1)); return Turn(got, turn);
            }
        }
        // Fills the shape w by h with the middle of a picture. Clear parts become dark.
        internal static Pic Fill(BitmapSource b, int w, int h, double shape = 1)
        {
            double k = Math.Max(w / (b.PixelWidth * shape), h / (double)b.PixelHeight); int cw = Math.Max(1, Math.Min(b.PixelWidth, (int)Math.Round(w / k / shape))), ch = Math.Max(1, Math.Min(b.PixelHeight, (int)Math.Round(h / k)));
            var part = new CroppedBitmap(b, new System.Windows.Int32Rect((b.PixelWidth - cw) / 2, (b.PixelHeight - ch) / 2, cw, ch)); double kx = w / (double)cw, ky = h / (double)ch; if (kx > 1 || ky > 1) { kx = ky = 1; }
            BitmapSource scaled = kx == 1 && ky == 1 ? (BitmapSource)part : new TransformedBitmap(part, new ScaleTransform(kx, ky)); var px = new FormatConvertedBitmap(scaled, PixelFormats.Pbgra32, null, 0);
            var pic = new Pic(px.PixelWidth, px.PixelHeight); px.CopyPixels(pic.Px, pic.W * 4, 0); for (int i = 0; i < pic.Px.Length; i += 4) { int rest = 255 - pic.Px[i + 3]; if (rest > 0) { pic.Px[i] += (byte)(rest * 20 / 255); pic.Px[i + 1] += (byte)(rest * 18 / 255); pic.Px[i + 2] += (byte)(rest * 17 / 255); pic.Px[i + 3] = 255; } } return pic;
        }
    }

    // A background that's running. Its pictures are made ahead of time on a thread of its own, and only while the camera asks for them.
    class Backdrop : IDisposable
    {
        const int Ahead = 3; class Shot { public Pic Pic; public double At; }
        readonly string key; readonly int w, h; readonly Thread thread; readonly AutoResetEvent work = new AutoResetEvent(true); readonly object door = new object();
        readonly List<Shot> line = new List<Shot>(); readonly Stack<Pic> free = new Stack<Pic>(); volatile bool closed; volatile Pic still; Pic mixed; bool blends; double next, now; volatile string problem;
        public string Problem { get { return problem; } }
        public string Key { get { return key; } }
        public bool Ready { get { if (still != null || problem != null) return true; lock (door) return line.Count > 0; } }

        public Backdrop(string key, int w, int h)
        {
            this.key = key; this.w = w; this.h = h; thread = new Thread(Work) { IsBackground = true, Name = "Background", Priority = ThreadPriority.BelowNormal }; thread.Start();
        }

        static Pic Plain(int rgb) { var p = new Pic(2, 2); for (int i = 0; i < 16; i += 4) { p.Px[i] = (byte)rgb; p.Px[i + 1] = (byte)(rgb >> 8); p.Px[i + 2] = (byte)(rgb >> 16); p.Px[i + 3] = 255; } return p; }
        public static readonly Pic Dark = Plain(0x111214);

        void Work()
        {
            try
            {
                string file = Backdrops.Own(key); var place = Backdrops.Built(key);
                if (key == "Green screen") still = Plain(0x00B140); else if (key == "Black") still = Plain(0); else if (key == "White") still = Plain(0xFFFFFF); else if (key == "Slate") still = Plain(0x2B3038);
                else if (place != null && !place.Moves && place.Stage != null)
                {
                    foreach (int wide in new[] { 320, Math.Min(1920, w) }) { var p = new Pic(wide, Math.Max(2, (int)Math.Round(wide * (double)h / w))); place.Stage(p.W, p.H)(p.Px, 0); if (closed) return; still = p; }
                }
                else if (place != null && !place.Moves)
                {
                    // A small one at once, then the sharp one.
                    var from = place.Make(); var quick = new Pic(320, Math.Max(2, 320 * h / w)); Places.Draw(from, quick.Px, quick.W, quick.H, 0); still = quick; if (closed) return;
                    double less = Math.Min(1, 1920.0 / w); var full = new Pic((int)(w * less), (int)(h * less)); Places.Draw(from, full.Px, full.W, full.H, 0, true, delegate { return closed; }); if (!closed) still = full;
                }
                else if (place != null)
                {
                    blends = place.Blends; double pace = 1.0 / place.Pace; int pw = Math.Min(place.Across, w), ph = Math.Max(2, (int)Math.Round(pw * (double)h / w)); double at = 20; Action<byte[], float> draw;
                    if (place.Stage != null) draw = place.Stage(pw, ph); else { var from = place.Make(); draw = delegate(byte[] px, float t) { Places.Draw(from, px, pw, ph, t); }; }
                    Run(delegate(Pic old, out double shows) { var p = old ?? new Pic(pw, ph); draw(p.Px, (float)at); at += pace; if (at > 3600) at = 20; shows = pace; return p; });
                }
                else if (file == null) throw new IOException("The file is gone.");
                else if (Backdrops.IsVideo(file)) Video(file);
                else if (Backdrops.IsGif(file)) Gif(file);
                else still = Backdrops.Fill(Backdrops.Picture(File.ReadAllBytes(file), Math.Max(w, h) * 2), w, h);
            }
            catch (Exception e) { if (!closed) problem = "That background couldn't be shown. (" + e.Message.Trim() + ")"; }
            finally { var d = Dispatcher.FromThread(Thread.CurrentThread); if (d != null) d.InvokeShutdown(); }
        }

        delegate Pic Maker(Pic old, out double shows);
        // Keeps a few pictures ready, and rests while nobody asks.
        void Run(Maker make)
        {
            while (!closed)
            {
                bool full; Pic old = null; lock (door) { full = line.Count >= Ahead; if (!full && free.Count > 0) old = free.Pop(); } if (full) { work.WaitOne(); continue; }
                double shows; var made = make(old, out shows); lock (door) { if (line.Count == 0) next = Math.Max(next, now); line.Add(new Shot { Pic = made, At = next }); next += shows; }
            }
        }

        void Video(string file)
        {
            using (var v = new VideoFile(file, Math.Min(1280, w), Math.Min(1280, w) * h / w))
                Run(delegate(Pic old, out double shows) { byte[] px = old == null ? null : old.Px; shows = v.Read(ref px); return old != null && old.Px == px ? old : new Pic(v.W, v.H, px); });
        }

        void Gif(string file)
        {
            using (var from = new MemoryStream(File.ReadAllBytes(file)))
            {
                var all = new GifBitmapDecoder(from, BitmapCreateOptions.IgnoreColorProfile, BitmapCacheOption.None).Frames; int gw = all[0].PixelWidth, gh = all[0].PixelHeight, n = 0;
                var info = new BitmapMetadata[all.Count]; Func<int, string, int, int> ask = (i, what, not) => { try { object o = (info[i] ?? (info[i] = (BitmapMetadata)all[i].Metadata)).GetQuery(what); return o == null ? not : Convert.ToInt32(o); } catch (Exception) { return not; } };
                try { var m = (BitmapMetadata)all[0].Metadata; } catch (NotSupportedException) { }
                try { var m = new GifBitmapDecoder(new MemoryStream(from.ToArray()), BitmapCreateOptions.None, BitmapCacheOption.Default).Metadata; gw = Math.Max(gw, Convert.ToInt32(m.GetQuery("/logscrdesc/Width"))); gh = Math.Max(gh, Convert.ToInt32(m.GetQuery("/logscrdesc/Height"))); } catch (Exception) { }
                if (all.Count == 1) { still = Backdrops.Fill(all[0], w, h); return; }
                if ((long)gw * gh > 40000000) throw new IOException("This GIF is too large.");
                var canvas = new uint[gw * gh]; uint[] kept = null; int gone = 0, left = 0, top = 0, wide = 0, high = 0;
                Run(delegate(Pic old, out double shows)
                {
                    if (n == 0) { Array.Clear(canvas, 0, canvas.Length); gone = 0; }
                    // What the last picture asked for before this one is drawn over it.
                    if (gone == 2) for (int y = top; y < top + high; y++) Array.Clear(canvas, y * gw + left, wide); else if (gone == 3 && kept != null) Array.Copy(kept, canvas, canvas.Length);
                    var part = new FormatConvertedBitmap(all[n], PixelFormats.Pbgra32, null, 0); int pw = part.PixelWidth, ph = part.PixelHeight; left = ask(n, "/imgdesc/Left", 0); top = ask(n, "/imgdesc/Top", 0); gone = ask(n, "/grctlext/Disposal", 0); int wait = ask(n, "/grctlext/Delay", 10); if (wait < 2) wait = 10;
                    if (left < 0 || left >= gw) left = 0; if (top < 0 || top >= gh) top = 0; wide = Math.Min(pw, gw - left); high = Math.Min(ph, gh - top); if (gone == 3) kept = (uint[])canvas.Clone();
                    var px = new uint[pw * ph]; part.CopyPixels(px, pw * 4, 0); for (int y = 0; y < high; y++) for (int x = 0; x < wide; x++) { uint v = px[y * pw + x]; if (v >> 24 > 127) canvas[(y + top) * gw + x + left] = v | 0xFF000000; }
                    n = (n + 1) % all.Count; shows = wait / 100.0;
                    double k = Math.Max(w / (double)gw, h / (double)gh); int tw = Math.Max(2, Math.Min(gw, (int)Math.Round(w / k))), th = Math.Max(2, Math.Min(gh, (int)Math.Round(h / k))), cx = (gw - tw) / 2, cy = (gh - th) / 2; var p = old != null && old.W == tw && old.H == th ? old : new Pic(tw, th);
                    for (int y = 0; y < th; y++) for (int x = 0, i = y * tw * 4; x < tw; x++, i += 4) { uint v = canvas[(y + cy) * gw + x + cx]; if (v == 0) v = 0xFF111214; p.Px[i] = (byte)v; p.Px[i + 1] = (byte)(v >> 8); p.Px[i + 2] = (byte)(v >> 16); p.Px[i + 3] = 255; }
                    return p;
                });
            }
        }

        // The picture to show at this moment. Call it from one thread; it may be used until the next call.
        public unsafe Pic Now(double time)
        {
            var s = still; if (s != null) return s; Shot a, b;
            lock (door)
            {
                now = time; if (line.Count == 0) { work.Set(); return Dark; }
                // After a pause it carries on from where it was instead of rushing.
                if (time > next + 0.5 || time < line[0].At - 0.5) { double by = time - line[0].At; foreach (var each in line) each.At += by; next += by; }
                while (line.Count > 1 && line[1].At <= time) { if (free.Count < 3) free.Push(line[0].Pic); line.RemoveAt(0); }
                a = line[0]; b = line.Count > 1 ? line[1] : null;
            }
            work.Set(); if (!blends || b == null) return a.Pic; double part = (time - a.At) / (b.At - a.At); int k = (int)(256 * Math.Max(0, Math.Min(1, part))); if (k == 0) return a.Pic;
            if (mixed == null) mixed = new Pic(a.Pic.W, a.Pic.H); int size = mixed.Px.Length / 8;
            fixed (byte* pa = a.Pic.Px) fixed (byte* pb = b.Pic.Px) fixed (byte* po = mixed.Px)
            {
                // Two dots at a time, four colours in each half.
                ulong* x = (ulong*)pa, y = (ulong*)pb, o = (ulong*)po; ulong m = 0x00FF00FF00FF00FF, i = (ulong)(256 - k), j = (ulong)k;
                for (int n = 0; n < size; n++) o[n] = ((x[n] & m) * i + (y[n] & m) * j >> 8 & m) | ((x[n] >> 8 & m) * i + (y[n] >> 8 & m) * j & ~m);
            }
            return mixed;
        }

        // Doesn't wait for the thread unless asked, as when the file is about to be deleted.
        public void Dispose() { Close(0); }
        public void Close(int wait) { closed = true; work.Set(); if (wait > 0) thread.Join(wait); }
    }

    // Puts the chosen background behind the person in each picture of the camera.
    class Behind : IDisposable
    {
        CutOut cut; Backdrop shown, coming; int w, h; string told; bool toldCut, rested, open; double last, since; byte[] hold;
        public volatile string Problem;   // why the chosen one can't be shown

        public void Apply(byte[] px, int width, int height, string key, double now)
        {
            if (key == null) { if (cut != null) Dispose(); open = true; return; }
            if (cut == null) cut = new CutOut(); if (w != width || h != height) { Drop(); hold = null; w = width; h = height; }
            if (Wait(px, key, now)) return;
            bool quick = !rested && now - last < 0.024; rested = quick; last = now; cut.Look(px, width, height, quick); if (cut.Problem != null && !toldCut) { toldCut = true; Problem = cut.Problem; }
            if (key == "Soft blur" || key == "Strong blur") { Drop(); cut.Put(px, cut.Problem != null ? Backdrop.Dark : cut.Blur(key == "Soft blur" ? 3 : 7)); return; }
            Fetch(key);
            if (shown != null && shown.Problem != null && told != key) { told = key; Problem = shown.Problem; }
            cut.Put(px, shown == null || shown.Problem != null ? Backdrop.Dark : shown.Now(now));
        }
        // The last one stays until the next is ready.
        void Fetch(string key)
        {
            string got = coming != null ? coming.Key : shown != null ? shown.Key : null; if (got != key) { if (coming != null) coming.Dispose(); coming = new Backdrop(key, w, h); }
            if (coming != null && coming.Ready) { if (shown != null) shown.Dispose(); shown = coming; coming = null; }
        }
        // Until everything is ready, the last picture from before stays, so other apps don't get a black one. When there was none, the room must not show, so it's dark.
        bool Wait(byte[] px, string key, double now)
        {
            bool blur = key == "Soft blur" || key == "Strong blur", ready = cut.Ready; if (ready && hold == null) return false; if (!blur) Fetch(key);
            if (hold == null) { since = now; hold = new byte[px.Length]; if (open) Buffer.BlockCopy(px, 0, hold, 0, px.Length); else for (int i = 0; i < hold.Length; i += 4) Buffer.BlockCopy(Backdrop.Dark.Px, 0, hold, i, 4); open = false; }
            if (ready && (blur || shown != null || now - since > 3)) { hold = null; return false; }
            Buffer.BlockCopy(hold, 0, px, 0, px.Length); return true;
        }
        void Drop() { if (shown != null) shown.Dispose(); if (coming != null) coming.Dispose(); shown = coming = null; }
        // Lets go of a file, so it can be deleted.
        public void Release(int wait) { foreach (var each in new[] { shown, coming }) if (each != null) each.Close(wait); }
        public void Dispose() { Drop(); if (cut != null) { cut.Dispose(); Models.Tidy(); } cut = null; hold = null; told = null; toldCut = false; }
    }
}
