using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;

namespace WinVolumeFlyout.Services
{
    public enum VolumeKeyAction
    {
        VolumeUp,
        VolumeDown,
        VolumeMute
    }

    public sealed class KeyboardHookService : IDisposable
    {
        private const int WhKeyboardLl = 13;
        private const int WmKeyDown = 0x0100;
        private const int WmSysKeyDown = 0x0104;

        private const int VkMenu = 0x12; // Alt tuşu
        private const int VkVolumeMute = 0xAD;
        private const int VkVolumeDown = 0xAE;
        private const int VkVolumeUp = 0xAF;

        private delegate IntPtr LowLevelHookDelegate(int code, IntPtr wParam, IntPtr lParam);

        private readonly LowLevelHookDelegate _hookDelegate;
        private IntPtr _hookHandle = IntPtr.Zero;

        // İkinci parametre (bool): Alt tuşuna basılı tutulup tutulmadığını bildirir
        public event Action<VolumeKeyAction, bool>? VolumeKeyPressed;

        public KeyboardHookService()
        {
            _hookDelegate = ProcessHookEvent;
            _hookHandle = InstallHook(_hookDelegate);
        }

        private static IntPtr InstallHook(LowLevelHookDelegate callback)
        {
            using var currentProcess = Process.GetCurrentProcess();
            using var mainModule = currentProcess.MainModule;
            IntPtr moduleHandle = mainModule != null
                ? GetModuleHandle(mainModule.ModuleName)
                : IntPtr.Zero;

            return SetWindowsHookEx(WhKeyboardLl, callback, moduleHandle, 0);
        }

        private IntPtr ProcessHookEvent(int code, IntPtr wParam, IntPtr lParam)
        {
            if (code >= 0 && (wParam == (IntPtr)WmKeyDown || wParam == (IntPtr)WmSysKeyDown))
            {
                int virtualKey = Marshal.ReadInt32(lParam);
                VolumeKeyAction? detectedAction = virtualKey switch
                {
                    VkVolumeUp => VolumeKeyAction.VolumeUp,
                    VkVolumeDown => VolumeKeyAction.VolumeDown,
                    VkVolumeMute => VolumeKeyAction.VolumeMute,
                    _ => null
                };

                if (detectedAction.HasValue)
                {
                    bool isAltPressed = (GetAsyncKeyState(VkMenu) & 0x8000) != 0;

                    Application.Current?.Dispatcher.BeginInvoke(() =>
                        VolumeKeyPressed?.Invoke(detectedAction.Value, isAltPressed));

                    return (IntPtr)1;
                }
            }

            return CallNextHookEx(_hookHandle, code, wParam, lParam);
        }

        public void Dispose()
        {
            if (_hookHandle != IntPtr.Zero)
            {
                UnhookWindowsHookEx(_hookHandle);
                _hookHandle = IntPtr.Zero;
            }
        }

        [DllImport("user32.dll", SetLastError = true)]
        private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelHookDelegate lpfn, IntPtr hMod, uint dwThreadId);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool UnhookWindowsHookEx(IntPtr hhk);

        [DllImport("user32.dll")]
        private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern short GetAsyncKeyState(int vKey);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr GetModuleHandle(string? lpModuleName);
    }
}