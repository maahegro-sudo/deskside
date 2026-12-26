// Webcam picture controls and live preview, through DirectShow. Works with any standard USB webcam.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;

namespace Deskside
{
    [ComImport, Guid("62BE5D10-60EB-11D0-BD3B-00A0C911CE86")] class DeviceEnumCom { }
    [ComImport, Guid("E436EBB3-524F-11CE-9F53-0020AF0BA770")] class FilterGraphCom { }
    [ComImport, Guid("BF87B6E1-8C27-11D0-B3F0-00AA003761C5")] class CaptureBuilderCom { }

    [ComImport, Guid("29840822-5B84-11D0-BD3B-00A0C911CE86"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface ICreateDevEnum { [PreserveSig] int CreateClassEnumerator(ref Guid category, out IEnumMoniker monikers, int flags); }

    [ComImport, Guid("55272A00-42CB-11CE-8135-00AA004BB851"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IPropertyBag { [PreserveSig] int Read([MarshalAs(UnmanagedType.LPWStr)] string name, ref object value, IntPtr log); }

    [ComImport, Guid("56A86895-0AD4-11CE-B03A-0020AF0BA770"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IBaseFilter { }

    [ComImport, Guid("C6E13360-30AC-11D0-A18C-00A0C9118956"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAMVideoProcAmp
    {
        [PreserveSig] int GetRange(int prop, out int min, out int max, out int step, out int def, out int flags);
        [PreserveSig] int Set(int prop, int value, int flags);
        [PreserveSig] int Get(int prop, out int value, out int flags);
    }

    [ComImport, Guid("C6E13370-30AC-11D0-A18C-00A0C9118956"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAMCameraControl
    {
        [PreserveSig] int GetRange(int prop, out int min, out int max, out int step, out int def, out int flags);
        [PreserveSig] int Set(int prop, int value, int flags);
        [PreserveSig] int Get(int prop, out int value, out int flags);
    }

    [ComImport, Guid("56A868A9-0AD4-11CE-B03A-0020AF0BA770"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IGraphBuilder { [PreserveSig] int AddFilter(IBaseFilter filter, [MarshalAs(UnmanagedType.LPWStr)] string name); }

    [ComImport, Guid("93E5A4E0-2D50-11D2-ABFA-00A0C9C6E38D"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface ICaptureGraphBuilder2
    {
        [PreserveSig] int SetFiltergraph(IGraphBuilder graph);
        [PreserveSig] int GetFiltergraph(out IGraphBuilder graph);
        void Unused1();
        [PreserveSig] int FindInterface(ref Guid category, ref Guid type, IBaseFilter filter, ref Guid iid, [MarshalAs(UnmanagedType.IUnknown)] out object found);
        [PreserveSig] int RenderStream(ref Guid category, ref Guid type, [MarshalAs(UnmanagedType.IUnknown)] object source, IBaseFilter middle, IBaseFilter sink);
    }

    [ComImport, Guid("56A868B1-0AD4-11CE-B03A-0020AF0BA770"), InterfaceType(ComInterfaceType.InterfaceIsDual)]
    interface IMediaControl { [PreserveSig] int Run(); [PreserveSig] int Pause(); [PreserveSig] int Stop(); }

    [ComImport, Guid("C6E13340-30AC-11D0-A18C-00A0C9118956"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAMStreamConfig
    {
        [PreserveSig] int SetFormat(IntPtr type);
        [PreserveSig] int GetFormat(out IntPtr type);
        [PreserveSig] int GetNumberOfCapabilities(out int count, out int size);
        [PreserveSig] int GetStreamCaps(int index, out IntPtr type, IntPtr caps);
    }

    [ComImport, Guid("C1F400A0-3F08-11D3-9F0B-006008039E37")] class SampleGrabberCom { }
    [ComImport, Guid("C1F400A4-3F08-11D3-9F0B-006008039E37")] class NullRendererCom { }

    [StructLayout(LayoutKind.Sequential)]
    struct MediaType
    {
        public Guid Major, Sub;
        public int FixedSize, Compressed, SampleSize;
        public Guid Format;
        public IntPtr Unknown; public int FormatLength; public IntPtr FormatData;
    }

    [ComImport, Guid("0579154A-2B53-4994-B0D0-E773148EFF85"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface ISampleGrabberCB
    {
        [PreserveSig] int SampleCB(double time, IntPtr sample);
        [PreserveSig] int BufferCB(double time, IntPtr buffer, int length);
    }

    [ComImport, Guid("6B652FFF-11FE-4FCE-92AD-0266B5D7C78F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface ISampleGrabber
    {
        [PreserveSig] int SetOneShot(int on);
        [PreserveSig] int SetMediaType(ref MediaType type);
        [PreserveSig] int GetConnectedMediaType(out MediaType type);
        [PreserveSig] int SetBufferSamples(int on);
        [PreserveSig] int GetCurrentBuffer(ref int size, IntPtr buffer);
        [PreserveSig] int GetCurrentSample(IntPtr sample);
        [PreserveSig] int SetCallback(ISampleGrabberCB callback, int which);
    }

    class CameraControl
    {
        public string Key, Label, Group;
        public int Min, Max, Step, Default;
        public bool CanAuto, CanManual;
        public string[] Choices;   // set when the values are named options, counting from 0, not a scale
        internal bool Lens;   // true: IAMCameraControl, false: IAMVideoProcAmp
        internal int Prop;
        internal object Filter;

        public bool Read(out int value, out bool auto)
        {
            int flags;
            int hr = Lens ? ((IAMCameraControl)Filter).Get(Prop, out value, out flags) : ((IAMVideoProcAmp)Filter).Get(Prop, out value, out flags);
            auto = (flags & 1) != 0;
            return hr == 0;
        }

        public bool Write(int value, bool auto)
        {
            value = Math.Max(Min, Math.Min(Max, value));
            if (Step > 1) value = Min + (int)Math.Round((value - Min) / (double)Step) * Step;
            int flags = auto ? 1 : 2;
            return (Lens ? ((IAMCameraControl)Filter).Set(Prop, value, flags) : ((IAMVideoProcAmp)Filter).Set(Prop, value, flags)) == 0;
        }

        // The value the way photographers write it, where webcams have a standard for that; otherwise how far along the scale it is.
        public string Show(int v)
        {
            if (Key == "exposure" && Min >= -20 && Max <= 10) return v < 0 ? "1/" + Math.Round(Math.Pow(2, -v)) + " s" : Math.Pow(2, v) + " s";
            if (Key == "whitebalance" && Min >= 1000 && Max <= 20000) return v + " K";
            if (Key == "roll") return v + "\u00B0";
            return Math.Round((v - Min) * 100.0 / (Max - Min)) + "%";
        }

        public bool Reset() { return Write(Default, CanAuto); }
    }

    // A picture size and frame rate.
    class VideoMode
    {
        public int Width, Height, Fps;
        public bool Same(VideoMode o) { return o != null && o.Width == Width && o.Height == Height && o.Fps == Fps; }
    }

    // One entry of the list a camera gives of what it can send.
    class Offer
    {
        public int Index, Width, Height, Kind;   // kind 0: uncompressed, 1: Motion JPEG, 2: anything else
        public bool Newer; public long Shortest, Longest;           // time per frame, in 100 ns units
        public bool Fits(VideoMode m) { long t = 10000000 / m.Fps; return Width == m.Width && Height == m.Height && Shortest <= t * 1.01 && Longest >= t * 0.99; }

        static readonly Guid videoInfo = new Guid("05589F80-C356-11CE-BF01-00AA0055595A"), videoInfo2 = new Guid("F72A76A0-EB0A-11D0-ACE4-0000C0CC16BA");
        // Some cameras describe their pictures in a newer, longer form, with the size further along.
        internal static int SizeAt(MediaType t) { return t.Format == videoInfo && t.FormatLength >= 88 ? 52 : t.Format == videoInfo2 && t.FormatLength >= 112 ? 76 : 0; }
        static readonly string[] raw = { "32595559-0000-0010-8000-00AA00389B71", "3231564E-0000-0010-8000-00AA00389B71", "30323449-0000-0010-8000-00AA00389B71", "E436EB7D-524F-11CE-9F53-0020AF0BA770" };

        internal static IAMStreamConfig Config(object builder, object source)
        {
            object o; Guid iid = typeof(IAMStreamConfig).GUID, capture = new Guid("FB6C4281-0353-11D1-905F-0000C0CC16BA"), video = new Guid("73646976-0000-0010-8000-00AA00389B71");
            return ((ICaptureGraphBuilder2)builder).FindInterface(ref capture, ref video, (IBaseFilter)source, ref iid, out o) == 0 ? o as IAMStreamConfig : null;
        }

        // Lists the offers. With a mode, asks the camera for that offer at that frame rate instead.
        internal static List<Offer> Read(IAMStreamConfig config, int set, VideoMode mode, out bool accepted)
        {
            var found = new List<Offer>(); accepted = false; int count, size;
            if (config == null || config.GetNumberOfCapabilities(out count, out size) != 0) return found;
            IntPtr caps = Marshal.AllocHGlobal(Math.Max(128, size));
            try
            {
                for (int i = mode == null ? 0 : set; i < (mode == null ? count : set + 1); i++)
                {
                    IntPtr p; if (config.GetStreamCaps(i, out p, caps) != 0) continue;
                    var t = (MediaType)Marshal.PtrToStructure(p, typeof(MediaType));
                    int at = SizeAt(t); if (at > 0)
                    {
                        string sub = t.Sub.ToString().ToUpperInvariant();
                        found.Add(new Offer { Index = i, Newer = at > 52, Width = Marshal.ReadInt32(t.FormatData, at), Height = Math.Abs(Marshal.ReadInt32(t.FormatData, at + 4)),
                            Shortest = Marshal.ReadInt64(caps, 104), Longest = Marshal.ReadInt64(caps, 112), Kind = raw.Contains(sub) ? 0 : sub.StartsWith("47504A4D") ? 1 : 2 });
                        if (mode != null) { Marshal.WriteInt64(t.FormatData, 40, 10000000 / mode.Fps); accepted = config.SetFormat(p) == 0; }
                    }
                    Marshal.FreeCoTaskMem(t.FormatData); Marshal.FreeCoTaskMem(p);
                }
            }
            finally { Marshal.FreeHGlobal(caps); }
            return found;
        }
    }

    class Camera
    {
        public string Id, Name;
        public List<CameraControl> Controls = new List<CameraControl>();
        internal IMoniker Moniker;
        object filter;

        static readonly object[][] known = {
            new object[] { "zoom", "Zoom", "Framing", true, 3 },
            new object[] { "pan", "Pan", "Framing", true, 0 },
            new object[] { "tilt", "Tilt", "Framing", true, 1 },
            new object[] { "roll", "Roll", "Framing", true, 2 },
            new object[] { "focus", "Focus", "Lens", true, 6 },
            new object[] { "exposure", "Exposure", "Lens", true, 4 },
            new object[] { "iris", "Iris", "Lens", true, 5 },
            new object[] { "gain", "Gain", "Lens", false, 9 },
            new object[] { "backlight", "Backlight boost", "Lens", false, 8 },
            new object[] { "lowlight", "Low light compensation", "Lens", true, 19, new[] { "Off", "On" } },
            new object[] { "flicker", "Anti-flicker", "Lens", false, 13, new[] { "Off", "50 Hz", "60 Hz" } },
            new object[] { "brightness", "Brightness", "Picture", false, 0 },
            new object[] { "contrast", "Contrast", "Picture", false, 1 },
            new object[] { "saturation", "Saturation", "Picture", false, 3 },
            new object[] { "sharpness", "Sharpness", "Picture", false, 4 },
            new object[] { "whitebalance", "White balance", "Picture", false, 7 },
            new object[] { "hue", "Hue", "Picture", false, 2 },
            new object[] { "gamma", "Gamma", "Picture", false, 5 },
            new object[] { "colour", "Colour picture", "Picture", false, 6, new[] { "Off", "On" } },
        };

        internal static object Bind(IMoniker moniker)
        {
            object o; Guid iid = typeof(IBaseFilter).GUID;
            moniker.BindToObject(null, null, ref iid, out o);
            return o;
        }

        // Reads which controls this camera offers. Does not start the camera.
        public void Open()
        {
            if (filter != null) return;
            filter = Bind(Moniker);
            Controls.Clear();
            foreach (var k in known)
            {
                bool lens = (bool)k[3]; int prop = (int)k[4];
                int min, max, step, def, flags, hr;
                if (lens) { var c = filter as IAMCameraControl; if (c == null) continue; hr = c.GetRange(prop, out min, out max, out step, out def, out flags); }
                else { var c = filter as IAMVideoProcAmp; if (c == null) continue; hr = c.GetRange(prop, out min, out max, out step, out def, out flags); }
                var choices = k.Length > 5 ? (string[])k[5] : null;
                if (hr == 0 && choices != null)
                {
                    // Cameras describe these loosely: some give no range, and none say they can be set by hand.
                    int now, _; hr = lens ? ((IAMCameraControl)filter).Get(prop, out now, out _) : ((IAMVideoProcAmp)filter).Get(prop, out now, out _);
                    if (max <= min) { min = 0; max = choices.Length - 1; }
                    max = Math.Min(max, choices.Length - 1); flags = 2;
                }
                if (hr != 0 || max <= min) continue;
                Controls.Add(new CameraControl {
                    Key = (string)k[0], Label = (string)k[1], Group = (string)k[2], Lens = lens, Prop = prop, Filter = filter,
                    Min = min, Max = max, Step = Math.Max(1, step), Default = def, Choices = choices, CanAuto = (flags & 1) != 0, CanManual = (flags & 2) != 0 });
            }
        }

        // The sizes and frame rates worth offering: up to 4K, the widest shape at each height. Does not start the camera.
        public List<VideoMode> Modes()
        {
            var modes = new List<VideoMode>(); if (filter == null) return modes;
            object builder = new CaptureBuilderCom(); bool _;
            try
            {
                var offers = Offer.Read(Offer.Config(builder, filter), 0, null, out _).Where(o => o.Width <= 3840 && o.Height <= 2160).ToList();
                // The usual sizes, plus anything larger. A camera with none of those gets everything it has.
                var heights = offers.Select(o => o.Height).Distinct().OrderByDescending(n => n).ToList(); var usual = heights.Where(n => n >= 1080 || n == 720 || n == 480 || n == 360).ToList();
                foreach (int height in usual.Count > 0 ? usual : heights)
                {
                    var here = offers.Where(o => o.Height == height).ToList(); if (here.Count == 0) continue;
                    int width = here.Max(o => o.Width);
                    foreach (int fps in new[] { 240, 180, 165, 144, 120, 100, 90, 60, 50, 30, 25, 24, 20, 15, 10, 5 })
                    {
                        var m = new VideoMode { Width = width, Height = height, Fps = fps }; if (!here.Any(o => o.Fits(m))) continue;
                        // In-between and very low rates only matter when there is nothing better.
                        bool common = fps >= 60 && fps != 100 || fps == 30 || fps == 24 || fps == 15; if (common || !modes.Any(o => o.Height == height && o.Fps >= 24)) modes.Add(m);
                    }
                }
            }
            finally { Marshal.ReleaseComObject(builder); }
            return modes;
        }

        public Dictionary<string, object> Snapshot()
        {
            var s = new Dictionary<string, object>();
            foreach (var c in Controls) { int v; bool a; if (c.Read(out v, out a)) s[c.Key] = new object[] { v, a }; }
            return s;
        }

        public void Close()
        {
            Controls.Clear();
            if (filter != null && Marshal.IsComObject(filter)) Marshal.ReleaseComObject(filter);
            filter = null;
        }
    }

    // Pulls frames from the camera, applies the current filter and hands them on. Nothing is stored.
    class CameraPreview : ISampleGrabberCB, IDisposable
    {
        object graph, builder, source, grabber, sink;
        readonly FilterEngine engine = new FilterEngine(); readonly TuneEngine tuner = new TuneEngine(); double lastPicture;
        byte[] frame, spare; bool bottomUp;
        public int Width, Height;
        public volatile Filter Filter = new Filter();
        public volatile Tune Tune = new Tune();   // the advanced settings
        public volatile bool Mirror;
        public volatile Framing Framing = new Framing();
        public volatile Framing Shown = new Framing();   // what the last picture used
        public volatile bool LockZoom;                   // keep the zoom when the face is lost
        volatile FaceFinder finder; Operator guide; volatile bool following;
        public volatile int Count;          // frames so far
        public readonly EffectEngine Effects = new EffectEngine();
        public volatile int Entry;          // which of the shared cameras this webcam is, 0 when it is the only one
        public volatile FramePipe Pipe;     // set while other apps may use Deskside Camera
        readonly System.Diagnostics.Stopwatch clock = System.Diagnostics.Stopwatch.StartNew();
        public Action<byte[]> FrameReady;   // called on the camera's thread

        // Connects the camera. It only starts in Run.
        public CameraPreview(Camera camera, VideoMode want = null)
        {
            try
            {
                graph = new FilterGraphCom(); builder = new CaptureBuilderCom(); grabber = new SampleGrabberCom(); sink = new NullRendererCom();
                source = Camera.Bind(camera.Moniker);
                Guid capture = new Guid("FB6C4281-0353-11D1-905F-0000C0CC16BA"), video = new Guid("73646976-0000-0010-8000-00AA00389B71");
                var type = new MediaType { Major = video, Sub = new Guid("E436EB7E-524F-11CE-9F53-0020AF0BA770") };   // 32-bit colour
                Marshal.ThrowExceptionForHR(((ISampleGrabber)grabber).SetMediaType(ref type));
                var g = (IGraphBuilder)graph;
                Marshal.ThrowExceptionForHR(g.AddFilter((IBaseFilter)source, "Camera"));
                Marshal.ThrowExceptionForHR(g.AddFilter((IBaseFilter)grabber, "Frames"));
                Marshal.ThrowExceptionForHR(g.AddFilter((IBaseFilter)sink, "End"));
                Marshal.ThrowExceptionForHR(((ICaptureGraphBuilder2)builder).SetFiltergraph(g));
                int made = -1; bool ok;
                var config = Offer.Config(builder, source); var offers = Offer.Read(config, 0, null, out ok);
                // What was asked for first, then common modes. Uncompressed looks best, so it goes before Motion JPEG where both are fast enough.
                foreach (var mode in new[] { want, new VideoMode { Width = 1280, Height = 720, Fps = 30 }, new VideoMode { Width = 640, Height = 480, Fps = 30 } })
                {
                    if (mode == null) continue;
                    foreach (var offer in offers.Where(o => o.Fits(mode)).OrderBy(o => o.Kind).ThenBy(o => o.Newer))
                    {
                        Offer.Read(config, offer.Index, mode, out ok); if (!ok) continue;
                        made = ((ICaptureGraphBuilder2)builder).RenderStream(ref capture, ref video, source, (IBaseFilter)grabber, (IBaseFilter)sink);
                        if (made >= 0) break;
                    }
                    if (made >= 0) break;
                }
                if (made < 0) made = ((ICaptureGraphBuilder2)builder).RenderStream(ref capture, ref video, source, (IBaseFilter)grabber, (IBaseFilter)sink);
                // A few cameras only have an output meant for previews.
                if (made < 0) { Guid watch = new Guid("FB6C4282-0353-11D1-905F-0000C0CC16BA"); int other = ((ICaptureGraphBuilder2)builder).RenderStream(ref watch, ref video, source, (IBaseFilter)grabber, (IBaseFilter)sink); if (other >= 0) made = other; }
                Marshal.ThrowExceptionForHR(made);
                Marshal.ThrowExceptionForHR(((ISampleGrabber)grabber).GetConnectedMediaType(out type));
                int at = Offer.SizeAt(type); if (at == 0) throw new COMException("This camera sends a kind of picture Deskside can't read.");
                Width = Marshal.ReadInt32(type.FormatData, at);
                int h = Marshal.ReadInt32(type.FormatData, at + 4);
                Marshal.FreeCoTaskMem(type.FormatData);
                bottomUp = h > 0; Height = Math.Abs(h);
                frame = new byte[Width * Height * 4]; spare = new byte[frame.Length];
                ((ISampleGrabber)grabber).SetBufferSamples(0);
                Marshal.ThrowExceptionForHR(((ISampleGrabber)grabber).SetCallback(this, 1));
            }
            catch { Dispose(); throw; }
        }

        public bool Following { get { return following; } }
        public bool FaceInView { get { var f = finder; var face = f == null ? null : f.Latest; return face != null && clock.Elapsed.TotalSeconds - face.Seen < Operator.LostAfter; } }
        // Null until the first picture that needs it.
        public FaceFinder Finder { get { return finder; } }
        public void Follow(bool on)
        {
            if (on && !following) guide = new Operator(Shown);
            following = on;
        }

        readonly HeadGlide head = new HeadGlide(); readonly HandGlide glide = new HandGlide(); volatile HandFinder hands;
        public volatile Dictionary<Gesture, string> Gestures;   // what each hand gesture plays; null while they're off
        public HandFinder Hands { get { return hands; } }
        readonly Behind behind = new Behind(); public Behind Behind { get { return behind; } }
        public volatile string Background;   // what shows behind the person; null for the room itself

        public void Run() { Marshal.ThrowExceptionForHR(((IMediaControl)graph).Run()); }

        int ISampleGrabberCB.SampleCB(double time, IntPtr sample) { return 0; }

        int ISampleGrabberCB.BufferCB(double time, IntPtr buffer, int length)
        {
            var ready = FrameReady;
            if (ready == null || length < frame.Length) return 0;
            Arrange(buffer, frame, Width, Height, bottomUp, Mirror);
            var tune = Tune; if (tuner.Move(frame, spare, Width, Height, tune)) { var turned = frame; frame = spare; spare = turned; }
            tuner.Calm(frame, Width, Height, tune.Get("noise"));
            var framing = Framing; bool follow = following, wear = Effects.NeedsFace; double now = clock.Elapsed.TotalSeconds;
            if (follow || wear)
            {
                if (finder == null) finder = new FaceFinder(); finder.Often = wear;
                finder.Offer(frame, Width, Height, now); if (follow) framing = guide.Next(finder.Latest, framing.Zoom, now, LockZoom);
            }
            else if (finder != null) { finder.Dispose(); finder = null; }
            Effects.Face = wear ? head.Next(finder.Latest, framing, now, Width / (double)Height) : null;
            Shown = framing;
            var plays = Gestures;
            if (plays != null)
            {
                if (hands == null) hands = new HandFinder(); hands.Offer(frame, Width, Height, now); var spots = Effects.Hands = glide.Next(hands.Latest, framing, now);
                for (Made m = hands.Take(); m != null; m = hands.Take()) { string play; if (plays.TryGetValue(m.Is, out play)) Effects.Burst(play, spots.FirstOrDefault(s => s.Id == m.Hand)); }
            }
            else if (hands != null) { hands.Dispose(); hands = null; Effects.Hands = new HandSpot[0]; }
            if (!framing.IsWhole()) { framing.Apply(frame, spare, Width, Height); var swap = frame; frame = spare; spare = swap; }
            tuner.Light(frame, Width, Height, tune, now - lastPicture); lastPicture = now;
            behind.Apply(frame, Width, Height, Background, now);
            engine.Apply(frame, Width, Height, Filter);
            Effects.Apply(frame, Width, Height, now);
            var pipe = Pipe; if (pipe != null) pipe.Write(frame, Width, Height, Entry);
            Count++;
            ready(frame);
            return 0;
        }

        // Cameras deliver rows bottom first; this turns them the right way up, and mirrors if asked.
        internal static unsafe void Arrange(IntPtr from, byte[] to, int width, int height, bool bottomUp, bool mirror)
        {
            int row = width * 4;
            // Every pixel is made solid on the way, because some apps look at that part.
            fixed (byte* p = to)
                for (int y = 0; y < height; y++)
                {
                    uint* i = (uint*)((byte*)from + (long)(bottomUp ? height - 1 - y : y) * row), o = (uint*)(p + (long)y * row); int x = 0;
                    if (mirror) { for (uint* r = i + width - 1; x < width; x++) o[x] = *r-- | 0xFF000000; continue; }
                    for (; x + 1 < width; x += 2) *(ulong*)(o + x) = *(ulong*)(i + x) | 0xFF000000FF000000;
                    if (x < width) o[x] = i[x] | 0xFF000000;
                }
        }

        public void Dispose()
        {
            FrameReady = null;
            if (graph != null) ((IMediaControl)graph).Stop();
            if (finder != null || hands != null) Models.Tidy(); if (finder != null) { finder.Dispose(); finder = null; }
            if (hands != null) { hands.Dispose(); hands = null; }
            behind.Dispose();
            if (grabber != null) ((ISampleGrabber)grabber).SetCallback(null, 1);
            foreach (var o in new[] { source, builder, grabber, sink, graph }) if (o != null && Marshal.IsComObject(o)) Marshal.ReleaseComObject(o);
            source = builder = grabber = sink = graph = null;
        }
    }

    static class Cameras
    {
        public static List<Camera> List(bool withOwn = false)
        {
            var found = new List<Camera>();
            Guid category = new Guid("860BB310-5D01-11D0-BD3B-00A0C911CE86"), bagId = typeof(IPropertyBag).GUID;
            IEnumMoniker all;
            if (((ICreateDevEnum)new DeviceEnumCom()).CreateClassEnumerator(ref category, out all, 0) != 0 || all == null) return found;
            var one = new IMoniker[1];
            while (all.Next(1, one, IntPtr.Zero) == 0)
            {
                object bag, name = null, path = null;
                one[0].BindToStorage(null, null, ref bagId, out bag);
                ((IPropertyBag)bag).Read("FriendlyName", ref name, IntPtr.Zero);
                // Cameras made by other apps, such as OBS or a phone, have no device path. Deskside's own are left out, or it would film itself.
                if (((IPropertyBag)bag).Read("DevicePath", ref path, IntPtr.Zero) != 0 || path == null) { if (!withOwn && (name as string ?? "").StartsWith("Deskside")) continue; path = "virtual:" + name; }
                found.Add(new Camera { Id = (string)path, Name = (name as string) ?? "Camera", Moniker = one[0] });
            }
            return found;
        }
    }
}
