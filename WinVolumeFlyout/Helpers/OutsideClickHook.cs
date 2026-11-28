using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;

namespace WinVolumeFlyout.Helpers
{
    public sealed class OutsideClickHook : IDisposable
    {
        private const int WhMouseLl = 14;
        private const int WmLButtonDown = 0x0201;
        private const int WmRButtonDown = 0x0204;

        private delegate IntPtr LowLevelMouseDelegate(int code, IntPtr wParam, IntPtr lParam);

        private readonly LowLevelMouseDelegate _mouseDelegate;
        private IntPtr _hookHandle = IntPtr.Zero;

        public event Action<int, int>? MouseClicked;

        public OutsideClickHook()
        {
            _mouseDelegate = ProcessMouseEvent;
        }

        public void Start()
        {
            if (_hookHandle != IntPtr.Zero) return;

            using var currentProcess = Process.GetCurrentProcess();
            using var mainModule = currentProcess.MainModule;
            IntPtr moduleHandle = mainModule != null
                ? GetModuleHandle(mainModule.ModuleName)
                : IntPtr.Zero;

            _hookHandle = SetWindowsHookEx(WhMouseLl, _mouseDelegate, moduleHandle, 0);
        }

        public void Stop()
        {
            if (_hookHandle == IntPtr.Zero) return;

            UnhookWindowsHookEx(_hookHandle);
            _hookHandle = IntPtr.Zero;
        }

        private IntPtr ProcessMouseEvent(int code, IntPtr wParam, IntPtr lParam)
        {
            if (code >= 0 && (wParam == (IntPtr)WmLButtonDown || wParam == (IntPtr)WmRButtonDown))
            {
                var hookStruct = Marshal.PtrToStructure<MsLlHookStruct>(lParam);
                int x = hookStruct.Pt.X;
                int y = hookStruct.Pt.Y;

                Application.Current?.Dispatcher.BeginInvoke(() => MouseClicked?.Invoke(x, y));
            }

            return CallNextHookEx(_hookHandle, code, wParam, lParam);
        }

        public void Dispose() => Stop();

        [StructLayout(LayoutKind.Sequential)]
        private struct PointStruct
        {
            public int X;
            public int Y;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct MsLlHookStruct
        {
            public PointStruct Pt;
            public uint MouseData;
            public uint Flags;
            public uint Time;
            public IntPtr DwExtraInfo;
        }

        [DllImport("user32.dll", SetLastError = true)]
        private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelMouseDelegate lpfn, IntPtr hMod, uint dwThreadId);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool UnhookWindowsHookEx(IntPtr hhk);

        [DllImport("user32.dll")]
        private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr GetModuleHandle(string? lpModuleName);
    }
}