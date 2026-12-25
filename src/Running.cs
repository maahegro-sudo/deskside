// Lets a second start, or the installer, talk to a Deskside that is already running. Compiled into both programs.
using System;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading;

namespace Deskside
{
    static class Running
    {
        [DllImport("user32.dll")] static extern bool AllowSetForegroundWindow(int process);

        // Each installed folder has its own signals, so a copy somewhere else is left alone.
        static string Name(string folder, string what)
        {
            using (var sha = SHA256.Create()) return @"Local\Deskside-" + what + "-" + BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(folder.TrimEnd('\\').ToLowerInvariant())), 0, 6).Replace("-", "");
        }

        // False if nothing is listening. "show" opens its window and "quit" closes it for good.
        public static bool Ask(string folder, string what)
        {
            EventWaitHandle signal; if (!EventWaitHandle.TryOpenExisting(Name(folder, what), out signal)) return false;
            AllowSetForegroundWindow(-1);
            using (signal) signal.Set(); return true;
        }

        public static IDisposable Listen(string folder, string what, Action answer)
        {
            var signal = new EventWaitHandle(false, EventResetMode.AutoReset, Name(folder, what));
            ThreadPool.RegisterWaitForSingleObject(signal, delegate { answer(); }, null, -1, false);
            return signal;
        }
    }
}
