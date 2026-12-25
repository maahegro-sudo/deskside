// Speakers and microphones, through the Windows Core Audio API.
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace Deskside
{
    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class MMDeviceEnumeratorCom { }
    [ComImport, Guid("870AF99C-171D-4F9E-AF0D-E63DF40C2BC9")] class PolicyConfigCom { }

    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMMDeviceEnumerator
    {
        [PreserveSig] int EnumAudioEndpoints(int flow, int stateMask, out IMMDeviceCollection devices);
        [PreserveSig] int GetDefaultAudioEndpoint(int flow, int role, out IMMDevice device);
        [PreserveSig] int GetDevice([MarshalAs(UnmanagedType.LPWStr)] string id, out IMMDevice device);
    }

    [ComImport, Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMMDeviceCollection
    {
        [PreserveSig] int GetCount(out int count);
        [PreserveSig] int Item(int index, out IMMDevice device);
    }

    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMMDevice
    {
        [PreserveSig] int Activate(ref Guid iid, int context, IntPtr parameters, [MarshalAs(UnmanagedType.IUnknown)] out object result);
        [PreserveSig] int OpenPropertyStore(int access, out IPropertyStore store);
        [PreserveSig] int GetId([MarshalAs(UnmanagedType.LPWStr)] out string id);
        [PreserveSig] int GetState(out int state);
    }

    [StructLayout(LayoutKind.Sequential, Pack = 4)] struct PropertyKey { public Guid Format; public int Id; }
    [StructLayout(LayoutKind.Sequential)] struct PropVariant { public ushort Type; ushort a, b, c; public IntPtr Value; IntPtr extra; }

    [ComImport, Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IPropertyStore
    {
        [PreserveSig] int GetCount(out int count);
        [PreserveSig] int GetAt(int index, out PropertyKey key);
        [PreserveSig] int GetValue(ref PropertyKey key, out PropVariant value);
    }

    [ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioEndpointVolume
    {
        [PreserveSig] int RegisterControlChangeNotify(IntPtr callback);
        [PreserveSig] int UnregisterControlChangeNotify(IntPtr callback);
        [PreserveSig] int GetChannelCount(out int count);
        [PreserveSig] int SetMasterVolumeLevel(float db, ref Guid context);
        [PreserveSig] int SetMasterVolumeLevelScalar(float level, ref Guid context);
        [PreserveSig] int GetMasterVolumeLevel(out float db);
        [PreserveSig] int GetMasterVolumeLevelScalar(out float level);
        [PreserveSig] int SetChannelVolumeLevel(uint channel, float db, ref Guid context);
        [PreserveSig] int SetChannelVolumeLevelScalar(uint channel, float level, ref Guid context);
        [PreserveSig] int GetChannelVolumeLevel(uint channel, out float db);
        [PreserveSig] int GetChannelVolumeLevelScalar(uint channel, out float level);
        [PreserveSig] int SetMute([MarshalAs(UnmanagedType.Bool)] bool mute, ref Guid context);
        [PreserveSig] int GetMute([MarshalAs(UnmanagedType.Bool)] out bool mute);
    }

    [ComImport, Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioMeterInformation { [PreserveSig] int GetPeakValue(out float peak); }

    [ComImport, Guid("1CB9AD4C-DBFA-4C32-B178-C2F568A703B2"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioClient
    {
        [PreserveSig] int Initialize(int shareMode, int flags, long duration, long period, IntPtr format, IntPtr session);
        [PreserveSig] int GetBufferSize(out uint frames);
        [PreserveSig] int GetStreamLatency(out long latency);
        [PreserveSig] int GetCurrentPadding(out uint frames);
        [PreserveSig] int IsFormatSupported(int shareMode, IntPtr format, IntPtr closest);
        [PreserveSig] int GetMixFormat(out IntPtr format);
        [PreserveSig] int GetDevicePeriod(out long normal, out long minimum);
        [PreserveSig] int Start();
        [PreserveSig] int Stop();
    }

    // Windows has no public call for changing the default device; this interface is the one its own sound panel uses.
    [ComImport, Guid("F8679F50-850A-41CF-9C72-430F290290C8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IPolicyConfig
    {
        void Unused1(); void Unused2(); void Unused3(); void Unused4(); void Unused5();
        void Unused6(); void Unused7(); void Unused8(); void Unused9(); void Unused10();
        [PreserveSig] int SetDefaultEndpoint([MarshalAs(UnmanagedType.LPWStr)] string id, int role);
    }

    class AudioDevice
    {
        public string Id, Name;
        public bool IsMic, IsDefault;
        internal IMMDevice Device;
        internal IAudioEndpointVolume Endpoint;
        internal IAudioMeterInformation Meter;
        IAudioClient listening;
        static Guid context = Guid.NewGuid();

        public int Volume
        {
            get { float v; Marshal.ThrowExceptionForHR(Endpoint.GetMasterVolumeLevelScalar(out v)); return (int)Math.Round(v * 100); }
            set { Marshal.ThrowExceptionForHR(Endpoint.SetMasterVolumeLevelScalar(Math.Max(0, Math.Min(100, value)) / 100f, ref context)); }
        }

        public bool Muted
        {
            get { bool m; Marshal.ThrowExceptionForHR(Endpoint.GetMute(out m)); return m; }
            set { Marshal.ThrowExceptionForHR(Endpoint.SetMute(value, ref context)); }
        }

        public float Peak { get { float p; return Meter != null && Meter.GetPeakValue(out p) == 0 ? p : 0; } }
        public bool Listening { get { return listening != null; } }

        // A microphone only reports a level while something has it open. Samples are never read or stored.
        public void StartListening()
        {
            if (listening != null) return;
            object o; Guid iid = typeof(IAudioClient).GUID;
            Marshal.ThrowExceptionForHR(Device.Activate(ref iid, 23, IntPtr.Zero, out o));
            var client = (IAudioClient)o;
            IntPtr format;
            Marshal.ThrowExceptionForHR(client.GetMixFormat(out format));
            try { Marshal.ThrowExceptionForHR(client.Initialize(0, 0, 10000000, 0, format, IntPtr.Zero)); }
            finally { Marshal.FreeCoTaskMem(format); }
            Marshal.ThrowExceptionForHR(client.Start());
            listening = client;
        }

        public void StopListening()
        {
            if (listening == null) return;
            listening.Stop();
            Marshal.ReleaseComObject(listening);
            listening = null;
        }
    }

    static class Audio
    {
        [DllImport("ole32.dll")] static extern int PropVariantClear(ref PropVariant value);
        static readonly IMMDeviceEnumerator enumerator = (IMMDeviceEnumerator)new MMDeviceEnumeratorCom();

        public static string DefaultId(bool mic)
        {
            IMMDevice d; string id;
            if (enumerator.GetDefaultAudioEndpoint(mic ? 1 : 0, 0, out d) != 0) return null;
            return d.GetId(out id) == 0 ? id : null;
        }

        // Cheap fingerprint used to notice plugged and unplugged devices.
        public static string Signature()
        {
            string s = DefaultId(false) + "|" + DefaultId(true);
            IMMDeviceCollection all; int n;
            if (enumerator.EnumAudioEndpoints(2, 1, out all) != 0) return s;
            all.GetCount(out n);
            for (int i = 0; i < n; i++) { IMMDevice d; string id; if (all.Item(i, out d) == 0 && d.GetId(out id) == 0) s += "|" + id; }
            return s;
        }

        public static List<AudioDevice> List()
        {
            var found = new List<AudioDevice>();
            for (int flow = 0; flow < 2; flow++)
            {
                string def = DefaultId(flow == 1);
                IMMDeviceCollection all; int n;
                if (enumerator.EnumAudioEndpoints(flow, 1, out all) != 0) continue;
                all.GetCount(out n);
                for (int i = 0; i < n; i++)
                {
                    IMMDevice d; string id;
                    if (all.Item(i, out d) != 0 || d.GetId(out id) != 0) continue;
                    object volume, meter;
                    Guid vid = typeof(IAudioEndpointVolume).GUID, mid = typeof(IAudioMeterInformation).GUID;
                    if (d.Activate(ref vid, 23, IntPtr.Zero, out volume) != 0) continue;
                    d.Activate(ref mid, 23, IntPtr.Zero, out meter);
                    found.Add(new AudioDevice {
                        Id = id, Name = NameOf(d), IsMic = flow == 1, IsDefault = id == def, Device = d,
                        Endpoint = (IAudioEndpointVolume)volume, Meter = meter as IAudioMeterInformation });
                }
            }
            return found;
        }

        static string NameOf(IMMDevice d)
        {
            IPropertyStore store; PropVariant v;
            var key = new PropertyKey { Format = new Guid("A45C254E-DF1C-4EFD-8020-67D146A850E0"), Id = 14 };
            if (d.OpenPropertyStore(0, out store) != 0 || store.GetValue(ref key, out v) != 0) return "Audio device";
            string name = v.Type == 31 ? Marshal.PtrToStringUni(v.Value) : null;
            PropVariantClear(ref v);
            return name ?? "Audio device";
        }

        public static void MakeDefault(string id)
        {
            var policy = (IPolicyConfig)new PolicyConfigCom();
            for (int role = 0; role < 3; role++) Marshal.ThrowExceptionForHR(policy.SetDefaultEndpoint(id, role));
        }
    }
}
