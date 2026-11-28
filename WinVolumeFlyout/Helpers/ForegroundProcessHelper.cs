using System.Diagnostics;
using System.Runtime.InteropServices;

namespace WinVolumeFlyout.Helpers
{
    public static class ForegroundProcessHelper
    {
        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll", SetLastError = true)]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        public static (uint ProcessId, string? ProcessName) GetActiveWindowProcess()
        {
            IntPtr hWnd = GetForegroundWindow();
            if (hWnd == IntPtr.Zero)
                return (0, null);

            GetWindowThreadProcessId(hWnd, out uint pid);
            if (pid == 0)
                return (0, null);

            try
            {
                using var process = Process.GetProcessById((int)pid);
                return (pid, process.ProcessName);
            }
            catch
            {
                return (pid, null);
            }
        }
    }
}