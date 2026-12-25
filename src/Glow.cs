// A soft light round the inside of the window that slowly comes and goes.
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace Deskside
{
    class Glow : Grid
    {
        const double Deep = 26, Slowest = 1.5;   // how far in it reaches, and seconds from dim to bright
        static readonly Color light = Color.FromRgb(0x7C, 0xC4, 0xFF);
        readonly DispatcherTimer edge = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(66) }; Window window;
        public bool On { get { return Visibility == Visibility.Visible; } }

        public Glow()
        {
            IsHitTestVisible = false; Visibility = Visibility.Collapsed; System.Windows.Automation.AutomationProperties.SetName(this, "An update is ready");
            Side(HorizontalAlignment.Left, VerticalAlignment.Stretch, new Point(0, 0), new Point(1, 0)); Side(HorizontalAlignment.Right, VerticalAlignment.Stretch, new Point(1, 0), new Point(0, 0));
            Side(HorizontalAlignment.Stretch, VerticalAlignment.Top, new Point(0, 0), new Point(0, 1)); Side(HorizontalAlignment.Stretch, VerticalAlignment.Bottom, new Point(0, 1), new Point(0, 0));
            Children.Add(new Border { BorderThickness = new Thickness(2), BorderBrush = new SolidColorBrush(light) });
            // The window's own outline keeps the same beat, and rests while the window can't be seen.
            edge.Tick += delegate { if (window != null && window.IsVisible && window.WindowState != WindowState.Minimized) { double k = 0.25 + 0.75 * (Opacity - Least) / (1 - Least); Look.Edge(window, Mix(light.B, 0x2E, k) << 16 | Mix(light.G, 0x27, k) << 8 | Mix(light.R, 0x23, k)); } };
        }
        const double Least = 0.18;
        static int Mix(int a, int b, double k) { return (int)(b + (a - b) * Math.Max(0, Math.Min(1, k))); }

        void Side(HorizontalAlignment across, VerticalAlignment down, Point from, Point to)
        {
            var fade = new GradientStopCollection { new GradientStop(Color.FromArgb(150, light.R, light.G, light.B), 0), new GradientStop(Color.FromArgb(46, light.R, light.G, light.B), 0.4), new GradientStop(Color.FromArgb(0, light.R, light.G, light.B), 1) };
            var side = new System.Windows.Shapes.Rectangle { HorizontalAlignment = across, VerticalAlignment = down, Fill = new LinearGradientBrush(fade, from, to) }; if (across != HorizontalAlignment.Stretch) side.Width = Deep; else side.Height = Deep; Children.Add(side);
        }

        public void Start(Window on)
        {
            if (On) return; window = on; Visibility = Visibility.Visible;
            // Anyone who has turned animations off in Windows gets a steady light.
            if (!SystemParameters.ClientAreaAnimation) { Opacity = 1; Look.Edge(on, light.B << 16 | light.G << 8 | light.R); return; }
            var pulse = new DoubleAnimation(Least, 1, TimeSpan.FromSeconds(Slowest)) { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever, EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut } }; Timeline.SetDesiredFrameRate(pulse, 24);
            BeginAnimation(OpacityProperty, pulse); edge.Start();
        }
        public void Stop() { edge.Stop(); BeginAnimation(OpacityProperty, null); Visibility = Visibility.Collapsed; if (window != null) Look.Edge(window, Look.PlainEdge); }
    }
}
