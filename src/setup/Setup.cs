// Installs Deskside for the current Windows user, and removes it again. No admin rights, no downloads.
//   Deskside-Setup-<version>.exe [/quiet] [/desktop]          install or update
//     /update skips if this version or a newer one is there already; /reopen [/minimized or /background] opens Deskside afterwards
//   Uninstall.exe /uninstall [/quiet] [/settings]  remove (/settings also deletes saved filters, looks and backgrounds)
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;

[assembly: AssemblyTitle("Deskside Setup")]
[assembly: AssemblyProduct("Deskside")]

namespace Deskside
{
    static class Installer
    {
        const string Entry = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\Deskside";
        // The program goes last: its version says whether everything before it was replaced.
        static readonly string[] payload = { "DesksideCamera.dll", "Deskside.exe" };
        public static readonly string Folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "Deskside");
        public static string App { get { return Path.Combine(Folder, "Deskside.exe"); } }
        public static string Version { get { return Assembly.GetExecutingAssembly().GetName().Version.ToString(3); } }
        static string StartLink { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "Deskside.lnk"); } }
        static string DesktopLink { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "Deskside.lnk"); } }

        // One at a time: closing Deskside can start a waiting update while someone runs this by hand.
        public static void Install(bool desktop, bool onlyNewer = false)
        {
            using (var turn = new System.Threading.Mutex(false, @"Local\DesksideSetup"))
            {
                try { if (!turn.WaitOne(30000)) throw new IOException("Another Deskside installer is still running."); }
                catch (System.Threading.AbandonedMutexException) { }
                try
                {
                    if (onlyNewer && File.Exists(App) && AssemblyName.GetAssemblyName(App).Version >= Assembly.GetExecutingAssembly().GetName().Version) return;
                    Put(desktop);
                }
                finally { turn.ReleaseMutex(); }
            }
        }

        public static void Open(string with) { Process.Start(new ProcessStartInfo(App, with) { WorkingDirectory = Folder, UseShellExecute = false }); }

        static void Put(bool desktop)
        {
            CloseApp();
            Directory.CreateDirectory(Folder);
            foreach (string name in payload)
            {
                // Write beside the old file first, so a failure never leaves half a program.
                string target = Path.Combine(Folder, name), fresh = target + ".new";
                using (var from = Assembly.GetExecutingAssembly().GetManifestResourceStream(name)) using (var to = File.Create(fresh)) from.CopyTo(to);
                if (File.Exists(target)) File.Delete(target);
                File.Move(fresh, target);
            }
            string remover = Path.Combine(Folder, "Uninstall.exe"), me = Assembly.GetExecutingAssembly().Location;
            if (!string.Equals(me, remover, StringComparison.OrdinalIgnoreCase)) File.Copy(me, remover, true);
            Link(StartLink);
            if (desktop) Link(DesktopLink);
            using (var k = Registry.CurrentUser.CreateSubKey(Entry))
            {
                k.SetValue("DisplayName", "Deskside"); k.SetValue("DisplayVersion", Version); k.SetValue("Publisher", "Deskside"); k.SetValue("DisplayIcon", App); k.SetValue("InstallLocation", Folder);
                k.SetValue("UninstallString", "\"" + remover + "\" /uninstall"); k.SetValue("QuietUninstallString", "\"" + remover + "\" /uninstall /quiet");
                k.SetValue("EstimatedSize", (int)(new DirectoryInfo(Folder).GetFiles().Sum(f => f.Length) / 1024), RegistryValueKind.DWord);
                k.SetValue("NoModify", 1, RegistryValueKind.DWord); k.SetValue("NoRepair", 1, RegistryValueKind.DWord);
            }
        }

        // Only ever deletes files Deskside put there, never a whole folder.
        public static void Remove(bool settings)
        {
            CloseApp();
            CameraSetup.TurnOff();
            foreach (string link in new[] { StartLink, DesktopLink }) if (File.Exists(link)) File.Delete(link);
            // The user's own backgrounds are copies that Deskside made.
            string own = Path.Combine(Folder, "backgrounds"); var copies = settings && Directory.Exists(own) ? Directory.GetFiles(own).Select(f => Path.Combine("backgrounds", Path.GetFileName(f))) : new string[0];
            foreach (string name in payload.Concat(new[] { "Uninstall.exe" }).Concat(settings ? new[] { "deskside-settings.json", "deskside-settings.json.unreadable" } : new string[0]).Concat(copies))
            {
                string f = Path.Combine(Folder, name);
                for (int i = 0; File.Exists(f); i++)
                {
                    // The first copy of the uninstaller may need a moment to exit.
                    try { File.Delete(f); }
                    catch (UnauthorizedAccessException) { if (i == 20) throw; System.Threading.Thread.Sleep(250); }
                    catch (IOException) { if (i == 20) throw; System.Threading.Thread.Sleep(250); }
                }
            }
            foreach (string d in new[] { own, Folder, Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".deskside") })
                if (Directory.Exists(d) && !Directory.EnumerateFileSystemEntries(d).Any()) Directory.Delete(d);
            Registry.CurrentUser.DeleteSubKeyTree(Entry, false);
        }

        static void CloseApp()
        {
            foreach (var p in Process.GetProcessesByName("Deskside"))
            {
                string path;
                try { path = p.MainModule.FileName; } catch (System.ComponentModel.Win32Exception) { continue; } catch (InvalidOperationException) { continue; }
                if (!string.Equals(path, App, StringComparison.OrdinalIgnoreCase)) continue;
                // Since 1.4.4 closing the window only hides it, so those are asked to quit.
                try { if (!Running.Ask(Folder, "quit")) p.CloseMainWindow(); } catch (InvalidOperationException) { continue; }   // it closed by itself
                if (!p.WaitForExit(6000)) throw new IOException("Deskside is still open. Close it, then try again.");
            }
        }

        static void Link(string file)
        {
            Type type = Type.GetTypeFromProgID("WScript.Shell"); object shell = Activator.CreateInstance(type);
            object link = type.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { file });
            foreach (var p in new[] { new[] { "TargetPath", App }, new[] { "WorkingDirectory", Folder }, new[] { "Description", "Camera, sound and device controls" } })
                link.GetType().InvokeMember(p[0], BindingFlags.SetProperty, null, link, new object[] { p[1] });
            link.GetType().InvokeMember("Save", BindingFlags.InvokeMethod, null, link, null);
        }

        // Programs started from inside a Store-style app get private copies of these folders, so nothing would show up in Windows.
        [DllImport("kernel32.dll")] static extern int GetCurrentPackageFullName(ref int length, IntPtr name);
        public static bool Boxed { get { int n = 0; return GetCurrentPackageFullName(ref n, IntPtr.Zero) != 15700; } }
    }

    class SetupWindow : Window
    {
        readonly StackPanel body = new StackPanel { Margin = new Thickness(32, 28, 32, 28) };

        public SetupWindow(bool removing)
        {
            Title = removing ? "Remove Deskside" : "Deskside Setup"; Width = 500; SizeToContent = SizeToContent.Height; ResizeMode = ResizeMode.CanMinimize;
            WindowStartupLocation = WindowStartupLocation.CenterScreen; FontFamily = new FontFamily("Segoe UI Variable Text, Segoe UI"); FontSize = 14;
            SetResourceReference(BackgroundProperty, "Ground"); Look.Frame(this); Content = body;
            if (removing) AskRemove(); else AskInstall();
        }

        void Fill(string title, string text, UIElement option, params Button[] buttons)
        {
            body.Children.Clear();
            var t = new TextBlock { Text = title }; t.SetResourceReference(StyleProperty, "Title"); body.Children.Add(t);
            body.Children.Add(new TextBlock { Text = text, Margin = new Thickness(0, 8, 0, 18), LineHeight = 21 });
            if (option != null) body.Children.Add(option);
            var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, option == null ? 0 : 20, 0, 0) };
            foreach (var b in buttons) row.Children.Add(b);
            body.Children.Add(row);
            var credit = new TextBlock { Text = Look.Credit, FontSize = 12, Margin = new Thickness(0, 20, 0, 0) }; credit.SetResourceReference(TextBlock.ForegroundProperty, "QuietInk"); body.Children.Add(credit);
        }

        Button Make(string text, bool primary, Action click)
        {
            var b = new Button { Content = text, Margin = new Thickness(0, 0, 8, 0), IsDefault = primary };
            if (primary) b.SetResourceReference(StyleProperty, "Primary");
            b.Click += delegate
            {
                try { click(); }
                catch (Exception e)
                {
                    if (!(e is IOException || e is UnauthorizedAccessException || e is COMException || e is TargetInvocationException)) throw;
                    Fill("That didn't work", (e.InnerException ?? e).Message, null, Make("Try again", true, click), Make("Close", false, Close));
                }
            };
            return b;
        }

        void AskInstall()
        {
            bool update = File.Exists(Installer.App);
            string text = (update ? "This updates Deskside to version " + Installer.Version + Look.Stage + ". Your saved filters and looks stay as they are."
                : "Webcam controls, filters and effects, plus sound settings, in one place. It installs for your account only, so Windows won't ask for an admin password.")
                + (Installer.Boxed ? "\n\nThis was opened from inside another app, so Windows may hide the installed program. Close this, open the file from File Explorer and run it there." : "");
            var desktop = new CheckBox { Content = "Add a desktop shortcut", IsChecked = false };
            Fill(update ? "Update Deskside" : "Install Deskside", text, desktop,
                Make(update ? "Update" : "Install", true, delegate { Installer.Install(desktop.IsChecked == true); Done(); }), Make("Cancel", false, Close));
        }

        void Done()
        {
            Fill("Deskside is installed", "You'll find it in the Start menu. To remove it later, use Installed apps in Windows Settings.", null,
                Make("Open Deskside", true, delegate { Process.Start(new ProcessStartInfo(Installer.App) { WorkingDirectory = Installer.Folder }); Close(); }), Make("Close", false, Close));
        }

        void AskRemove()
        {
            var settings = new CheckBox { Content = "Also delete my saved filters, looks and backgrounds", IsChecked = false };
            Fill("Remove Deskside?", "This removes the app, its shortcuts and Deskside Camera from other apps.", settings,
                Make("Remove", true, delegate { Installer.Remove(settings.IsChecked == true); Fill("Deskside is removed", settings.IsChecked == true ? "Your saved filters, looks and backgrounds were deleted too." : "Your saved filters, looks and backgrounds were kept in case you install it again.", null, Make("Close", true, Close)); }),
                Make("Cancel", false, Close));
        }
    }

    static class SetupProgram
    {
        [STAThread]
        static int Main(string[] args)
        {
            Func<string, bool> has = name => args.Any(a => string.Equals(a, name, StringComparison.OrdinalIgnoreCase));
            bool removing = has("/uninstall"), quiet = has("/quiet");
            string me = Assembly.GetExecutingAssembly().Location;
            if (removing && string.Equals(Path.GetDirectoryName(me), Installer.Folder, StringComparison.OrdinalIgnoreCase))
            {
                // A running program can't delete itself, so carry on from a copy in the temporary folder.
                string copy = Path.Combine(Path.GetTempPath(), "Deskside-uninstall.exe");
                File.Copy(me, copy, true);
                var p = Process.Start(new ProcessStartInfo(copy, string.Join(" ", args)) { UseShellExecute = false, WorkingDirectory = Path.GetTempPath() });
                return p == null ? 1 : 0;
            }
            if (quiet)
            {
                int result = 0;
                try { if (removing) Installer.Remove(has("/settings")); else Installer.Install(has("/desktop"), has("/update")); }
                catch (Exception e) { File.WriteAllText(Path.Combine(Path.GetTempPath(), "Deskside-setup-error.txt"), e.ToString()); result = 1; }
                // Even after a failed update, put back what was open.
                if (!removing && has("/reopen") && File.Exists(Installer.App)) Installer.Open(has("/background") ? "--background" : has("/minimized") ? "--minimized" : "");
                return result;
            }
            var app = new Application(); Look.Load(app);
            return app.Run(new SetupWindow(removing));
        }
    }
}
