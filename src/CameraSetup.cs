// Adds "Deskside Camera" to the camera list of other apps, for this Windows user only, and removes it again.
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using Microsoft.Win32;

namespace Deskside
{
    static class CameraSetup
    {
        const string Class = @"Software\Classes\CLSID\{" + CameraIdentity.Clsid + "}";
        const string Listing = @"Software\Classes\CLSID\{860BB310-5D01-11D0-BD3B-00A0C911CE86}\Instance\{" + CameraIdentity.Clsid + "}";
        static readonly RegistryView[] views = { RegistryView.Registry64, RegistryView.Registry32 };   // 64-bit and 32-bit apps
        static string Folder { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".deskside"); } }

        // The full path matters: Discord restricts where it loads files from, and Windows then refuses a bare "mscoree.dll" (error 0x80070057).
        // 32-bit apps are sent to their own copy of this folder by Windows.
        static string Loader { get { return Path.Combine(Environment.SystemDirectory, "mscoree.dll"); } }

        static bool UsesLoader(RegistryView view)
        {
            using (var root = RegistryKey.OpenBaseKey(RegistryHive.CurrentUser, view))
            using (var k = root.OpenSubKey(Class + @"\InprocServer32")) return k != null && string.Equals(k.GetValue(null) as string, Loader, StringComparison.OrdinalIgnoreCase);
        }

        static string InstalledFile()
        {
            using (var root = RegistryKey.OpenBaseKey(RegistryHive.CurrentUser, RegistryView.Registry64))
            using (var k = root.OpenSubKey(Class + @"\InprocServer32"))
            {
                string url = k == null ? null : k.GetValue("CodeBase") as string;
                return url == null ? null : new Uri(url).LocalPath;
            }
        }

        public static bool IsOn { get { string f = InstalledFile(); return f != null && File.Exists(f); } }

        // Apps keep the file open while they run, so each version gets its own name instead of replacing it.
        static string Target(byte[] content)
        {
            using (var sha = SHA256.Create()) return Path.Combine(Folder, "DesksideCamera-" + BitConverter.ToString(sha.ComputeHash(content), 0, 4).Replace("-", "") + ".dll");
        }

        static byte[] Content() { return File.ReadAllBytes(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "DesksideCamera.dll")); }

        public static void TurnOn()
        {
            byte[] content = Content(); string file = Target(content);
            Directory.CreateDirectory(Folder);
            if (!File.Exists(file)) File.WriteAllBytes(file, content);
            string assembly = AssemblyName.GetAssemblyName(file).FullName, id = "{" + CameraIdentity.Clsid + "}";
            foreach (var view in views)
                using (var root = RegistryKey.OpenBaseKey(RegistryHive.CurrentUser, view))
                {
                    using (var k = root.CreateSubKey(Class)) k.SetValue(null, CameraIdentity.Name);
                    using (var k = root.CreateSubKey(Class + @"\InprocServer32"))
                    {
                        k.SetValue(null, Loader); k.SetValue("ThreadingModel", "Both"); k.SetValue("Class", "Deskside.CameraFilter");
                        k.SetValue("Assembly", assembly); k.SetValue("RuntimeVersion", "v4.0.30319"); k.SetValue("CodeBase", new Uri(file).AbsoluteUri);
                    }
                    using (var k = root.CreateSubKey(Listing)) { k.SetValue("CLSID", id); k.SetValue("FriendlyName", CameraIdentity.Name); }
                }
            RemoveFiles(file);
        }

        public static void TurnOff()
        {
            foreach (var view in views)
                using (var root = RegistryKey.OpenBaseKey(RegistryHive.CurrentUser, view)) { root.DeleteSubKeyTree(Listing, false); root.DeleteSubKeyTree(Class, false); }
            RemoveFiles(null);
        }

        // Moves an existing setup to this version after an update.
        public static void Refresh()
        {
            string now = InstalledFile();
            if (now != null && (!string.Equals(now, Target(Content()), StringComparison.OrdinalIgnoreCase) || !views.All(UsesLoader))) TurnOn();
        }

        static void RemoveFiles(string keep)
        {
            if (!Directory.Exists(Folder)) return;
            foreach (string f in Directory.GetFiles(Folder, "DesksideCamera-*.dll").Where(f => f != keep))
                try { File.Delete(f); } catch (IOException) { } catch (UnauthorizedAccessException) { }   // still open in an app; removed next time
        }
    }
}
