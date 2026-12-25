// Shared memory that carries finished frames from Deskside to the virtual camera inside other apps.
// Compiled into both programs. Local to this Windows sign-in; nothing goes over a network.
using System;
using System.IO;
using System.IO.MemoryMappedFiles;
using System.Runtime.InteropServices;

namespace Deskside
{
    static class CameraIdentity
    {
        public const string Clsid = "7B1F5C0E-3D0A-4E0B-9C55-2A64D1E8B9F3";
        public const string Name = "Deskside Camera";
        // With several webcams, each also gets an entry of its own. Numbered from 1; 0 is the one above, which shows whichever is on.
        public const string Clsid1 = "3E0C7A51-8B26-4C7F-A1D4-90F5B7C21E01", Clsid2 = "3E0C7A51-8B26-4C7F-A1D4-90F5B7C21E02", Clsid3 = "3E0C7A51-8B26-4C7F-A1D4-90F5B7C21E03", Clsid4 = "3E0C7A51-8B26-4C7F-A1D4-90F5B7C21E04";
        public static readonly string[] All = { Clsid, Clsid1, Clsid2, Clsid3, Clsid4 };
    }

    // Header: width, height, slot, which entry the picture belongs to, time, then when each entry was last asked for. Three slots, so a reader is never on the one being written.
    // Apps keep the camera they loaded until they restart, so the name and layout for sizes up to 1080p must stay as they are. Larger pictures go in a second block.
    class FramePipe : IDisposable
    {
        const string Name = @"Local\DesksideCameraFrames1", Large = @"Local\DesksideCameraFramesLarge1";
        const int Header = 64; const long Small = 1920 * 1080 * 4, Most = 3840 * 2160 * 4;

        class Block : IDisposable
        {
            readonly MemoryMappedFile file; readonly long max; readonly IntPtr at; public readonly MemoryMappedViewAccessor View;
            public Block(MemoryMappedFile file, long max) { this.file = file; this.max = max; View = file.CreateViewAccessor(); at = View.SafeMemoryMappedViewHandle.DangerousGetHandle(); }
            public static Block Open(string name, long max)
            {
                try { return new Block(MemoryMappedFile.OpenExisting(name, MemoryMappedFileRights.ReadWrite), max); }
                catch (FileNotFoundException) { return null; }
                catch (UnauthorizedAccessException) { return null; }
            }
            public static Block Create(string name, long max) { return new Block(MemoryMappedFile.CreateOrOpen(name, Header + 3 * max), max); }

            public void Write(byte[] frame, int width, int height, int entry)
            {
                int slot = (View.ReadInt32(8) + 1) % 3; if (slot < 0) slot = 0;
                Marshal.Copy(frame, 0, (IntPtr)((long)at + Header + slot * max), width * height * 4);
                View.Write(0, width); View.Write(4, height); View.Write(8, slot); View.Write(12, entry); View.Write(16, DateTime.UtcNow.Ticks);
            }

            // Null when there was no picture in the last second, or it is another webcam's.
            public IntPtr Latest(int entry, out int width, out int height)
            {
                width = View.ReadInt32(0); height = View.ReadInt32(4); int slot = View.ReadInt32(8);
                bool good = DateTime.UtcNow.Ticks - View.ReadInt64(16) < 10000000 && width > 0 && height > 0 && (long)width * height * 4 <= max && slot >= 0 && slot < 3 && (entry == 0 || View.ReadInt32(12) == entry);
                return good ? (IntPtr)((long)at + Header + slot * max) : IntPtr.Zero;
            }
            public void Dispose() { View.Dispose(); file.Dispose(); }
        }

        readonly Block small; Block large; readonly bool sends; int retry;
        FramePipe(Block small, bool sends) { this.small = small; this.sends = sends; }

        public static FramePipe Create() { return new FramePipe(Block.Create(Name, Small), true); }
        public static FramePipe Open() { var b = Block.Open(Name, Small); return b == null ? null : new FramePipe(b, false); }

        public void Write(byte[] frame, int width, int height, int entry = 0)
        {
            long size = (long)width * height * 4; if (size > Most) return;
            if (size <= Small) { small.Write(frame, width, height, entry); if (large != null) { large.Dispose(); large = null; } return; }
            if (large == null) { large = Block.Create(Large, Most); small.View.Write(16, 0L); }
            large.Write(frame, width, height, entry);
        }

        public void Clear() { small.View.Write(16, 0L); if (large != null) large.View.Write(16, 0L); }

        // An app that is showing an entry says so with every picture, so Deskside can start that webcam and stop it afterwards.
        public void Ask(int entry) { small.View.Write(24 + entry * 8, DateTime.UtcNow.Ticks); }
        public bool Asked(int entry) { return DateTime.UtcNow.Ticks - small.View.ReadInt64(24 + entry * 8) < 15000000; }

        public IntPtr Latest(int entry, out int width, out int height)
        {
            IntPtr p = small.Latest(entry, out width, out height); if (p != IntPtr.Zero || sends) return p;
            if (large != null) { p = large.Latest(entry, out width, out height); if (p != IntPtr.Zero) return p; }
            // Look again now and then; it only exists while larger pictures are being sent.
            if (--retry > 0) return IntPtr.Zero; retry = 15; if (large != null) large.Dispose();
            large = Block.Open(Large, Most); return large == null ? IntPtr.Zero : large.Latest(entry, out width, out height);
        }

        public void Dispose() { small.Dispose(); if (large != null) large.Dispose(); }
    }
}
