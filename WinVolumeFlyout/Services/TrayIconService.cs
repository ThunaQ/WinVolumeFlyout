using Microsoft.Win32;
using Drawing = System.Drawing;
using Drawing2D = System.Drawing.Drawing2D;
using WinForms = System.Windows.Forms;

namespace WinVolumeFlyout.Services
{
    public sealed class TrayIconService : IDisposable
    {
        private const string RunRegistryPath = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run";
        private const string AppRegistryName = "WinVolumeFlyout";

        private readonly WinForms.NotifyIcon _notifyIcon;
        private readonly WinForms.ContextMenuStrip _contextMenu;
        private readonly Drawing.Icon _trayIcon;

        public TrayIconService(Action onOpenRequested, Action onExitRequested)
        {
            _trayIcon = CreateCrispSpeakerIcon();

            _contextMenu = new WinForms.ContextMenuStrip
            {
                Renderer = new DarkMenuRenderer(),
                ShowImageMargin = false,
                Font = new Drawing.Font("Segoe UI", 9.5f)
            };

            var openItem = new WinForms.ToolStripMenuItem("Ses Karıştırıcısını Aç")
            {
                ForeColor = Drawing.Color.White
            };
            openItem.Click += (_, _) => onOpenRequested();

            var startupItem = new WinForms.ToolStripMenuItem("Windows ile Başlat")
            {
                ForeColor = Drawing.Color.White,
                Checked = IsStartupEnabled()
            };
            startupItem.Click += (_, _) =>
            {
                bool nextState = !startupItem.Checked;
                SetStartupEnabled(nextState);
                startupItem.Checked = nextState;
            };

            var exitItem = new WinForms.ToolStripMenuItem("Çıkış")
            {
                ForeColor = Drawing.Color.FromArgb(255, 115, 115)
            };
            exitItem.Click += (_, _) => onExitRequested();

            _contextMenu.Items.Add(openItem);
            _contextMenu.Items.Add(startupItem);
            _contextMenu.Items.Add(new WinForms.ToolStripSeparator());
            _contextMenu.Items.Add(exitItem);

            _notifyIcon = new WinForms.NotifyIcon
            {
                Icon = _trayIcon,
                Text = "WinVolumeFlyout - Ses Karıştırıcı",
                ContextMenuStrip = _contextMenu,
                Visible = true
            };

            _notifyIcon.MouseClick += (_, e) =>
            {
                if (e.Button == WinForms.MouseButtons.Left)
                    onOpenRequested();
            };
        }

        private static Drawing.Icon CreateCrispSpeakerIcon()
        {
            using var bmp = new Drawing.Bitmap(32, 32);
            using var g = Drawing.Graphics.FromImage(bmp);
            g.SmoothingMode = Drawing2D.SmoothingMode.AntiAlias;
            g.Clear(Drawing.Color.Transparent);

            using var whiteBrush = new Drawing.SolidBrush(Drawing.Color.White);
            using var accentPen = new Drawing.Pen(Drawing.Color.FromArgb(96, 205, 255), 2.6f)
            {
                StartCap = Drawing2D.LineCap.Round,
                EndCap = Drawing2D.LineCap.Round
            };

            // Hoparlör gövdesi
            var speakerPoints = new[]
            {
                new Drawing.PointF(4, 12),
                new Drawing.PointF(9, 12),
                new Drawing.PointF(16, 6),
                new Drawing.PointF(16, 26),
                new Drawing.PointF(9, 20),
                new Drawing.PointF(4, 20)
            };
            g.FillPolygon(whiteBrush, speakerPoints);

            // Ses dalgaları
            g.DrawArc(accentPen, 16, 10, 7, 12, -55, 110);
            g.DrawArc(accentPen, 18, 6, 11, 20, -55, 110);

            IntPtr hIcon = bmp.GetHicon();
            return (Drawing.Icon)Drawing.Icon.FromHandle(hIcon).Clone();
        }

        private static bool IsStartupEnabled()
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunRegistryPath, false);
            return key?.GetValue(AppRegistryName) != null;
        }

        private static void SetStartupEnabled(bool enable)
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunRegistryPath, true);
            if (key == null) return;

            if (enable)
            {
                string? exePath = Environment.ProcessPath;
                if (!string.IsNullOrEmpty(exePath))
                    key.SetValue(AppRegistryName, $"\"{exePath}\"");
            }
            else
            {
                key.DeleteValue(AppRegistryName, false);
            }
        }

        public void Dispose()
        {
            _notifyIcon.Visible = false;
            _notifyIcon.Dispose();
            _contextMenu.Dispose();
            _trayIcon.Dispose();
        }

        private sealed class DarkMenuRenderer : WinForms.ToolStripProfessionalRenderer
        {
            public DarkMenuRenderer() : base(new DarkColorTable()) { }

            protected override void OnRenderMenuItemBackground(WinForms.ToolStripItemRenderEventArgs e)
            {
                var rect = new Drawing.Rectangle(4, 2, e.Item.Width - 8, e.Item.Height - 4);
                var bgColor = e.Item.Selected
                    ? Drawing.Color.FromArgb(52, 52, 58)
                    : Drawing.Color.FromArgb(30, 30, 34);

                using var brush = new Drawing.SolidBrush(bgColor);
                e.Graphics.FillRectangle(brush, rect);
            }

            protected override void OnRenderSeparator(WinForms.ToolStripSeparatorRenderEventArgs e)
            {
                int y = e.Item.Height / 2;
                using var pen = new Drawing.Pen(Drawing.Color.FromArgb(55, 55, 62));
                e.Graphics.DrawLine(pen, 8, y, e.Item.Width - 8, y);
            }
        }

        private sealed class DarkColorTable : WinForms.ProfessionalColorTable
        {
            public override Drawing.Color ToolStripDropDownBackground => Drawing.Color.FromArgb(30, 30, 34);
            public override Drawing.Color MenuBorder => Drawing.Color.FromArgb(65, 65, 72);
            public override Drawing.Color ImageMarginGradientBegin => Drawing.Color.FromArgb(30, 30, 34);
            public override Drawing.Color ImageMarginGradientMiddle => Drawing.Color.FromArgb(30, 30, 34);
            public override Drawing.Color ImageMarginGradientEnd => Drawing.Color.FromArgb(30, 30, 34);
        }
    }
}