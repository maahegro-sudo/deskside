// Reads the pictures of a video file one after another, with the video player that's part of Windows. The sound isn't touched.
using System;
using System.IO;
using System.Runtime.InteropServices;

namespace Deskside
{
    class VideoFile : IDisposable
    {
        [DllImport("mfplat.dll")] static extern int MFStartup(uint version, uint flags);
        [DllImport("mfplat.dll")] static extern int MFShutdown();
        [DllImport("mfplat.dll")] static extern int MFCreateAttributes(out IAttributes made, uint size);
        [DllImport("mfplat.dll")] static extern int MFCreateMediaType(out IAttributes made);
        [DllImport("mfreadwrite.dll", CharSet = CharSet.Unicode)] static extern int MFCreateSourceReaderFromURL(string url, IAttributes with, out IReader made);

        // Only the methods used here have their real form; the rest keep the places in between.
        [ComImport, Guid("2cd2d921-c447-44a7-a13c-4adabfc247e3"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IAttributes
        {
            void GetItem(); void GetItemType(); void CompareItem(); void Compare();
            [PreserveSig] int GetUINT32(ref Guid key, out uint value);
            [PreserveSig] int GetUINT64(ref Guid key, out ulong value);
            void GetDouble(); void GetGUID(); void GetStringLength(); void GetString(); void GetAllocatedString(); void GetBlobSize(); void GetBlob(); void GetAllocatedBlob(); void GetUnknown(); void SetItem(); void DeleteItem(); void DeleteAllItems();
            [PreserveSig] int SetUINT32(ref Guid key, uint value);
            [PreserveSig] int SetUINT64(ref Guid key, ulong value);
            void SetDouble();
            [PreserveSig] int SetGUID(ref Guid key, ref Guid value);
        }
        [ComImport, Guid("70ae66f2-c809-4e4f-8915-bdcb406b7993"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IReader
        {
            void GetStreamSelection();
            [PreserveSig] int SetStreamSelection(uint stream, int on);
            [PreserveSig] int GetNativeMediaType(uint stream, uint index, out IAttributes type);
            [PreserveSig] int GetCurrentMediaType(uint stream, out IAttributes type);
            [PreserveSig] int SetCurrentMediaType(uint stream, IntPtr reserved, IAttributes type);
            [PreserveSig] int SetCurrentPosition(ref Guid format, ref Moment at);
            [PreserveSig] int ReadSample(uint stream, uint control, out uint actual, out uint flags, out long time, out ISample sample);
            void Flush(); void GetServiceForStream();
            [PreserveSig] int GetPresentationAttribute(uint stream, ref Guid key, out Moment value);
        }
        [StructLayout(LayoutKind.Explicit, Size = 24)] struct Moment { [FieldOffset(0)] public ushort Kind; [FieldOffset(8)] public long Value; }
        [ComImport, Guid("c40a00f2-b93a-4d80-ae8c-5a1c634f58e4"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface ISample
        {
            void a1(); void a2(); void a3(); void a4(); void a5(); void a6(); void a7(); void a8(); void a9(); void a10(); void a11(); void a12(); void a13(); void a14(); void a15(); void a16(); void a17(); void a18(); void a19(); void a20(); void a21(); void a22(); void a23(); void a24(); void a25(); void a26(); void a27(); void a28(); void a29(); void a30();
            void GetSampleFlags(); void SetSampleFlags(); void GetSampleTime(); void SetSampleTime(); void GetSampleDuration(); void SetSampleDuration(); void GetBufferCount(); void GetBufferByIndex();
            [PreserveSig] int ConvertToContiguousBuffer(out IBuffer made);
        }
        [ComImport, Guid("045fa593-8799-42b8-bc8d-8968c6453507"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IBuffer { [PreserveSig] int Lock(out IntPtr at, out int most, out int length); [PreserveSig] int Unlock(); }

        const uint First = 0xFFFFFFFC, All = 0xFFFFFFFE, Whole = 0xFFFFFFFF;   // the first video, every stream, the file itself
        static Guid major = new Guid("48eba18e-f8c9-4687-bf11-0a74c9f96a8f"), sub = new Guid("f7e34c9a-42e8-4714-b74b-cb29d72c35e5"), size = new Guid("1652c33d-d6b2-4012-b834-72030849a37d"), rate = new Guid("c459a2e8-3d2c-4e44-b132-fee5156c7bb0"), stride = new Guid("644b4e48-1e02-4516-b0eb-c01ca9d49ac6"),
            turn = new Guid("c380465d-2271-428c-9b83-ecea3b4a85c1"), shape = new Guid("c6376a1e-8d0a-4027-be45-6d9a0ad39bb6"), better = new Guid("0f81da2c-b537-4672-a8b2-a681b17307a3"), length = new Guid("6c990d33-bb8e-477a-8598-0d5d96fcd88a"),
            video = new Guid("73646976-0000-0010-8000-00aa00389b71"), rgb32 = new Guid("00000016-0000-0010-8000-00aa00389b71"), nv12 = new Guid("3231564e-0000-0010-8000-00aa00389b71");

        IReader reader; bool started, planes = true; int turned, row, cw, ch, vw, vh; double last = -1, usual = 1 / 30.0;
        int[] mapA, mapB, mapC, mapD;   // which places of the file each column and row of the result is made from, two each
        internal static bool NoPlanes = false;  // for tests
        public readonly int W, H;       // the size of what Read gives: upright, with square dots
        public double Length;           // seconds
        public bool Heavy;              // so large or quick that playing it all day would keep the processor busy

        // Saves a copy that's easier to play: no larger than 720p, 30 a second and without sound. Says whether that worked out.
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        public static bool Lighten(string from, string folder, string name)
        {
            int w, h; bool lying; using (var v = new VideoFile(from, 1280, 0)) { lying = v.turned == 90 || v.turned == 270; if (!v.Heavy || v.Length <= 0 || v.Length > 900) return false; w = v.W & ~1; h = v.H & ~1; }
            // Videos filmed on their side usually stay that way in the copy, with a note to turn them. If not, the shape comes out wrong and it's done the other way.
            return lying && Lighten(from, folder, name, w, h, true) || Lighten(from, folder, name, w, h, false);
        }
        static bool Lighten(string from, string folder, string name, int w, int h, bool lying)
        {
            string to = Path.Combine(folder, name);
            try
            {
                var profile = Windows.Media.MediaProperties.MediaEncodingProfile.CreateMp4(Windows.Media.MediaProperties.VideoEncodingQuality.HD720p); profile.Audio = null; profile.Video.Width = (uint)(lying ? h : w); profile.Video.Height = (uint)(lying ? w : h); profile.Video.FrameRate.Numerator = 30; profile.Video.FrameRate.Denominator = 1; profile.Video.Bitrate = 6000000;
                var source = FaceFinder.Wait(Windows.Storage.StorageFile.GetFileFromPathAsync(Path.GetFullPath(from))); var place = FaceFinder.Wait(Windows.Storage.StorageFolder.GetFolderFromPathAsync(folder)); var made = FaceFinder.Wait(place.CreateFileAsync(name, Windows.Storage.CreationCollisionOption.ReplaceExisting));
                var ready = FaceFinder.Wait(new Windows.Media.Transcoding.MediaTranscoder { AlwaysReencode = true }.PrepareFileTranscodeAsync(source, made, profile)); bool good = false;
                if (ready.CanTranscode) { var work = ready.TranscodeAsync(); while (work.Status == Windows.Foundation.AsyncStatus.Started) System.Threading.Thread.Sleep(50); good = work.Status == Windows.Foundation.AsyncStatus.Completed; if (good) work.GetResults(); }
                if (good) using (var v = new VideoFile(to, 1280, 0)) { byte[] px = null; v.Read(ref px); if (v.Length > 0 && Math.Abs(v.W / (double)v.H - w / (double)h) < 0.03) return true; }
            }
            catch (Exception) { }
            if (File.Exists(to)) File.Delete(to); return false;
        }

        // Gives the middle part of the video that fills w by h, or all of it when h is 0. It's never larger than the video itself.
        public VideoFile(string path, int w, int h)
        {
            try
            {
                Check(MFStartup(0x20070, 1)); started = true; IAttributes with; Check(MFCreateAttributes(out with, 1)); Check(with.SetUINT32(ref better, 1)); Check(MFCreateSourceReaderFromURL(path, with, out reader));
                Check(reader.SetStreamSelection(All, 0)); if (reader.SetStreamSelection(First, 1) < 0) throw new IOException("There's no picture in this file."); IAttributes own; Check(reader.GetNativeMediaType(First, 0, out own)); ulong v; uint n; double shape1 = 1;
                Check(own.GetUINT64(ref size, out v)); vw = (int)(v >> 32); vh = (int)(v & 0xFFFFFFFF); if (own.GetUINT32(ref turn, out n) == 0) turned = (int)n % 360; if (own.GetUINT64(ref shape, out v) == 0 && (v & 0xFFFFFFFF) != 0 && v >> 32 != 0) shape1 = (v >> 32) / (double)(v & 0xFFFFFFFF);
                if (own.GetUINT64(ref rate, out v) == 0 && v >> 32 != 0) usual = Math.Max(1 / 240.0, Math.Min(1, (v & 0xFFFFFFFF) / (double)(v >> 32)));
                Heavy = (long)vw * vh > 1300000 || usual < 1 / 45.0; bool tall = turned == 90 || turned == 270; double uw = tall ? vh : vw * shape1, uh = tall ? vw * shape1 : vh, k = h == 0 ? Math.Min(1, w / Math.Max(uw, uh)) : Math.Min(1, Math.Max(w / uw, h / uh)); double most = h == 0 ? 1 : Math.Max(w / uw, h / uh);
                W = Math.Max(2, h == 0 ? (int)Math.Round(uw * k) : (int)Math.Round(w * k / most)); H = Math.Max(2, h == 0 ? (int)Math.Round(uh * k) : (int)Math.Round(h * k / most));
                // Decoders give brightness and colour apart. Turning only the needed part into a picture here is several times quicker than letting Windows do all of it.
                if (NoPlanes || !Ask(nv12, 0, 0))
                {
                    planes = false; vw = Math.Max(2, (int)Math.Round(uw * k)) & ~1; vh = Math.Max(2, (int)Math.Round(uh * k)) & ~1; turned = 0; shape1 = 1; uw = vw; uh = vh; k = 1; if (!Ask(rgb32, vw, vh)) throw new IOException("Windows can't play this kind of video.");
                }
                Settle(); Moment long1; if (reader.GetPresentationAttribute(Whole, ref length, out long1) == 0) Length = long1.Value / 1e7; Map(uw, uh, k);
            }
            catch { Dispose(); throw; }
        }
        bool Ask(Guid kind, int w, int h)
        {
            IAttributes want; Check(MFCreateMediaType(out want)); Check(want.SetGUID(ref major, ref video)); Check(want.SetGUID(ref sub, ref kind)); if (w > 0) Check(want.SetUINT64(ref size, (ulong)w << 32 | (uint)h)); return reader.SetCurrentMediaType(First, IntPtr.Zero, want) >= 0;
        }
        void Map(double uw, double uh, double k)
        {
            bool tall = turned == 90 || turned == 270; mapA = new int[W]; mapB = new int[W]; mapC = new int[H]; mapD = new int[H]; double left = (uw - W / k) / 2, top = (uh - H / k) / 2;
            // Along the result's width this walks the file's width, or its height when the video lies on its side.
            Action<int[], int[], double, double, int, bool> fill = (a, b, from, whole, real, back) => { for (int i = 0; i < a.Length; i++) { double c = from + (i + 0.5) / k, d = 0.25 / k; for (int q = 0; q < 2; q++) { double at = (q == 0 ? c - d : c + d) / whole; if (back) at = 1 - at; int p = (int)(at * real); (q == 0 ? a : b)[i] = p < 0 ? 0 : p >= real ? real - 1 : p; } } };
            fill(mapA, mapB, left, uw, tall ? vh : vw, turned == 180 || turned == 90); fill(mapC, mapD, top, uh, tall ? vw : vh, turned == 180 || turned == 270);
        }
        static void Check(int hr) { if (hr < 0) Marshal.ThrowExceptionForHR(hr, new IntPtr(-1)); }
        void Settle() { IAttributes now; Check(reader.GetCurrentMediaType(First, out now)); ulong v; Check(now.GetUINT64(ref size, out v)); cw = (int)(v >> 32); ch = (int)(v & 0xFFFFFFFF); uint n; row = now.GetUINT32(ref stride, out n) == 0 ? (int)n : planes ? cw : cw * 4; }

        public void Seek(double to) { var none = Guid.Empty; var at = new Moment { Kind = 20, Value = (long)(to * 1e7) }; Check(reader.SetCurrentPosition(ref none, ref at)); last = -1; }

        // The next picture, starting over at the end. Says for how many seconds the one before should have shown.
        public unsafe double Read(ref byte[] into)
        {
            int ends = 0; for (int tries = 0; tries < 600; tries++)
            {
                uint at, flags; long time; ISample sample; Check(reader.ReadSample(First, 0, out at, out flags, out time, out sample)); if ((flags & 1) != 0) throw new IOException("The video stopped partway.");
                if ((flags & 0x20) != 0) Settle();
                if ((flags & 2) != 0) { if (sample != null) Marshal.ReleaseComObject(sample); if (++ends > 1) throw new IOException("There's no picture in this video."); Seek(0); continue; }
                if (sample == null) continue;
                double now = time / 1e7, gap = last < 0 ? usual : now - last;
                // More than about 30 a second wouldn't be seen behind somebody.
                if (last >= 0 && gap >= 0 && gap < 0.024) { Marshal.ReleaseComObject(sample); continue; }
                IBuffer b = null;
                try
                {
                    Check(sample.ConvertToContiguousBuffer(out b)); IntPtr p; int most, has; Check(b.Lock(out p, out most, out has));
                    try
                    {
                        if (into == null || into.Length != W * H * 4) into = new byte[W * H * 4]; int step = Math.Abs(row); if (cw < 2 || has < (planes ? (long)step * ch * 3 / 2 : (long)step * (ch - 1) + cw * 4)) throw new IOException("Windows sent the video in a form Deskside can't read.");
                        if (planes) Mix((byte*)p, step, into); else Copy((byte*)p, step, into);
                    }
                    finally { b.Unlock(); }
                }
                finally { if (b != null) Marshal.ReleaseComObject(b); Marshal.ReleaseComObject(sample); }
                last = now; return gap > 0 && gap < 2 ? gap : usual;
            }
            throw new IOException("There's no picture in this video.");
        }

        unsafe void Copy(byte* p, int step, byte[] into)
        {
            fixed (byte* o0 = into) fixed (int* a = mapA) for (int y = 0; y < H; y++) { int sy = Math.Min(ch - 1, mapC[y]); uint* i = (uint*)(p + (long)(row < 0 ? ch - 1 - sy : sy) * step), o = (uint*)(o0 + (long)y * W * 4); for (int x = 0; x < W; x++) o[x] = i[Math.Min(cw - 1, a[x])] | 0xFF000000; }
        }
        // From brightness and colour to a picture: every dot is the average of four spots, which keeps fine patterns calm when the video is larger.
        unsafe void Mix(byte* p, int step, byte[] into)
        {
            bool tall = turned == 90 || turned == 270, sharp = vh >= 720 || vw >= 1280; int rv = sharp ? 459 : 409, gu = sharp ? 55 : 100, gv = sharp ? 136 : 208, bu = sharp ? 541 : 516; byte* colour = p + (long)step * ch;
            fixed (byte* f0 = into) fixed (int* a0 = mapA) fixed (int* b0 = mapB) fixed (int* c0 = mapC) fixed (int* d0 = mapD)
            {
                byte* first = f0; int* ma = a0, mb = b0, mc = c0, md = d0; int wide = W;
                Rows.For(0, H, y =>
                {
                    byte* o = first + (long)y * wide * 4; int c = mc[y], d = md[y]; byte* r0 = tall ? p + c : p + (long)c * step, r1 = tall ? p + d : p + (long)d * step, uv = tall ? colour + (c & ~1) : colour + (long)(c >> 1) * step;
                    for (int x = 0; x < wide; x++, o += 4)
                    {
                        int a = ma[x], b = mb[x], light; byte* q; if (tall) { long s = (long)a * step, t = (long)b * step; light = r0[s] + r0[t] + r1[s] + r1[t]; q = uv + (long)(a >> 1) * step; } else { light = r0[a] + r0[b] + r1[a] + r1[b]; q = uv + (a & ~1); }
                        int v = (light - 64) * 298 / 4 + 128, u = q[0] - 128, w = q[1] - 128, red = v + rv * w >> 8, green = v - gu * u - gv * w >> 8, blue = v + bu * u >> 8;
                        o[0] = (byte)(blue < 0 ? 0 : blue > 255 ? 255 : blue); o[1] = (byte)(green < 0 ? 0 : green > 255 ? 255 : green); o[2] = (byte)(red < 0 ? 0 : red > 255 ? 255 : red); o[3] = 255;
                    }
                });
            }
        }

        public void Dispose() { if (reader != null) Marshal.ReleaseComObject(reader); reader = null; if (started) MFShutdown(); started = false; }
    }
}
