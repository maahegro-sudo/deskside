// Window, pages and saved settings.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Input = System.Windows.Input;

[assembly: AssemblyTitle("Deskside")]
[assembly: AssemblyProduct("Deskside")]

namespace Deskside
{
    // Everything set for a camera, kept under a name. What's missing is left alone, as in the saved looks from before 1.5.11.
    class Profile
    {
        public Dictionary<string, object> Controls; public Tune Tune; public Filter Filter; public Framing Framing; public VideoMode Quality;
        public List<string> Effects; public string Background;   // empty for none
        public bool? Mirror, FollowFace, LockZoom, Gestures; public Dictionary<string, string> GestureEffects;

        // One of its own, so later changes to the camera don't reach what's saved.
        public Profile Copy() { var j = new JavaScriptSerializer(); return j.Deserialize<Profile>(j.Serialize(this)); }
        public static Profile From(Dictionary<string, object> look) { return new Profile { Controls = look.Where(p => !p.Key.StartsWith("tune.")).ToDictionary(p => p.Key, p => p.Value), Tune = MainWindow.LookTune(look) }; }

        // A few words on what's in it.
        public string About()
        {
            var all = new List<string>(); if (!string.IsNullOrEmpty(Background)) all.Add(Background.StartsWith("mine:") ? "your own background" : Background.ToLowerInvariant() + " background");
            if (Filter != null && !Filter.Same(new Filter())) { string name = Filter.Ready.Where(p => p.Value.Same(Filter)).Select(p => p.Key).FirstOrDefault(); all.Add(name == null ? "your own filter" : name.ToLowerInvariant() + " filter"); }
            if (Effects != null && Effects.Count > 0) all.Add(Effects.Count == 1 ? Effects[0].ToLowerInvariant() : Effects.Count + " effects"); if (FollowFace == true) all.Add("follows your face"); if (Quality != null) all.Add(Quality.Height == 2160 ? "4K" : Quality.Height + "p");
            string text = all.Count == 0 ? "camera settings" : string.Join(", ", all); return char.ToUpperInvariant(text[0]) + text.Substring(1);
        }
    }

    // Everything is kept in one readable file next to the program.
    class Settings
    {
        public bool MuteShortcut, EffectShortcuts;
        public Dictionary<string, int> Hotkeys = new Dictionary<string, int>();   // the user's own, per special effect
        public List<string> Effects = new List<string>();   // lasting effects left on
        public bool Gestures = true;   // hand gestures play special effects
        public Dictionary<string, string> GestureEffects = new Dictionary<string, string>();   // the user's own, per gesture; empty for nothing
        public string Plays(Gestures.Kind g) { string own; return !GestureEffects.TryGetValue(g.Key, out own) || own == null || own != "" && Array.IndexOf(EffectEngine.Bursts, own) < 0 ? g.Effect : own; }
        public Dictionary<Gesture, string> Playing() { return Gestures ? Deskside.Gestures.All.Where(g => Plays(g) != "").ToDictionary(g => g.Is, g => Plays(g)) : null; }
        public Dictionary<string, Dictionary<string, Profile>> Profiles = new Dictionary<string, Dictionary<string, Profile>>();   // per camera, by name
        // Only from versions before 1.5.11: camera id -> look name -> control -> [value, auto]
        public Dictionary<string, Dictionary<string, Dictionary<string, object>>> Looks = new Dictionary<string, Dictionary<string, Dictionary<string, object>>>();

        public Dictionary<string, Filter> Filters = new Dictionary<string, Filter>();   // the user's own, by name
        public Dictionary<string, Filter> Using = new Dictionary<string, Filter>();     // last filter per camera
        public bool Mirror, FollowFace, Compact;
        public bool Remember = true;   // open with the camera settings last used
        public Dictionary<string, Dictionary<string, object>> Controls = new Dictionary<string, Dictionary<string, object>>();   // the webcam's own settings, per camera
        public bool LockZoom = true;   // keep the zoom while following, even when the face is lost
        public bool KeepRunning = true, ToldHidden;   // closing the window leaves it running by the clock
        public string Seen;            // the version whose changes were last shown
        public string Last;            // the page that was open
        public bool AutoUpdate = true; public string UpdateTried;   // the last version it tried to install by itself
        public bool ResumeCamera = true;   // turn the preview back on after an update that interrupted it
        public string Resume;          // the preview to turn back on after an update: when it closed, from which version, and the page of the camera
        public double[] FullSize, CompactSize;   // width and height the window was left at in each mode
        public Dictionary<string, string> Picked = new Dictionary<string, string>();   // the open tab, the part shown under each tab, and which device lists are folded
        public List<string> Closed = new List<string>();   // the same from versions before 1.5
        public Dictionary<string, VideoMode> Quality = new Dictionary<string, VideoMode>();   // per camera
        public Dictionary<string, Tune> Tunes = new Dictionary<string, Tune>();                // the advanced settings, per camera
        public Dictionary<string, string> Backgrounds = new Dictionary<string, string>();      // what shows behind the person, per camera
        public string LastBackground;  // what comes back when it's turned on again
        public Dictionary<string, Framing> Framings = new Dictionary<string, Framing>();       // per camera

        static string FilePath { get { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "deskside-settings.json"); } }

        public static Settings Load(out string problem)
        {
            problem = null;
            if (!File.Exists(FilePath)) return new Settings { Seen = Update.Current.ToString() };   // nothing is new to someone who just started
            try
            {
                var s = new JavaScriptSerializer().Deserialize<Settings>(File.ReadAllText(FilePath)) ?? new Settings();
                s.MoveLooks(); if (!s.Remember) s.Forget();
                return s;
            }
            catch (Exception e)
            {
                // Keep the unreadable file so nothing saved is lost.
                string kept = FilePath + ".unreadable";
                try { File.Copy(FilePath, kept, true); } catch (IOException) { }
                problem = "Your saved settings couldn't be read, so Deskside started fresh. The old file is kept as " + Path.GetFileName(kept) + ". (" + e.Message + ")";
                return new Settings();
            }
        }

        // Saved looks became profiles.
        internal void MoveLooks()
        {
            foreach (var cam in Looks) foreach (var look in cam.Value) { Dictionary<string, Profile> here; if (!Profiles.TryGetValue(cam.Key, out here)) Profiles[cam.Key] = here = new Dictionary<string, Profile>(); if (!here.ContainsKey(look.Key)) here[look.Key] = Profile.From(look.Value); }
            Looks.Clear();
        }

        // Back to the defaults for the camera. Saved filters, profiles, shortcuts and the window stay.
        void Forget() { Using.Clear(); Framings.Clear(); Tunes.Clear(); Quality.Clear(); Effects.Clear(); Controls.Clear(); Backgrounds.Clear(); Mirror = FollowFace = false; LockZoom = true; }

        // Written beside the old file first, so being cut off halfway can't lose what was saved.
        public void Save()
        {
            string fresh = FilePath + ".new"; File.WriteAllText(fresh, new JavaScriptSerializer().Serialize(this));
            if (File.Exists(FilePath)) File.Replace(fresh, FilePath, null); else File.Move(fresh, FilePath);
        }
    }

    class MainWindow : Window
    {
        [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr h, int id, int modifiers, int key);
        [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr h, int id);

        readonly Settings settings;
        readonly ListBox nav = new ListBox();
        readonly List<Action> categories = new List<Action>();   // refresh each category heading
        readonly StackPanel page = new StackPanel { MaxWidth = 760, Margin = new Thickness(36, 30, 36, 36) };
        readonly ScrollViewer scroller = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false };
        readonly TextBlock notice = new TextBlock();
        readonly Border noticeBar;
        readonly DispatcherTimer fast = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(60) };
        readonly DispatcherTimer slow = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        readonly DispatcherTimer rescan = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(900) };

        readonly DispatcherTimer saveSoon = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(600) };

        List<Camera> cameras = new List<Camera>();
        List<AudioDevice> audio = new List<AudioDevice>();
        List<InputDevice> inputs = new List<InputDevice>();
        readonly Dictionary<string, TextBlock> navStatus = new Dictionary<string, TextBlock>();
        string selected, audioSignature;
        bool inputsLoading, filling;
        Action onFast, onSlow, onLeave;
        CameraPreview live; string liveId;

        // A camera page set aside while its camera keeps running.
        class Aside { public string Id; public List<UIElement> Parts; public Action Slow, Leave; }
        Aside aside; FramePipe pipe;

        // Compact mode shows either the device list or one page.
        readonly Grid grid = new Grid(), stage = new Grid(), bar = new Grid();
        readonly TextBlock barTitle = Text("", "Section"), barSub = Text("", "Quiet");

        // The picture always stays in view, and the tabs show one short part at a time. Normal mode keeps the everyday controls under the picture, compact mode on the Preview tab.
        static readonly string[][] deskNames = {
            new[] { "Preview", "\uE714", "Drag the picture to move it, scroll over it to zoom." },
            new[] { "Filters", "\uE790", "They also show in Discord, OBS and other apps." }, new[] { "Adjust", "\uE9E9", "Fine-tune the picture, then save it as your own filter." },
            new[] { "Background", "\uE91B", "Hides your room. It shows in your other apps too." },
            new[] { "Effects", "\uE945", "Tap to play one. Right-click it to set a hotkey." }, new[] { "Keep on", "\uE76E", "Mix as many as you like. Worn ones follow your head." },
            new[] { "Gestures", "\uE8E1", "Make one with your hand and its effect plays." },
            new[] { "Camera", "\uE722", "The webcam's own settings, for every app." },
            new[] { "Advanced", "\uE9F5", "Extra fixes that work with any webcam." },
            new[] { "Profiles", "\uE728", "Save how it's set now, and switch back in one click." } };
        readonly Dictionary<string, Button> deskTabs = new Dictionary<string, Button>(); readonly Grid deskRow = new Grid();
        readonly StackPanel screen = new StackPanel(); readonly Border dockHost = new Border(), panelBack = new Border { CornerRadius = new CornerRadius(14), BorderThickness = new Thickness(1) };
        readonly TextBlock deskHint = Text("", "Quiet"); readonly WrapPanel subs = new WrapPanel(); Button power;
        internal static bool Wide;   // normal mode, for the parts that lay themselves out
        // Longer names get more room.
        GridLength TabWidth(string name) { return new GridLength(TabText(name) + 4, GridUnitType.Star); }
        readonly Dictionary<string, double> tabText = new Dictionary<string, double>();
        double TabText(string name)
        {
            double w; if (tabText.TryGetValue(name, out w)) return w; var t = new TextBlock { Text = name, FontFamily = FontFamily, FontSize = 10, Style = null }; t.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity)); return tabText[name] = t.DesiredSize.Width;
        }
        // The names get a little smaller in a narrow window, so none is cut off.
        void FitTabs()
        {
            var shown = deskTabs.Where(t => t.Value.Visibility == Visibility.Visible).ToList(); if (deskRow.ActualWidth <= 0 || shown.Count == 0) return;
            double size = Math.Max(9, Math.Min(compact ? 10 : 11, Math.Floor((deskRow.ActualWidth - shown.Count * 3) / shown.Sum(t => TabText(t.Key)) * 20) / 2)); foreach (var t in shown) ((TextBlock)((StackPanel)t.Value.Content).Children[1]).FontSize = size;
        }
        List<string> TabsHere() { return deskTabs.Keys.Where(t => compact || t != "Preview").ToList(); }

        // Where something shows: a tab, "tab/part", several with | between, or "-" for nowhere.
        static readonly DependencyProperty SpotProperty = DependencyProperty.RegisterAttached("Spot", typeof(string), typeof(MainWindow));
        static T At<T>(T what, string where) where T : FrameworkElement { what.SetValue(SpotProperty, where); return what; }
        static string Spot(DependencyObject what) { return (string)what.GetValue(SpotProperty); }
        string spot;

        // The categories in one place, as a row of buttons.
        class Strip : WrapPanel
        {
            public List<string> Names = new List<string>(); public List<Action> Shows = new List<Action>(); public Dictionary<string, Func<int>> Used = new Dictionary<string, Func<int>>();
            public Border Halves; public Button Year, Season; public bool Stay;   // the switch above it, and whether picking keeps the page where it is
        }
        // A switch that screen readers and voice control can use as well. The usual one only changes its look for them, without telling the app.
        class Toggle : CheckBox
        {
            public Toggle() { SetResourceReference(StyleProperty, typeof(CheckBox)); }
            void Press() { if (IsEnabled) OnClick(); }
            protected override System.Windows.Automation.Peers.AutomationPeer OnCreateAutomationPeer() { return new Peer(this); }
            class Peer : System.Windows.Automation.Peers.CheckBoxAutomationPeer, System.Windows.Automation.Provider.IToggleProvider
            {
                readonly Toggle of; public Peer(Toggle of) : base(of) { this.of = of; }
                void System.Windows.Automation.Provider.IToggleProvider.Toggle() { of.Press(); }
                ToggleState System.Windows.Automation.Provider.IToggleProvider.ToggleState { get { return of.IsChecked == true ? ToggleState.On : ToggleState.Off; } }
            }
        }
        // Even columns: two, or three for short names in compact mode.
        class Tiles : WrapPanel
        {
            public bool Short, Pictures;   // pictures are small enough for three everywhere
            protected override Size MeasureOverride(Size room)
            {
                ItemWidth = double.IsInfinity(room.Width) ? double.NaN : Math.Floor(room.Width / (Pictures || Short && !Wide ? 3 : 2));
                if (Short && !Pictures) foreach (var b in Inside(this).OfType<Button>()) b.Padding = new Thickness(5, 7, 5, 8);
                return base.MeasureOverride(room);
            }
        }
        static IEnumerable<FrameworkElement> Inside(DependencyObject top)
        {
            foreach (var each in LogicalTreeHelper.GetChildren(top).OfType<FrameworkElement>().ToList()) { yield return each; foreach (var deeper in Inside(each)) yield return deeper; }
        }

        readonly Button undo = Button("Undo", false, delegate { }), sizeButton = Button("Compact mode", false, delegate { });
        Button back, resetHere; Border sideBorder; Grid main;
        bool compact, browsing;
        Size fullSize = new Size(1200, 780), compactSize = new Size(430, 800);
        internal bool KeepSizes = true;
        UserControl pinned; StackPanel pinnedHome, dock; readonly StackPanel rolled = new StackPanel(); Action undoing;

        public MainWindow(Settings settings, string problem)
        {
            this.settings = settings; selected = settings.Last;
            Title = "Deskside"; Width = fullSize.Width; Height = fullSize.Height; ResizeMode = ResizeMode.CanResize; MinWidth = 960; MinHeight = 540;
            FontFamily = new FontFamily("Segoe UI Variable Text, Segoe UI"); FontSize = 14;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            SetResourceReference(BackgroundProperty, "Ground"); Look.Frame(this);

            var word = Text("Deskside", "Section"); word.FontSize = 18; word.VerticalAlignment = VerticalAlignment.Center;
            var lens = new Grid { Width = 22, Height = 22, Margin = new Thickness(0, 0, 10, 0) };
            var ring = new System.Windows.Shapes.Ellipse { StrokeThickness = 3 }; ring.SetResourceReference(System.Windows.Shapes.Shape.StrokeProperty, "Ink"); lens.Children.Add(ring);
            var iris = new System.Windows.Shapes.Ellipse { Margin = new Thickness(6) }; iris.SetResourceReference(System.Windows.Shapes.Shape.FillProperty, "Ice"); lens.Children.Add(iris);
            var name = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(20, 20, 16, 8) }; name.Children.Add(lens); name.Children.Add(word);
            var side = new DockPanel();
            DockPanel.SetDock(name, Dock.Top); side.Children.Add(name);
            var credit = Text(Look.Credit, "Quiet"); credit.FontSize = 12; credit.Margin = new Thickness(21, 10, 16, 14); DockPanel.SetDock(credit, Dock.Bottom); side.Children.Add(credit);
            sizeButton.Margin = new Thickness(12, 10, 12, 0); DockPanel.SetDock(sizeButton, Dock.Bottom); side.Children.Add(sizeButton);
            sizeButton.Click += delegate { SetCompact(!compact); settings.Compact = compact; Try(settings.Save); };
            side.Children.Add(nav);
            sideBorder = new Border { Child = side, BorderThickness = new Thickness(0, 0, 1, 0) };
            sideBorder.SetResourceReference(Border.BackgroundProperty, "Side"); sideBorder.SetResourceReference(Border.BorderBrushProperty, "Line");
            AutomationProperties.SetName(nav, "Devices"); Input.KeyboardNavigation.SetTabNavigation(nav, Input.KeyboardNavigationMode.Continue);

            var dismiss = new Button { Content = "Dismiss", Margin = new Thickness(12, 0, 0, 0) };
            var noticeRow = new DockPanel(); DockPanel.SetDock(dismiss, Dock.Right); DockPanel.SetDock(undo, Dock.Right); undo.Margin = new Thickness(12, 0, 0, 0);
            undo.Click += delegate { noticeBar.Visibility = Visibility.Collapsed; var u = undoing; undoing = null; if (u != null) Try(u); };
            notice.VerticalAlignment = VerticalAlignment.Center; AutomationProperties.SetLiveSetting(notice, AutomationLiveSetting.Assertive);
            noticeRow.Children.Add(dismiss); noticeRow.Children.Add(undo); noticeRow.Children.Add(notice);
            noticeBar = new Border { Child = noticeRow, Padding = new Thickness(20, 10, 14, 10), BorderThickness = new Thickness(0, 0, 0, 2), Visibility = Visibility.Collapsed };
            noticeBar.SetResourceReference(Border.BackgroundProperty, "Panel"); noticeBar.SetResourceReference(Border.BorderBrushProperty, "Alert");
            dismiss.Click += delegate { noticeBar.Visibility = Visibility.Collapsed; };

            rolled.Children.Add(page); scroller.Content = rolled;
            back = Button("\uE72B", false, delegate { browsing = true; Arrange(); var item = nav.SelectedItem as ListBoxItem; if (item != null) item.Focus(); });
            back.SetResourceReference(StyleProperty, "Icon"); back.Margin = new Thickness(10, 8, 0, 8); back.ToolTip = "All devices"; AutomationProperties.SetName(back, "Back to all devices");
            resetHere = Button("Reset", false, delegate { var b = page.Children.OfType<Button>().FirstOrDefault(); if (b != null) b.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent)); });
            resetHere.Margin = new Thickness(0, 8, 10, 8); resetHere.ToolTip = "Reset this camera to default settings"; AutomationProperties.SetName(resetHere, "Reset to default settings, compact");
            barTitle.TextWrapping = TextWrapping.NoWrap; barTitle.TextTrimming = TextTrimming.CharacterEllipsis; barTitle.VerticalAlignment = VerticalAlignment.Center; barTitle.TextAlignment = TextAlignment.Center; barTitle.Margin = new Thickness(8, 0, 8, 0);
            foreach (var w in new[] { new GridLength(80), new GridLength(1, GridUnitType.Star), new GridLength(80) }) bar.ColumnDefinitions.Add(new ColumnDefinition { Width = w });
            back.HorizontalAlignment = HorizontalAlignment.Left; resetHere.HorizontalAlignment = HorizontalAlignment.Right;
            var titles = new StackPanel { VerticalAlignment = VerticalAlignment.Center }; barSub.TextWrapping = TextWrapping.NoWrap; barSub.TextTrimming = TextTrimming.CharacterEllipsis; titles.Children.Add(barTitle); titles.Children.Add(barSub);
            Grid.SetColumn(titles, 1); Grid.SetColumn(resetHere, 2); bar.Children.Add(back); bar.Children.Add(titles); bar.Children.Add(resetHere);
            power = Button("\uE7E8", false, delegate { if (pinned != null) ((Action)pinned.Tag)(); });
            power.SetResourceReference(StyleProperty, "Icon"); power.Margin = new Thickness(10); power.HorizontalAlignment = HorizontalAlignment.Right; power.VerticalAlignment = VerticalAlignment.Bottom;
            power.ToolTip = "Turn the preview on or off"; AutomationProperties.SetName(power, "Turn the preview on or off"); stage.Children.Add(power);
            foreach (var each in deskNames)
            {
                string t = each[0]; var b = new Button(); b.SetResourceReference(StyleProperty, "DeskTab");
                var sign = new TextBlock { Text = each[1], FontFamily = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets"), FontSize = 18, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 0, 0, 5) };
                var under = new TextBlock { Text = t, FontSize = 11, TextWrapping = TextWrapping.NoWrap, HorizontalAlignment = HorizontalAlignment.Center }; var both = new StackPanel(); both.Children.Add(sign); both.Children.Add(under); b.Content = both;
                foreach (var part in new[] { sign, under }) part.SetBinding(TextBlock.ForegroundProperty, new System.Windows.Data.Binding("Foreground") { Source = b });
                b.ToolTip = t; b.Click += delegate { PickPart("tab", t); };
                deskRow.ColumnDefinitions.Add(new ColumnDefinition { Width = TabWidth(t) }); Grid.SetColumn(b, deskTabs.Count); deskRow.Children.Add(b); deskTabs[t] = b;
            }
            panelBack.SetResourceReference(Border.BackgroundProperty, "Panel"); panelBack.SetResourceReference(Border.BorderBrushProperty, "Line");
            // Compact mode uses one column, normal mode two. Arrange puts everything in its place.
            screen.Children.Add(stage); screen.Children.Add(dockHost);
            main = new Grid(); main.ColumnDefinitions.Add(new ColumnDefinition()); main.ColumnDefinitions.Add(new ColumnDefinition());
            for (int i = 0; i < 6; i++) main.RowDefinitions.Add(new RowDefinition { Height = i < 5 ? GridLength.Auto : new GridLength(1, GridUnitType.Star) });
            foreach (var part in new UIElement[] { panelBack, bar, screen, deskRow, deskHint, subs, scroller }) main.Children.Add(part);
            Grid.SetRow(deskRow, 2); Grid.SetRow(deskHint, 3); Grid.SetRow(subs, 4); Grid.SetRow(scroller, 5); Grid.SetRow(screen, 1); Grid.SetRow(panelBack, 1); Grid.SetRowSpan(panelBack, 5); Grid.SetColumn(panelBack, 1);
            grid.ColumnDefinitions.Add(new ColumnDefinition()); grid.ColumnDefinitions.Add(new ColumnDefinition());
            Grid.SetColumn(main, 1); grid.Children.Add(sideBorder); grid.Children.Add(main);
            var all = new DockPanel(); DockPanel.SetDock(updateBar, Dock.Top); all.Children.Add(updateBar); DockPanel.SetDock(noticeBar, Dock.Top); all.Children.Add(noticeBar); all.Children.Add(grid);
            layers.Children.Add(all); layers.Children.Add(glow); body = all; Content = layers;
            if (settings.FullSize != null && settings.FullSize.Length == 2) fullSize = new Size(settings.FullSize[0], settings.FullSize[1]);
            if (settings.CompactSize != null && settings.CompactSize.Length == 2) compactSize = new Size(settings.CompactSize[0], settings.CompactSize[1]);
            SetCompact(settings.Compact); browsing = true; Arrange();
            deskRow.SizeChanged += delegate { FitTabs(); };
            SizeChanged += delegate { Dispatcher.BeginInvoke((Action)FitPicture, DispatcherPriority.Loaded); };   // after the page has its new width
            Closing += delegate(object o, System.ComponentModel.CancelEventArgs e)
            {
                if (tray != null && settings.KeepRunning && !quitting && !leaving) { e.Cancel = true; Tuck(); }
            };
            Closing += delegate { NoteSize(); Keep(); settings.Last = selected; if (KeepSizes) Try(settings.Save); };

            nav.SelectionChanged += delegate
            {
                var item = nav.SelectedItem as ListBoxItem;
                if (!filling && item != null && item.Tag != null) Try(delegate { Show((string)item.Tag); foreach (var c in categories) c(); });
            };
            fast.Tick += delegate { if (onFast != null) Try(onFast); };
            slow.Tick += delegate { Try(SlowTick); };
            saveSoon.Tick += delegate { saveSoon.Stop(); Keep(); Try(settings.Save); };
            rescan.Tick += delegate { rescan.Stop(); Try(delegate { Scan(); }); };
            SourceInitialized += delegate
            {
                ((HwndSource)PresentationSource.FromVisual(this)).AddHook(OnMessage);
                if (settings.MuteShortcut && !SetShortcut(true)) Say("Ctrl+Alt+M is already used by another app, so the mute shortcut is off.");
            };
            StateChanged += delegate { fast.IsEnabled = IsVisible && WindowState != WindowState.Minimized; if (looked != null) looked(); };
            IsVisibleChanged += delegate { fast.IsEnabled = IsVisible && WindowState != WindowState.Minimized; };
            Closed += delegate { if (saveSoon.IsEnabled) Try(settings.Save); Leave(); DropAside(); if (pipe != null) pipe.Dispose(); SetShortcut(false); };
            if (problem != null) Say(problem);
            Try(delegate { CameraSetup.Refresh(); if (CameraSetup.IsOn) pipe = FramePipe.Create(); });
            // Wait for Loaded: background results only return to this thread once the app is running.
            Loaded += delegate { bool updating = settings.UpdateTried != null; if (KeepSizes) StayAround(); Try(delegate { Scan(); }); fast.Start(); slow.Start(); if (KeepSizes) { TellUpdated(); TurnBackOn(updating); } if (KeepSizes && settings.AutoUpdate) CheckForUpdate(true, null); };
            updates.Tick += delegate { if (KeepSizes && settings.AutoUpdate) CheckForUpdate(false, null); };
            updates.Start(); listen.Tick += delegate { Try(Answer); }; listen.Start();
            // Waits until the camera has been off for a moment, so turning it straight back on isn't interrupted.
            waiting.Tick += delegate
            {
                if (ready == null || !settings.AutoUpdate || Tried) { waiting.Stop(); return; }
                offFor = live == null ? offFor + 1 : 0; if (offFor > 1) { waiting.Stop(); InstallNow(2500); }
            };
            if (Application.Current != null) Application.Current.SessionEnding += delegate { leaving = true; };
            // An update that was waiting goes in as the window closes.
            Closed += delegate { if (ready != null && settings.AutoUpdate && !leaving && !Tried) StartUpdate(false); };
            Closed += delegate { if (tray != null) tray.Dispose(); foreach (var s in signals) s.Dispose(); };
        }

        // ---- small helpers

        void Say(string message, Action undoWith = null, string button = "Undo")
        {
            notice.Text = message; noticeBar.Visibility = Visibility.Visible; undoing = undoWith;
            undo.Content = button; undo.Visibility = undoWith != null ? Visibility.Visible : Visibility.Collapsed;
            noticeBar.SetResourceReference(Border.BorderBrushProperty, undoWith != null ? "Accent" : "Alert");
        }

        // ---- running in the background

        Tray tray; bool quitting; readonly List<IDisposable> signals = new List<IDisposable>(); readonly Grid layers = new Grid(); DockPanel body;
        internal bool StartHidden;

        void StayAround()
        {
            tray = new Tray(Untuck, Quit); string here = AppDomain.CurrentDomain.BaseDirectory;
            signals.Add(Running.Listen(here, "show", delegate { Dispatcher.BeginInvoke((Action)Untuck); }));
            signals.Add(Running.Listen(here, "quit", delegate { Dispatcher.BeginInvoke((Action)delegate { NoteLive(); Quit(); }); }));
            if (StartHidden) { Hide(); ShowInTaskbar = true; WindowState = WindowState.Normal; }
        }

        // Out of sight, but everything keeps going, the camera included.
        void Tuck()
        {
            Hide(); if (settings.ToldHidden) return;
            settings.ToldHidden = true;
            tray.Notify("Deskside is still running", (live != null ? "Your camera stays on for other apps. " : "") + "Click its icon by the clock to open it, or right-click it to quit.");
        }

        void Untuck() { Show(); if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal; Activate(); }
        void Quit() { quitting = true; Close(); }

        // ---- remembering the webcam's own settings

        Action keep; readonly HashSet<Camera> restored = new HashSet<Camera>();

        // Something was changed here, so save how the webcam is set now, once the changes stop coming.
        void Changed(Camera cam) { keep = delegate { var now = cam.Snapshot(); if (now.Count > 0) settings.Controls[cam.Id] = now; }; saveSoon.Stop(); saveSoon.Start(); }

        void Keep() { var k = keep; keep = null; if (k != null) Try(k); }

        // Webcams can forget their settings when unplugged, so put them back the first time one is opened.
        void Restore(Camera cam)
        {
            Dictionary<string, object> saved;
            if (!KeepSizes || !settings.Remember || !restored.Add(cam) || !settings.Controls.TryGetValue(cam.Id, out saved)) return;
            var different = new Dictionary<string, object>();
            foreach (var c in cam.Controls)
            {
                object was; int v; bool a; if (!saved.TryGetValue(c.Key, out was) || !c.Read(out v, out a)) continue;
                var pair = ((IEnumerable)was).Cast<object>().ToArray(); bool auto = Convert.ToBoolean(pair[1]);
                if (auto != a || (!auto && Convert.ToInt32(pair[0]) != v)) different[c.Key] = was;
            }
            ApplyLook(cam, different);
        }

        // ---- updates

        List<KeyValuePair<Version, string>> news; bool newsOpen; FrameworkElement newsCard;

        // The list of changes, on the Settings page.
        async void FillNews(StackPanel into)
        {
            into.Children.Clear(); if (!newsOpen) return;
            if (news == null)
            {
                into.Children.Add(Text("Loading...", "Quiet")); string problem = null;
                try { news = await Task.Run(() => Update.History()); }
                catch (Exception e) { problem = "Couldn't load this. You may be offline. (" + e.Message.TrimEnd('.') + ")"; }
                into.Children.Clear();
                if (news == null) { into.Children.Add(Text(problem, "Quiet")); return; }
            }
            if (news.Count == 0) into.Children.Add(Text("Nothing to show yet.", "Quiet"));
            WriteNews(into, news);
        }

        static void WriteNews(StackPanel into, IEnumerable<KeyValuePair<Version, string>> list)
        {
            foreach (var release in list)
            {
                var h = Text("Version " + release.Key, null); h.FontWeight = FontWeights.SemiBold; h.Margin = new Thickness(0, 10, 0, 4); into.Children.Add(h);
                foreach (string each in release.Value.Split('\n').Where(l => l.Trim() != ""))
                {
                    // Just enough Markdown for these notes: bullets and bold.
                    string line = each.Trim().TrimStart('#', ' '); if (line.StartsWith("- ") || line.StartsWith("* ")) line = "\u2022 " + line.Substring(2);
                    var t = Text("", "Quiet"); t.Margin = new Thickness(0, 0, 0, 4); var parts = line.Split(new[] { "**" }, StringSplitOptions.None);
                    for (int i = 0; i < parts.Length; i++) t.Inlines.Add(new System.Windows.Documents.Run(parts[i]) { FontWeight = i % 2 == 1 ? FontWeights.SemiBold : FontWeights.Normal });
                    into.Children.Add(t);
                }
            }
        }

        // Opens over the window after an update, with everything that changed since the version used before.
        Border popup;
        async void PopNews(Version since)
        {
            var list = new List<KeyValuePair<Version, string>>();
            try { if (news == null) news = await Task.Run(() => Update.History()); list = news.Where(n => since == null ? n.Key == Update.Current : n.Key > since).ToList(); } catch (Exception) { }   // offline
            list.RemoveAll(n => n.Value.Length == 0);
            if (!list.Any(n => n.Key == Update.Current) && Update.Notes != null) list.Insert(0, new KeyValuePair<Version, string>(Update.Current, Update.Notes));
            if (list.Count == 0 || popup != null || leaving) return;
            var notes = new StackPanel(); WriteNews(notes, list);
            var done = Button("Got it", true, delegate { ClosePopup(); }); done.HorizontalAlignment = HorizontalAlignment.Right; done.Margin = new Thickness(0, 18, 0, 0); done.IsDefault = done.IsCancel = true;
            var title = Text("What's new in Deskside " + Update.Current + Look.Stage, "Title"); title.FontSize = 22; var sub = Text(since == null ? "Deskside has been updated." : "Deskside has been updated from " + since + ".", "Quiet"); sub.Margin = new Thickness(0, 2, 0, 8);
            var card = new DockPanel(); foreach (var top in new[] { title, sub }) { DockPanel.SetDock(top, Dock.Top); card.Children.Add(top); } DockPanel.SetDock(done, Dock.Bottom); card.Children.Add(done);
            card.Children.Add(new ScrollViewer { Content = notes, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = true });
            var box = new Border { Child = card, MaxWidth = 560, Margin = new Thickness(20), Padding = new Thickness(26, 22, 26, 22), CornerRadius = new CornerRadius(16), BorderThickness = new Thickness(1), VerticalAlignment = VerticalAlignment.Center };
            box.SetResourceReference(Border.BackgroundProperty, "Panel"); box.SetResourceReference(Border.BorderBrushProperty, "Accent"); AutomationProperties.SetName(done, "Got it, close what's new");
            popup = new Border { Background = new SolidColorBrush(Color.FromArgb(200, 0, 0, 0)), Child = box };
            Input.KeyboardNavigation.SetTabNavigation(popup, Input.KeyboardNavigationMode.Cycle); Input.KeyboardNavigation.SetTabNavigation(body, Input.KeyboardNavigationMode.None);
            layers.Children.Add(popup); done.Loaded += delegate { done.Focus(); };
        }

        void ClosePopup()
        {
            layers.Children.Remove(popup); popup = null; Input.KeyboardNavigation.SetTabNavigation(body, Input.KeyboardNavigationMode.Continue);
            settings.Seen = Update.Current.ToString(); Try(settings.Save);
        }

        void ShowNews()
        {
            newsOpen = true; settings.Picked["Settings"] = "Updates"; if (selected == "settings") Show("settings"); else Select("settings");
            browsing = false; Arrange();
            Dispatcher.BeginInvoke((Action)delegate { if (newsCard != null) newsCard.BringIntoView(new Rect(0, 0, 1, Math.Max(1, scroller.ViewportHeight - 40))); }, DispatcherPriority.Loaded);
        }

        // While an update waits, the edge of the window glows slowly and a bar offers to restart. Both stay until it's installed.
        readonly Border updateBar = new Border { Visibility = Visibility.Collapsed, Padding = new Thickness(20, 9, 14, 9), BorderThickness = new Thickness(0, 0, 0, 1) }; readonly TextBlock updateText = Text("", null); readonly Glow glow = new Glow();
        void OfferUpdate()
        {
            if (updateBar.Child == null)
            {
                var restart = Button("Restart and update", true, delegate { StartUpdate(true); }); restart.Margin = new Thickness(12, 0, 0, 0); restart.VerticalAlignment = VerticalAlignment.Center; DockPanel.SetDock(restart, Dock.Right);
                updateText.VerticalAlignment = VerticalAlignment.Center; AutomationProperties.SetLiveSetting(updateText, AutomationLiveSetting.Polite); updateBar.SetResourceReference(Border.BackgroundProperty, "Selected"); updateBar.SetResourceReference(Border.BorderBrushProperty, "Accent");
                var row = new DockPanel(); row.Children.Add(restart); row.Children.Add(updateText); updateBar.Child = row;
            }
            updateText.Text = "Deskside " + ready.Version + (Tried ? " didn't install by itself. Try again here." : !settings.AutoUpdate ? " is ready." : live != null ? " is ready. It installs when you turn your camera off, or right now." + (settings.ResumeCamera ? " Your camera comes back on afterwards." : "") : " is ready. Deskside restarts in a moment to install it.");
            updateBar.Visibility = Visibility.Visible; glow.Start(this);
        }

        readonly DispatcherTimer updates = new DispatcherTimer { Interval = TimeSpan.FromMinutes(5) }, waiting = new DispatcherTimer { Interval = TimeSpan.FromSeconds(6) };
        Update ready; bool checking, leaving, installing; int offFor;
        bool Tried { get { return settings.UpdateTried == ready.Version.ToString(); } }   // it didn't take last time, so don't go round in circles

        // Closes, installs and reopens by itself, but waits while the camera is on so it never cuts off a call.
        async void CheckForUpdate(bool opening, Action<string> tell)
        {
            if (checking || leaving) return;
            if (!Update.Possible) { if (tell != null) tell("Updates only work once Deskside is installed."); return; }
            checking = true; if (tell != null) tell("Checking...");
            string result = null; bool isNew = false;
            try
            {
                var found = await Task.Run(() => Update.Fetch(ready));
                if (found != null) { isNew = ready == null || ready.Version != found.Version; ready = found; }
                result = ready == null ? "You have the newest version." : "Version " + ready.Version + " is ready to install.";
            }
            catch (Exception e)
            {
                // Being offline is normal, so this only shows when someone asked.
                var web = e as System.Net.WebException; var answer = web == null ? null : web.Response as System.Net.HttpWebResponse;
                result = answer != null && answer.StatusCode == System.Net.HttpStatusCode.NotFound ? "There are no updates yet." : "Couldn't check for updates: " + e.Message.TrimEnd('.') + ".";
            }
            checking = false; if (tell != null) tell(result);
            if (ready == null || leaving) return;
            bool tried = Tried, own = settings.AutoUpdate && !tried;
            OfferUpdate();
            // Someone looking at the window gets a moment to see what's about to happen.
            if (own && live == null) { InstallNow(IsVisible && WindowState != WindowState.Minimized ? 8000 : opening ? 1500 : 4000); return; }
            if (own) { offFor = 0; waiting.Start(); }
            if (isNew && !tried && tray != null) tray.Notify("Deskside " + ready.Version + " is ready", own ? "It installs by itself when you turn your camera off. Click to install it now." : "Click to restart and update.", delegate { StartUpdate(true); });
        }

        // The first time a version opens after Deskside installed it, or someone did.
        void TellUpdated()
        {
            Version before; if (settings.Seen != Update.Current.ToString()) PopNews(Version.TryParse(settings.Seen, out before) ? before : null);
            if (settings.UpdateTried != Update.Current.ToString()) return;
            settings.UpdateTried = null; Try(settings.Save);
            if (StartHidden) tray.Notify("Deskside was updated to " + Update.Current, "Click to see what's new.");
        }

        // An installer someone runs by hand asks to quit as well, so this is noted then too. A camera that's only on because another app asked starts again by itself.
        void NoteLive() { if (settings.ResumeCamera && live != null && beganFor == null) settings.Resume = DateTime.UtcNow.Ticks + " " + Update.Current + " " + liveId; }

        // Turns the preview back on if an update interrupted it, but never after simply closing and opening Deskside.
        async void TurnBackOn(bool updating)
        {
            if (settings.Resume == null) return; var was = settings.Resume.Split(new[] { ' ' }, 3); settings.Resume = null; Try(settings.Save); long at;
            if (was.Length < 3 || !long.TryParse(was[0], out at) || !updating && was[1] == Update.Current.ToString()) return;
            double ago = (DateTime.UtcNow.Ticks - at) / (double)TimeSpan.TicksPerMinute; if (ago < 0 || ago > 10) return;
            // The webcam may need a moment, and someone may have gone to another page by then.
            string page = selected, id = was[2]; bool failed = false;
            for (int go = 0; go < 6; go++)
            {
                if (go > 0) await Task.Delay(1000); if (leaving || quitting || live != null) return; if (!cameras.Any(c => "cam:" + c.Id == id)) continue;
                if (failed && selected != id) return; bool began = false;
                Try(delegate { Select(id); if (selected != id || begin == null) return; began = true; begin(); });
                if (!began) continue; if (live == null) { failed = true; continue; }
                if (failed) noticeBar.Visibility = Visibility.Collapsed; if (page != null && page != id && !failed) Select(page); browsing = false; Arrange(); return;
            }
        }

        // The notification gets a moment to be read. The camera may have been turned on meanwhile.
        async void InstallNow(int pause)
        {
            if (installing) return; installing = true;
            if (tray != null) tray.Notify("Updating to Deskside " + ready.Version, "Deskside closes, installs the update and opens again by itself.");
            await Task.Delay(pause); installing = false;
            if (leaving) return; if (live == null) StartUpdate(true); else { offFor = 0; waiting.Start(); OfferUpdate(); }
        }

        void StartUpdate(bool reopen)
        {
            if (leaving) return;
            settings.UpdateTried = ready.Version.ToString(); if (reopen) NoteLive(); Try(settings.Save);
            try { ready.Install(reopen, !IsVisible ? " /background" : WindowState == WindowState.Minimized ? " /minimized" : ""); }
            catch (System.ComponentModel.Win32Exception e) { settings.Resume = null; Try(settings.Save); Say("The update couldn't start: " + e.Message); return; }
            leaving = true; if (reopen) Close();
        }

        // ---- compact mode

        // Only moves things around, so a running camera keeps going.
        internal void SetCompact(bool on)
        {
            if (IsLoaded) NoteSize();
            if (WindowState == WindowState.Maximized) WindowState = WindowState.Normal;
            compact = on; Wide = !on; browsing = false; sizeButton.Content = on ? "Full size" : "Compact mode";
            MinWidth = on ? 410 : 960; MinHeight = on ? 460 : 540; var size = on ? compactSize : fullSize;
            Width = Math.Max(MinWidth, Math.Min(size.Width, SystemParameters.VirtualScreenWidth)); Height = Math.Max(MinHeight, Math.Min(size.Height, SystemParameters.VirtualScreenHeight));
            if (IsLoaded)
            {
                // Growing back near an edge mustn't push the window off the screen.
                double right = SystemParameters.VirtualScreenLeft + SystemParameters.VirtualScreenWidth;
                if (Left + Width > right) Left = Math.Max(SystemParameters.VirtualScreenLeft, right - Width);
                FillNav();
            }
            Arrange();
        }

        // Each mode keeps its own size.
        void NoteSize()
        {
            var size = WindowState == WindowState.Normal ? new Size(ActualWidth, ActualHeight) : RestoreBounds.Size; if (size.IsEmpty || size.Width < 1) return;
            if (compact) compactSize = size; else fullSize = size;
            settings.FullSize = new[] { fullSize.Width, fullSize.Height }; settings.CompactSize = new[] { compactSize.Width, compactSize.Height };
        }

        // The picture grows and shrinks with the window, but always leaves room for the settings.
        void FitPicture()
        {
            bool desk = !compact && selected != null && selected.StartsWith("cam:"); if (!compact) grid.ColumnDefinitions[0].Width = new GridLength(ActualWidth < 1120 ? 204 : 244);
            // Outside the camera page, normal mode keeps its cards at a readable width under the title.
            if (compact) deskHint.Visibility = ActualHeight < 620 || deskHint.Text == "" ? Visibility.Collapsed : Visibility.Visible;   // a short window needs the room
            page.Width = !compact && !desk && scroller.ViewportWidth > 200 ? Math.Min(760, scroller.ViewportWidth - page.Margin.Left - page.Margin.Right) : double.NaN;
            if (pinned == null || main.ActualWidth < 100) return;
            main.UpdateLayout(); double wide = desk ? stage.ActualWidth : main.ActualWidth; if (wide < 100) return;
            double most = desk ? main.ActualHeight - bar.ActualHeight - screen.Margin.Bottom - dockHost.ActualHeight : ActualHeight * 0.38;
            ((Border)pinned.Content).Height = Math.Max(desk ? 120 : 130, Math.Min(wide * 9 / 16, most));
        }

        // Which tab is open, and which part of it.
        void PickPart(string of, string name) { settings.Picked[of] = name; saveSoon.Stop(); saveSoon.Start(); scroller.ScrollToTop(); Arrange(); }
        string Picked(string of, IList<string> from) { string now; return settings.Picked.TryGetValue(of, out now) && from.Contains(now) ? now : from.FirstOrDefault(); }

        void Arrange()
        {
            Dispatcher.BeginInvoke((Action)FitPicture, DispatcherPriority.Loaded);   // once the new layout has its sizes
            var one = new GridLength(1, GridUnitType.Star); var none = new GridLength(0); var a = grid.ColumnDefinitions[0]; var b = grid.ColumnDefinitions[1]; Wide = !compact;
            a.Width = !compact ? new GridLength(ActualWidth > 0 && ActualWidth < 1120 ? 204 : 244) : browsing ? one : none; b.Width = !compact || !browsing ? one : none;
            sideBorder.Visibility = !compact || browsing ? Visibility.Visible : Visibility.Collapsed; main.Visibility = !compact || !browsing ? Visibility.Visible : Visibility.Collapsed;

            bool cam = selected != null && selected.StartsWith("cam:"), desk = !compact && cam;
            stage.Visibility = cam ? Visibility.Visible : Visibility.Collapsed; power.Visibility = compact && cam ? Visibility.Visible : Visibility.Collapsed; resetHere.Visibility = cam ? Visibility.Visible : Visibility.Collapsed;
            deskRow.Visibility = cam ? Visibility.Visible : Visibility.Collapsed; deskHint.Visibility = cam || compact ? Visibility.Visible : Visibility.Collapsed; panelBack.Visibility = desk ? Visibility.Visible : Visibility.Collapsed;

            // The bar on top: small and centred in compact mode, a title in normal mode.
            back.Visibility = barSub.Visibility = Visibility.Visible; (compact ? (FrameworkElement)barSub : back).Visibility = Visibility.Collapsed;
            bar.ColumnDefinitions[0].Width = compact ? new GridLength(80) : none; bar.ColumnDefinitions[2].Width = compact ? new GridLength(80) : GridLength.Auto; bar.SetResourceReference(Panel.BackgroundProperty, compact ? "Side" : "Ground");
            barTitle.TextAlignment = compact ? TextAlignment.Center : TextAlignment.Left; barTitle.Margin = new Thickness(compact ? 8 : 0, 0, 8, 0); barTitle.FontSize = compact ? 16 : 22; bar.Margin = compact ? new Thickness(0) : new Thickness(24, 14, 20, 12);
            resetHere.Margin = compact ? new Thickness(0, 8, 10, 8) : new Thickness(0); AutomationProperties.SetName(resetHere, compact ? "Reset to default settings, compact" : "Reset to default settings");

            // Two columns beside each other for a camera in normal mode, otherwise one.
            var left = main.ColumnDefinitions[0]; var right = main.ColumnDefinitions[1]; right.MinWidth = desk ? 404 : 0; right.MaxWidth = desk ? 480 : double.PositiveInfinity;
            left.Width = desk ? new GridLength(1.25, GridUnitType.Star) : one; right.Width = desk ? one : none;
            int wide = desk ? 1 : 2, column = desk ? 1 : 0; Grid.SetColumnSpan(bar, 2); Grid.SetColumnSpan(screen, wide); Grid.SetRowSpan(screen, desk ? 5 : 1);
            foreach (var part in new FrameworkElement[] { deskRow, deskHint, subs, scroller }) { Grid.SetColumn(part, column); Grid.SetColumnSpan(part, wide); }
            screen.Margin = desk ? new Thickness(24, 0, 20, 16) : new Thickness(0); panelBack.Margin = desk ? new Thickness(0, 0, 20, 20) : new Thickness(0);
            deskRow.Margin = desk ? new Thickness(6, 8, 26, 0) : new Thickness(4, 6, 4, 0); deskRow.ColumnDefinitions[0].Width = desk ? none : TabWidth("Preview"); deskTabs["Preview"].Visibility = desk ? Visibility.Collapsed : Visibility.Visible;
            FitTabs();
            deskHint.Margin = desk ? new Thickness(18, 12, 36, 10) : new Thickness(16, 12, 16, 10); subs.Margin = desk ? new Thickness(18, 0, 30, 4) : compact ? new Thickness(16, 0, 10, 4) : new Thickness(24, 0, 24, 6);
            scroller.Margin = desk ? new Thickness(1, 0, 24, 24) : new Thickness(0);
            page.Margin = compact ? cam ? new Thickness(16, 2, 14, 12) : new Thickness(12, 2, 12, 12) : desk ? new Thickness(17, 2, 8, 4) : new Thickness(24, 4, 24, 24); page.MaxWidth = compact ? 760 : double.PositiveInfinity; page.HorizontalAlignment = compact || desk ? HorizontalAlignment.Stretch : HorizontalAlignment.Left;
            if (cam) Pin(); else Unpin();

            // The tab that's open, and the parts it has on this page.
            string now = cam ? Picked("tab", TabsHere()) : "Settings"; deskHint.Text = cam ? deskNames.First(n => n[0] == now)[2] : page.Children.OfType<TextBlock>().Where(t => "Sub".Equals(t.Tag)).Select(t => t.Text).FirstOrDefault() ?? "";
            // The everyday controls: under the picture in normal mode, on their own tab in compact mode.
            Panel place = compact ? rolled : screen; if (dockHost.Parent != place) { if (dockHost.Parent != null) ((Panel)dockHost.Parent).Children.Remove(dockHost); place.Children.Insert(compact ? 0 : 1, dockHost); }
            dockHost.Visibility = desk || cam && now == "Preview" ? Visibility.Visible : Visibility.Collapsed; dockHost.Margin = compact ? new Thickness(16, 4, 14, 0) : new Thickness(0);
            var names = page.Children.Cast<FrameworkElement>().Select(c => Spot(c) ?? "").Where(p => p.StartsWith(now + "/")).Select(p => p.Substring(now.Length + 1)).Distinct().OrderBy(p => p == "About").ToList();
            string partNow = names.Count > 0 ? Picked(now, names) : null, whole = partNow == null ? now : now + "/" + partNow;
            var had = subs.Children.Cast<Button>().Select(x => (string)x.Content).ToList();
            if (!had.SequenceEqual(names))
            {
                subs.Children.Clear();
                foreach (string each in names) { string name = each; var pill = new Button { Content = name }; pill.SetResourceReference(StyleProperty, "Pill"); pill.Click += delegate { PickPart(selected == "settings" ? "Settings" : Picked("tab", TabsHere()), name); }; subs.Children.Add(pill); }
            }
            foreach (Button pill in subs.Children) { bool on = (string)pill.Content == partNow; pill.Tag = on ? "on" : null; AutomationProperties.SetName(pill, pill.Content + (on ? " part, selected" : " part")); }
            subs.Visibility = names.Count > 1 ? Visibility.Visible : Visibility.Collapsed;
            foreach (var t in deskTabs) { t.Value.Tag = t.Key == now ? "on" : null; AutomationProperties.SetName(t.Value, t.Key + (t.Key == now ? ", tab, selected" : ", tab")); }

            foreach (var each in page.Children.Cast<FrameworkElement>())
            {
                string tag = each.Tag as string, where = Spot(each); var card = each as Border;
                if (tag == "Title") barTitle.Text = ((TextBlock)each).Text; if (tag == "Sub") barSub.Text = ((TextBlock)each).Text;
                bool show = tag != "Title" && tag != "Sub" && (cam ? where != null && where.Split('|').Contains(whole) : where == null || where == whole);
                each.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
                if (card == null) continue;
                card.Padding = cam ? new Thickness(0) : compact ? new Thickness(14, 12, 14, 12) : new Thickness(20, 16, 20, 16); card.BorderThickness = new Thickness(cam ? 0 : 1); card.Margin = new Thickness(0, 0, 0, cam ? 0 : 14);
                if (cam) card.Background = null; else card.SetResourceReference(Border.BackgroundProperty, "Panel");
                Settle((Panel)card.Child, cam, whole);
            }
            foreach (var each in Inside(page).Concat(Inside(dockHost)).ToList())
            {
                var strip = each as Strip; if (strip != null) foreach (var show in strip.Shows) show();
                if (each is Tiles) each.InvalidateMeasure();
                var fit = each.Tag as Action; if (fit != null && each is Grid) fit();
            }
        }

        // Shows the parts of a card that belong on the open tab. Other pages show everything.
        void Settle(Panel inside, bool tabbed, string now)
        {
            foreach (var part in inside.Children.OfType<FrameworkElement>())
            {
                string where = Spot(part); if (where == null) continue;
                part.Visibility = !tabbed || where == now ? Visibility.Visible : Visibility.Collapsed; if (part is Panel) Settle((Panel)part, tabbed, now);
            }
        }

        // The picture and its everyday controls live in a card of their own, and move out so they stay in view.
        void Pin()
        {
            if (pinned == null) foreach (var card in page.Children.OfType<Border>())
            {
                var home = (StackPanel)card.Child; var stand = home.Children.OfType<UserControl>().FirstOrDefault(); if (stand == null) continue;
                pinnedHome = home; pinned = stand; dock = home.Children.OfType<StackPanel>().First();
                home.Children.Clear(); stage.Children.Insert(0, stand); dockHost.Child = dock; break;
            }
            if (pinned == null) return;
            var frame = (Border)pinned.Content; frame.Margin = new Thickness(0, 0, 0, compact ? 0 : 12); frame.CornerRadius = new CornerRadius(compact ? 0 : 12);
        }

        void Unpin()
        {
            if (pinned == null) return;
            stage.Children.Remove(pinned); dockHost.Child = null; pinnedHome.Children.Add(pinned); pinnedHome.Children.Add(dock);
            pinned = null; pinnedHome = dock = null;
        }

        void Try(Action work)
        {
            try { work(); }
            catch (COMException e)
            {
                Say("Windows couldn't reach that device. It may have been unplugged or be in use by another app. (" + e.Message.Trim() + ")");
                onFast = onSlow = null;
                rescan.Start();
            }
            catch (IOException e) { Say("Couldn't save your settings: " + e.Message); }
            catch (UnauthorizedAccessException e) { Say("Windows blocked that: " + e.Message); }
        }

        static TextBlock Text(string text, string style)
        {
            var t = new TextBlock { Text = text };
            if (style != null) t.SetResourceReference(StyleProperty, style);
            return t;
        }

        static Button Button(string text, bool primary, Action click)
        {
            var b = new Button { Content = text, Margin = new Thickness(0, 0, 8, 8) };
            if (primary) b.SetResourceReference(StyleProperty, "Primary");
            b.Click += delegate { click(); };
            return b;
        }

        static ToolTip Tip(string text) { return new ToolTip { Content = new TextBlock { Text = text, MaxWidth = 320 } }; }

        // A small button with just an icon.
        static Button Small(string icon, string name, Action click)
        {
            var b = Button(icon, false, click);
            b.SetResourceReference(StyleProperty, "Icon"); b.ToolTip = name; ToolTipService.SetShowOnDisabled(b, true); AutomationProperties.SetName(b, name); return b;
        }

        StackPanel Card(string heading, string hint)
        {
            var inside = new StackPanel();
            if (heading != null) { var h = At(Text(heading, "Section"), "-"); h.Margin = new Thickness(0, 0, 0, hint == null ? 10 : 2); inside.Children.Add(h); }
            if (hint != null) { var q = At(Text(hint, "Quiet"), "-"); q.Margin = new Thickness(0, 0, 0, 12); inside.Children.Add(q); }
            var card = new Border { Child = inside, CornerRadius = new CornerRadius(14), BorderThickness = new Thickness(1), Padding = new Thickness(20, 16, 20, 16), Margin = new Thickness(0, 0, 0, 14) };
            card.SetResourceReference(Border.BackgroundProperty, "Panel"); card.SetResourceReference(Border.BorderBrushProperty, "Line");
            At(card, spot); page.Children.Add(card);
            return inside;
        }

        void Header(string title, string sub)
        {
            var t = Text(title, "Title"); t.Tag = "Title"; page.Children.Add(t);
            var s = Text(sub, "Quiet"); s.Tag = "Sub"; s.Margin = new Thickness(0, 2, 0, 20); page.Children.Add(s);
        }

        // label | slider | value | auto switch
        static Grid Row(string label, Slider slider, TextBlock value, CheckBox auto)
        {
            var g = new Grid { Margin = new Thickness(0, 3, 0, 3), MinHeight = 30 };
            foreach (double w in new double[] { 124, 0, 58, 92 }) g.ColumnDefinitions.Add(new ColumnDefinition { Width = w == 0 ? new GridLength(1, GridUnitType.Star) : new GridLength(w) });
            var l = Text(label, null); l.VerticalAlignment = VerticalAlignment.Center;
            slider.VerticalAlignment = VerticalAlignment.Center; AutomationProperties.SetName(slider, label);
            value.VerticalAlignment = VerticalAlignment.Center; value.TextAlignment = TextAlignment.Right; value.Margin = new Thickness(0, 0, 14, 0);
            Grid.SetColumn(slider, 1); Grid.SetColumn(value, 2);
            g.Children.Add(l); g.Children.Add(slider); g.Children.Add(value);
            if (auto != null) { auto.VerticalAlignment = VerticalAlignment.Center; Grid.SetColumn(auto, 3); g.Children.Add(auto); AutomationProperties.SetName(auto, label + " automatic"); }
            // In a narrow window the slider gets a full line of its own.
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            Action fit = delegate
            {
                bool tight = g.ActualWidth < (auto == null ? 250 : Wide ? 400 : 340); var c = g.ColumnDefinitions;
                c[0].Width = new GridLength(116); c[2].Width = new GridLength(auto != null ? 70 : 50); c[3].Width = new GridLength(auto != null ? 78 : 0); value.Margin = new Thickness(0, 0, auto == null ? 0 : 14, 0);
                Grid.SetRow(slider, tight ? 1 : 0); Grid.SetColumn(slider, tight ? 0 : 1); Grid.SetColumnSpan(slider, tight ? 4 : 1);
            };
            g.SizeChanged += delegate { fit(); }; g.Tag = fit;
            return g;
        }

        // ---- finding devices

        void Scan()
        {
            // Reuse camera objects that are still present, so an open preview survives a rescan.
            var old = cameras;
            cameras = Cameras.List().Select(c => old.FirstOrDefault(o => o.Id == c.Id) ?? c).ToList();
            if (aside != null && !cameras.Any(c => "cam:" + c.Id == aside.Id)) DropAside();
            foreach (var gone in old.Except(cameras).ToList()) if ("cam:" + gone.Id != selected) gone.Close();
            audio.ForEach(a => a.StopListening());
            audio = Audio.List();
            audioSignature = Audio.Signature();
            FillNav();
            LoadInputs(); ShareCameras();
        }

        // ---- webcams that other apps ask for

        Dictionary<string, int> entries = new Dictionary<string, int>(); readonly Dictionary<int, int> asked = new Dictionary<int, int>(); readonly DispatcherTimer listen = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(300) };
        Action begin, end, looked; string beganFor; int unasked;

        void ShareCameras()
        {
            if (pipe != null) Try(delegate { entries = CameraSetup.Share(cameras.Select(c => new KeyValuePair<string, string>(c.Id, c.Name)).ToList()); });
            if (live != null) live.Entry = EntryOf(liveId.Substring(4));
        }
        int EntryOf(string camera) { int n; return entries.TryGetValue(camera, out n) ? n : 0; }

        // When someone picks one of the webcams in Discord, say, it starts here, and stops once that app is done with it.
        void Answer()
        {
            if (pipe == null) return;
            // The shared entry shows whichever webcam is on, or else the one used last.
            string last = selected != null && selected.StartsWith("cam:") ? selected : settings.Last; var usual = cameras.FirstOrDefault(c => "cam:" + c.Id == last) ?? cameras.FirstOrDefault();
            foreach (var e in entries.Concat(new[] { new KeyValuePair<string, int>(usual == null ? null : usual.Id, 0) }))
            {
                // A busy PC can hold up an app for a moment, so only a longer silence counts as having stopped.
                bool before = asked.ContainsKey(e.Value);
                if (!pipe.Asked(e.Value)) { if (before && ++asked[e.Value] > 8) asked.Remove(e.Value); continue; }
                asked[e.Value] = 0; if (before) continue;   // only when it begins, so turning the preview off here still works
                string id = "cam:" + e.Key; if (live != null && (e.Value == 0 || liveId == id) || !cameras.Any(c => c.Id == e.Key)) continue;
                Select(id); if (begin != null) begin(); if (live != null && liveId == id) { beganFor = e.Key; unasked = 0; }
                break;
            }
            if (beganFor == null) return;
            if (live == null || liveId != "cam:" + beganFor) { beganFor = null; return; }
            unasked = pipe.Asked(EntryOf(beganFor)) || pipe.Asked(0) ? 0 : unasked + 1;
            if (unasked > 15) { beganFor = null; if (end != null) end(); }
        }

        async void LoadInputs()
        {
            if (inputsLoading) return;
            inputsLoading = true;
            try
            {
                var list = await Task.Run(() => InputDevices.List());
                bool changed = !list.Select(i => i.Id + i.Name + i.BatteryText).SequenceEqual(inputs.Select(i => i.Id + i.Name + i.BatteryText));
                inputs = list;
                if (changed) Try(FillNav);
            }
            catch (Exception e) { Say("Couldn't read mice and keyboards: " + e.Message); }
            finally { inputsLoading = false; }
        }

        void FillNav()
        {
            filling = true;
            nav.Items.Clear(); navStatus.Clear(); categories.Clear();
            Group("Cameras", cameras.Count, "No webcam found", delegate { foreach (var c in cameras) Item("cam:" + c.Id, c.Name, "Connected", "\uE8B8"); });
            Group("Microphones", audio.Count(a => a.IsMic), "No microphone found", delegate { foreach (var a in audio.Where(a => a.IsMic)) Item("aud:" + a.Id, a.Name, AudioStatus(a), "\uE720"); });
            Group("Speakers and headphones", audio.Count(a => !a.IsMic), "Nothing to play sound", delegate { foreach (var a in audio.Where(a => !a.IsMic)) Item("aud:" + a.Id, a.Name, AudioStatus(a), "\uE767"); });
            if (inputs.Count > 0) Group("Mice and keyboards", inputs.Count, null, delegate { foreach (var i in inputs) Item("inp:" + i.Id, i.Name, i.BatteryText ?? i.Connection, "\uE962"); });
            Item("settings", "Settings", settings.MuteShortcut ? "Mute shortcut on" : "Mute shortcut off", "\uE713");
            ((ListBoxItem)nav.Items[nav.Items.Count - 1]).Margin = new Thickness(0, 12, 0, 0);

            var items = nav.Items.Cast<ListBoxItem>().Where(i => i.Tag != null).ToList();
            var pick = items.FirstOrDefault(i => (string)i.Tag == selected) ?? items[0];
            nav.SelectedItem = pick;
            filling = false;
            Show((string)pick.Tag); foreach (var c in categories) c();
        }

        // One category of effects, filters or sliders. One shows at a time, picked from the row of buttons above them, and a dot marks the ones with something on.
        Panel Menu(Panel into, string key, string text, int count, Func<int> used, bool shortNames, out Action again) { var inside = new Tiles { Margin = new Thickness(0, 2, 0, 8), Short = shortNames }; again = Menu(into, inside, key, text, count, " effects", used); return inside; }
        Action Menu(Panel into, Panel inside, string set, string text, int count, string kind, Func<int> used, bool stay = false)
        {
            var strip = into.Children.OfType<Strip>().FirstOrDefault(); if (strip == null) into.Children.Add(strip = MenuStrip(into, set, stay));
            var pill = new Button(); pill.SetResourceReference(StyleProperty, "Pill"); pill.Click += delegate { PickMenu(strip, set, text); };
            strip.Names.Add(text); if (used != null) strip.Used[text] = used; strip.Children.Add(pill); into.Children.Add(inside);
            Action show = delegate
            {
                int on = used == null ? 0 : used(); string picked = Picked(set, strip.Names); strip.Visibility = strip.Names.Count > 1 ? Visibility.Visible : Visibility.Collapsed; bool open = picked == text;
                pill.Visibility = Occasions.Is(text) == Occasions.Is(picked) ? Visibility.Visible : Visibility.Collapsed;
                inside.Visibility = open ? Visibility.Visible : Visibility.Collapsed; pill.Tag = open ? "on" : null; pill.Content = text + (on > 0 ? "  \u2022" : "");
                AutomationProperties.SetName(pill, text + ", " + count + kind + (on > 0 ? ", " + on + " on" : "") + (open ? ", selected" : ""));
            };
            strip.Shows.Add(show); foreach (var each in strip.Shows) each(); return show;
        }
        // Opens a category, and remembers it.
        void PickMenu(Strip strip, string set, string text)
        {
            settings.Picked[set] = text; if (!Occasions.Is(text)) settings.Picked[set + " year"] = text; saveSoon.Stop(); saveSoon.Start(); foreach (var each in strip.Shows) each(); if (!strip.Stay) scroller.ScrollToTop();
        }
        // The row of categories, with a switch above it between the ones for all year and the ones for seasons and holidays.
        Strip MenuStrip(Panel into, string set, bool stay)
        {
            var strip = new Strip { Margin = new Thickness(0, 0, -6, 6), Stay = stay }; var both = new System.Windows.Controls.Primitives.UniformGrid { Rows = 1 }; strip.Year = new Button { Content = "All year" }; strip.Season = new Button { Content = "Seasons and holidays" };
            foreach (var b in new[] { strip.Year, strip.Season }) { b.SetResourceReference(StyleProperty, "DeskTab"); both.Children.Add(b); }
            strip.Halves = new Border { Child = both, CornerRadius = new CornerRadius(12), Padding = new Thickness(2), Margin = new Thickness(0, 2, 0, 10), BorderThickness = new Thickness(1) }; strip.Halves.SetResourceReference(Border.BorderBrushProperty, "Line"); into.Children.Add(strip.Halves);
            Func<bool, string> back = delegate(bool season)
            {
                // One that's in use, or the holiday that's nearly here, or what was open last.
                var some = strip.Names.Where(n => Occasions.Is(n) == season).ToList(); string near = Occasions.Near(DateTime.Now), was, inUse = some.FirstOrDefault(n => strip.Used.ContainsKey(n) && strip.Used[n]() > 0); if (inUse != null) return inUse; if (season && some.Contains(near)) return near;
                return settings.Picked.TryGetValue(set + " year", out was) && some.Contains(was) ? was : some.First();
            };
            strip.Year.Click += delegate { if (Occasions.Is(Picked(set, strip.Names))) PickMenu(strip, set, back(false)); }; strip.Season.Click += delegate { if (!Occasions.Is(Picked(set, strip.Names))) PickMenu(strip, set, back(true)); };
            strip.Shows.Add(delegate
            {
                bool now = Occasions.Is(Picked(set, strip.Names)); strip.Halves.Visibility = strip.Names.Any(Occasions.Is) && !strip.Names.All(Occasions.Is) ? Visibility.Visible : Visibility.Collapsed;
                foreach (bool season in new[] { false, true })
                {
                    var b = season ? strip.Season : strip.Year; string name = season ? "Seasons and holidays" : "All year"; int on = strip.Used.Where(u => Occasions.Is(u.Key) == season).Sum(u => u.Value());
                    b.Tag = season == now ? "on" : null; b.Content = name + (on > 0 ? "  \u2022" : ""); AutomationProperties.SetName(b, name + (on > 0 ? ", " + on + " on" : "") + (season == now ? ", selected" : ""));
                }
            });
            return strip;
        }

        // With many devices, only the cameras start unfolded, so the whole list fits.
        bool Unfolded(string text)
        {
            string set; return settings.Picked.TryGetValue("list " + text, out set) ? set == "open" : !settings.Closed.Contains(text) && (text == "Cameras" || cameras.Count + audio.Count + inputs.Count <= 5);
        }

        // A category that opens and closes. Which ones are closed is remembered.
        void Group(string text, int count, string empty, Action fill)
        {
            var b = new Button { Content = (text.StartsWith("Speakers") ? "Speakers" : text) + "  (" + count + ")" }; b.SetResourceReference(StyleProperty, "Category");
            var holder = new ListBoxItem { Content = b, Focusable = false }; holder.SetResourceReference(StyleProperty, "Bare"); nav.Items.Add(holder);
            int first = nav.Items.Count; fill(); if (count == 0) Empty(empty);
            var inside = nav.Items.Cast<ListBoxItem>().Skip(first).ToList();
            Action show = delegate
            {
                bool open = Unfolded(text), here = inside.Any(i => (string)i.Tag == selected);
                foreach (var i in inside) i.Visibility = open ? Visibility.Visible : Visibility.Collapsed;
                b.Tag = open ? "open" : here ? "closed around the page" : "closed";
                AutomationProperties.SetName(b, text + ", " + count + (count == 1 ? " device" : " devices") + (open ? ", open" : ", closed"));
            };
            b.Click += delegate
            {
                settings.Picked["list " + text] = Unfolded(text) ? "closed" : "open";
                Try(settings.Save); show();
            };
            show(); categories.Add(show);
        }
        void Empty(string text) { var t = Text(text, "Quiet"); t.FontStyle = FontStyles.Italic; nav.Items.Add(new ListBoxItem { Content = t, IsEnabled = false, Focusable = false }); }

        void Item(string id, string name, string status, string icon)
        {
            var p = new StackPanel();
            var n = Text(name, null); n.TextWrapping = TextWrapping.NoWrap; n.TextTrimming = TextTrimming.CharacterEllipsis;
            var s = Text(status, "Quiet"); s.FontSize = 12; s.TextWrapping = TextWrapping.NoWrap; s.TextTrimming = TextTrimming.CharacterEllipsis;
            p.Children.Add(n); p.Children.Add(s); navStatus[id] = s;
            if (id.StartsWith("cam:")) s.SetResourceReference(TextBlock.ForegroundProperty, "Good");
            var item = new ListBoxItem { Content = p, Tag = id, ToolTip = name };
            if (compact)
            {
                var g = Text(icon, "Quiet"); g.FontFamily = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets"); g.FontSize = 22; g.Width = 38; g.VerticalAlignment = VerticalAlignment.Center;
                item.Content = null; var d = new DockPanel(); d.Children.Add(g); d.Children.Add(p); item.Content = d; item.SetResourceReference(StyleProperty, "Tile");
            }
            item.PreviewMouseLeftButtonUp += delegate { OpenPage(); };
            item.KeyDown += delegate(object o, Input.KeyEventArgs e) { if (e.Key == Input.Key.Enter) { e.Handled = true; OpenPage(); } };
            AutomationProperties.SetName(item, name + ", " + status);
            nav.Items.Add(item);
        }

        void OpenPage() { if (!compact) return; browsing = false; Arrange(); back.Focus(); }

        static string AudioStatus(AudioDevice a) { return (a.Muted ? "Muted" : a.Volume + "%") + (a.IsDefault ? ", in use" : ""); }

        void SlowTick()
        {
            if (Audio.Signature() != audioSignature) { Scan(); return; }
            foreach (var a in audio) { TextBlock t; if (navStatus.TryGetValue("aud:" + a.Id, out t)) t.Text = AudioStatus(a); }
            if (onSlow != null) onSlow();
        }

        // ---- pages

        void DropAside() { var a = aside; aside = null; if (a != null) a.Leave(); }

        void Leave() { if (onLeave != null) onLeave(); onLeave = onFast = onSlow = null; }

        public void Show(string id)
        {
            // A rescan re-selects the same camera; leave its page and preview alone.
            if (id == selected && id.StartsWith("cam:") && page.Children.Count > 0 && cameras.Any(c => "cam:" + c.Id == id && c.Controls.Count > 0)) return;
            Unpin(); spot = null;
            if (undoing != null && "Undo".Equals(undo.Content)) { undoing = null; noticeBar.Visibility = Visibility.Collapsed; }
            if (live != null && liveId == selected && page.Children.Count > 0)
            {
                aside = new Aside { Id = selected, Parts = page.Children.Cast<UIElement>().ToList(), Slow = onSlow, Leave = onLeave };
                onLeave = onFast = onSlow = null;
            }
            else Leave();
            if (id != selected) scroller.ScrollToTop();
            if (aside != null && aside.Id == id)
            {
                selected = id; page.Children.Clear();
                foreach (var part in aside.Parts) page.Children.Add(part);
                onSlow = aside.Slow; onLeave = aside.Leave; aside = null; Arrange();
                return;
            }
            selected = id; page.Children.Clear();
            var cam = cameras.FirstOrDefault(c => "cam:" + c.Id == id);
            var aud = audio.FirstOrDefault(a => "aud:" + a.Id == id);
            var inp = inputs.FirstOrDefault(i => "inp:" + i.Id == id);
            if (cam != null) CameraPage(cam); else if (aud != null) AudioPage(aud); else if (inp != null) InputPage(inp); else SettingsPage();
            Arrange();
        }

        void CameraPage(Camera cam)
        {
            Header(cam.Name, "Lens and picture settings apply in every app that uses this camera.");
            cam.Open(); Restore(cam);
            var refreshers = new List<Action>();
            Action refresh = delegate { foreach (var r in refreshers) r(); };

            var resets = new List<Func<Action>>();   // each resets its part and returns what undoes it
            page.Children.Add(Button("Reset to default settings", false, delegate { ResetCamera(cam, resets, refresh); }));
            ((Button)page.Children[page.Children.Count - 1]).HorizontalAlignment = HorizontalAlignment.Left; ((Button)page.Children[page.Children.Count - 1]).Margin = new Thickness(0, -8, 0, 18);
            Action advanced; Action stop = PreviewCards(cam, resets, out advanced);
            spot = "Camera/Picture";

            if (cam.Controls.Count == 0) { Card("No adjustable settings", "This camera doesn't let Windows change its picture."); foreach (var t in Inside(page.Children[page.Children.Count - 1])) At(t, null); }

            StackPanel card = null;
            foreach (var group in cam.Controls.GroupBy(c => c.Group))
            {
                spot = "Camera/" + group.Key; card = Card(group.Key, group.Key == "Framing" ? "These move the webcam itself, for every app. Most webcams only pan and tilt once you zoom in." : null);
                foreach (var each in group)
                {
                    var c = each; bool loading = false;
                    if (c.Choices != null) { card.Children.Add(ChoiceRow(cam, c, refreshers)); continue; }
                    var s = new Slider { Minimum = c.Min, Maximum = c.Max, SmallChange = c.Step, LargeChange = Math.Max(c.Step, (c.Max - c.Min) / 10) };
                    var shown = Text("", "Quiet");
                    var auto = c.CanAuto && c.CanManual ? new Toggle { Content = "Auto" } : null;
                    Action read = delegate
                    {
                        int v; bool a;
                        loading = true;
                        if (c.Read(out v, out a)) { s.Value = v; shown.Text = c.Show(v); s.IsEnabled = c.CanManual && !a; if (auto != null) auto.IsChecked = a; }
                        else { s.IsEnabled = false; shown.Text = "n/a"; }
                        loading = false;
                    };
                    s.ValueChanged += delegate
                    {
                        if (loading) return;
                        shown.Text = c.Show((int)Math.Round(s.Value));
                        if (!c.Write((int)Math.Round(s.Value), false)) { Say(c.Label + " wasn't accepted by the camera."); read(); }
                        Changed(cam);
                    };
                    if (auto != null) auto.Click += delegate
                    {
                        if (!c.Write((int)Math.Round(s.Value), auto.IsChecked == true)) Say(c.Label + " wasn't accepted by the camera.");
                        read(); Changed(cam);
                    };
                    read(); refreshers.Add(read);
                    card.Children.Add(Row(c.Label, s, shown, auto));
                }
            }
            if (card != null) { var back = Button("Reset lens and picture only", false, delegate { foreach (var c in cam.Controls) c.Reset(); refresh(); Changed(cam); }); back.HorizontalAlignment = HorizontalAlignment.Left; back.Margin = new Thickness(0, 12, 0, 0); card.Children.Add(back); }
            spot = "Advanced"; advanced(); spot = "Profiles"; ProfilesCard(cam, refresh); spot = null;
            onSlow = delegate { if (System.Windows.Input.Mouse.LeftButton != System.Windows.Input.MouseButtonState.Pressed) refresh(); };
            onLeave = delegate { stop(); Keep(); cam.Close(); };
        }

        // A setting with named options: a switch for off and on, otherwise a button for each.
        UIElement ChoiceRow(Camera cam, CameraControl c, List<Action> refreshers)
        {
            var row = new DockPanel { Margin = new Thickness(0, 6, 0, 6), MinHeight = 30 }; int now = -1; Action read = null;
            Action<int> set = delegate(int v) { if (!c.Write(v, false)) Say(c.Label + " wasn't accepted by the camera."); now = -1; read(); Changed(cam); };
            if (c.Choices.Length == 2)
            {
                var on = new Toggle { Content = c.Label }; row.Children.Add(on); on.Click += delegate { set(on.IsChecked == true ? 1 : 0); };
                read = delegate { int v; bool a; on.IsEnabled = c.Read(out v, out a); on.IsChecked = on.IsEnabled && v == 1; };
            }
            else
            {
                var options = new WrapPanel(); DockPanel.SetDock(options, Dock.Right); row.Children.Add(options);
                var l = Text(c.Label, null); l.VerticalAlignment = VerticalAlignment.Center; row.Children.Add(l);
                read = delegate
                {
                    int v; bool a; if (!c.Read(out v, out a) || v == now) return;
                    now = v; options.Children.Clear();
                    for (int i = c.Min; i <= c.Max; i++)
                    {
                        int value = i; var b = Button(c.Choices[i], i == v, delegate { set(value); }); b.Margin = new Thickness(6, 0, 0, 0); b.Padding = new Thickness(11, 6, 11, 6);
                        AutomationProperties.SetName(b, c.Label + " " + c.Choices[i] + (i == v ? ", selected" : "")); options.Children.Add(b);
                    }
                };
            }
            read(); refreshers.Add(read);
            return row;
        }

        void ResetCamera(Camera cam, List<Func<Action>> resets, Action refresh)
        {
            var before = cam.Snapshot(); var refused = new List<string>();
            foreach (var c in cam.Controls) if (!c.Reset()) refused.Add(c.Label);
            var undos = resets.Select(r => r()).ToList(); refresh(); Changed(cam);
            Say((refused.Count == 0 ? "This camera is back to its default settings." : "Reset, but the camera didn't accept: " + string.Join(", ", refused) + ".") + " Saved filters, profiles and backgrounds are still here.",
                delegate { ApplyLook(cam, before); foreach (var u in undos) u(); refresh(); Changed(cam); });
        }

        // Preview, filters and the pop-out window. Returns what turns the camera off.
        Action PreviewCards(Camera cam, List<Func<Action>> resets, out Action advanced)
        {
            spot = "-";
            var view = Card(null, null);
            var picture = new Image { Stretch = Stretch.Uniform }; AutomationProperties.SetName(picture, "Camera preview");
            const string offText = "Click here to start the preview";
            var off = new Button { Content = offText }; off.SetResourceReference(StyleProperty, "Start");
            var frame = new Border { Height = 340, CornerRadius = new CornerRadius(8), BorderThickness = new Thickness(1), Margin = new Thickness(0, 0, 0, 12), Child = off };
            frame.SetResourceReference(Border.BackgroundProperty, "Ground"); frame.SetResourceReference(Border.BorderBrushProperty, "Line");
            // Holds the focus for the arrow keys; unlike a plain border, screen readers can see it.
            var stand = new UserControl { Content = frame, Focusable = false }; stand.SetResourceReference(FocusVisualStyleProperty, "Focus"); view.Children.Add(stand); var under = new StackPanel(); view.Children.Add(under);

            Tune tune; if (!settings.Tunes.TryGetValue(cam.Id, out tune)) tune = new Tune();
            // The picture with thin lines over it, in thirds, for lining things up. Only seen here.
            var thirds = new Image { Stretch = Stretch.Uniform, IsHitTestVisible = false, Visibility = Visibility.Collapsed }; var seen = new Grid(); seen.Children.Add(picture); seen.Children.Add(thirds);
            Filter filter; if (!settings.Using.TryGetValue(cam.Id, out filter)) filter = new Filter();
            Framing framing; framing = settings.Framings.TryGetValue(cam.Id, out framing) && framing != null ? framing.Checked() : new Framing();
            var modes = cam.Modes(); VideoMode quality; settings.Quality.TryGetValue(cam.Id, out quality);
            var usual = modes.OrderBy(m => Math.Abs(m.Height - 720) * 100 + Math.Abs(m.Fps - 30)).FirstOrDefault(); Action<VideoMode> pick = null;
            if (!modes.Any(m => m.Same(quality))) quality = usual;
            string scene; settings.Backgrounds.TryGetValue(cam.Id, out scene); if (scene != null) scene = Backdrops.Known(scene) ?? "Soft blur";   // when the file has gone, the room still stays hidden
            CameraPreview preview = null; WriteableBitmap bitmap = null; Window popout = null; Image popped = null; bool watched = true;
            var status = Text("", "Quiet"); status.Margin = new Thickness(0, 0, 0, 10); under.Children.Add(status);
            Action<bool> track = null; bool faceTold = false, handTold = false;
            int counted = 0, slowFor = 0; var meter = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) }; var since = new System.Diagnostics.Stopwatch();
            meter.Tick += delegate
            {
                int now = preview.Count, fps = (int)Math.Round((now - counted) / since.Elapsed.TotalSeconds); counted = now; since.Restart();
                slowFor = quality != null && fps < quality.Fps * 0.8 ? slowFor + 1 : 0;
                if (!handTold && preview.Hands != null && preview.Hands.Problem != null) { handTold = true; Say(preview.Hands.Problem); }
                string trouble = preview.Behind.Problem; if (trouble != null) { preview.Behind.Problem = null; Say(trouble); }
                if (!faceTold && preview.Finder != null && preview.Finder.Problem != null) { faceTold = true; Say(preview.Finder.Problem); track(false); }
                status.Text = preview.Width + " \u00D7 " + preview.Height + ", " + fps + " frames a second"
                    + (preview.Following && !preview.FaceInView ? ". Looking for a face" : "")
                    + (slowFor > 4 ? ". That's fewer than you picked. Webcams often slow down in dim light, so try more light, or turn off Auto next to Exposure." + (quality.Height > 1080 || quality.Fps > 30 ? " A lower quality or fewer effects also help." : "") : "");
            };

            // Moving around the picture: drag it, zoom with the slider or the wheel, or use the keyboard.
            var zoom = new Slider { Minimum = 100, Maximum = Framing.MaxZoom * 100, SmallChange = 5, LargeChange = 25 }; var zoomed = Text("", "Quiet"); bool zooming = false;
            Button whole = null;
            Action showZoom = delegate { zooming = true; zoom.Value = framing.Zoom * 100; zoomed.Text = Math.Round(framing.Zoom * 100) + "%"; whole.IsEnabled = !framing.IsWhole(); zooming = false; };
            Action<Framing> move = delegate(Framing f)
            {
                framing = f; if (preview != null) preview.Framing = f;
                settings.Framings[cam.Id] = f; saveSoon.Stop(); saveSoon.Start(); showZoom();
            };
            // Whether the picture is on screen, here or in its own window.
            Action look = null; look = delegate { looked = look; watched = picture.IsVisible && WindowState != WindowState.Minimized || popped != null && popped.IsVisible && popout != null && popout.WindowState != WindowState.Minimized; };
            picture.IsVisibleChanged += delegate { look(); };
            Action<Image> grab = delegate(Image image)
            {
                bool held = false, moved = false; Point from = new Point(); Framing began = null;
                image.Cursor = Input.Cursors.SizeAll;
                image.MouseLeftButtonDown += delegate(object o, Input.MouseButtonEventArgs e)
                {
                    e.Handled = true; if (image == picture) stand.Focus();
                    if (e.ClickCount == 2) { track(false); move(new Framing()); return; }
                    from = e.GetPosition(image); began = null; moved = false; held = image.CaptureMouse();
                };
                image.MouseMove += delegate(object o, Input.MouseEventArgs e)
                {
                    if (!held) return;
                    var by = e.GetPosition(image) - from; if (!moved && by.Length < 4) return;
                    if (!moved) { track(false); began = framing; }   // taking hold of the picture takes over from face tracking
                    moved = true; move(began.Drag(by.X / image.ActualWidth, by.Y / image.ActualHeight));
                };
                image.MouseLeftButtonUp += delegate { image.ReleaseMouseCapture(); };
                image.LostMouseCapture += delegate { held = false; };
                image.MouseWheel += delegate(object o, Input.MouseWheelEventArgs e)
                {
                    var at = e.GetPosition(image); e.Handled = true;
                    move(framing.ZoomTo(framing.Zoom * Math.Pow(1.1, e.Delta / 120.0), at.X / image.ActualWidth, at.Y / image.ActualHeight));
                };
            };
            grab(picture);
            AutomationProperties.SetName(stand, "Camera picture. Arrow keys move it, plus and minus zoom.");
            stand.KeyDown += delegate(object o, Input.KeyEventArgs e)
            {
                e.Handled = true;
                if (e.Key == Input.Key.Left || e.Key == Input.Key.Right || e.Key == Input.Key.Up || e.Key == Input.Key.Down) track(false);
                if (e.Key == Input.Key.Left) move(framing.Drag(0.05, 0));
                else if (e.Key == Input.Key.Right) move(framing.Drag(-0.05, 0));
                else if (e.Key == Input.Key.Up) move(framing.Drag(0, 0.05));
                else if (e.Key == Input.Key.Down) move(framing.Drag(0, -0.05));
                else if (e.Key == Input.Key.Add || e.Key == Input.Key.OemPlus) move(framing.ZoomTo(framing.Zoom * 1.1));
                else if (e.Key == Input.Key.Subtract || e.Key == Input.Key.OemMinus) move(framing.ZoomTo(framing.Zoom / 1.1));
                else e.Handled = false;
            };
            whole = Small("\uE9A6", "Show the whole picture", delegate { track(false); move(new Framing()); });
            zoom.ValueChanged += delegate { if (!zooming) move(framing.ZoomTo(zoom.Value / 100)); };
            showZoom();

            var follow = new Toggle { Content = "Follow my face", IsChecked = settings.FollowFace, Margin = new Thickness(0, 6, 22, 6) };
            track = delegate(bool on)
            {
                follow.IsChecked = on;
                if (settings.FollowFace != on) { settings.FollowFace = on; saveSoon.Stop(); saveSoon.Start(); }
                // Following needs room to move, and stopping leaves the picture where it is.
                if (on && framing.Zoom < 1.2) move(framing.ZoomTo(1.7));
                if (preview == null) return;
                if (!on && preview.Following) move(preview.Shown);
                preview.Follow(on);
            };
            follow.Click += delegate { track(follow.IsChecked == true); };

            Button toggle = null, photo = null, pop = null; var bursts = new List<Button>();
            Action<bool> ready = delegate(bool yes) { photo.IsEnabled = pop.IsEnabled = yes; foreach (var b in bursts) b.IsEnabled = yes; stand.Focusable = stand.IsTabStop = yes; };
            Action halt = delegate { meter.Stop(); status.Text = ""; if (preview != null) preview.Dispose(); preview = null; };
            Action stop = delegate
            {
                meter.Stop(); status.Text = "";
                if (preview != null) { preview.Dispose(); if (live == preview) { live = null; EffectKeys(false); if (pipe != null) pipe.Clear(); } }
                preview = null; bitmap = null; picture.Source = null; frame.Child = off; off.Content = offText;
                toggle.Content = "Turn on preview"; ready(false);
                if (popout != null) { var w = popout; popout = null; w.Close(); }
            };
            Action start = delegate
            {
                DropAside();   // one camera at a time
                try
                {
                    var p = new CameraPreview(cam, quality) { Pipe = pipe, Filter = filter, Mirror = settings.Mirror, Tune = tune, Framing = framing, LockZoom = settings.LockZoom, Entry = EntryOf(cam.Id) };
                    preview = p; p.Effects.On = settings.Effects.ToArray(); p.Gestures = settings.Playing(); p.Background = scene;
                    var b = bitmap = new WriteableBitmap(p.Width, p.Height, 96, 96, PixelFormats.Bgr32, null);
                    var shown = new byte[p.Width * p.Height * 4]; int busy = 0;
                    p.FrameReady = delegate(byte[] pixels)
                    {
                        // Nothing to draw while nobody can see it; other apps still get every picture.
                        if (!watched) return;
                        // Skip a frame rather than queue up if the window is still drawing the last one.
                        if (System.Threading.Interlocked.Exchange(ref busy, 1) == 1) return;
                        Buffer.BlockCopy(pixels, 0, shown, 0, shown.Length);
                        Dispatcher.BeginInvoke((Action)delegate { b.WritePixels(new Int32Rect(0, 0, p.Width, p.Height), shown, p.Width * 4, 0); System.Threading.Interlocked.Exchange(ref busy, 0); });
                    };
                    picture.Source = b; thirds.Source = Thirds(p.Width, p.Height); frame.Child = seen; if (popped != null) popped.Source = b; look();
                    if (settings.FollowFace) track(true);
                    p.Run(); counted = 0; slowFor = 0; since.Restart(); meter.Start(); toggle.Content = "Turn off preview"; ready(true);
                    live = p; liveId = "cam:" + cam.Id; end = stop; beganFor = null; EffectKeys(settings.EffectShortcuts);
                }
                catch (COMException) { stop(); off.Content = "No preview available. Another app is probably using this webcam. Click to try again."; Say("The preview couldn't start. Another app is probably using this camera. Close it and try again."); }
            };
            Action flip = delegate { if (preview != null) stop(); else start(); };
            begin = delegate { if (preview == null) start(); };
            stand.Tag = flip; off.Click += delegate { flip(); }; toggle = Button("Turn on preview", true, flip);
            photo = Small("\uE722", "Save a photo", delegate
            {
                var still = BitmapFrame.Create(bitmap.Clone());
                var ask = new Microsoft.Win32.SaveFileDialog { Filter = "PNG picture|*.png", FileName = "Photo " + DateTime.Now.ToString("yyyy-MM-dd HH.mm.ss") };
                if (ask.ShowDialog(this) != true) return;
                Try(delegate { var png = new PngBitmapEncoder(); png.Frames.Add(still); using (var f = File.Create(ask.FileName)) png.Save(f); });
            });
            pop = Small("\uE8A7", "Open in its own window", delegate
            {
                if (popout != null) { popout.Activate(); return; }
                popout = new Window { Title = "Deskside camera", Width = 800, Height = 640, Background = Brushes.Black, Content = popped = new Image { Source = bitmap, Stretch = Stretch.Uniform } };
                Look.Frame(popout); grab(popped); popped.IsVisibleChanged += delegate { look(); }; popout.StateChanged += delegate { look(); };
                popout.Closed += delegate { popout = null; popped = null; };
                popout.Show();
            });
            var small = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right }; foreach (var b in new[] { whole, photo, pop }) small.Children.Add(b);
            var first = new DockPanel { LastChildFill = false, Margin = new Thickness(0, 0, -8, 4) }; DockPanel.SetDock(small, Dock.Right); first.Children.Add(small); first.Children.Add(toggle); under.Children.Add(first);
            var zoomRow = Row("Zoom in", zoom, zoomed, null); zoomRow.Margin = new Thickness(0, 0, 0, 2); under.Children.Add(zoomRow);
            var switches = new WrapPanel { Margin = new Thickness(0, 4, 0, 0) }; under.Children.Add(switches); switches.Children.Add(follow);
            var hold = new Toggle { Content = "Lock the zoom", IsChecked = settings.LockZoom, Margin = new Thickness(0, 6, 22, 6) };
            RoutedEventHandler holdSet = delegate { settings.LockZoom = hold.IsChecked == true; if (preview != null) preview.LockZoom = settings.LockZoom; Try(settings.Save); }; hold.Checked += holdSet; hold.Unchecked += holdSet;
            switches.Children.Add(hold);

            var share = new Toggle { Content = "Use in Discord, OBS and other apps", IsChecked = CameraSetup.IsOn, Margin = new Thickness(0, 6, 0, 2) };
            var pickIt = Text("", "Quiet"); pickIt.FontSize = 12;
            Action explain = delegate
            {
                pickIt.Text = share.IsChecked == true ? "In the other app, pick Deskside Camera as the camera." : "Adds a camera called Deskside Camera to your other apps.";
                string how = share.IsChecked == true
                    ? "In Discord, open User Settings, then Voice & Video, and pick Deskside Camera. In OBS, add a Video Capture Device and pick Deskside Camera. If it isn't listed, restart that app. Your webcam turns on when the app needs it, and off again afterwards. You can close this window, but keep Deskside running."
                        + (entries.Count > 1 ? " Each of your webcams is also listed by its own name, starting with Deskside. Pick one of those to use that webcam." : "")
                    : "Adds a camera called Deskside Camera that shows this picture with its filters and effects."; share.ToolTip = Tip(how); pickIt.ToolTip = Tip(how);
            };
            share.Click += delegate
            {
                bool want = share.IsChecked == true;
                Try(delegate
                {
                    if (want) { CameraSetup.TurnOn(); if (pipe == null) pipe = FramePipe.Create(); ShareCameras(); }
                    else { if (preview != null) preview.Pipe = null; if (pipe != null) pipe.Clear(); CameraSetup.TurnOff(); entries.Clear(); }
                });
                share.IsChecked = CameraSetup.IsOn;
                if (preview != null) preview.Pipe = share.IsChecked == true ? pipe : null;
                explain();
            };
            explain(); under.Children.Add(share); under.Children.Add(pickIt); pickIt.Margin = new Thickness(45, 0, 0, 0);

            follow.ToolTip = Tip("Keeps you in the middle as you move, by moving the zoomed-in picture. Dragging the picture turns this off. Faces are found on this PC and nothing is saved.");
            hold.ToolTip = Tip("While following you, keeps your face the same size as you move back and forward. When off, the picture zooms out to look for you if it loses your face.");
            picture.ToolTip = Tip("Drag to move the picture, scroll to zoom, double-click to see it all."); ToolTipService.SetInitialShowDelay(picture, 1200);

            spot = "Camera/Quality";
            if (modes.Count > 0)
            {
                var q = Card("Quality", "What the webcam sends to Deskside, up to 4K. Only what this webcam can do is listed. Discord and other apps pick their own size for the call, so others may see less than this.");
                var sizes = new WrapPanel(); var rates = new WrapPanel(); Action show = null;
                pick = delegate(VideoMode m)
                {
                    if (m.Same(quality)) return;
                    quality = m; settings.Quality[cam.Id] = m; Try(settings.Save); show();
                    if (preview != null) { halt(); start(); }   // the camera can only change this while stopped
                };
                show = delegate
                {
                    sizes.Children.Clear(); rates.Children.Clear();
                    foreach (var each in modes.GroupBy(m => m.Height))
                    {
                        var here = each.ToList(); bool on = here[0].Height == quality.Height;
                        string size = here[0].Height == 2160 ? "4K" : here[0].Height + "p"; var b = Button(size, on, delegate { pick(here.OrderBy(m => Math.Abs(m.Fps - quality.Fps)).First()); });
                        b.ToolTip = here[0].Width + " \u00D7 " + here[0].Height; AutomationProperties.SetName(b, size + (on ? ", selected" : "")); sizes.Children.Add(b);
                    }
                    foreach (var each in modes.Where(m => m.Height == quality.Height))
                    {
                        var m = each; bool on = m.Same(quality); var b = Button(m.Fps.ToString(), on, delegate { pick(m); });
                        AutomationProperties.SetName(b, m.Fps + " frames a second" + (on ? ", selected" : "")); rates.Children.Add(b);
                    }
                };
                show();
                var h1 = Text("Resolution", null); h1.FontWeight = FontWeights.SemiBold; h1.Margin = new Thickness(0, 0, 0, 6);
                var h2 = Text("Frames a second", null); h2.FontWeight = FontWeights.SemiBold; h2.Margin = new Thickness(0, 8, 0, 6);
                q.Children.Add(h1); q.Children.Add(sizes); q.Children.Add(h2); q.Children.Add(rates);
            }

            spot = "Effects|Gestures|Keep on";
            var fx0 = Card("Special effects", "Tap one while your camera is on. It plays once over your picture. Right-click one to choose its hotkey.");
            var fx = At(new StackPanel(), "Effects"); fx0.Children.Add(fx);
            CheckBox keys = null; var names = new List<Action>(); Action rename = delegate { foreach (var n in names) n(); keys.IsChecked = settings.EffectShortcuts; };
            foreach (var set in EffectEngine.BurstGroups)
            {
              Action again; var once = Menu(fx, "once", set.Key, set.Value.Length, null, true, out again);
              foreach (string each in set.Value)
              {
                string burst = each; int i = Array.IndexOf(EffectEngine.Bursts, burst);
                var b = Button(burst, false, delegate { if (preview != null) preview.Effects.Burst(burst); });
                bursts.Add(b);
                Action name = delegate
                {
                    int k = Hotkey(burst); bool own = settings.Hotkeys.ContainsKey(burst) && k != 0; b.Content = burst + (own ? "  \u00B7  " + HotkeyName(k) : "");
                    b.ToolTip = k == 0 ? "Right-click to give it a hotkey" : HotkeyName(k) + (settings.EffectShortcuts ? "" : " when hotkeys are on") + ". Right-click to change it"; AutomationProperties.SetName(b, burst); AutomationProperties.SetHelpText(b, (string)b.ToolTip);
                };
                name(); names.Add(name); ToolTipService.SetShowOnDisabled(b, true);
                // The button is off while the camera is, so what's around it listens.
                var around = new Border { Background = Brushes.Transparent, Child = b }; once.Children.Add(around);
                around.MouseRightButtonUp += delegate(object o, Input.MouseButtonEventArgs e) { e.Handled = true; RecordHotkey(burst, rename); };
                b.KeyDown += delegate(object o, Input.KeyEventArgs e) { if (e.Key == Input.Key.Apps || (e.Key == Input.Key.System && e.SystemKey == Input.Key.F10 && Input.Keyboard.Modifiers == Input.ModifierKeys.Shift)) { e.Handled = true; RecordHotkey(burst, rename); } };
              }
            }
            keys = new Toggle { Content = "Hotkeys work from any app", IsChecked = settings.EffectShortcuts, Margin = new Thickness(0, 10, 0, 14) };
            keys.Click += delegate { settings.EffectShortcuts = keys.IsChecked == true; Try(settings.Save); EffectKeys(settings.EffectShortcuts && live != null); rename(); };
            fx.Children.Add(keys);
            var byHand = At(new StackPanel { Margin = new Thickness(0, 2, 0, 0) }, "Gestures"); fx0.Children.Add(byHand);
            GestureRows(byHand, delegate { if (preview != null) preview.Gestures = settings.Playing(); });
            fx = At(new StackPanel(), "Keep on"); fx0.Children.Add(fx);
            var stay = At(Text("Keep on", null), "-"); stay.FontWeight = FontWeights.SemiBold; stay.Margin = new Thickness(0, 12, 0, 6); fx.Children.Add(stay);
            fx.Children.Add(At(Text("Use as many as you like together. Hats, glasses, masks and faces follow your head and lean with it.", "Quiet"), "-"));
            var lasting = new List<CheckBox>(); Action onOff = delegate { foreach (var strip in fx.Children.OfType<Strip>()) strip.Shows[0](); };
            foreach (var set in EffectEngine.Groups)
            {
              var here = set.Value; Action count; var some = Menu(fx, "keep", set.Key, here.Length, delegate { return here.Count(settings.Effects.Contains); }, false, out count);
              foreach (string each in set.Value)
              {
                string name = each;
                var c = new Toggle { Content = name, IsChecked = settings.Effects.Contains(name), Width = 160, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 4, 0, 4) };
                RoutedEventHandler flick = delegate
                {
                    settings.Effects.Remove(name); if (c.IsChecked == true) settings.Effects.Add(name);
                    if (preview != null) preview.Effects.On = settings.Effects.ToArray();
                    count(); some.Dispatcher.BeginInvoke(onOff, DispatcherPriority.Background); saveSoon.Stop(); saveSoon.Start();
                };
                c.Checked += flick; c.Unchecked += flick; lasting.Add(c); some.Children.Add(c);
              }
            }
            var none = Button("Turn off all effects", false, delegate { foreach (var c in lasting) c.IsChecked = false; }); none.HorizontalAlignment = HorizontalAlignment.Left; none.Margin = new Thickness(0, 12, 0, 0); fx.Children.Add(none);
            ready(false);

            spot = "Filters|Adjust";
            var card = Card("Filters", "Filters show here, in the pop-out window and in Deskside Camera. An app that uses the webcam directly still gets the plain picture.");
            var ready0 = At(new StackPanel(), "Filters"); card.Children.Add(ready0);
            var chips = new StackPanel(); ready0.Children.Add(chips);
            var sliders = new List<Action>(); var folded = new List<Action>(); Action fill = null;
            Action<Filter> use = delegate(Filter f)
            {
                filter = f; if (preview != null) preview.Filter = f;
                settings.Using[cam.Id] = f; saveSoon.Stop(); saveSoon.Start();
            };
            fill = delegate
            {
                foreach (var a in folded) a();
                chips.Children.Clear();
                foreach (var set in Filter.Sets.Select(x => new { Name = x.Key, All = x.Value.AsEnumerable() }).Concat(new[] { new { Name = "My filters", All = settings.Filters.OrderBy(p => p.Key).AsEnumerable() } }))
                {
                  if (!set.All.Any()) continue;
                  var plain = new Filter(); var all = set.All.Where(x => !x.Value.Same(plain)).ToList(); Func<int> used = delegate { return all.Any(x => x.Value.Same(filter)) ? 1 : 0; };
                  var some = new Tiles { Margin = new Thickness(0, 2, 0, 8), Short = set.Name != "My filters" }; Menu(chips, some, "filter", set.Name, all.Count, " filters", used);
                  // "None" comes first everywhere, so a filter can be turned off from any category.
                  foreach (var each in Filter.Ready.Where(x => x.Key == "None").Concat(set.All.Where(x => x.Key != "None")))
                  {
                    var f = each.Value; string name = each.Key; bool mine = settings.Filters.ContainsKey(name) && settings.Filters[name] == f, on = f.Same(filter);
                    Action choose = delegate { use(f.Copy()); foreach (var s in sliders) s(); fill(); };
                    var chip = Button(name, on, choose);
                    AutomationProperties.SetName(chip, name + (on ? ", selected" : ""));
                    if (!mine) { some.Children.Add(chip); continue; }
                    var both = new DockPanel(); some.Children.Add(both); chip.Margin = new Thickness(0, 0, 2, 8);
                    var remove = Button("\u00D7", false, delegate { settings.Filters.Remove(name); Try(settings.Save); fill(); });
                    remove.Padding = new Thickness(9, 7, 9, 7); remove.ToolTip = "Delete " + name; AutomationProperties.SetName(remove, "Delete " + name);
                    DockPanel.SetDock(remove, Dock.Right); both.Children.Add(remove); both.Children.Add(chip);
                  }
                }
            };
            fill();
            var mirror = new Toggle { Content = "Mirror the picture", IsChecked = settings.Mirror, Margin = new Thickness(0, 6, 22, 6) };
            mirror.Click += delegate { settings.Mirror = mirror.IsChecked == true; if (preview != null) preview.Mirror = settings.Mirror; Try(settings.Save); };
            switches.Children.Add(mirror);
            var adjust = At(new StackPanel(), "Adjust"); card.Children.Add(adjust); card = adjust;

            var hand = At(Text("Adjust it yourself", null), "-"); hand.FontWeight = FontWeights.SemiBold; hand.Margin = new Thickness(0, 10, 0, 4); card.Children.Add(hand);
            foreach (var group in Filter.All.GroupBy(x => x.Group))
            {
                var inside = new StackPanel { Margin = new Thickness(0, 2, 0, 8) }; var here = group.ToList(); folded.Add(Menu(card, inside, "adjust", group.Key, here.Count, " sliders", delegate { return here.Count(x => filter.Get(x.Key) != 0); }));
                foreach (var each in group)
                {
                    var x = each; bool loading = false;
                    var s = new Slider { Minimum = x.Min, Maximum = x.Max, SmallChange = 1, LargeChange = 10 }; var shown = Text("", "Quiet");
                    Action read = delegate { loading = true; s.Value = filter.Get(x.Key); shown.Text = filter.Get(x.Key).ToString(); loading = false; };
                    s.ValueChanged += delegate
                    {
                        if (loading) return;
                        shown.Text = ((int)Math.Round(s.Value)).ToString();
                        use(filter.With(x.Key, (int)Math.Round(s.Value))); fill();
                    };
                    read(); sliders.Add(read); inside.Children.Add(Row(x.Label, s, shown, null));
                }
            }
            var box = new TextBox { Width = 180, MaxLength = 40, Margin = new Thickness(0, 0, 8, 8) }; AutomationProperties.SetName(box, "Name for this filter");
            var label = Text("Name", null); label.Margin = new Thickness(0, 7, 8, 0);
            var row = new WrapPanel { Margin = new Thickness(0, 14, 0, 0) }; row.Children.Add(label); row.Children.Add(box);
            row.Children.Add(Button("Save as my filter", false, delegate
            {
                string name = box.Text.Trim();
                if (name == "") { Say("Give the filter a name first."); box.Focus(); return; }
                if (Filter.Ready.Any(p => string.Equals(p.Key, name, StringComparison.OrdinalIgnoreCase))) { Say(name + " is a built-in filter. Pick another name."); box.Focus(); return; }
                settings.Filters[name] = filter.Copy(); Try(settings.Save); box.Clear(); fill();
            }));
            card.Children.Add(row);

            Action<string> behind = BackgroundCard(cam, delegate { return scene; }, delegate(string key) { scene = key; if (preview != null) preview.Background = key; }, delegate { if (preview != null) preview.Behind.Release(1500); });

            Action<Filter, Framing, bool, bool, VideoMode, List<string>> put = delegate(Filter f, Framing place, bool flipped, bool following, VideoMode size, List<string> on)
            {
                use(f.Copy()); foreach (var s in sliders) s(); fill();
                settings.Mirror = flipped; mirror.IsChecked = flipped; if (preview != null) preview.Mirror = flipped;
                settings.Effects = on.ToList(); foreach (var c in lasting) c.IsChecked = on.Contains((string)c.Content);
                if (preview != null) preview.Effects.On = on.ToArray();
                track(false); move(place); if (following) track(true);
                if (size != null) pick(size);
                Try(settings.Save);
            };
            // ---- advanced settings, worked out on this PC, so any webcam has them
            var tuned = new List<Action>();
            Action<Tune> retune = delegate(Tune t)
            {
                tune = t; if (preview != null) preview.Tune = t; settings.Tunes[cam.Id] = t; saveSoon.Stop(); saveSoon.Start();
                thirds.Visibility = t.Get("grid") > 0 ? Visibility.Visible : Visibility.Collapsed; foreach (var a in tuned) a();
            };
            thirds.Visibility = tune.Get("grid") > 0 ? Visibility.Visible : Visibility.Collapsed;
            profileNow = delegate
            {
                return new Profile { Tune = tune, Filter = filter, Framing = framing, Quality = quality, Effects = settings.Effects, Background = scene ?? "", Mirror = settings.Mirror, FollowFace = settings.FollowFace, LockZoom = settings.LockZoom, Gestures = settings.Gestures, GestureEffects = settings.GestureEffects }.Copy();
            };
            profileTo = delegate(Profile saved)
            {
                // The background goes first, so the room doesn't show in between. When its file has gone, the room still stays hidden.
                var p = saved.Copy(); if (p.Background != null) behind(p.Background == "" ? null : Backdrops.Known(p.Background) ?? "Soft blur");
                if (p.Tune != null) retune(p.Tune); if (p.LockZoom != null) hold.IsChecked = p.LockZoom;
                if (p.Gestures != null) { settings.Gestures = p.Gestures.Value; settings.GestureEffects = p.GestureEffects ?? new Dictionary<string, string>(); if (preview != null) preview.Gestures = settings.Playing(); gesturesShown(); }
                put(p.Filter ?? filter, p.Framing != null ? p.Framing.Checked() : framing, p.Mirror ?? settings.Mirror, p.FollowFace ?? settings.FollowFace, modes.FirstOrDefault(m => m.Same(p.Quality)), p.Effects ?? settings.Effects);
            };
            advanced = delegate { AdvancedCard(delegate { return tune; }, retune, tuned); };

            resets.Add(delegate { string was = scene; behind(null); return delegate { behind(was); }; });
            resets.Add(delegate
            {
                var t = tune; retune(new Tune()); return delegate { retune(t); };
            });
            resets.Add(delegate
            {
                var f = filter; var place = framing; bool flipped = settings.Mirror, following = settings.FollowFace; var size = quality; var on = settings.Effects.ToList(); bool held = settings.LockZoom;
                put(new Filter(), new Framing(), false, false, usual, new List<string>()); hold.IsChecked = true;
                return delegate { hold.IsChecked = held; put(f, place, flipped, following, size, on); };
            });
            return stop;
        }

        // What shows behind the person. Returns what picks another one, or none.
        Action<string> BackgroundCard(Camera cam, Func<string> now, Action<string> show, Action release)
        {
            spot = "Background"; var card = Card("Background", "Takes your room out of the picture and puts something else behind you. It works on this PC, and nothing is sent anywhere.");
            var on = new Toggle { Content = "Remove my background", Margin = new Thickness(0, 4, 0, 8) }; card.Children.Add(on); on.ToolTip = Tip("Finds you in the picture and hides everything else. An even light from the front gives the cleanest edges.");
            var marks = new Dictionary<string, Action>(); var counts = new List<Action>(); Action<string> use = null;
            use = delegate(string key)
            {
                key = Backdrops.Known(key); show(key); on.IsChecked = key != null; if (key == null) settings.Backgrounds.Remove(cam.Id); else { settings.Backgrounds[cam.Id] = key; settings.LastBackground = key; }
                saveSoon.Stop(); saveSoon.Start(); foreach (var a in marks.Values) a(); foreach (var a in counts) a(); foreach (var strip in card.Children.OfType<Strip>()) strip.Shows[0]();
            };
            on.Click += delegate { use(on.IsChecked == true ? Backdrops.Known(settings.LastBackground) ?? "Soft blur" : null); }; on.IsChecked = now() != null;
            Func<string, string, bool, Button> tile = delegate(string key, string name, bool moves)
            {
                var image = new Image { Source = Thumbs.Blank, Stretch = Stretch.Uniform }; RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.HighQuality); bool asked = false;
                image.SizeChanged += delegate { image.Clip = new RectangleGeometry(new Rect(0, 0, image.ActualWidth, image.ActualHeight), 5, 5); };
                image.IsVisibleChanged += delegate { if (image.IsVisible && !asked) { asked = true; Thumbs.Want(key, delegate(BitmapSource b) { image.Source = b; }); } };
                var under = new TextBlock { Text = name, FontSize = 11.5, TextTrimming = TextTrimming.CharacterEllipsis, TextWrapping = TextWrapping.NoWrap, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(2, 4, 2, 0) };
                var line = new Border { BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(5), IsHitTestVisible = false }; line.SetResourceReference(Border.BorderBrushProperty, "Line"); var framed = new Grid(); framed.Children.Add(image); framed.Children.Add(line);
                if (moves) framed.Children.Add(new Border { Background = new SolidColorBrush(Color.FromArgb(150, 0, 0, 0)), CornerRadius = new CornerRadius(4), Padding = new Thickness(5, 1, 5, 2), Margin = new Thickness(5), HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, IsHitTestVisible = false, Child = new TextBlock { Text = "Moving", FontSize = 9.5, Foreground = Brushes.White } });
                var both = new StackPanel(); both.Children.Add(framed); both.Children.Add(under); var b1 = Button("", false, delegate { use(key); }); b1.SetResourceReference(StyleProperty, "Scene"); b1.Content = both; b1.Margin = new Thickness(-4, 0, 4, 2); b1.ToolTip = moves ? name + ", animated" : name; if (moves) AutomationProperties.SetHelpText(b1, "Animated");
                Action mark = delegate { bool picked = now() == key; b1.Tag = picked ? "on" : null; AutomationProperties.SetName(b1, name + (picked ? ", selected" : "")); }; mark(); marks[key] = mark; return b1;
            };
            var moving = new HashSet<string>(Places.Moving.Select(p => p.Name)); Func<string, IEnumerable<string>, Tiles> group = delegate(string name, IEnumerable<string> all)
            {
                var keys = all.ToList(); var some = new Tiles { Pictures = true, Margin = new Thickness(0, 2, -6, 8) }; counts.Add(Menu(card, some, "background", name, keys.Count, " backgrounds", delegate { return keys.Contains(now()) ? 1 : 0; })); foreach (string k in keys) some.Children.Add(tile(k, k, Occasions.Is(name) && moving.Contains(k))); return some;
            };
            group("Simple", Backdrops.Simple); foreach (var set in Places.Sets.Concat(Occasions.Backgrounds)) group(set.Key, set.Value);

            // The user's own. Files are copied, so the originals can go anywhere.
            var mine = new StackPanel { Margin = new Thickness(0, 2, 0, 8) }; var own = new Tiles { Pictures = true, Margin = new Thickness(0, 0, -6, 0) }; var tip = Text("Add pictures, GIFs or videos. They fill the picture and repeat by themselves.", "Quiet"); tip.Margin = new Thickness(0, 0, 0, 8);
            Action fill = null; Button add = null; add = Button("Add your own", true, delegate
            {
                var ask = new Microsoft.Win32.OpenFileDialog { Filter = Backdrops.Choice, Multiselect = true, Title = "Pick pictures, GIFs or videos" }; if (ask.ShowDialog(this) == true) AddBackgrounds(ask.FileNames, add, delegate(string name) { fill(); if (name != null) use("mine:" + name); });
            });
            add.HorizontalAlignment = HorizontalAlignment.Left; add.Margin = new Thickness(0, 0, 0, 10); mine.Children.Add(add); mine.Children.Add(tip); mine.Children.Add(own);
            fill = delegate
            {
                foreach (string k in marks.Keys.Where(k => k.StartsWith("mine:")).ToList()) marks.Remove(k); own.Children.Clear(); var files = new List<string>(); Try(delegate { files = Backdrops.Mine(); }); tip.Visibility = files.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
                foreach (string each in files)
                {
                    string name = each, key = "mine:" + name; var both = new Grid(); both.Children.Add(tile(key, Path.GetFileNameWithoutExtension(name), false));
                    var remove = Button("\u00D7", false, delegate { RemoveBackground(name, now() == key, use, release, fill); }); remove.Padding = new Thickness(7, 1, 7, 3); remove.Margin = new Thickness(0, 6, 12, 0); remove.HorizontalAlignment = HorizontalAlignment.Right; remove.VerticalAlignment = VerticalAlignment.Top; remove.ToolTip = "Remove " + name; AutomationProperties.SetName(remove, "Remove " + name);
                    both.Children.Add(remove); own.Children.Add(both);
                }
            };
            fill(); counts.Add(Menu(card, mine, "background", "My own", Backdrops.Mine().Count, " backgrounds", delegate { return (now() ?? "").StartsWith("mine:") ? 1 : 0; }));
            return use;
        }

        // Copying a long video can take a moment, so it happens aside.
        internal void AddBackgrounds(string[] files, Button button, Action<string> done)
        {
            button.IsEnabled = false; button.Content = "Adding\u2026"; string last = null; var refused = new List<string>();
            Thumbs.Later(delegate
            {
                foreach (string f in files) try { last = Backdrops.Add(f); } catch (Exception e) { refused.Add(Path.GetFileName(f) + ": " + e.Message.Trim()); }
                Dispatcher.BeginInvoke((Action)delegate { button.IsEnabled = true; button.Content = "Add your own"; done(last); if (refused.Count > 0) Say("Couldn't add " + string.Join(" ", refused)); });
            });
        }

        // The file is only set aside at first, so Undo can bring it back.
        void RemoveBackground(string name, bool inUse, Action<string> use, Action release, Action fill)
        {
            string file = Path.Combine(Backdrops.Folder, name), aside = file + ".removed"; if (inUse) { release(); use(null); }
            Try(delegate
            {
                Backdrops.Tidy(); for (int i = 0; ; i++) try { File.Move(file, aside); break; } catch (IOException) { if (i == 10) throw; System.Threading.Thread.Sleep(60); }
                Thumbs.Forget("mine:" + name); fill();
                Say(Path.GetFileNameWithoutExtension(name) + " is removed from Deskside. Your original file is still where it was.", delegate { File.Move(aside, file); fill(); if (inUse) use("mine:" + name); });
            });
        }

        static ImageSource Thirds(int w, int h)
        {
            var g = new DrawingGroup(); g.Children.Add(new GeometryDrawing(Brushes.Transparent, null, new RectangleGeometry(new Rect(0, 0, w, h)))); double thick = h / 480.0; var lines = new GeometryGroup();
            for (int i = 1; i < 3; i++) { lines.Children.Add(new LineGeometry(new Point(w * i / 3.0, 0), new Point(w * i / 3.0, h))); lines.Children.Add(new LineGeometry(new Point(0, h * i / 3.0), new Point(w, h * i / 3.0))); }
            g.Children.Add(new GeometryDrawing(null, new Pen(new SolidColorBrush(Color.FromArgb(110, 0, 0, 0)), thick * 2.4), lines)); g.Children.Add(new GeometryDrawing(null, new Pen(new SolidColorBrush(Color.FromArgb(200, 255, 255, 255)), thick), lines));
            g.ClipGeometry = new RectangleGeometry(new Rect(0, 0, w, h)); var image = new DrawingImage(g); image.Freeze(); return image;
        }

        Func<Profile> profileNow; Action<Profile> profileTo; Action gesturesShown;

        void AdvancedCard(Func<Tune> now, Action<Tune> set, List<Action> refreshers)
        {
            var card = Card("Advanced", "Deskside does these itself, so they work with every webcam. They show in the preview and in Deskside Camera.");
            var quick = new WrapPanel { Margin = new Thickness(0, 0, 0, 6) }; card.Children.Add(quick);
            Action presets = delegate
            {
                quick.Children.Clear();
                foreach (var each in Tune.Ready)
                {
                    // The quick set-ups leave how the camera is mounted, and the lines, as they are.
                    var one = each; var t = new Tune(); foreach (var a in now().Amounts) if (a.Key == "straighten" || a.Key == "rotate" || a.Key == "shape" || a.Key == "grid") t.Amounts[a.Key] = a.Value; foreach (var a in one.Value.Amounts) t.Amounts[a.Key] = a.Value;
                    bool on = t.Same(now()); var b = Button(one.Key, on, delegate { set(t); }); AutomationProperties.SetName(b, "Quick set-up " + one.Key + (on ? ", selected" : "")); quick.Children.Add(b);
                }
            };
            presets(); refreshers.Add(presets);
            var light = Fold(card, "Light and detail", refreshers, now, "autolight", "shadows", "highlights", "noise", "sharpen");
            light.Children.Add(Switch("Even out the light by itself", "autolight", now, set, refreshers));
            foreach (var x in new[] { new[] { "shadows", "Brighten dark areas" }, new[] { "highlights", "Rescue bright areas" }, new[] { "noise", "Less noise" }, new[] { "sharpen", "Sharpen" } }) light.Children.Add(Amount(x[1], x[0], 0, 100, v => v.ToString(), now, set, refreshers));
            light.Children.Add(Text("Less noise calms the flicker webcams have in dim rooms. Very high settings can leave a faint trail behind quick movement.", "Quiet"));
            var place = Fold(card, "Lens and position", refreshers, now, "straighten", "bend", "rotate", "shape", "grid");
            place.Children.Add(Amount("Straighten", "straighten", -40, 40, v => (v / 2.0).ToString("0.#") + "\u00B0", now, set, refreshers));
            place.Children.Add(Amount("Fix bent edges", "bend", 0, 100, v => v.ToString(), now, set, refreshers));
            place.Children.Add(Options("Turn the picture", "rotate", Tune.Turns, now, set, refreshers)); place.Children.Add(Options("Shape", "shape", Tune.Shapes, now, set, refreshers));
            place.Children.Add(Switch("Show lines in the preview", "grid", now, set, refreshers));
            place.Children.Add(Text("Fix bent edges is for wide-angle webcams, where straight lines curve. The lines only show here, never in your calls.", "Quiet"));
        }
        StackPanel Fold(StackPanel card, string name, List<Action> refreshers, Func<Tune> now, params string[] keys) { var inside = new StackPanel { Margin = new Thickness(0, 2, 0, 8) }; refreshers.Add(Menu(card, inside, "advanced", name, keys.Length, " settings", delegate { return keys.Count(k => now().Get(k) != 0); })); return inside; }
        UIElement Switch(string label, string key, Func<Tune> now, Action<Tune> set, List<Action> refreshers)
        {
            var on = new Toggle { Content = label, Margin = new Thickness(0, 6, 0, 6) }; Action read = delegate { on.IsChecked = now().Get(key) > 0; }; read(); refreshers.Add(read); on.Click += delegate { set(now().With(key, on.IsChecked == true ? 1 : 0)); }; return on;
        }
        UIElement Amount(string label, string key, int min, int max, Func<int, string> show, Func<Tune> now, Action<Tune> set, List<Action> refreshers)
        {
            bool loading = false; var s = new Slider { Minimum = min, Maximum = max, SmallChange = 1, LargeChange = 10 }; var shown = Text("", "Quiet");
            Action read = delegate { loading = true; int v = now().Get(key); if ((int)Math.Round(s.Value) != v) s.Value = v; shown.Text = show(v); loading = false; }; read(); refreshers.Add(read);
            s.ValueChanged += delegate { if (!loading) set(now().With(key, (int)Math.Round(s.Value))); }; return Row(label, s, shown, null);
        }
        UIElement Options(string label, string key, string[] names, Func<Tune> now, Action<Tune> set, List<Action> refreshers)
        {
            var row = new DockPanel { Margin = new Thickness(0, 6, 0, 6), MinHeight = 30 }; var options = new WrapPanel(); DockPanel.SetDock(options, Dock.Right); row.Children.Add(options); var l = Text(label, null); l.VerticalAlignment = VerticalAlignment.Center; row.Children.Add(l); int was = -1;
            Action read = delegate
            {
                int v = now().Get(key); if (v == was) return; was = v; options.Children.Clear();
                for (int i = 0; i < names.Length; i++) { int value = i; var b = Button(names[i], i == v, delegate { set(now().With(key, value)); }); b.Margin = new Thickness(6, 0, 0, 4); b.Padding = new Thickness(11, 6, 11, 6); AutomationProperties.SetName(b, label + " " + names[i] + (i == v ? ", selected" : "")); options.Children.Add(b); }
            };
            read(); refreshers.Add(read); return row;
        }

        // The switch for hand gestures, and what each one plays. A row opens to every special effect, and the first one sets all nine for a season or holiday.
        void GestureRows(Panel fx, Action changed)
        {
            var title = At(Text("Hand gestures", null), "-"); title.FontWeight = FontWeights.SemiBold; title.Margin = new Thickness(0, 0, 0, 6); fx.Children.Add(title);
            fx.Children.Add(At(Text("Hold a gesture up to the camera for a moment and its effect plays from your hand. Lower your hand to do it again.", "Quiet"), "-"));
            var on = new Toggle { Content = "Play effects when I make a gesture", IsChecked = settings.Gestures, Margin = new Thickness(0, 4, 0, 6) }; fx.Children.Add(on);
            var kinds = Gestures.All; var list = new StackPanel { Margin = new Thickness(0, 2, 0, 14) }; var refresh = new List<Action>(); string open = null;
            fx.Children.Add(list);
            on.Click += delegate { settings.Gestures = on.IsChecked == true; Try(settings.Save); list.IsEnabled = settings.Gestures; changed(); }; list.IsEnabled = settings.Gestures;
            // A holiday for all of them at once.
            {
                var row = new DockPanel { Margin = new Thickness(0, 4, 0, 4), MinHeight = 30 }; var choices = new WrapPanel { Margin = new Thickness(0, 4, 0, 10), Visibility = Visibility.Collapsed };
                var b = Button("", false, delegate { open = open == "set" ? null : "set"; foreach (var a in refresh) a(); }); b.Margin = new Thickness(6, 0, 0, 0); b.MinWidth = 150; DockPanel.SetDock(b, Dock.Right); row.Children.Add(b);
                var l = Text("Season or holiday", null); l.VerticalAlignment = VerticalAlignment.Center; row.Children.Add(l); list.Children.Add(row); list.Children.Add(choices);
                var line = new Border { Height = 1, Margin = new Thickness(0, 4, 0, 6) }; line.SetResourceReference(Border.BackgroundProperty, "Line"); list.Children.Add(line);
                var sets = new[] { new KeyValuePair<string, string[]>("Usual", kinds.Select(k => k.Effect).ToArray()) }.Concat(Occasions.Hands).ToList();
                Action show = delegate
                {
                    var plays = kinds.Select(settings.Plays).ToList(); string now = sets.Where(x => x.Value.SequenceEqual(plays)).Select(x => x.Key).FirstOrDefault() ?? "Your own mix"; bool here = open == "set"; b.Content = now; AutomationProperties.SetName(b, "Gestures for " + now + (here ? ", open" : "")); b.ToolTip = here ? "Close" : "Set all nine at once";
                    choices.Visibility = here ? Visibility.Visible : Visibility.Collapsed; choices.Children.Clear(); if (!here) return;
                    foreach (var each in sets)
                    {
                        var set = each; var c = Button(set.Key, set.Key == now, delegate
                        {
                            var before = new Dictionary<string, string>(settings.GestureEffects);
                            for (int i = 0; i < kinds.Length; i++) if (set.Value[i] == kinds[i].Effect) settings.GestureEffects.Remove(kinds[i].Key); else settings.GestureEffects[kinds[i].Key] = set.Value[i];
                            Try(settings.Save); open = null; foreach (var a in refresh) a(); changed(); b.Focus();
                            Say(set.Key == "Usual" ? "Gestures play their usual effects." : "Gestures are set for " + set.Key + ".", delegate { settings.GestureEffects = before; Try(settings.Save); foreach (var a in refresh) a(); changed(); });
                        });
                        AutomationProperties.SetName(c, "All gestures: " + set.Key + (set.Key == now ? ", selected" : "")); choices.Children.Add(c);
                    }
                };
                refresh.Add(show); show();
            }
            foreach (var each in kinds)
            {
                var g = each; var row = new DockPanel { Margin = new Thickness(0, 4, 0, 4), MinHeight = 30 }; var choices = new StackPanel { Margin = new Thickness(0, 6, 0, 10), Visibility = Visibility.Collapsed };
                var b = Button("", false, delegate { open = open == g.Key ? null : g.Key; if (open != null) { string plays = settings.Plays(g); var home = EffectEngine.BurstGroups.FirstOrDefault(x => x.Value.Contains(plays)); if (home.Key != null) settings.Picked["gesture"] = home.Key; } foreach (var a in refresh) a(); }); b.Margin = new Thickness(6, 0, 0, 0); b.MinWidth = 150; DockPanel.SetDock(b, Dock.Right); row.Children.Add(b);
                var l = Text(g.Name, null); l.VerticalAlignment = VerticalAlignment.Center; row.Children.Add(l); list.Children.Add(row); list.Children.Add(choices);
                Action show = delegate
                {
                    string plays = settings.Plays(g); bool here = open == g.Key; b.Content = plays == "" ? "Nothing" : plays; AutomationProperties.SetName(b, g.Name + " plays " + (plays == "" ? "nothing" : plays) + (here ? ", open" : "")); b.ToolTip = here ? "Close" : "Choose what it plays";
                    choices.Visibility = here ? Visibility.Visible : Visibility.Collapsed; choices.Children.Clear(); if (!here) return;
                    Func<string, Button> choice = delegate(string pick)
                    {
                        string text = pick == "" ? "Nothing" : pick; var c = Button(text, pick == plays, delegate
                        {
                            if (pick == g.Effect) settings.GestureEffects.Remove(g.Key); else settings.GestureEffects[g.Key] = pick;
                            Try(settings.Save); open = null; foreach (var a in refresh) a(); changed(); b.Focus();
                        });
                        AutomationProperties.SetName(c, g.Name + ": " + text + (pick == plays ? ", selected" : "")); return c;
                    };
                    var none = choice(""); none.HorizontalAlignment = HorizontalAlignment.Left; choices.Children.Add(none);
                    foreach (var each2 in EffectEngine.BurstGroups)
                    {
                        var some = new WrapPanel { Margin = new Thickness(0, 2, 0, 4) }; foreach (string name in each2.Value) some.Children.Add(choice(name));
                        Menu(choices, some, "gesture", each2.Key, each2.Value.Length, " effects", each2.Value.Contains(plays) ? delegate { return 1; } : (Func<int>)null, true);
                    }
                };
                refresh.Add(show); show();
            }
            gesturesShown = delegate { on.IsChecked = list.IsEnabled = settings.Gestures; foreach (var a in refresh) a(); };
        }

        // Everything set for this camera, saved under names.
        void ProfilesCard(Camera cam, Action refresh)
        {
            var card = Card("Profiles", "A profile keeps everything set for this camera: filter, background, effects, gestures, zoom, quality, and the camera and advanced settings.");
            Dictionary<string, Profile> all; if (!settings.Profiles.TryGetValue(cam.Id, out all)) all = new Dictionary<string, Profile>();
            Func<Profile> now = delegate { var p = profileNow(); p.Controls = cam.Snapshot(); return p; };
            Action<Profile> to = delegate(Profile p) { profileTo(p); if (p.Controls != null) ApplyLook(cam, p.Controls); refresh(); Changed(cam); };
            var box = new TextBox { MaxLength = 40, Margin = new Thickness(0, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center }; AutomationProperties.SetName(box, "Name for this profile");
            var list = new StackPanel { Margin = new Thickness(0, 10, 0, 0) }; var none = Text("No profiles yet. Set up your picture the way you like, give it a name such as Work or Gaming, and save it.", "Quiet"); Action fill = null;
            // Saves, and says so with a way back.
            Action<string, Profile, string> set = delegate(string name, Profile p, string said)
            {
                Profile was; all.TryGetValue(name, out was); if (p == null) all.Remove(name); else all[name] = p; settings.Profiles[cam.Id] = all; Try(settings.Save); fill();
                Say(said, delegate { if (was == null) all.Remove(name); else all[name] = was; Try(settings.Save); fill(); });
            };
            fill = delegate
            {
                list.Children.Clear(); none.Visibility = all.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
                foreach (string each in all.Keys.OrderBy(k => k, StringComparer.CurrentCultureIgnoreCase).ToList())
                {
                    string name = each; var row = new DockPanel { Margin = new Thickness(0, 0, 0, 8) }; var words = new StackPanel(); var title = new TextBlock { Text = name, TextTrimming = TextTrimming.CharacterEllipsis, TextWrapping = TextWrapping.NoWrap, FontWeight = FontWeights.SemiBold }; words.Children.Add(title);
                    var about = Text(all[name].About(), "Quiet"); about.FontSize = 12; about.TextTrimming = TextTrimming.CharacterEllipsis; about.TextWrapping = TextWrapping.NoWrap; about.Margin = new Thickness(0, 2, 0, 0); words.Children.Add(about);
                    var use = Button("", false, delegate { var before = now(); to(all[name]); Say(name + " is on.", delegate { to(before); }); }); use.SetResourceReference(StyleProperty, "Entry"); use.Content = words; use.Margin = new Thickness(0); use.ToolTip = "Switch to " + name; AutomationProperties.SetName(use, "Use " + name); AutomationProperties.SetHelpText(use, about.Text);
                    var again = Small("\uE74E", "Save the current settings to " + name, delegate { set(name, now(), name + " now has the current settings."); }); var remove = Small("\uE74D", "Delete " + name, delegate { set(name, null, name + " is deleted."); });
                    foreach (var b in new[] { remove, again }) { b.Margin = new Thickness(6, 0, 0, 0); b.VerticalAlignment = VerticalAlignment.Center; DockPanel.SetDock(b, Dock.Right); row.Children.Add(b); }
                    row.Children.Add(use); list.Children.Add(row);
                }
            };
            Action save = delegate
            {
                string name = box.Text.Trim(); if (name == "") { Say("Give the profile a name first, such as Work."); box.Focus(); return; }
                name = all.Keys.FirstOrDefault(k => string.Equals(k, name, StringComparison.CurrentCultureIgnoreCase)) ?? name; bool had = all.ContainsKey(name); box.Clear(); set(name, now(), name + (had ? " now has the current settings." : " is saved."));
            };
            var add = Button("Save profile", true, delegate { save(); }); add.Margin = new Thickness(0); box.KeyDown += delegate(object o, Input.KeyEventArgs e) { if (e.Key == Input.Key.Enter) { e.Handled = true; save(); } };
            var top = new DockPanel { Margin = new Thickness(0, 4, 0, 4) }; DockPanel.SetDock(add, Dock.Right); top.Children.Add(add); var hint = Text("Name, such as Work", "Quiet"); hint.IsHitTestVisible = false; hint.VerticalAlignment = VerticalAlignment.Center; hint.Margin = new Thickness(13, 0, 0, 0); box.TextChanged += delegate { hint.Visibility = box.Text == "" ? Visibility.Visible : Visibility.Collapsed; };
            var field = new Grid(); field.Children.Add(box); field.Children.Add(hint); top.Children.Add(field); card.Children.Add(top); card.Children.Add(none); card.Children.Add(list); fill();
        }

        // The advanced settings kept in a look. Looks from before there were any leave them alone.
        internal static Tune LookTune(Dictionary<string, object> look)
        {
            if (!look.ContainsKey("tune.")) return null; var t = new Tune();
            foreach (var p in look) if (p.Key.StartsWith("tune.") && p.Key.Length > 5) t.Amounts[p.Key.Substring(5)] = Convert.ToInt32(((IEnumerable)p.Value).Cast<object>().First());
            return t;
        }

        internal static void ApplyLook(Camera cam, Dictionary<string, object> look)
        {
            foreach (var c in cam.Controls)
            {
                object saved; if (!look.TryGetValue(c.Key, out saved)) continue;
                var pair = ((IEnumerable)saved).Cast<object>().ToArray();
                c.Write(Convert.ToInt32(pair[0]), Convert.ToBoolean(pair[1]));
            }
        }

        void AudioPage(AudioDevice a)
        {
            Header(a.Name, a.IsDefault ? (a.IsMic ? "Apps use this microphone unless you choose another in the app." : "Your sound plays here.") : "Connected, but not the one Windows uses.");
            bool loading = false;
            var level = Card("Volume", null);
            var s = new Slider { Minimum = 0, Maximum = 100, SmallChange = 2, LargeChange = 10 };
            var shown = Text("", "Quiet"); var mute = new Toggle { Content = "Mute" };
            Action read = delegate { loading = true; s.Value = a.Volume; shown.Text = a.Volume + "%"; mute.IsChecked = a.Muted; loading = false; };
            s.ValueChanged += delegate { if (!loading) Try(delegate { a.Volume = (int)Math.Round(s.Value); shown.Text = a.Volume + "%"; }); };
            mute.Click += delegate { Try(delegate { a.Muted = mute.IsChecked == true; }); };
            read(); onSlow = read;
            level.Children.Add(Row("Level", s, shown, mute)); AutomationProperties.SetName(mute, "Mute");

            var meter = new ProgressBar { Minimum = 0, Maximum = 1, Margin = new Thickness(0, 0, 0, 12) };
            AutomationProperties.SetName(meter, "Sound level");
            double smooth = 0;
            onFast = delegate { smooth = Math.Max(a.IsMic && !a.Listening ? 0 : Math.Sqrt(a.Peak), smooth * 0.82); meter.Value = smooth; };
            var live = a.IsMic ? Card("Test your microphone", "Speak and watch the bar move. Nothing is recorded.") : Card("What's playing", "The bar moves while sound is playing here.");
            live.Children.Add(meter);
            if (a.IsMic)
            {
                Button test = null;
                test = Button("Start test", true, delegate
                {
                    Try(delegate { if (a.Listening) a.StopListening(); else a.StartListening(); });
                    test.Content = a.Listening ? "Stop test" : "Start test";
                });
                test.HorizontalAlignment = HorizontalAlignment.Left; live.Children.Add(test);
                onLeave = delegate { a.StopListening(); };
            }

            if (!a.IsDefault)
            {
                var use = Card(a.IsMic ? "Use this microphone" : "Play sound here", "Switches Windows, and apps that follow it, to this device for calls and everything else.");
                var b = Button(a.IsMic ? "Use this microphone" : "Play sound here", false, delegate { Try(delegate { Audio.MakeDefault(a.Id); Scan(); }); });
                b.HorizontalAlignment = HorizontalAlignment.Left; use.Children.Add(b);
            }
        }

        void InputPage(InputDevice d)
        {
            Header(d.Name, d.Connection);
            var card = Card("Battery", null);
            if (d.BatteryPercent >= 0) card.Children.Add(new ProgressBar { Minimum = 0, Maximum = 100, Value = d.BatteryPercent, Margin = new Thickness(0, 0, 0, 10) });
            card.Children.Add(Text(d.BatteryText ?? (d.Connection.StartsWith("USB cable") ? "Powered by its cable." : "No answer yet. Move or click the device to wake it, then check again."), null));
            if (d.BatteryPercent < 0 && d.BatteryMillivolts > 0) card.Children.Add(Text("This model reports voltage, not a percentage. Full is about 4.2 V and empty is about 3.5 V.", "Quiet"));
            var again = Button("Check again", false, LoadInputs); again.HorizontalAlignment = HorizontalAlignment.Left; again.Margin = new Thickness(0, 12, 0, 0);
            card.Children.Add(again);
        }

        void SettingsPage()
        {
            Header("Settings", "Your camera, sound and settings stay on this PC. Deskside has no account and only goes online for updates and their release notes.");
            spot = "Settings/General";
            var memory = Card("Your camera settings", "When on, Deskside opens with the filter, effects, zoom, quality and webcam settings you last used, also after an update. When off, filters, effects, zoom and quality start at their defaults each time, and the webcam's own settings are left alone. Saved filters and looks always stay.");
            var remember = new Toggle { Content = "Remember my settings", IsChecked = settings.Remember };
            RoutedEventHandler rememberSet = delegate { settings.Remember = remember.IsChecked == true; Try(settings.Save); }; remember.Checked += rememberSet; remember.Unchecked += rememberSet;
            memory.Children.Add(remember);
            var card = Card("Mute shortcut", "Press Ctrl+Alt+M anywhere to mute or unmute the microphone Windows is using. Works while Deskside is open.");
            var on = new Toggle { Content = "Use Ctrl+Alt+M", IsChecked = settings.MuteShortcut };
            on.Click += delegate
            {
                bool want = on.IsChecked == true;
                if (!SetShortcut(want) && want) { on.IsChecked = false; Say("Another app already uses Ctrl+Alt+M, so it can't be turned on."); return; }
                settings.MuteShortcut = want; Try(settings.Save);
                navStatus["settings"].Text = want ? "Mute shortcut on" : "Mute shortcut off";
            };
            card.Children.Add(on);
            var closing = Card("Closing the window", "When on, the X hides the window and Deskside keeps running by the clock on the taskbar, with the camera too if it's on. Click its icon there to open it, or right-click it to quit.");
            var stayOn = new Toggle { Content = "Keep running when I close the window", IsChecked = settings.KeepRunning, Margin = new Thickness(0, 0, 0, 12) };
            RoutedEventHandler staySet = delegate { settings.KeepRunning = stayOn.IsChecked == true; Try(settings.Save); }; stayOn.Checked += staySet; stayOn.Unchecked += staySet;
            var quit = Button("Quit Deskside", false, Quit); quit.HorizontalAlignment = HorizontalAlignment.Left; closing.Children.Add(stayOn); closing.Children.Add(quit);
            spot = "Settings/About"; Card("Running alongside Logi Tune", "Both apps control the same devices. If a camera setting jumps back, Logi Tune may be putting its own value back, so close it while you use Deskside.");
            spot = "Settings/Updates"; var news = Card("Updates", "New versions come from Deskside's page on GitHub. Deskside checks every 5 minutes, tells you when there's an update, then closes, installs it and opens again. It never does that while your camera is on.");
            var state = Text("", "Quiet"); state.Margin = new Thickness(0, 6, 0, 0); AutomationProperties.SetLiveSetting(state, AutomationLiveSetting.Polite);
            var own = new Toggle { Content = "Update automatically", IsChecked = settings.AutoUpdate, Margin = new Thickness(0, 0, 0, 12) };
            RoutedEventHandler ownSet = delegate { settings.AutoUpdate = own.IsChecked == true; Try(settings.Save); }; own.Checked += ownSet; own.Unchecked += ownSet; own.Margin = new Thickness(0, 0, 0, 6);
            var again = new Toggle { Content = "Turn my camera back on after an update", IsChecked = settings.ResumeCamera, Margin = new Thickness(0, 0, 0, 12), ToolTip = Tip("If you update while the preview is on, it comes back on by itself. If the camera was off, it stays off.") };
            RoutedEventHandler againSet = delegate { settings.ResumeCamera = again.IsChecked == true; Try(settings.Save); if (ready != null) OfferUpdate(); }; again.Checked += againSet; again.Unchecked += againSet;
            var look = Button("Check for updates", false, delegate { CheckForUpdate(false, delegate(string s) { state.Text = s; }); }); look.HorizontalAlignment = HorizontalAlignment.Left;
            news.Children.Add(own); news.Children.Add(again); news.Children.Add(look); news.Children.Add(state);
            var changes = Card("What's new", null); newsCard = (FrameworkElement)changes.Parent; var notes = new StackPanel(); Button open = null;
            open = Button(newsOpen ? "Hide" : "Show what's new", false, delegate { newsOpen = !newsOpen; open.Content = newsOpen ? "Hide" : "Show what's new"; FillNews(notes); });
            open.HorizontalAlignment = HorizontalAlignment.Left; changes.Children.Add(open); changes.Children.Add(notes); FillNews(notes);
            spot = "Settings/About"; Card("About Deskside", null).Children.Add(Text(Look.Credit + ". Version " + System.Reflection.Assembly.GetExecutingAssembly().GetName().Version.ToString(3) + Look.Stage, null)); spot = null;
        }

        // ---- shortcut and plug events

        // Only held while the camera is on, so other apps can use these keys the rest of the time.
        const int Keys = 9;

        // A hotkey is one number: the modifiers (1 Alt, 2 Ctrl, 4 Shift) above the key's own code. 0 means none.
        int Hotkey(string effect)
        {
            int k; if (settings.Hotkeys.TryGetValue(effect, out k)) return k;
            int i = Array.IndexOf(EffectEngine.Bursts, effect); return i >= 0 && i < Keys ? 0x30031 + i : 0;
        }

        [DllImport("user32.dll")] static extern int MapVirtualKey(int code, int kind);
        internal static string HotkeyName(int k)
        {
            if (k == 0) return "None"; int key = k & 0xFFFF, on = k >> 16, sign = MapVirtualKey(key, 2) & 0xFFFF;
            string name = key >= 0x70 && key <= 0x87 ? "F" + (key - 0x6F) : key >= 0x60 && key <= 0x69 ? "Num " + (key - 0x60) : key >= 0x6A && key <= 0x6F ? "Num " + (char)sign : sign > 32 ? ((char)sign).ToString() : Input.KeyInterop.KeyFromVirtualKey(key).ToString();
            return ((on & 2) != 0 ? "Ctrl+" : "") + ((on & 1) != 0 ? "Alt+" : "") + ((on & 4) != 0 ? "Shift+" : "") + name;
        }

        // What's wrong with a hotkey, or null. A plain key would stop working for typing everywhere else.
        internal static string HotkeyProblem(int k)
        {
            int key = k & 0xFFFF, on = k >> 16;
            if ((on & 3) == 0 && !(key >= 0x70 && key <= 0x87)) return "Add Ctrl or Alt, or use a function key such as F8. Otherwise it would get in the way of typing.";
            return k == 0x3004D ? "Ctrl+Alt+M is kept for muting the microphone." : null;
        }

        void EffectKeys(bool on)
        {
            IntPtr h = new WindowInteropHelper(this).Handle; if (h == IntPtr.Zero) return; var taken = new List<string>();
            for (int i = 0; i < EffectEngine.Bursts.Length; i++)
            {
                UnregisterHotKey(h, 10 + i); int k = Hotkey(EffectEngine.Bursts[i]);
                if (on && k != 0 && !RegisterHotKey(h, 10 + i, k >> 16 | 0x4000, k & 0xFFFF)) taken.Add(HotkeyName(k));
            }
            if (taken.Count > 0) Say("Another app already uses " + string.Join(", ", taken) + ", so " + (taken.Count == 1 ? "that hotkey won't" : "those hotkeys won't") + " work here.");
        }

        // Opens over the window: press the keys, then save. Undo steps back, also past the last save.
        readonly Dictionary<string, int> hotkeyPast = new Dictionary<string, int>();
        internal void RecordHotkey(string effect, Action changed)
        {
            if (popup != null) return;
            IntPtr h = new WindowInteropHelper(this).Handle; int now = Hotkey(effect), before; var steps = new Stack<int>(); if (hotkeyPast.TryGetValue(effect, out before) && before != now) steps.Push(before);
            // Pause the ones in use, or pressing them here would set them off instead.
            EffectKeys(false); UnregisterHotKey(h, 1); var from = Input.Keyboard.FocusedElement;
            var title = Text("Hotkey for " + effect, "Title"); title.FontSize = 22;
            var sub = Text("Press the keys you want, for example Ctrl+Shift+F or F8. It works from any app while your camera is on.", "Quiet"); sub.Margin = new Thickness(0, 4, 0, 14);
            var press = Button("", false, delegate { }); press.Height = 64; press.Margin = new Thickness(0); press.FontSize = 20; press.FontWeight = FontWeights.SemiBold; press.HorizontalAlignment = HorizontalAlignment.Stretch;
            var tip = Text("", "Quiet"); tip.MinHeight = 38; tip.Margin = new Thickness(0, 10, 0, 6); AutomationProperties.SetLiveSetting(tip, AutomationLiveSetting.Polite);
            Button undoKey = null, remove = null, save = null, cancel = null; Action show = null;
            Func<int, string> owner = delegate(int k) { return k == 0 ? null : EffectEngine.Bursts.FirstOrDefault(n => n != effect && Hotkey(n) == k); };
            show = delegate
            {
                press.Content = now == 0 ? "No hotkey" : HotkeyName(now); string bad = now == 0 ? null : HotkeyProblem(now), other = owner(now);
                tip.Text = bad ?? (other != null ? other + " uses this now. Saving moves it to " + effect + "." : now == 0 ? "" : "Press other keys to change it.");
                save.IsEnabled = bad == null; undoKey.IsEnabled = steps.Count > 0; remove.IsEnabled = now != 0; AutomationProperties.SetName(press, "Hotkey: " + press.Content + ". Press the keys you want.");
            };
            Action<int> set = delegate(int k) { if (k != now) { steps.Push(now); now = k; } show(); };
            Action close = delegate
            {
                layers.Children.Remove(popup); popup = null; Input.KeyboardNavigation.SetTabNavigation(body, Input.KeyboardNavigationMode.Continue);
                if (settings.MuteShortcut) SetShortcut(true); EffectKeys(settings.EffectShortcuts && live != null); if (from != null) from.Focus();
            };
            undoKey = Button("Undo", false, delegate { if (steps.Count > 0) now = steps.Pop(); show(); }); remove = Button("Remove", false, delegate { set(0); }); cancel = Button("Cancel", false, delegate { close(); });
            save = Button("Save", true, delegate
            {
                int was = Hotkey(effect); if (now == was) { close(); return; }
                if (now != 0)
                {
                    // Try it for real: another app may have it.
                    if (!RegisterHotKey(h, 9, now >> 16 | 0x4000, now & 0xFFFF)) { tip.Text = "Another app already uses " + HotkeyName(now) + ". Try different keys."; return; }
                    UnregisterHotKey(h, 9);
                }
                var old = new Dictionary<string, int>(settings.Hotkeys); bool wasOn = settings.EffectShortcuts; string other = owner(now);
                if (other != null) settings.Hotkeys[other] = 0; settings.Hotkeys[effect] = now; hotkeyPast[effect] = was; if (now != 0) settings.EffectShortcuts = true;
                Try(settings.Save); close(); changed();
                Say(now == 0 ? effect + " no longer has a hotkey." : effect + " now plays with " + HotkeyName(now) + ".", delegate
                {
                    settings.Hotkeys = old; settings.EffectShortcuts = wasOn; hotkeyPast.Remove(effect); Try(settings.Save); EffectKeys(wasOn && live != null); changed();
                });
            });
            cancel.IsCancel = true;
            press.PreviewKeyDown += delegate(object o, Input.KeyEventArgs e)
            {
                var key = e.Key == Input.Key.System ? e.SystemKey : e.Key == Input.Key.ImeProcessed ? e.ImeProcessedKey : e.Key; var with = Input.Keyboard.Modifiers;
                // Leave the keys that move around the window alone.
                if ((with & ~Input.ModifierKeys.Shift) == 0 && (key == Input.Key.Tab || key == Input.Key.Escape)) return;
                e.Handled = true; if (e.IsRepeat || key == Input.Key.LWin || key == Input.Key.RWin || (with & Input.ModifierKeys.Windows) != 0) return;
                int on = ((with & Input.ModifierKeys.Alt) != 0 ? 1 : 0) | ((with & Input.ModifierKeys.Control) != 0 ? 2 : 0) | ((with & Input.ModifierKeys.Shift) != 0 ? 4 : 0);
                if (key == Input.Key.LeftCtrl || key == Input.Key.RightCtrl || key == Input.Key.LeftAlt || key == Input.Key.RightAlt || key == Input.Key.LeftShift || key == Input.Key.RightShift)
                { press.Content = ((on & 2) != 0 ? "Ctrl+" : "") + ((on & 1) != 0 ? "Alt+" : "") + ((on & 4) != 0 ? "Shift+" : "") + "..."; return; }
                int code = Input.KeyInterop.VirtualKeyFromKey(key); if (code != 0) set(on << 16 | code);
            };
            press.PreviewKeyUp += delegate(object o, Input.KeyEventArgs e) { if (((string)press.Content).EndsWith("...") && Input.Keyboard.Modifiers == Input.ModifierKeys.None) show(); };
            var left = new WrapPanel(); left.Children.Add(undoKey); left.Children.Add(remove); var right = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Right }; right.Children.Add(cancel); right.Children.Add(save);
            var row = new DockPanel(); DockPanel.SetDock(left, Dock.Left); row.Children.Add(left); row.Children.Add(right);
            var all = new StackPanel(); foreach (var part in new UIElement[] { title, sub, press, tip, row }) all.Children.Add(part);
            var box = new Border { Child = all, MaxWidth = 480, Margin = new Thickness(16), Padding = new Thickness(22, 20, 22, 18), CornerRadius = new CornerRadius(16), BorderThickness = new Thickness(1), VerticalAlignment = VerticalAlignment.Center };
            box.SetResourceReference(Border.BackgroundProperty, "Panel"); box.SetResourceReference(Border.BorderBrushProperty, "Accent");
            popup = new Border { Background = new SolidColorBrush(Color.FromArgb(200, 0, 0, 0)), Child = box };
            Input.KeyboardNavigation.SetTabNavigation(popup, Input.KeyboardNavigationMode.Cycle); Input.KeyboardNavigation.SetTabNavigation(body, Input.KeyboardNavigationMode.None);
            show(); layers.Children.Add(popup); press.Loaded += delegate { press.Focus(); };
        }

        bool SetShortcut(bool on)
        {
            IntPtr h = new WindowInteropHelper(this).Handle;
            if (h == IntPtr.Zero) return false;
            UnregisterHotKey(h, 1);
            return !on || RegisterHotKey(h, 1, 0x4003, 0x4D);
        }

        IntPtr OnMessage(IntPtr h, int message, IntPtr w, IntPtr l, ref bool handled)
        {
            if (message == 0x0312 && w.ToInt32() >= 10) { if (live != null) live.Effects.Burst(EffectEngine.Bursts[w.ToInt32() - 10]); }
            else if (message == 0x0312) Try(delegate
            {
                var mic = audio.FirstOrDefault(a => a.IsMic && a.IsDefault);
                if (mic == null) { Say("There's no microphone to mute."); return; }
                mic.Muted = !mic.Muted; SlowTick();
                (mic.Muted ? System.Media.SystemSounds.Hand : System.Media.SystemSounds.Asterisk).Play();
            });
            else if (message == 0x0219) { rescan.Stop(); rescan.Start(); }
            return IntPtr.Zero;
        }

        internal IEnumerable<string> PageIds { get { return nav.Items.Cast<ListBoxItem>().Where(i => i.Tag != null).Select(i => (string)i.Tag); } }
        internal void Select(string id) { nav.SelectedItem = nav.Items.Cast<ListBoxItem>().First(i => (string)i.Tag == id); }
        // For the layout check: the list, or the last camera or first page of a kind.
        internal void ShowCompact(string step)
        {
            browsing = step == "list"; if (!browsing) { var ids = PageIds.Where(i => i.StartsWith(step)).ToList(); if (ids.Count > 0) Select(ids.Last()); }
            Arrange();
        }
        internal IEnumerable<string> Desk(string tab) { PickPart("tab", tab); return subs.Children.Cast<Button>().Select(b => (string)b.Content).ToList(); }
        internal void DeskPart(string tab, string part) { PickPart(tab == "Background" ? "background" : tab, part); }
        internal List<string> DeskTabs { get { return TabsHere(); } }
        internal FrameworkElement Page { get { return page; } }
        internal bool InputsReady { get { return !inputsLoading; } }
    }

    static class Program
    {
        [STAThread]
        static int Main(string[] args)
        {
            if (args.Length == 2 && args[0] == "--camerafeed") return SelfTest.Feed(int.Parse(args[1]));
            if (args.Length == 2 && args[0] == "--selftest") return SelfTest.Run(args[1], false);
            if (args.Length == 2 && args[0] == "--selftest-quiet") return SelfTest.Run(args[1], true);   // changes no device settings
            bool shots = args.Length == 2 && args[0] == "--screens";
            if (!shots && Running.Ask(AppDomain.CurrentDomain.BaseDirectory, "show")) return 0;   // already running, so bring that one up
            var app = new Application { ShutdownMode = ShutdownMode.OnMainWindowClose };
            Look.Load(app);
            string problem;
            var window = new MainWindow(Settings.Load(out problem), problem);
            if (args.Contains("--minimized")) window.WindowState = WindowState.Minimized;
            if (args.Contains("--background")) { window.StartHidden = true; window.ShowInTaskbar = false; window.WindowState = WindowState.Minimized; }
            if (shots) window.KeepSizes = false; if (shots) window.Loaded += async delegate { await Screens(app, window, args[1]); app.Shutdown(); };
            return app.Run(window);
        }

        // Draws each page of this window (not the desktop) to PNG files, for checking the layout. The camera stays off.
        static List<string> Steps(MainWindow window)
        {
            return window.DeskTabs.SelectMany(t => { var parts = t == "Background" ? new List<string> { "Simple", "Colours", "Patterns", "Rooms", "Views", "Animated colours", "Animated nature", "Animated cosy", "Animated tech", "Animated space", "My own", "Halloween", "Christmas", "4th of July" } : window.Desk(t).ToList(); return parts.Count == 0 ? new[] { t } : parts.Select(p => t + "/" + p); }).ToList();
        }
        static async Task Screens(Application app, MainWindow window, string folder)
        {
            Directory.CreateDirectory(folder);
            foreach (bool fx in new[] { false, true })
            {
                var sheet = new PngBitmapEncoder(); sheet.Frames.Add(BitmapFrame.Create(SelfTest.Sheet(fx)));
                using (var f = File.Create(Path.Combine(folder, fx ? "effects.png" : "filters.png"))) sheet.Save(f);
            }
            for (int i = 0; i < 40 && !window.InputsReady; i++) await Task.Delay(250);
            foreach (bool narrow in new[] { false, true })
            {
                int n = 0;
                foreach (string id in window.PageIds.ToList())
                {
                    window.Width = narrow ? 960 : 1200; window.Height = narrow ? 620 : 780;
                    window.Select(id);
                    await Task.Delay(120);
                    // Each tab of a camera, and each part of a tab.
                    foreach (string step in id.StartsWith("cam:") ? Steps(window) : new List<string> { "" })
                    {
                    if (step != "") { var part = step.Split('/'); window.Desk(part[0]); if (part.Length > 1) window.DeskPart(part[0], part[1]); await Task.Delay(120); while (Thumbs.Busy) await Task.Delay(50); }
                    var root = (FrameworkElement)window.Content;
                    var bitmap = new RenderTargetBitmap((int)root.ActualWidth, (int)root.ActualHeight, 96, 96, PixelFormats.Pbgra32);
                    var back = new DrawingVisual();
                    using (var dc = back.RenderOpen()) dc.DrawRectangle(window.Background, null, new Rect(0, 0, root.ActualWidth, root.ActualHeight));
                    bitmap.Render(back); bitmap.Render(root);
                    var png = new PngBitmapEncoder(); png.Frames.Add(BitmapFrame.Create(bitmap));
                    using (var f = File.Create(Path.Combine(folder, (narrow ? "narrow-" : "wide-") + (n++).ToString("00") + "-" + id.Split(':')[0] + (step == "" ? "" : "-" + step.Replace("/", "-")) + ".png"))) png.Save(f);
                    }
                }
            }
            window.SetCompact(true);
            foreach (bool small in new[] { false, true })
            {
                window.Width = small ? 410 : 430; window.Height = small ? 560 : 800;
                foreach (string page in new[] { "list", "cam:", "aud:", "settings" })
                {
                    window.ShowCompact(page); await Task.Delay(150);
                    var steps = page == "cam:" ? Steps(window) : new List<string> { "" };
                    if (page == "settings") steps = new List<string> { "Settings/General", "Settings/Updates", "Settings/About" };
                    foreach (string step in steps)
                    {
                        if (step != "") { var part = step.Split('/'); if (page == "cam:") window.Desk(part[0]); if (part.Length > 1) window.DeskPart(part[0], part[1]); }
                        await Task.Delay(120); while (Thumbs.Busy) await Task.Delay(50); var root = (FrameworkElement)window.Content;
                        var bitmap = new RenderTargetBitmap((int)root.ActualWidth, (int)root.ActualHeight, 96, 96, PixelFormats.Pbgra32); var back = new DrawingVisual();
                        using (var dc = back.RenderOpen()) dc.DrawRectangle(window.Background, null, new Rect(0, 0, root.ActualWidth, root.ActualHeight));
                        bitmap.Render(back); bitmap.Render(root); var png = new PngBitmapEncoder(); png.Frames.Add(BitmapFrame.Create(bitmap));
                        using (var f = File.Create(Path.Combine(folder, (small ? "small-" : "compact-") + page.TrimEnd(':') + (step == "" ? "" : "-" + step.Replace("/", "-")) + ".png"))) png.Save(f);
                    }
                }
            }
        }
    }

    // Exercises the real devices and puts every value back.
    static class SelfTest
    {
        static byte[] TestCard(int w, int h)
        {
            var px = new byte[w * h * 4];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                int i = (y * w + x) * 4; double fx = (x - w * 0.5) / h, fy = (y - h * 0.55) / h;
                int r = 90 + 90 * x / w, g = 120 + 50 * y / h, b = 170 - 80 * x / w;                       // wall
                if (fx * fx * 1.6 + fy * fy < 0.06) { r = 214 - 60 * x / w; g = 160 - 40 * x / w; b = 130 - 40 * x / w; }  // face
                else if (fy > 0.22 && fx * fx * 1.2 < fy * 0.5) { r = 40; g = 90; b = 130; }                 // jumper
                if (x < w / 9) { int k = y * 6 / h; r = k == 0 || k > 3 ? 230 : 20; g = k == 1 || k == 3 || k == 5 ? 220 : 20; b = k == 2 || k > 2 && k != 5 ? 220 : 20; }
                px[i] = (byte)b; px[i + 1] = (byte)g; px[i + 2] = (byte)r; px[i + 3] = 255;
            }
            return px;
        }

        static void FilterChecks(Action<string, Func<string>> check, StringBuilder log)
        {
            const int w = 640, h = 480; var card = TestCard(w, h); var engine = new FilterEngine();
            check("no filter leaves the picture untouched", delegate { var p = (byte[])card.Clone(); engine.Apply(p, w, h, new Filter()); return p.SequenceEqual(card) ? null : "changed"; });
            check("colour strength -100 is pure grey", delegate
            {
                var p = (byte[])card.Clone(); engine.Apply(p, w, h, new Filter().With("colour", -100));
                for (int i = 0; i < p.Length; i += 4) if (p[i] != p[i + 1] || p[i] != p[i + 2]) return "tinted at " + i; return null;
            });
            check("every control changes the picture at both ends", delegate
            {
                foreach (var x in Filter.All) foreach (int v in new[] { x.Min, x.Max })
                {
                    if (v == 0) continue;
                    string needs = x.Key == "hue" ? "wash" : x.Key == "shadehue" ? "shadetone" : x.Key == "lighthue" ? "lighttone" : null; var start = new Filter(); if (needs != null) start = start.With(needs, 80);
                    var a = (byte[])card.Clone(); engine.Apply(a, w, h, start);
                    var b = (byte[])card.Clone(); engine.Apply(b, w, h, start.With(x.Key, needs != null ? 180 : v));
                    if (a.SequenceEqual(b)) return x.Key + " " + v + " did nothing";
                }
                return null;
            });
            check("rows: every one is done exactly once", delegate
            {
                foreach (int many in new[] { 1, 2, 7, 97, 1000, 2161 }) { var done = new int[many + 3]; Rows.For(3, many + 3, y => System.Threading.Interlocked.Increment(ref done[y])); if (done.Take(3).Any(d => d != 0) || done.Skip(3).Any(d => d != 1)) return many + " rows"; }
                Rows.For(5, 5, y => { throw new Exception("ran for nothing"); }); return null;
            });
            check("zoom: matches the other way of working it out", delegate
            {
                var one = new byte[card.Length]; var two = new byte[card.Length]; var a = System.Runtime.InteropServices.GCHandle.Alloc(card, System.Runtime.InteropServices.GCHandleType.Pinned); var b = System.Runtime.InteropServices.GCHandle.Alloc(two, System.Runtime.InteropServices.GCHandleType.Pinned);
                try { foreach (var f in new[] { new Framing(), new Framing().ZoomTo(1.3, 0, 0), new Framing().ZoomTo(2.77, 1, 1), new Framing().ZoomTo(4, 0.4, 0.7) }) { f.Apply(card, one, w, h); Scaler.Draw(a.AddrOfPinnedObject(), w, h, (f.X - 0.5 / f.Zoom) * w, (f.Y - 0.5 / f.Zoom) * h, w / f.Zoom, h / f.Zoom, b.AddrOfPinnedObject(), w, h); if (!one.SequenceEqual(two)) return "different at " + f.Zoom; } }
                finally { a.Free(); b.Free(); } return null;
            });
            check("flip and mirror", delegate
            {
                var from = new byte[] { 1, 1, 1, 0, 2, 2, 2, 0, 3, 3, 3, 0, 4, 4, 4, 0 }; var to = new byte[16];
                var pin = GCHandle.Alloc(from, GCHandleType.Pinned);
                try { CameraPreview.Arrange(pin.AddrOfPinnedObject(), to, 2, 2, true, true); } finally { pin.Free(); }
                return to[0] == 4 && to[4] == 3 && to[8] == 2 && to[12] == 1 ? null : string.Join(",", to);
            });
            foreach (var each in Filter.Ready.Skip(1))
            {
                var f = each; double ms = 0;
                check("filter " + f.Key + " keeps up with 30 pictures a second", delegate
                {
                    var p = new byte[card.Length]; engine.Apply((byte[])card.Clone(), w, h, f.Value);
                    var clock = new System.Diagnostics.Stopwatch();
                    for (int i = 0; i < 20; i++) { Buffer.BlockCopy(card, 0, p, 0, p.Length); clock.Start(); engine.Apply(p, w, h, f.Value); clock.Stop(); }
                    ms = clock.Elapsed.TotalMilliseconds / 20; return ms < 25 ? null : ms.ToString("0.0") + " ms";
                });
                log.AppendLine("        " + ms.ToString("0.0") + " ms per picture");
            }
        }

        static void FramingChecks(Action<string, Func<string>> check, StringBuilder log)
        {
            const int w = 1920, h = 1080; var card = TestCard(w, h); var to = new byte[card.Length];
            check("framing: the whole picture comes through unchanged", delegate { new Framing().Apply(card, to, w, h); for (int i = 0; i < card.Length; i++) if (i % 4 != 3 && card[i] != to[i]) return "differs at " + i; return null; });
            check("framing: a drag moves the picture with the pointer", delegate
            {
                var a = new Framing().ZoomTo(2); var b = a.Drag(0.1, -0.1);
                var pa = new byte[card.Length]; var pb = new byte[card.Length]; a.Apply(card, pa, w, h); b.Apply(card, pb, w, h);
                // What was at (600, 700) should now be 192 right and 108 up.
                for (int c = 0; c < 3; c++) if (Math.Abs(pa[(700 * w + 600) * 4 + c] - pb[(592 * w + 792) * 4 + c]) > 2) return "didn't follow";
                return Math.Abs(b.X - 0.45) < 1e-9 && Math.Abs(b.Y - 0.55) < 1e-9 ? null : b.X + ", " + b.Y;
            });
            check("framing: stops at the edges", delegate { var f = new Framing().ZoomTo(2).Drag(9, -9); return f.X == 0.25 && f.Y == 0.75 ? null : f.X + ", " + f.Y; });
            check("framing: the first drag zooms in a little", delegate { return new Framing().Drag(0.01, 0).Zoom == Framing.StartZoom ? null : "no"; });
            check("framing: the wheel keeps the point under the pointer", delegate
            {
                var a = new Framing().ZoomTo(2); var b = a.ZoomTo(2.5, 0.7, 0.4);
                return Math.Abs((a.X + 0.2 / 2) - (b.X + 0.2 / 2.5)) < 1e-9 && Math.Abs((a.Y - 0.1 / 2) - (b.Y - 0.1 / 2.5)) < 1e-9 ? null : "moved";
            });
            check("quality and framing survive saving", delegate
            {
                var json = new JavaScriptSerializer(); var s = new Settings(); s.Framings["c"] = new Framing().ZoomTo(2).Drag(0.1, 0); s.Quality["c"] = new VideoMode { Width = 1920, Height = 1080, Fps = 30 };
                var b = json.Deserialize<Settings>(json.Serialize(s)); return b.Framings["c"].X == s.Framings["c"].X && b.Quality["c"].Same(s.Quality["c"]) ? null : "lost";
            });
            check("advanced settings and looks survive saving", delegate
            {
                var json = new JavaScriptSerializer(); var s = new Settings(); s.Tunes["c"] = Tune.Ready[1].Value.With("rotate", 2); var b = json.Deserialize<Settings>(json.Serialize(s)); if (!b.Tunes["c"].Same(s.Tunes["c"])) return "lost";
                var look = new Dictionary<string, object> { { "tune.", new object[] { 0, false } }, { "tune.noise", new object[] { 40, false } } }; look = (Dictionary<string, object>)json.Deserialize<Dictionary<string, Dictionary<string, object>>>(json.Serialize(new Dictionary<string, object> { { "a", look } }))["a"];
                return MainWindow.LookTune(look).Get("noise") == 40 && MainWindow.LookTune(new Dictionary<string, object>()) == null ? null : "look lost";
            });
            check("advanced: off leaves the picture untouched", delegate
            {
                var t = new TuneEngine(); var p = (byte[])card.Clone(); if (t.Move(p, to, w, h, new Tune())) return "moved"; t.Calm(p, w, h, 0); t.Light(p, w, h, new Tune(), 0.03); return p.SequenceEqual(card) ? null : "changed";
            });
            check("advanced: turning upside down twice gives the picture back", delegate
            {
                var t = new TuneEngine(); var half = new Tune().With("rotate", 2); var once = new byte[card.Length]; t.Move(card, once, w, h, half); if (Math.Abs(once[(10 * w + 10) * 4] - card[((h - 11) * w + w - 11) * 4]) > 2) return "not upside down"; t.Move(once, to, w, h, half);
                for (int y = 2; y < h - 2; y += 7) for (int x = 2; x < w - 2; x += 7) for (int c = 0; c < 3; c++) if (Math.Abs(to[(y * w + x) * 4 + c] - card[(y * w + x) * 4 + c]) > 3) return "differs at " + x + ", " + y; return null;
            });
            check("advanced: straightening leaves no empty corners, shapes leave black bars", delegate
            {
                var white = new byte[card.Length]; for (int i = 0; i < white.Length; i++) white[i] = 255; var t = new TuneEngine();
                foreach (int lean in new[] { -40, -7, 13, 40 }) foreach (int turn in new[] { 0, 2 }) { t.Move(white, to, w, h, new Tune().With("straighten", lean).With("rotate", turn).With("bend", 60)); for (int i = 0; i < to.Length; i += 4) if (to[i] < 250) return "empty at " + i / 4 % w + ", " + i / 4 / w; }
                t.Move(white, to, w, h, new Tune().With("shape", 2)); int lit = 0; for (int x = 0; x < w; x++) if (to[(h / 2 * w + x) * 4] > 128) lit++; if (Math.Abs(lit - h) > 2) return "square is " + lit + " wide";
                t.Move(white, to, w, h, new Tune().With("rotate", 1)); lit = 0; for (int x = 0; x < w; x++) if (to[(h / 2 * w + x) * 4] > 128) lit++; return Math.Abs(lit - h * h / (double)w) < 3 ? null : "on its side it is " + lit + " wide";
            });
            check("advanced: less noise calms a still picture and doesn't smear movement", delegate
            {
                var t = new TuneEngine(); var rnd = new Random(4); var p = new byte[card.Length]; double sum = 0;
                for (int n = 0; n < 12; n++) { for (int i = 0; i < p.Length; i++) p[i] = (byte)(120 + rnd.Next(-9, 10)); t.Calm(p, w, h, 60); } for (int i = 0; i < p.Length; i += 41) sum += Math.Abs(p[i] - 120); double left = sum / (p.Length / 41);
                for (int i = 0; i < p.Length; i++) p[i] = 200; t.Calm(p, w, h, 100); return left > 3 ? "still " + left.ToString("0.0") + " of 4.7" : p[4000] < 198 ? "smeared" : null;
            });
            check("advanced: evens out dark and bright pictures", delegate
            {
                foreach (int level in new[] { 45, 215 }) { var t = new TuneEngine(); var p = new byte[card.Length]; for (int n = 0; n < 90; n++) { if (n == 0 || n > 86) for (int i = 0; i < p.Length; i++) p[i] = (byte)level; if (n > 86) t.Light(p, w, h, new Tune().With("autolight", 1), 0.2); else if (n % 3 == 0) { var small = new byte[160 * 90 * 4]; for (int i = 0; i < small.Length; i++) small[i] = (byte)level; t.Light(small, 160, 90, new Tune().With("autolight", 1), 0.2); } } if (level < 100 ? p[0] < 75 : p[0] > 208) return level + " became " + p[0]; } return null;
            });
            check("worn effects keep up with a moving head and rest on a still one", delegate
            {
                var g = new HeadGlide(); var f = new Framing(); var rnd = new Random(7); FaceFinder.Face face = null; double worst = 0, wobble = 0; FaceSpot last = null;
                for (int i = 0; i < 300; i++)
                {
                    double t = 1 + i / 30.0, s = Math.Floor(t * 10) / 10, at = s < 6 ? 0.5 : 0.5 + 0.18 * Math.Sin((s - 6) * 2.2); if (face == null || face.Seen != s) face = new FaceFinder.Face { X = at + (rnd.NextDouble() - 0.5) * 0.004, Y = 0.5, Size = 0.2, Turn = s < 6 ? 0 : 0.9, Seen = s };
                    var spot = g.Next(face, f, t, 16 / 9.0); double real = t < 6 ? 0.5 : 0.5 + 0.18 * Math.Sin((t - 6) * 2.2); if (t > 7) worst = Math.Max(worst, Math.Abs(spot.X - real) / 0.2); if (t > 3 && t < 5.9) wobble = Math.Max(wobble, Math.Abs(spot.X - last.X) / 0.2); last = spot;
                }
                return worst > 0.3 ? "trails by " + worst.ToString("0.00") + " of a face" : wobble > 0.012 ? "wobbles " + wobble.ToString("0.000") : Math.Abs(last.Turn - 0.9) > 0.05 ? "doesn't turn" : null;
            });
            // Someone walks from arm's length to the back of the room and returns.
            check("zoom lock: the face keeps its size while moving away and back", delegate
            {
                var op = new Operator(new Framing().ZoomTo(1.5)); double start = 0, low = 9, high = 0;
                for (int i = 0; i < 30 * 40; i++)
                {
                    double t = i / 30.0, size = t < 5 ? 0.2 : t < 15 ? 0.2 - 0.012 * (t - 5) : t < 25 ? 0.08 : t < 35 ? 0.08 + 0.012 * (t - 25) : 0.2;
                    var at = op.Next(new FaceFinder.Face { X = 0.5, Y = 0.5, Size = size, Seen = t }, 1.5, t, true); double shown = size * at.Zoom;
                    if (i == 120) start = shown; if (i > 120) { low = Math.Min(low, shown / start); high = Math.Max(high, shown / start); }
                }
                return low > 0.85 && high < 1.15 ? null : "between " + low.ToString("0.00") + " and " + high.ToString("0.00") + " of its size";
            });
            check("zoom lock: stays put when the face is lost", delegate
            {
                var op = new Operator(new Framing().ZoomTo(2)); var seen = new FaceFinder.Face { X = 0.6, Y = 0.5, Size = 0.15 }; Framing a = null, b = null;
                for (int i = 0; i < 600; i++) { double t = i / 30.0; if (t < 5) seen.Seen = t; b = op.Next(seen, 2, t, true); if (i == 150) a = b; }
                return Math.Abs(a.Zoom - b.Zoom) < 0.05 && Math.Abs(a.X - b.X) < 0.02 ? null : a.Zoom + " became " + b.Zoom;
            });
            // The heaviest everyday mix at 1080p has to fit in the 33 ms between pictures.
            foreach (string each in new[] { "", "Kaleidoscope", "Old TV", "everything advanced" })
            {
                string name = each; double ms = 0;
                check("1080p mirrored, zoomed, filtered" + (name == "" ? "" : " with " + name) + " keeps up", delegate
                {
                    var pin = GCHandle.Alloc(card, GCHandleType.Pinned); var engine = new FilterEngine(); var fx = new EffectEngine(); if (name != "" && !name.StartsWith("every")) fx.On = new[] { name };
                    var tuner = new TuneEngine(); var tune = new Tune(); if (name.StartsWith("every")) tune = tune.With("straighten", 9).With("bend", 30).With("autolight", 1).With("noise", 60).With("shadows", 30).With("sharpen", 30); var b = new byte[card.Length];
                    var a = new byte[card.Length]; var f = new Framing().ZoomTo(1.7); var clock = new System.Diagnostics.Stopwatch();
                    try { for (int i = 0; i < 33; i++) { if (i == 3) clock.Restart(); CameraPreview.Arrange(pin.AddrOfPinnedObject(), a, w, h, true, true); var from = tuner.Move(a, b, w, h, tune) ? b : a; tuner.Calm(from, w, h, tune.Get("noise")); f.Apply(from, to, w, h); tuner.Light(to, w, h, tune, 0.033); engine.Apply(to, w, h, Filter.Ready.First(x => x.Key == "Studio light").Value); fx.Apply(to, w, h, i / 30.0); } }
                    finally { pin.Free(); }
                    ms = clock.Elapsed.TotalMilliseconds / 30; return ms < 33 ? null : "too slow";
                });
                log.AppendLine("        " + ms.ToString("0.0") + " ms a picture");
            }
        }

        static readonly FaceSpot Head = new FaceSpot { X = 0.5, Y = 0.5, Size = 0.2, Alpha = 1 };   // where the test card's face is

        static void EffectChecks(Action<string, Func<string>> check, StringBuilder log)
        {
            const int w = 1280, h = 720; var card = TestCard(w, h);
            check("every special effect is in one menu", delegate { return EffectEngine.BurstGroups.SelectMany(g => g.Value).OrderBy(n => n).SequenceEqual(EffectEngine.Bursts.OrderBy(n => n)) ? null : "missing or twice"; });
            check("quick sums are as good as exact ones", delegate
            {
                for (double x = -900; x < 900; x += 0.0137) { if (Math.Abs(Quick.Sin(x) - Math.Sin(x)) > 0.00001 || Math.Abs(Quick.Cos(x) - Math.Cos(x)) > 0.00001) return "sine at " + x; if (Math.Abs(x) < 80 && Math.Abs(Quick.Exp((float)x) / Math.Exp((float)x) - 1) > 0.00002) return "power at " + x; }
                return null;
            });
            check("no effect or filter is there twice", delegate { var all = EffectEngine.Lasting.Concat(EffectEngine.Bursts).ToList(); var twice = all.GroupBy(n => n).Concat(Filter.Sets.SelectMany(x => x.Value).Select(f => f.Key).Where(n => n != "None").GroupBy(n => n)).FirstOrDefault(g => g.Count() > 1); return twice == null ? null : twice.Key; });
            check("every season and holiday has something of everything", delegate
            {
                foreach (string o in Occasions.Names)
                {
                    if (EffectEngine.Groups.Count(g => g.Key == o) != 1) return o + " has no lasting effects"; if (EffectEngine.BurstGroups.Count(g => g.Key == o) != 1) return o + " has no special effects"; if (Filter.Sets.Count(g => g.Key == o) != 1) return o + " has no filters";
                    var b = Occasions.Backgrounds.Where(x => x.Key == o).SelectMany(x => x.Value).ToList(); if (b.Count == 0 || b.Any(n => Backdrops.Built(n) == null)) return o + " has a background that isn't there";
                    var nine = Occasions.Hands.Where(x => x.Key == o).SelectMany(x => x.Value).ToList(); if (nine.Count != Gestures.All.Length || nine.Any(n => !EffectEngine.Bursts.Contains(n))) return o + " has a gesture that plays nothing";
                }
                return Occasions.Backgrounds.SelectMany(b => b.Value).GroupBy(n => n).Any(g => g.Count() > 1) ? "a background is there twice" : null;
            });
            check("the next holiday is the right one", delegate
            {
                foreach (var each in new[] { "2026-01-01 New Year", "2026-02-10 Valentine's", "2026-03-10 St Patrick's", "2026-04-05 Easter", "2027-03-28 Easter", "2026-04-08 Summer", "2026-07-04 4th of July", "2026-07-05 Summer", "2026-09-10 Autumn", "2026-10-31 Halloween", "2026-11-26 Autumn", "2026-12-25 Christmas", "2026-12-31 New Year" })
                { string near = Occasions.Near(DateTime.Parse(each.Substring(0, 10), System.Globalization.CultureInfo.InvariantCulture)); if (near != each.Substring(11)) return each + ": " + near; }
                return Occasions.Easter(2026) == new DateTime(2026, 4, 5) && Occasions.Easter(2024) == new DateTime(2024, 3, 31) && Occasions.Easter(2038) == new DateTime(2038, 4, 25) ? null : "Easter is on the wrong day";
            });
            check("every effect has its drawing", delegate { var e = new EffectEngine(); return EffectEngine.Lasting.Concat(EffectEngine.Bursts).FirstOrDefault(n => !e.Draws(n)); });
            check("everything worn draws from every side", delegate
            {
                foreach (string name in EffectEngine.Lasting) foreach (double turn in new[] { -1.4, -0.7, 0.7, 1.4 })
                {
                    var plain = new EffectEngine { Face = new FaceSpot { X = 0.5, Y = 0.5, Size = 0.2, Alpha = 1, Turn = turn, Tilt = 0.2, Nod = 0.1 }, On = new[] { name } }; if (!plain.NeedsFace) break;
                    var p = (byte[])card.Clone(); plain.Apply(p, w, h, 1); plain.Apply(p, w, h, 1.1); if (p.SequenceEqual(card)) return name + " vanishes at " + turn;
                }
                return null;
            });
            check("no effects leaves the picture untouched", delegate { var p = (byte[])card.Clone(); new EffectEngine().Apply(p, w, h, 1); return p.SequenceEqual(card) ? null : "changed"; });
            foreach (var each in EffectEngine.Lasting.Concat(EffectEngine.Bursts))
            {
                string name = each; bool burst = EffectEngine.Bursts.Contains(name); double worst = 0, total = 0;
                check("effect " + name + " shows and keeps up at 1280x720", delegate
                {
                    var e = new EffectEngine { Face = Head }; if (burst) e.Burst(name); else e.On = new[] { name };
                    var p = new byte[card.Length]; bool changed = false; int n = 0;
                    var tiny = TestCard(33, 17); var small = new EffectEngine { On = e.On, Face = Head }; if (burst) small.Burst(name);
                    for (double t = 0; t < 4.4; t += 0.1, n++)
                    {
                        // Ghost trails only show when something moves, so slide the picture.
                        int slide = name == "Ghost trails" ? n * 400 : 0;
                        Buffer.BlockCopy(card, slide, p, 0, p.Length - slide); var before = (byte[])p.Clone();
                        var clock = System.Diagnostics.Stopwatch.StartNew(); e.Apply(p, w, h, t); double ms = clock.Elapsed.TotalMilliseconds;
                        if (n > 1) { worst = Math.Max(worst, ms); total += ms; }
                        changed |= !p.SequenceEqual(before);
                        small.Apply(tiny, 33, 17, t);
                    }
                    total /= n - 2;
                    if (!changed) return "nothing drawn";
                    if (burst) { var after = (byte[])card.Clone(); e.Apply(after, w, h, 9); if (!after.SequenceEqual(card)) return "never ended"; }
                    // Nothing may freeze the picture either, however good the average.
                    return total >= 25 ? total.ToString("0.0") + " ms average" : worst > 250 ? "froze for " + worst.ToString("0") + " ms" : null;
                });
                log.AppendLine("        " + total.ToString("0.0") + " ms average, " + worst.ToString("0.0") + " ms worst");
            }
        }

        // Turns the virtual camera on and shows a moving test card for some seconds, so another program can read it.
        public static int Feed(int seconds)
        {
            bool was = CameraSetup.IsOn;
            CameraSetup.TurnOn();
            try
            {
                using (var pipe = FramePipe.Create())
                {
                    var card = TestCard(1280, 720); var p = new byte[card.Length]; var fx = new EffectEngine { On = new[] { "Snow" } };
                    var clock = System.Diagnostics.Stopwatch.StartNew(); double next = 0;
                    while (clock.Elapsed.TotalSeconds < seconds)
                    {
                        double t = clock.Elapsed.TotalSeconds; if (t > next) { fx.Burst("Confetti"); next = t + 3; }
                        Buffer.BlockCopy(card, 0, p, 0, p.Length); fx.Apply(p, 1280, 720, t); pipe.Write(p, 1280, 720); System.Threading.Thread.Sleep(20);
                    }
                }
            }
            finally { if (!was) CameraSetup.TurnOff(); }
            return 0;
        }

        // One picture showing every built-in filter, or every effect, on a drawn test card.
        internal static BitmapSource Sheet(bool effects)
        {
            const int w = 320, h = 240; var names = EffectEngine.Lasting.Concat(EffectEngine.Bursts).ToArray(); var looks = Filter.Ready.ToArray(); int n = effects ? names.Length : looks.Length, cols = 6, rows = (n + cols - 1) / cols;
            var sheet = new WriteableBitmap(w * cols, h * rows, 96, 96, PixelFormats.Bgr32, null);
            for (int i = 0; i < n; i++) { var p = TestCard(w, h);
                if (!effects) new FilterEngine().Apply(p, w, h, looks[i].Value);
                else { var e = new EffectEngine { Face = Head }; if (i < EffectEngine.Lasting.Length) e.On = new[] { names[i] }; else e.Burst(names[i]); for (int k = 0; k < 12; k++) { p = TestCard(w, h); if (names[i] == "Ghost trails") Buffer.BlockCopy(p, 0, p, k * 32, p.Length - k * 32); e.Apply(p, w, h, k * 0.165); } }
                 sheet.WritePixels(new Int32Rect(i % cols * w, i / cols * h, w, h), p, w * 4, 0); }
            return sheet;
        }

        public static int Run(string output, bool quiet)
        {
            var log = new StringBuilder(); int failed = 0;
            Action<string, Func<string>> check = delegate(string name, Func<string> test)
            {
                string bad; try { bad = test(); } catch (Exception e) { bad = e.GetType().Name + ": " + e.Message.Trim(); }
                if (bad != null) failed++;
                log.AppendLine((bad == null ? "PASS  " : "FAIL  ") + name + (bad == null ? "" : "  -> " + bad));
            };
            foreach (var each in Cameras.List())
            {
                var cam = each; cam.Open();
                log.AppendLine("CAMERA  " + cam.Name + "  [" + string.Join(", ", cam.Controls.Select(c => c.Key + (c.CanAuto ? "*" : ""))) + "]");
                if (!quiet) foreach (var each2 in cam.Controls)
                {
                    var c = each2;
                    check("  change and restore " + c.Key, delegate
                    {
                        int before, now; bool auto, nowAuto;
                        if (!c.Read(out before, out auto)) return "cannot read";
                        int target = before + c.Step <= c.Max ? before + c.Step : before - c.Step;
                        string bad = null;
                        if (!c.Write(target, false)) bad = "write refused";
                        else if (!c.Read(out now, out nowAuto) || now != target) bad = "wrote " + target + ", read " + now;
                        c.Write(before, auto);
                        c.Read(out now, out nowAuto);
                        if (nowAuto != auto || (!auto && now != before)) bad = (bad ?? "") + " NOT RESTORED";
                        return bad;
                    });
                }
                if (!quiet) check("  saved look survives saving to disk format", delegate
                {
                    var json = new JavaScriptSerializer();
                    var old = new Settings(); var kept = cam.Snapshot(); kept["tune."] = new object[] { 0, false }; kept["tune.noise"] = new object[] { 40, false }; old.Looks[cam.Id] = new Dictionary<string, Dictionary<string, object>> { { "a", kept } };
                    old = new JavaScriptSerializer().Deserialize<Settings>(new JavaScriptSerializer().Serialize(old)); old.MoveLooks(); var moved = old.Profiles[cam.Id]["a"].Copy();
                    if (old.Looks.Count > 0 || moved.Controls.Count != cam.Controls.Count || moved.Tune.Get("noise") != 40 || moved.Filter != null || moved.Background != null || moved.Mirror != null) return "a saved look wasn't kept as a profile";
                    var s = new Settings(); s.Looks[cam.Id] = new Dictionary<string, Dictionary<string, object>> { { "a", cam.Snapshot() } };
                    var back = json.Deserialize<Settings>(json.Serialize(s));
                    string was = json.Serialize(cam.Snapshot());
                    MainWindow.ApplyLook(cam, back.Looks[cam.Id]["a"]);
                    return back.Looks[cam.Id]["a"].Count == cam.Controls.Count ? null : "lost controls: " + was;
                });
                foreach (var offered in cam.Modes())
                {
                    var m = offered;
                    check("  connects at " + m.Height + "p, " + m.Fps + " a second (camera not started)", delegate { using (var p = new CameraPreview(cam, m)) return p.Width == m.Width && p.Height == m.Height ? null : "got " + p.Width + "x" + p.Height; });
                }
                cam.Close();
            }
            if (!quiet) foreach (var each in Audio.List())
            {
                var a = each;
                log.AppendLine((a.IsMic ? "MIC     " : "SPEAKER ") + a.Name + "  " + a.Volume + "%" + (a.Muted ? " muted" : "") + (a.IsDefault ? " default" : ""));
                check("  volume change and restore", delegate
                {
                    int before = a.Volume, target = before > 0 ? before - 1 : 1;
                    try { a.Volume = target; return Math.Abs(a.Volume - target) <= 1 ? null : "read " + a.Volume; }
                    finally { a.Volume = before; }
                });
                // Someone may be on a call: never mute the devices in use.
                if (a.IsDefault) log.AppendLine("SKIP    mute (device in use)");
                else check("  mute change and restore", delegate { bool m = a.Muted; try { a.Muted = !m; return a.Muted == !m ? null : "unchanged"; } finally { a.Muted = m; } });
                if (a.IsDefault) check("  set default (same device)", delegate { Audio.MakeDefault(a.Id); return Audio.DefaultId(a.IsMic) == a.Id ? null : "default moved"; });
            }
            FilterChecks(check, log);
            EffectChecks(check, log);
            FramingChecks(check, log);
            GestureTests.Run(check, log);
            BackgroundTests.Run(check, log);
            check("mice and keyboards", delegate
            {
                foreach (var d in InputDevices.List()) log.AppendLine("INPUT   " + d.Name + " | " + d.Connection + " | " + (d.Answered ? "answered" : "no answer") + " | battery " + (d.BatteryText ?? "-"));
                return null;
            });
            log.AppendLine(failed == 0 ? "ALL PASSED" : failed + " FAILED");
            File.WriteAllText(output, log.ToString());
            return failed;
        }
    }
}
