using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

namespace OledTaskbar
{
    sealed class TrayMenu : ContextMenuStrip
    {
        [DllImport("user32.dll")]
        static extern bool SetForegroundWindow(IntPtr window);

        [DllImport("dwmapi.dll")]
        static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);

        readonly NativeWindow menuOwner = new NativeWindow();
        readonly Font menuFont = (Font)SystemFonts.MenuFont.Clone();
        bool dark;

        public TrayMenu()
        {
            Font = menuFont;
            ShowImageMargin = false;
            ShowCheckMargin = true;
            Padding = new Padding(3);
            AccessibleName = Program.Title;
            ApplyTheme();
        }

        public void ShowFromTray(Point position)
        {
            // NotifyIcon activates its own hidden window for right-clicks. Manual
            // popups also need an active window for WinForms to handle focus loss and Esc.
            if (menuOwner.Handle == IntPtr.Zero) menuOwner.CreateHandle(new CreateParams());
            SetForegroundWindow(menuOwner.Handle);
            Show(position);
        }

        public ToolStripMenuItem AddItem(string text, EventHandler action)
        {
            ToolStripMenuItem item = new ToolStripMenuItem(text, null, action);
            item.Padding = new Padding(2, 2, 8, 2);
            Items.Add(item);
            return item;
        }

        public ToolStripMenuItem AddStatus(string text)
        {
            ToolStripMenuItem item = AddItem(text, null);
            item.Enabled = false;
            return item;
        }

        public void ApplyTheme()
        {
            using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                dark = key != null && object.Equals(key.GetValue("AppsUseLightTheme"), 0);
            if (SystemInformation.HighContrast)
            {
                BackColor = SystemColors.Menu;
                ForeColor = SystemColors.MenuText;
                Renderer = new ToolStripSystemRenderer();
            }
            else
            {
                BackColor = dark ? Color.FromArgb(43, 43, 43) : Color.FromArgb(249, 249, 249);
                ForeColor = dark ? Color.FromArgb(245, 245, 245) : Color.FromArgb(26, 26, 26);
                Renderer = new MenuRenderer(dark);
            }
            if (IsHandleCreated) ApplyCorners();
        }

        void ApplyCorners()
        {
            int corners = 3, darkMode = dark ? 1 : 0;
            DwmSetWindowAttribute(Handle, 33, ref corners, sizeof(int));
            DwmSetWindowAttribute(Handle, 20, ref darkMode, sizeof(int));
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            ApplyCorners();
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing)
            {
                if (menuOwner.Handle != IntPtr.Zero) menuOwner.DestroyHandle();
                menuFont.Dispose();
            }
        }
    }

    sealed class MenuRenderer : ToolStripProfessionalRenderer
    {
        readonly bool dark;
        Color Border { get { return dark ? Color.FromArgb(65, 65, 65) : Color.FromArgb(222, 222, 222); } }
        Color Accent { get { return dark ? Color.FromArgb(96, 205, 255) : Color.FromArgb(0, 103, 192); } }

        public MenuRenderer(bool dark) { this.dark = dark; }

        protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
        {
            e.Graphics.Clear(e.ToolStrip.BackColor);
        }

        protected override void OnRenderImageMargin(ToolStripRenderEventArgs e) { }

        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
        {
            using (Pen pen = new Pen(Border))
                e.Graphics.DrawRectangle(pen, 0, 0, e.ToolStrip.Width - 1, e.ToolStrip.Height - 1);
        }

        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
        {
            if (!e.Item.Selected || !e.Item.Enabled) return;
            Rectangle rect = new Rectangle(2, 1, e.Item.Width - 4, e.Item.Height - 2);
            int radius = Math.Max(4, e.Item.Height / 6);
            using (GraphicsPath path = new GraphicsPath())
            using (Brush brush = new SolidBrush(dark ? Color.FromArgb(61, 61, 61) : Color.FromArgb(235, 235, 235)))
            {
                path.AddArc(rect.Left, rect.Top, radius * 2, radius * 2, 180, 90);
                path.AddArc(rect.Right - radius * 2, rect.Top, radius * 2, radius * 2, 270, 90);
                path.AddArc(rect.Right - radius * 2, rect.Bottom - radius * 2, radius * 2, radius * 2, 0, 90);
                path.AddArc(rect.Left, rect.Bottom - radius * 2, radius * 2, radius * 2, 90, 90);
                path.CloseFigure();
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                e.Graphics.FillPath(brush, path);
            }
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = e.Item.Enabled ? e.ToolStrip.ForeColor :
                (dark ? Color.FromArgb(179, 179, 179) : Color.FromArgb(100, 100, 100));
            if (e.Item.Font.Bold) e.TextColor = e.ToolStrip.ForeColor;
            base.OnRenderItemText(e);
        }

        protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
        {
            Rectangle rect = e.ImageRectangle;
            using (Pen pen = new Pen(Accent, Math.Max(1.6F, rect.Width / 9F)))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                e.Graphics.DrawLines(pen, new[] {
                    new PointF(rect.Left + rect.Width * .2F, rect.Top + rect.Height * .5F),
                    new PointF(rect.Left + rect.Width * .43F, rect.Top + rect.Height * .73F),
                    new PointF(rect.Left + rect.Width * .82F, rect.Top + rect.Height * .27F)
                });
            }
        }

        protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
        {
            using (Pen pen = new Pen(Border))
                e.Graphics.DrawLine(pen, 10, e.Item.Height / 2, e.Item.Width - 10, e.Item.Height / 2);
        }
    }
}
