// "Deskside Camera": a DirectShow camera that Discord and other apps load. It shows the frames Deskside shares.
// Pointers are passed as IntPtr and wrapped on the thread that uses them, because these objects can't cross COM apartments.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;

[assembly: AssemblyTitle("Deskside Camera")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: ComVisible(false)]

namespace Deskside
{
    [StructLayout(LayoutKind.Sequential)]
    struct MT { public Guid Major, Sub; public int Fixed, Temporal, Size; public Guid Format; public IntPtr Unk; public int Length; public IntPtr Data; }
    [StructLayout(LayoutKind.Sequential)] struct AllocatorProperties { public int Count, Size, Align, Prefix; }

    [ComVisible(true), Guid("0000010C-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IPersistV { [PreserveSig] int GetClassID(out Guid id); }

    [ComVisible(true), Guid("56A86899-0AD4-11CE-B03A-0020AF0BA770"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IMediaFilterV
    {
        [PreserveSig] int GetClassID(out Guid id);
        [PreserveSig] int Stop(); [PreserveSig] int Pause(); [PreserveSig] int Run(long start);
        [PreserveSig] int GetState(int wait, out int state);
        [PreserveSig] int SetSyncSource(IntPtr clock); [PreserveSig] int GetSyncSource(out IntPtr clock);
    }

    [ComVisible(true), Guid("56A86895-0AD4-11CE-B03A-0020AF0BA770"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IBaseFilterV
    {
        [PreserveSig] int GetClassID(out Guid id);
        [PreserveSig] int Stop(); [PreserveSig] int Pause(); [PreserveSig] int Run(long start);
        [PreserveSig] int GetState(int wait, out int state);
        [PreserveSig] int SetSyncSource(IntPtr clock); [PreserveSig] int GetSyncSource(out IntPtr clock);
        [PreserveSig] int EnumPins(out IntPtr pins);
        [PreserveSig] int FindPin([MarshalAs(UnmanagedType.LPWStr)] string id, out IntPtr pin);
        [PreserveSig] int QueryFilterInfo(IntPtr info);
        [PreserveSig] int JoinFilterGraph(IntPtr graph, [MarshalAs(UnmanagedType.LPWStr)] string name);
        [PreserveSig] int QueryVendorInfo(out IntPtr info);
    }

    [ComVisible(true), Guid("56A86891-0AD4-11CE-B03A-0020AF0BA770"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IPinV
    {
        [PreserveSig] int Connect(IntPtr receiver, IntPtr type);
        [PreserveSig] int ReceiveConnection(IntPtr connector, IntPtr type);
        [PreserveSig] int Disconnect();
        [PreserveSig] int ConnectedTo(out IntPtr pin);
        [PreserveSig] int ConnectionMediaType(IntPtr type);
        [PreserveSig] int QueryPinInfo(IntPtr info);
        [PreserveSig] int QueryDirection(out int direction);
        [PreserveSig] int QueryId(out IntPtr id);
        [PreserveSig] int QueryAccept(IntPtr type);
        [PreserveSig] int EnumMediaTypes(out IntPtr types);
        [PreserveSig] int QueryInternalConnections(IntPtr pins, IntPtr count);
        [PreserveSig] int EndOfStream(); [PreserveSig] int BeginFlush(); [PreserveSig] int EndFlush();
        [PreserveSig] int NewSegment(long start, long stop, double rate);
    }

    [ComVisible(true), Guid("C6E13340-30AC-11D0-A18C-00A0C9118956"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IAMStreamConfigV
    {
        [PreserveSig] int SetFormat(IntPtr type);
        [PreserveSig] int GetFormat(out IntPtr type);
        [PreserveSig] int GetNumberOfCapabilities(out int count, out int size);
        [PreserveSig] int GetStreamCaps(int index, out IntPtr type, IntPtr caps);
    }

    [ComVisible(true), Guid("31EFAC30-515C-11D0-A9AA-00AA0061BE93"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IKsPropertySetV
    {
        [PreserveSig] int Set(ref Guid set, int id, IntPtr instance, int instanceLength, IntPtr data, int length);
        [PreserveSig] int Get(ref Guid set, int id, IntPtr instance, int instanceLength, IntPtr data, int length, IntPtr returned);
        [PreserveSig] int QuerySupported(ref Guid set, int id, out int support);
    }

    [ComVisible(true), Guid("56A86892-0AD4-11CE-B03A-0020AF0BA770"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IEnumPinsV { [PreserveSig] int Next(int count, IntPtr pins, IntPtr fetched); [PreserveSig] int Skip(int count); [PreserveSig] int Reset(); [PreserveSig] int Clone(out IntPtr copy); }
    [ComVisible(true), Guid("89C31040-846B-11CE-97D3-00AA0055595A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IEnumMediaTypesV { [PreserveSig] int Next(int count, IntPtr types, IntPtr fetched); [PreserveSig] int Skip(int count); [PreserveSig] int Reset(); [PreserveSig] int Clone(out IntPtr copy); }

    // Provided by the app or by Windows, called from here.
    [ComImport, Guid("56A86891-0AD4-11CE-B03A-0020AF0BA770"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IPeerPin { void Unused(); [PreserveSig] int ReceiveConnection(IntPtr connector, IntPtr type); [PreserveSig] int Disconnect(); }
    [ComImport, Guid("1E651CC0-B199-11D0-8212-00C04FC32C45")] class MemoryAllocatorCom { }
    [ComImport, Guid("56A8689C-0AD4-11CE-B03A-0020AF0BA770"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMemAllocator
    {
        [PreserveSig] int SetProperties(ref AllocatorProperties want, out AllocatorProperties got);
        [PreserveSig] int GetProperties(out AllocatorProperties got);
        [PreserveSig] int Commit(); [PreserveSig] int Decommit();
        [PreserveSig] int GetBuffer(out IntPtr sample, IntPtr start, IntPtr end, int flags);
    }
    [ComImport, Guid("56A8689D-0AD4-11CE-B03A-0020AF0BA770"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMemInputPin
    {
        [PreserveSig] int GetAllocator(out IntPtr allocator);
        [PreserveSig] int NotifyAllocator(IntPtr allocator, int readOnly);
        [PreserveSig] int GetAllocatorRequirements(out AllocatorProperties wanted);
        [PreserveSig] int Receive(IntPtr sample);
    }
    [ComImport, Guid("56A8689A-0AD4-11CE-B03A-0020AF0BA770"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMediaSample
    {
        [PreserveSig] int GetPointer(out IntPtr buffer); [PreserveSig] int GetSize();
        [PreserveSig] int GetTime(out long start, out long end); [PreserveSig] int SetTime(ref long start, ref long end);
        [PreserveSig] int IsSyncPoint(); [PreserveSig] int SetSyncPoint(int on);
        [PreserveSig] int IsPreroll(); [PreserveSig] int SetPreroll(int on);
        [PreserveSig] int GetActualDataLength(); [PreserveSig] int SetActualDataLength(int length);
    }

    struct Mode { public int Width, Height, Fps; public Mode(int w, int h, int fps) { Width = w; Height = h; Fps = fps; } }

    // What this camera offers, all as YUY2. Apps that don't choose get the first.
    static class Format
    {
        public static readonly Mode[] Modes = { new Mode(1280, 720, 30), new Mode(1920, 1080, 30), new Mode(640, 480, 30), new Mode(640, 360, 30), new Mode(1280, 720, 60), new Mode(1920, 1080, 60), new Mode(2560, 1440, 30), new Mode(2560, 1440, 60), new Mode(3840, 2160, 30), new Mode(3840, 2160, 60) };
        static readonly Guid video = new Guid("73646976-0000-0010-8000-00AA00389B71"), yuy2 = new Guid("32595559-0000-0010-8000-00AA00389B71"), info = new Guid("05589F80-C356-11CE-BF01-00AA0055595A");

        public static void Fill(IntPtr to, Mode s)
        {
            IntPtr d = Marshal.AllocCoTaskMem(88); int bytes = s.Width * s.Height * 2;
            for (int i = 0; i < 88; i += 4) Marshal.WriteInt32(d, i, 0);
            Marshal.WriteInt32(d, 32, Rate(s)); Marshal.WriteInt64(d, 40, 10000000 / s.Fps);
            Marshal.WriteInt32(d, 48, 40); Marshal.WriteInt32(d, 52, s.Width); Marshal.WriteInt32(d, 56, s.Height);
            Marshal.WriteInt16(d, 60, 1); Marshal.WriteInt16(d, 62, 16); Marshal.WriteInt32(d, 64, 0x32595559); Marshal.WriteInt32(d, 68, bytes);
            Marshal.StructureToPtr(new MT { Major = video, Sub = yuy2, Fixed = 1, Size = bytes, Format = info, Length = 88, Data = d }, to, false);
        }

        public static int Rate(Mode s) { return (int)Math.Min(int.MaxValue, s.Width * (long)s.Height * 16 * s.Fps); }
        public static IntPtr Create(Mode s) { IntPtr p = Marshal.AllocCoTaskMem(Marshal.SizeOf(typeof(MT))); Fill(p, s); return p; }
        public static void Free(IntPtr p) { Marshal.FreeCoTaskMem(((MT)Marshal.PtrToStructure(p, typeof(MT))).Data); Marshal.FreeCoTaskMem(p); }

        // The modes a requested type allows, closest frame rate first.
        public static Mode[] Matching(IntPtr type, Mode[] from)
        {
            long time = 0;
            if (type != IntPtr.Zero) { var t = (MT)Marshal.PtrToStructure(type, typeof(MT)); if (t.Format == info && t.Data != IntPtr.Zero && t.Length >= 88) time = Marshal.ReadInt64(t.Data, 40); }
            var fit = from.Where(m => Allows(type, m));
            return (time > 0 ? fit.OrderBy(m => Math.Abs(m.Fps - 10000000.0 / time)) : fit).ToArray();
        }

        // Does a requested type (possibly only partly filled in) allow this size?
        static bool Allows(IntPtr type, Mode s)
        {
            if (type == IntPtr.Zero) return true;
            var t = (MT)Marshal.PtrToStructure(type, typeof(MT));
            if (t.Major != Guid.Empty && t.Major != video || t.Sub != Guid.Empty && t.Sub != yuy2) return false;
            if (t.Format == Guid.Empty || t.Data == IntPtr.Zero) return true;
            return t.Format == info && t.Length >= 88 && Marshal.ReadInt32(t.Data, 52) == s.Width && Math.Abs(Marshal.ReadInt32(t.Data, 56)) == s.Height;
        }
    }

    [ComVisible(true), Guid(CameraIdentity.Clsid), ClassInterface(ClassInterfaceType.None)]
    public class CameraFilter : IBaseFilterV, IMediaFilterV, IPersistV
    {
        readonly CameraPin pin; IntPtr graph, clock; string name = CameraIdentity.Name; int state;
        internal readonly int Entry;
        public CameraFilter() : this(0) { }
        internal CameraFilter(int entry) { Entry = entry; pin = new CameraPin(this); }
        internal int State { get { return state; } }

        public int GetClassID(out Guid id) { id = new Guid(CameraIdentity.All[Entry]); return 0; }
        public int Stop() { state = 0; pin.StopSending(); return 0; }
        public int Pause() { if (state == 0) pin.StartSending(); state = 1; return 0; }
        public int Run(long start) { if (state == 0) pin.StartSending(); state = 2; return 0; }
        public int GetState(int wait, out int s) { s = state; return state == 1 ? 0x00040268 : 0; }   // a live camera has nothing to show while paused
        public int SetSyncSource(IntPtr c) { if (c != IntPtr.Zero) Marshal.AddRef(c); if (clock != IntPtr.Zero) Marshal.Release(clock); clock = c; return 0; }
        public int GetSyncSource(out IntPtr c) { c = clock; if (c != IntPtr.Zero) Marshal.AddRef(c); return 0; }
        public int EnumPins(out IntPtr pins) { pins = Marshal.GetComInterfaceForObject(new PinList(pin, 0), typeof(IEnumPinsV)); return 0; }
        public int FindPin(string id, out IntPtr p) { p = id == CameraPin.Id ? pin.Pointer() : IntPtr.Zero; return p != IntPtr.Zero ? 0 : unchecked((int)0x80040216); }
        public int QueryFilterInfo(IntPtr info)
        {
            CameraPin.WriteText(info, name);
            Marshal.WriteIntPtr(info, 256, graph); if (graph != IntPtr.Zero) Marshal.AddRef(graph);
            return 0;
        }
        // The graph owns this filter, so holding a counted reference back would leak both.
        public int JoinFilterGraph(IntPtr g, string n) { graph = g; if (n != null) name = n; return 0; }
        public int QueryVendorInfo(out IntPtr info) { info = IntPtr.Zero; return unchecked((int)0x80004001); }
    }

    // One for each webcam, when there are several.
    [ComVisible(true), Guid(CameraIdentity.Clsid1), ClassInterface(ClassInterfaceType.None)] public class CameraFilter1 : CameraFilter { public CameraFilter1() : base(1) { } }
    [ComVisible(true), Guid(CameraIdentity.Clsid2), ClassInterface(ClassInterfaceType.None)] public class CameraFilter2 : CameraFilter { public CameraFilter2() : base(2) { } }
    [ComVisible(true), Guid(CameraIdentity.Clsid3), ClassInterface(ClassInterfaceType.None)] public class CameraFilter3 : CameraFilter { public CameraFilter3() : base(3) { } }
    [ComVisible(true), Guid(CameraIdentity.Clsid4), ClassInterface(ClassInterfaceType.None)] public class CameraFilter4 : CameraFilter { public CameraFilter4() : base(4) { } }

    [ComVisible(true), ClassInterface(ClassInterfaceType.None)]
    public class PinList : IEnumPinsV
    {
        readonly CameraPin pin; int at;
        internal PinList(CameraPin pin, int at) { this.pin = pin; this.at = at; }
        public int Next(int count, IntPtr pins, IntPtr fetched)
        {
            int n = at == 0 && count > 0 ? 1 : 0;
            if (n == 1) { Marshal.WriteIntPtr(pins, pin.Pointer()); at = 1; }
            if (fetched != IntPtr.Zero) Marshal.WriteInt32(fetched, n);
            return n == count ? 0 : 1;
        }
        public int Skip(int count) { at += count; return at <= 1 ? 0 : 1; }
        public int Reset() { at = 0; return 0; }
        public int Clone(out IntPtr copy) { copy = Marshal.GetComInterfaceForObject(new PinList(pin, at), typeof(IEnumPinsV)); return 0; }
    }

    [ComVisible(true), ClassInterface(ClassInterfaceType.None)]
    public class TypeList : IEnumMediaTypesV
    {
        readonly Mode[] sizes; int at;
        internal TypeList(Mode[] sizes, int at) { this.sizes = sizes; this.at = at; }
        public int Next(int count, IntPtr types, IntPtr fetched)
        {
            int n = 0;
            while (n < count && at < sizes.Length) Marshal.WriteIntPtr(types, n++ * IntPtr.Size, Format.Create(sizes[at++]));
            if (fetched != IntPtr.Zero) Marshal.WriteInt32(fetched, n);
            return n == count ? 0 : 1;
        }
        public int Skip(int count) { at += count; return at <= sizes.Length ? 0 : 1; }
        public int Reset() { at = 0; return 0; }
        public int Clone(out IntPtr copy) { copy = Marshal.GetComInterfaceForObject(new TypeList(sizes, at), typeof(IEnumMediaTypesV)); return 0; }
    }

    [ComVisible(true), ClassInterface(ClassInterfaceType.None)]
    public class CameraPin : IPinV, IAMStreamConfigV, IKsPropertySetV
    {
        internal const string Id = "Capture";
        const int NotConnected = unchecked((int)0x80040209), NoTypes = unchecked((int)0x80040207), Unexpected = unchecked((int)0x8000FFFF);
        static readonly Guid pinSet = new Guid("9B00F101-1567-11D1-B3F1-00AA003761C5"), capture = new Guid("FB6C4281-0353-11D1-905F-0000C0CC16BA");

        readonly CameraFilter filter;
        IntPtr peer, input, allocator; Mode size = Format.Modes[0]; bool chosen; Thread sender; volatile bool stop;
        internal CameraPin(CameraFilter filter) { this.filter = filter; }
        internal IntPtr Pointer() { return Marshal.GetComInterfaceForObject(this, typeof(IPinV)); }
        internal static void WriteText(IntPtr to, string s) { for (int i = 0; i < 128; i++) Marshal.WriteInt16(to, i * 2, (short)(i < s.Length && i < 127 ? s[i] : 0)); }
        static T Wrap<T>(IntPtr p) { return (T)Marshal.GetUniqueObjectForIUnknown(p); }

        // ---- connecting

        public int Connect(IntPtr receiver, IntPtr type)
        {
            if (receiver == IntPtr.Zero) return unchecked((int)0x80004003);
            if (peer != IntPtr.Zero) return unchecked((int)0x80040204);
            if (filter.State != 0) return unchecked((int)0x80040224);
            var other = Wrap<IPeerPin>(receiver); IntPtr me = Pointer(); int result = NoTypes;
            try
            {
                foreach (var s in Format.Matching(type, chosen ? new[] { size } : Format.Modes))
                {
                    IntPtr t = Format.Create(s);
                    try { if (other.ReceiveConnection(me, t) != 0) continue; }
                    finally { Format.Free(t); }
                    int hr = Agree(receiver, s);
                    if (hr == 0) { size = s; peer = receiver; Marshal.AddRef(peer); return 0; }
                    other.Disconnect(); result = hr;
                }
                return result;
            }
            finally { Marshal.Release(me); Marshal.ReleaseComObject(other); }
        }

        int Agree(IntPtr receiver, Mode s)
        {
            Guid iid = typeof(IMemInputPin).GUID; IntPtr mem;
            int hr = Marshal.QueryInterface(receiver, ref iid, out mem); if (hr != 0) return hr;
            var pin = Wrap<IMemInputPin>(mem); var a = new MemoryAllocatorCom();
            var want = new AllocatorProperties { Count = 3, Size = s.Width * s.Height * 2, Align = 1 }; AllocatorProperties got, asked;
            if (pin.GetAllocatorRequirements(out asked) == 0) { want.Align = Math.Max(1, asked.Align); want.Prefix = asked.Prefix; want.Count = Math.Max(3, asked.Count); }
            hr = ((IMemAllocator)a).SetProperties(ref want, out got);
            IntPtr p = Marshal.GetComInterfaceForObject(a, typeof(IMemAllocator));
            if (hr == 0) hr = pin.NotifyAllocator(p, 0);
            Marshal.ReleaseComObject(pin);
            if (hr != 0) { Marshal.Release(p); Marshal.Release(mem); return hr; }
            input = mem; allocator = p; return 0;
        }

        public int ReceiveConnection(IntPtr connector, IntPtr type) { return Unexpected; }
        public int Disconnect()
        {
            if (peer == IntPtr.Zero) return 1;
            if (filter.State != 0) return unchecked((int)0x80040224);
            foreach (var p in new[] { input, allocator, peer }) Marshal.Release(p);
            peer = input = allocator = IntPtr.Zero; return 0;
        }
        public int ConnectedTo(out IntPtr p) { p = peer; if (p == IntPtr.Zero) return NotConnected; Marshal.AddRef(p); return 0; }
        public int ConnectionMediaType(IntPtr type) { if (peer == IntPtr.Zero) return NotConnected; Format.Fill(type, size); return 0; }
        public int QueryPinInfo(IntPtr info)
        {
            Marshal.WriteIntPtr(info, Marshal.GetComInterfaceForObject(filter, typeof(IBaseFilterV)));
            Marshal.WriteInt32(info, IntPtr.Size, 1); WriteText(info + IntPtr.Size + 4, Id); return 0;
        }
        public int QueryDirection(out int d) { d = 1; return 0; }
        public int QueryId(out IntPtr id) { id = Marshal.StringToCoTaskMemUni(Id); return 0; }
        public int QueryAccept(IntPtr type) { return Format.Matching(type, Format.Modes).Length > 0 ? 0 : 1; }
        public int EnumMediaTypes(out IntPtr types) { types = Marshal.GetComInterfaceForObject(new TypeList(chosen ? new[] { size } : Format.Modes, 0), typeof(IEnumMediaTypesV)); return 0; }
        public int QueryInternalConnections(IntPtr pins, IntPtr count) { return unchecked((int)0x80004001); }
        public int EndOfStream() { return Unexpected; }
        public int BeginFlush() { return Unexpected; }
        public int EndFlush() { return Unexpected; }
        public int NewSegment(long a, long b, double rate) { return 0; }

        // ---- choosing a size

        public int SetFormat(IntPtr type)
        {
            if (type == IntPtr.Zero) { chosen = false; return 0; }
            if (peer != IntPtr.Zero && filter.State != 0) return unchecked((int)0x80040224);
            var fit = Format.Matching(type, Format.Modes); if (fit.Length == 0) return unchecked((int)0x80040200);
            size = fit[0]; chosen = true; return 0;
        }
        public int GetFormat(out IntPtr type) { type = Format.Create(size); return 0; }
        public int GetNumberOfCapabilities(out int count, out int bytes) { count = Format.Modes.Length; bytes = 128; return 0; }
        public int GetStreamCaps(int i, out IntPtr type, IntPtr caps)
        {
            type = IntPtr.Zero;
            if (i < 0) return unchecked((int)0x80070057); if (i >= Format.Modes.Length) return 1;
            var s = Format.Modes[i]; type = Format.Create(s);
            if (caps == IntPtr.Zero) return 0;
            for (int k = 0; k < 128; k += 4) Marshal.WriteInt32(caps, k, 0);
            Marshal.Copy(new Guid("05589F80-C356-11CE-BF01-00AA0055595A").ToByteArray(), 0, caps, 16);
            foreach (int k in new[] { 20, 28, 36, 60, 68 }) { Marshal.WriteInt32(caps, k, s.Width); Marshal.WriteInt32(caps, k + 4, s.Height); }
            Marshal.WriteInt64(caps, 104, 10000000 / s.Fps); Marshal.WriteInt64(caps, 112, 10000000 / s.Fps);
            int bits = Format.Rate(s); Marshal.WriteInt32(caps, 120, bits); Marshal.WriteInt32(caps, 124, bits);
            return 0;
        }

        // ---- tells apps this is a capture pin

        public int Set(ref Guid set, int id, IntPtr a, int b, IntPtr c, int d) { return unchecked((int)0x80004001); }
        public int Get(ref Guid set, int id, IntPtr instance, int instanceLength, IntPtr data, int length, IntPtr returned)
        {
            if (set != pinSet) return unchecked((int)0x80070492); if (id != 0) return unchecked((int)0x80070490);
            if (returned != IntPtr.Zero) Marshal.WriteInt32(returned, 16);
            if (data == IntPtr.Zero) return 0; if (length < 16) return Unexpected;
            Marshal.Copy(capture.ToByteArray(), 0, data, 16); return 0;
        }
        public int QuerySupported(ref Guid set, int id, out int support) { support = 0; if (set != pinSet) return unchecked((int)0x80070492); if (id != 0) return unchecked((int)0x80070490); support = 1; return 0; }

        // ---- sending frames

        internal void StartSending()
        {
            if (peer == IntPtr.Zero || sender != null) return;
            var a = Wrap<IMemAllocator>(allocator); a.Commit(); Marshal.ReleaseComObject(a);
            stop = false; sender = new Thread(Send) { IsBackground = true, Name = "Deskside Camera" }; sender.Start();
        }

        internal void StopSending()
        {
            if (sender == null) return;
            stop = true;
            var a = Wrap<IMemAllocator>(allocator); a.Decommit(); Marshal.ReleaseComObject(a);   // frees a sender waiting for a buffer
            sender.Join(3000); sender = null;
        }

        // Without this, Windows sleeps in steps of about 16 ms, too coarse for 60 frames a second.
        [DllImport("winmm.dll"), DefaultDllImportSearchPaths(DllImportSearchPath.System32)] static extern int timeBeginPeriod(int ms);
        [DllImport("winmm.dll"), DefaultDllImportSearchPaths(DllImportSearchPath.System32)] static extern int timeEndPeriod(int ms);

        void Send()
        {
            bool fine = false; int fps = size.Fps;
            IMemInputPin to = null; IMemAllocator from = null; FramePipe pipe = null;
            // An exception here would take the host app down with it, so end the stream quietly instead.
            try
            {
                fine = timeBeginPeriod(1) == 0;
                to = Wrap<IMemInputPin>(input); from = Wrap<IMemAllocator>(allocator);
                var clock = new Stopwatch(); long frame = 0; int retry = 0, quiet = 0; var painter = new Painter(size);
                while (!stop)
                {
                    if (filter.State != 2) { clock.Reset(); frame = 0; Thread.Sleep(5); continue; }
                    if (!clock.IsRunning) clock.Start();
                    long wait = frame * 1000 / fps - clock.ElapsedMilliseconds;
                    if (wait > 0) { Thread.Sleep((int)Math.Min(wait, 40)); continue; }
                    if (wait < -500) frame = clock.ElapsedMilliseconds * fps / 1000;
                    if (pipe == null && retry-- <= 0) { pipe = FramePipe.Open(); retry = 30; }
                    IntPtr p; if (from.GetBuffer(out p, IntPtr.Zero, IntPtr.Zero, 0) != 0) break;
                    var sample = Wrap<IMediaSample>(p);
                    try
                    {
                        IntPtr buffer; sample.GetPointer(out buffer);
                        if (pipe != null) pipe.Ask(filter.Entry);
                        int w = 0, h = 0; IntPtr latest = pipe == null ? IntPtr.Zero : pipe.Latest(filter.Entry, out w, out h);
                        painter.Paint(latest, w, h, buffer, pipe != null);
                        // Nothing for a while: let go and look afresh.
                        if (latest != IntPtr.Zero) quiet = 0; else if (pipe != null && ++quiet > fps * 3) { quiet = 0; pipe.Dispose(); pipe = null; retry = 0; }
                        long start = frame * 10000000 / fps, end = (frame + 1) * 10000000 / fps;
                        sample.SetTime(ref start, ref end); sample.SetSyncPoint(1); sample.SetActualDataLength(size.Width * size.Height * 2);
                        if (to.Receive(p) != 0) break;
                    }
                    finally { Marshal.ReleaseComObject(sample); Marshal.Release(p); }
                    frame++;
                }
            }
            catch (Exception e) { Trace.WriteLine("Deskside Camera stopped: " + e); }
            finally
            {
                if (fine) timeEndPeriod(1);
                if (pipe != null) pipe.Dispose();
                if (to != null) Marshal.ReleaseComObject(to); if (from != null) Marshal.ReleaseComObject(from);
            }
        }
    }

    // Fits a frame inside the output size, with black bars if the shape differs, and converts it to YUY2.
    class Painter
    {
        readonly Mode size; byte[] scaled; readonly byte[][] waiting = new byte[2][];
        public Painter(Mode size) { this.size = size; }

        public unsafe void Paint(IntPtr from, int w, int h, IntPtr to, bool running)
        {
            int W = size.Width, H = size.Height;
            if (from == IntPtr.Zero)
            {
                int card = running ? 1 : 0; if (waiting[card] == null) waiting[card] = WaitingCard(running ? "Starting your camera\nIf nothing happens, turn on the preview in Deskside" : "Open Deskside to show your camera");
                fixed (byte* p = waiting[card]) Convert((IntPtr)p, to);
            }
            else if (w == W && h == H) Convert(from, to);
            else
            {
                // Fit the whole picture in; the area reaches past its edges where bars are needed.
                if (scaled == null) scaled = new byte[W * H * 4];
                double scale = Math.Min(W / (double)w, H / (double)h), aw = W / scale, ah = H / scale;
                fixed (byte* p = scaled) { Scaler.Draw(from, w, h, (w - aw) / 2, (h - ah) / 2, aw, ah, (IntPtr)p, W, H); Convert((IntPtr)p, to); }
            }
        }

        unsafe void Convert(IntPtr source, IntPtr target)
        {
            int W = size.Width;
            Parallel.For(0, size.Height, y =>
            {
                byte* a = (byte*)source + (long)y * W * 4, to = (byte*)target + (long)y * W * 2;
                for (int x = 0; x < W; x += 2, a += 8, to += 4)
                {
                    byte* b = a + 4;
                    int cb = (a[0] + b[0]) >> 1, cg = (a[1] + b[1]) >> 1, cr = (a[2] + b[2]) >> 1;
                    to[0] = (byte)(((66 * a[2] + 129 * a[1] + 25 * a[0] + 128) >> 8) + 16);
                    to[1] = (byte)(((-38 * cr - 74 * cg + 112 * cb + 128) >> 8) + 128);
                    to[2] = (byte)(((66 * b[2] + 129 * b[1] + 25 * b[0] + 128) >> 8) + 16);
                    to[3] = (byte)(((112 * cr - 94 * cg - 18 * cb + 128) >> 8) + 128);
                }
            });
        }

        byte[] WaitingCard(string text)
        {
            using (var image = new Bitmap(size.Width, size.Height, PixelFormat.Format32bppRgb))
            {
                using (var g = Graphics.FromImage(image))
                using (var font = new Font("Segoe UI", size.Height / 22f, GraphicsUnit.Pixel))
                using (var middle = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                {
                    g.Clear(Color.FromArgb(21, 27, 29));
                    g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
                    g.DrawString(text, font, Brushes.White, new RectangleF(0, 0, size.Width, size.Height), middle);
                }
                var data = image.LockBits(new Rectangle(0, 0, size.Width, size.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppRgb);
                var bytes = new byte[size.Width * size.Height * 4];
                Marshal.Copy(data.Scan0, bytes, 0, bytes.Length); image.UnlockBits(data);
                return bytes;
            }
        }
    }
}
