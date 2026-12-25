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
    }

    // Header: width, height, slot, unused, time. Three slots, so a reader is never on the one being written.
    class FramePipe : IDisposable
    {
        const string Name = @"Local\DesksideCameraFrames1";
        const int Header = 64, MaxFrame = 1920 * 1080 * 4;
        readonly MemoryMappedFile file; readonly MemoryMappedViewAccessor view; readonly IntPtr at;

        FramePipe(MemoryMappedFile file) { this.file = file; view = file.CreateViewAccessor(); at = view.SafeMemoryMappedViewHandle.DangerousGetHandle(); }

        public static FramePipe Create() { return new FramePipe(MemoryMappedFile.CreateOrOpen(Name, Header + 3L * MaxFrame)); }

        public static FramePipe Open()
        {
            try { return new FramePipe(MemoryMappedFile.OpenExisting(Name, MemoryMappedFileRights.ReadWrite)); }
            catch (FileNotFoundException) { return null; }
            catch (UnauthorizedAccessException) { return null; }
        }

        public void Write(byte[] frame, int width, int height)
        {
            if (frame.Length > MaxFrame) return;
            int slot = (view.ReadInt32(8) + 1) % 3;
            Marshal.Copy(frame, 0, at + Header + slot * MaxFrame, frame.Length);
            view.Write(0, width); view.Write(4, height); view.Write(8, slot);
            view.Write(16, DateTime.UtcNow.Ticks);
        }

        public void Clear() { view.Write(16, 0L); }

        // Null when Deskside hasn't sent a frame in the last second.
        public IntPtr Latest(out int width, out int height)
        {
            width = view.ReadInt32(0); height = view.ReadInt32(4); int slot = view.ReadInt32(8);
            long age = DateTime.UtcNow.Ticks - view.ReadInt64(16);
            bool good = age < 10000000 && width > 0 && height > 0 && (long)width * height * 4 <= MaxFrame && slot >= 0 && slot < 3;
            return good ? at + Header + slot * MaxFrame : IntPtr.Zero;
        }

        public void Dispose() { view.Dispose(); file.Dispose(); }
    }
}
