// Version, colours and control styles, shared by the app and its installer.
using System;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;

// The one place the version is set. The app, the installer and the installer's file name all use it.
// GitHub replaces the third number with a new one for every push, so only change the first two.
[assembly: AssemblyVersion("1.5.0.0")]

namespace Deskside
{
    // One look: black, with an icy blue for whatever is on. It doesn't follow the light or dark setting in Windows.
    static class Look
    {
        public const string Credit = "Made by Claude, prompted by Hegro";

        // A trial copy built by hand says so.
#if BETA
        public const string Stage = " beta";
#else
        public const string Stage = "";
#endif

        public static void Load(Application app)
        {
            using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("Theme.xaml")) app.Resources.MergedDictionaries.Add((ResourceDictionary)XamlReader.Load(s));
        }

        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr window, int what, ref int value, int size);

        // Black title bar. Windows 10 only knows the first of these and ignores the rest.
        public static void Frame(Window window)
        {
            window.SourceInitialized += delegate
            {
                IntPtr h = new WindowInteropHelper(window).Handle;
                Set(h, 20, 1);          // dark buttons
                Set(h, 35, 0x000000);   // bar
                Set(h, 34, PlainEdge);   // edge, blue-green-red
                Set(h, 36, 0xF8F6F4);   // title
            };
        }

        // The thin line Windows draws round the window. Windows 11 only; blue-green-red.
        public static void Edge(Window window, int colour) { IntPtr h = new WindowInteropHelper(window).Handle; if (h != IntPtr.Zero) Set(h, 34, colour); }
        public const int PlainEdge = 0x2E2723;

        static void Set(IntPtr window, int what, int value) { DwmSetWindowAttribute(window, what, ref value, 4); }
    }
}
