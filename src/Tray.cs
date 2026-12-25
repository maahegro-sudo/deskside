// The icon by the clock, and the Windows notifications that come from it.
using System;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;

namespace Deskside
{
    class Tray : IDisposable
    {
        readonly NotifyIcon icon; Action clicked;

        public Tray(Action open, Action quit)
        {
            var menu = new ContextMenuStrip(); var first = menu.Items.Add("Open Deskside", null, delegate { open(); }); first.Font = new Font(first.Font, FontStyle.Bold);
            menu.Items.Add(new ToolStripSeparator()); menu.Items.Add("Quit Deskside", null, delegate { quit(); });
            icon = new NotifyIcon { Icon = Icon.ExtractAssociatedIcon(Assembly.GetExecutingAssembly().Location), Text = "Deskside", ContextMenuStrip = menu, Visible = true };
            icon.MouseClick += delegate(object o, MouseEventArgs e) { if (e.Button == MouseButtons.Left) open(); };
            icon.BalloonTipClicked += delegate { (clicked ?? open)(); };
        }

        public string Hint { set { if (icon.Text != value) icon.Text = value; } }

        public void Notify(string title, string text, Action click = null) { clicked = click; icon.ShowBalloonTip(8000, title, text, ToolTipIcon.None); }

        public void Dispose() { icon.Visible = false; icon.ContextMenuStrip.Dispose(); icon.Dispose(); }
    }
}
