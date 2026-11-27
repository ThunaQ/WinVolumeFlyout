using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace WinVolumeFlyout.Helpers
{
    public static class ProcessIconHelper
    {
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern uint PrivateExtractIcons(
            string szFileName, int nIconIndex, int cxIcon, int cyIcon,
            IntPtr[] phicon, uint[] piconid, uint nIcons, uint flags);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool DestroyIcon(IntPtr hIcon);

        public static (string AppName, ImageSource? Icon) GetProcessMetadata(uint processId, bool isSystemSounds)
        {
            if (isSystemSounds || processId == 0)
                return ("Sistem Sesleri", null);

            try
            {
                using var process = Process.GetProcessById((int)processId);
                string name = process.ProcessName;

                string? exePath = process.MainModule?.FileName;
                if (string.IsNullOrEmpty(exePath) || !File.Exists(exePath))
                    return (name, null);

                IntPtr[] hIcons = new IntPtr[1];
                uint[] iconIds = new uint[1];
                uint count = PrivateExtractIcons(exePath, 0, 48, 48, hIcons, iconIds, 1, 0);

                Icon? sysIcon = null;
                if (count > 0 && hIcons[0] != IntPtr.Zero)
                    sysIcon = (Icon)Icon.FromHandle(hIcons[0]).Clone();
                else
                    sysIcon = Icon.ExtractAssociatedIcon(exePath);

                if (hIcons[0] != IntPtr.Zero)
                    DestroyIcon(hIcons[0]);

                if (sysIcon == null)
                    return (name, null);

                using (sysIcon)
                using (var bmp = sysIcon.ToBitmap())
                using (var ms = new MemoryStream())
                {
                    bmp.Save(ms, System.Drawing.Imaging.ImageFormat.Png);
                    ms.Position = 0;

                    var bitmapImage = new BitmapImage();
                    bitmapImage.BeginInit();
                    bitmapImage.CacheOption = BitmapCacheOption.OnLoad;
                    bitmapImage.StreamSource = ms;
                    bitmapImage.EndInit();
                    bitmapImage.Freeze();

                    return (name, bitmapImage);
                }
            }
            catch
            {
                return ($"Uygulama ({processId})", null);
            }
        }
    }
}