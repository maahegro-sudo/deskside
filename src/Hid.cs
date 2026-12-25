// Names and battery levels for Logitech mice, keyboards and receivers.
// Speaks the publicly documented HID++ 2.0 protocol. Only sends read requests; never changes a device.
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Win32.SafeHandles;

namespace Deskside
{
    class InputDevice
    {
        public string Id, Name, Connection;
        public int BatteryPercent = -1, BatteryMillivolts = -1;
        public bool Charging, Answered;

        public string BatteryText
        {
            get
            {
                string s = BatteryPercent >= 0 ? BatteryPercent + "%" : BatteryMillivolts > 0 ? (BatteryMillivolts / 1000.0).ToString("0.00") + " V" : null;
                return s == null ? null : s + (Charging ? ", charging" : "");
            }
        }
    }

    static class InputDevices
    {
        [StructLayout(LayoutKind.Sequential)] struct InterfaceData { public int Size; public Guid Class; public int Flags; public IntPtr Reserved; }
        [StructLayout(LayoutKind.Sequential)] struct Attributes { public int Size; public ushort Vendor, Product, Version; }
        [StructLayout(LayoutKind.Sequential)] struct Caps
        {
            public ushort Usage, UsagePage, InputLength, OutputLength, FeatureLength;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 27)] public ushort[] Rest;
        }

        [DllImport("hid.dll")] static extern void HidD_GetHidGuid(out Guid guid);
        [DllImport("hid.dll")] static extern bool HidD_GetAttributes(SafeFileHandle h, ref Attributes a);
        [DllImport("hid.dll")] static extern bool HidD_GetPreparsedData(SafeFileHandle h, out IntPtr data);
        [DllImport("hid.dll")] static extern bool HidD_FreePreparsedData(IntPtr data);
        [DllImport("hid.dll")] static extern int HidP_GetCaps(IntPtr data, out Caps caps);
        [DllImport("hid.dll")] static extern bool HidD_GetProductString(SafeFileHandle h, byte[] buffer, int length);
        [DllImport("setupapi.dll", CharSet = CharSet.Unicode)] static extern IntPtr SetupDiGetClassDevs(ref Guid cls, IntPtr e, IntPtr w, int flags);
        [DllImport("setupapi.dll")] static extern bool SetupDiEnumDeviceInterfaces(IntPtr set, IntPtr info, ref Guid cls, int index, ref InterfaceData data);
        [DllImport("setupapi.dll", CharSet = CharSet.Unicode)] static extern bool SetupDiGetDeviceInterfaceDetail(IntPtr set, ref InterfaceData data, IntPtr detail, int size, out int needed, IntPtr info);
        [DllImport("setupapi.dll")] static extern bool SetupDiDestroyDeviceInfoList(IntPtr set);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern SafeFileHandle CreateFile(string path, uint access, int share, IntPtr sec, int mode, int flags, IntPtr template);

        static List<string> Paths()
        {
            var paths = new List<string>();
            Guid hid; HidD_GetHidGuid(out hid);
            IntPtr set = SetupDiGetClassDevs(ref hid, IntPtr.Zero, IntPtr.Zero, 0x12);
            try
            {
                var data = new InterfaceData { Size = Marshal.SizeOf(typeof(InterfaceData)) };
                for (int i = 0; SetupDiEnumDeviceInterfaces(set, IntPtr.Zero, ref hid, i, ref data); i++)
                {
                    int needed;
                    SetupDiGetDeviceInterfaceDetail(set, ref data, IntPtr.Zero, 0, out needed, IntPtr.Zero);
                    IntPtr buffer = Marshal.AllocHGlobal(needed);
                    try
                    {
                        Marshal.WriteInt32(buffer, 8);
                        if (SetupDiGetDeviceInterfaceDetail(set, ref data, buffer, needed, out needed, IntPtr.Zero)) paths.Add(Marshal.PtrToStringUni(buffer + 4));
                    }
                    finally { Marshal.FreeHGlobal(buffer); }
                }
            }
            finally { SetupDiDestroyDeviceInfoList(set); }
            return paths;
        }

        public static List<InputDevice> List()
        {
            var found = new List<InputDevice>();
            foreach (string path in Paths())
            {
                if (path.IndexOf("vid_046d", StringComparison.OrdinalIgnoreCase) < 0) continue;
                using (var h = CreateFile(path, 0xC0000000, 3, IntPtr.Zero, 3, 0x40000000, IntPtr.Zero))
                {
                    if (h.IsInvalid) continue;
                    IntPtr pre; Caps caps;
                    if (!HidD_GetPreparsedData(h, out pre)) continue;
                    HidP_GetCaps(pre, out caps);
                    HidD_FreePreparsedData(pre);
                    // HID++ long messages are 20 bytes on a vendor-defined page.
                    if (caps.UsagePage < 0xFF00 || caps.OutputLength != 20 || caps.InputLength != 20) continue;
                    var a = new Attributes { Size = 12 };
                    HidD_GetAttributes(h, ref a);
                    var text = new byte[256];
                    string product = HidD_GetProductString(h, text, text.Length) ? Encoding.Unicode.GetString(text).Split('\0')[0].Trim() : "";
                    if (product == "") product = "Logitech device";
                    try { Query(h, path, product, product.IndexOf("receiver", StringComparison.OrdinalIgnoreCase) >= 0, found); }
                    catch (IOException) { }
                }
            }
            return found;
        }

        static void Query(SafeFileHandle h, string path, string product, bool receiver, List<InputDevice> found)
        {
            using (var stream = new FileStream(h, FileAccess.ReadWrite, 20, true))
            {
                var link = new Link { Stream = stream };
                int first = receiver ? 1 : 0xFF, last = receiver ? 2 : 0xFF;
                bool any = false;
                for (int index = first; index <= last; index++)
                {
                    var d = new InputDevice { Id = path + "#" + index, Name = product, Connection = receiver ? "Wireless, through " + product : "USB cable" };
                    int feature = link.Feature(index, 0x0005);
                    if (feature > 0)
                    {
                        d.Answered = true;
                        byte[] r = link.Ask(index, feature, 0);
                        int length = r == null ? 0 : r[4];
                        var name = new StringBuilder();
                        while (name.Length < length)
                        {
                            r = link.Ask(index, feature, 1, (byte)name.Length);
                            if (r == null) break;
                            string part = Encoding.ASCII.GetString(r, 4, Math.Min(16, length - name.Length)).TrimEnd('\0');
                            if (part == "") break;
                            name.Append(part);
                        }
                        if (name.Length > 0) d.Name = name.ToString();
                        ReadBattery(link, index, d);
                    }
                    if (d.Answered) { any = true; found.Add(d); }
                }
                if (!any) found.Add(new InputDevice { Id = path, Name = product, Connection = receiver ? "USB receiver. Its device may be asleep" : "USB cable" });
            }
        }

        static void ReadBattery(Link link, int index, InputDevice d)
        {
            byte[] r; int f;
            if ((f = link.Feature(index, 0x1004)) > 0 && (r = link.Ask(index, f, 1)) != null) { if (r[4] > 0) d.BatteryPercent = r[4]; d.Charging = r[6] == 1 || r[6] == 2; }
            else if ((f = link.Feature(index, 0x1001)) > 0 && (r = link.Ask(index, f, 0)) != null) { d.BatteryMillivolts = r[4] << 8 | r[5]; d.Charging = (r[6] & 0x80) != 0; }
            else if ((f = link.Feature(index, 0x1000)) > 0 && (r = link.Ask(index, f, 0)) != null) { if (r[4] > 0) d.BatteryPercent = r[4]; d.Charging = r[6] >= 1 && r[6] <= 4; }
        }

        class Link
        {
            public FileStream Stream;
            Task<int> pending; byte[] buffer;
            const int Tag = 0x0B;   // marks our requests so replies meant for other apps are ignored

            public int Feature(int device, int id)
            {
                byte[] r = Ask(device, 0, 0, (byte)(id >> 8), (byte)id);
                return r == null ? 0 : r[4];
            }

            public byte[] Ask(int device, int feature, int function, params byte[] args)
            {
                var message = new byte[20];
                message[0] = 0x11; message[1] = (byte)device; message[2] = (byte)feature; message[3] = (byte)(function << 4 | Tag);
                Array.Copy(args, 0, message, 4, args.Length);
                if (!Finish(Stream.WriteAsync(message, 0, 20), 400)) return null;
                DateTime end = DateTime.UtcNow.AddMilliseconds(400);
                while (DateTime.UtcNow < end)
                {
                    if (pending == null) { buffer = new byte[20]; pending = Stream.ReadAsync(buffer, 0, 20); }
                    if (!Finish(pending, Math.Max(1, (int)(end - DateTime.UtcNow).TotalMilliseconds))) return null;
                    byte[] r = buffer; pending = null;
                    if (r[1] != device) continue;
                    if (r[2] == 0xFF && r[3] == feature && r[4] == message[3]) return null;   // the device refused
                    if (r[2] == feature && r[3] == message[3]) return r;
                }
                return null;
            }

            static bool Finish(Task task, int milliseconds)
            {
                try { return task.Wait(milliseconds); }
                catch (AggregateException e) { throw new IOException("The device stopped responding.", e.InnerException); }
            }
        }
    }
}
