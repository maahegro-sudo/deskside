// Adds "Deskside Camera" to the camera list of other apps, for this Windows user only, and removes it again.
using System;
using System.Collections.Generic;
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
        static string ClassOf(int entry) { return @"Software\Classes\CLSID\{" + CameraIdentity.All[entry] + "}"; }
        static string ListingOf(int entry) { return @"Software\Classes\CLSID\{860BB310-5D01-11D0-BD3B-00A0C911CE86}\Instance\{" + CameraIdentity.All[entry] + "}"; }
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
            Add(0, CameraIdentity.Name, null, file);
            for (int i = 1; i < CameraIdentity.All.Length; i++) { string name, id = Webcam(i, out name); if (id != null) Add(i, name, id, file); }   // keep the others in step
            RemoveFiles(file);
        }

        static void Add(int entry, string name, string webcam, string file)
        {
            string assembly = AssemblyName.GetAssemblyName(file).FullName;
            foreach (var view in views)
                using (var root = RegistryKey.OpenBaseKey(RegistryHive.CurrentUser, view))
                {
                    using (var k = root.CreateSubKey(ClassOf(entry))) { k.SetValue(null, name); if (webcam != null) k.SetValue("Webcam", webcam); }
                    using (var k = root.CreateSubKey(ClassOf(entry) + @"\InprocServer32"))
                    {
                        k.SetValue(null, Loader); k.SetValue("ThreadingModel", "Both"); k.SetValue("Class", "Deskside.CameraFilter" + (entry == 0 ? "" : entry.ToString()));
                        k.SetValue("Assembly", assembly); k.SetValue("RuntimeVersion", "v4.0.30319"); k.SetValue("CodeBase", new Uri(file).AbsoluteUri);
                    }
                    using (var k = root.CreateSubKey(ListingOf(entry))) { k.SetValue("CLSID", "{" + CameraIdentity.All[entry] + "}"); k.SetValue("FriendlyName", name); }
                }
        }

        static void Remove(int entry)
        {
            foreach (var view in views)
                using (var root = RegistryKey.OpenBaseKey(RegistryHive.CurrentUser, view)) { root.DeleteSubKeyTree(ListingOf(entry), false); root.DeleteSubKeyTree(ClassOf(entry), false); }
        }

        // The webcam an entry stands for, or null.
        static string Webcam(int entry, out string name)
        {
            using (var root = RegistryKey.OpenBaseKey(RegistryHive.CurrentUser, RegistryView.Registry64))
            using (var k = root.OpenSubKey(ClassOf(entry))) { name = k == null ? null : k.GetValue(null) as string; return k == null ? null : k.GetValue("Webcam") as string; }
        }

        // With several webcams, gives each its own entry in other apps. They keep their entry, so an app's choice stays right.
        // Takes ids and names; returns which entry each id has.
        public static Dictionary<string, int> Share(IList<KeyValuePair<string, string>> webcams)
        {
            var has = new Dictionary<string, int>(); string now = InstalledFile(); if (now == null || !File.Exists(now)) return has;
            var wanted = webcams.Count > 1 ? webcams.Take(CameraIdentity.All.Length - 1).ToList() : new List<KeyValuePair<string, string>>(); var free = new List<int>(); string name;
            for (int i = 1; i < CameraIdentity.All.Length; i++) { string id = Webcam(i, out name); if (id != null && wanted.Any(c => c.Key == id) && !has.ContainsKey(id)) has[id] = i; else { free.Add(i); if (id != null) Remove(i); } }
            // Those that already have an entry keep its name too; two of the same model get a number.
            var used = new List<string>();
            foreach (var cam in wanted.Where(c => has.ContainsKey(c.Key)).ToList())
            {
                Webcam(has[cam.Key], out name); if (name != null && name.StartsWith(Label(cam.Value)) && !used.Contains(name)) used.Add(name); else { Remove(has[cam.Key]); free.Add(has[cam.Key]); has.Remove(cam.Key); }
            }
            foreach (var cam in wanted.Where(c => !has.ContainsKey(c.Key)))
            {
                string label = Label(cam.Value); for (int n = 2; used.Contains(label); n++) label = Label(cam.Value) + " " + n; used.Add(label);
                has[cam.Key] = free[0]; free.RemoveAt(0); Add(has[cam.Key], label, cam.Key, now);
            }
            return has;
        }

        static string Label(string webcam) { return "Deskside - " + webcam.Replace(":", ""); }

        public static void TurnOff()
        {
            for (int i = 0; i < CameraIdentity.All.Length; i++) Remove(i);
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
