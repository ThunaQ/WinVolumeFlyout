using System.Windows;
using WinVolumeFlyout.Helpers;
using WinVolumeFlyout.Services;
using WinVolumeFlyout.Views;

namespace WinVolumeFlyout
{
    public partial class App : Application
    {
        private const string MutexName = @"Local\WinVolumeFlyout_SingleInstance_Mutex";
        private const string ShowEventName = @"Local\WinVolumeFlyout_ShowFlyout_Event";

        private Mutex? _instanceMutex;
        private EventWaitHandle? _showFlyoutEvent;
        private RegisteredWaitHandle? _registeredWait;

        private AudioMixerService? _mixerService;
        private MediaSessionService? _mediaService;
        private KeyboardHookService? _hookService;
        private TrayIconService? _trayService;
        private FlyoutWindow? _flyoutWindow;

        protected override async void OnStartup(StartupEventArgs e)
        {
            _instanceMutex = new Mutex(true, MutexName, out bool isNewInstance);

            if (!isNewInstance)
            {
                // Uygulama zaten açıksa mevcut pencereyi tetikle ve bu kopyayı kapat
                try
                {
                    using var existingEvent = EventWaitHandle.OpenExisting(ShowEventName);
                    existingEvent.Set();
                }
                catch { }

                Shutdown();
                return;
            }

            base.OnStartup(e);
            ShutdownMode = ShutdownMode.OnExplicitShutdown;

            _showFlyoutEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ShowEventName);
            _registeredWait = ThreadPool.RegisterWaitForSingleObject(
                _showFlyoutEvent,
                (_, _) => Dispatcher.BeginInvoke(() => _flyoutWindow?.ShowFlyout()),
                null,
                Timeout.Infinite,
                false);

            _mixerService = new AudioMixerService();
            _mediaService = new MediaSessionService();
            await _mediaService.InitializeAsync();

            _flyoutWindow = new FlyoutWindow(_mixerService, _mediaService);

            _hookService = new KeyboardHookService();
            _hookService.VolumeKeyPressed += HandleGlobalVolumeKey;

            _trayService = new TrayIconService(
                onOpenRequested: () => _flyoutWindow.ShowFlyout(),
                onExitRequested: () => Shutdown());
        }

        private void HandleGlobalVolumeKey(VolumeKeyAction action, bool isAltPressed)
        {
            if (_mixerService == null || _flyoutWindow == null) return;

            if (isAltPressed)
            {
                var (pid, processName) = ForegroundProcessHelper.GetActiveWindowProcess();
                bool handled = action switch
                {
                    VolumeKeyAction.VolumeUp => _mixerService.AdjustFocusedAppVolume(pid, processName, 0.04f, false),
                    VolumeKeyAction.VolumeDown => _mixerService.AdjustFocusedAppVolume(pid, processName, -0.04f, false),
                    VolumeKeyAction.VolumeMute => _mixerService.AdjustFocusedAppVolume(pid, processName, 0f, true),
                    _ => false
                };

                if (handled)
                {
                    _flyoutWindow.ShowFlyout();
                    return;
                }
            }

            // Alt basılı değilse veya odaklanılan pencerenin aktif bir ses oturumu yoksa ana sesi yönet
            switch (action)
            {
                case VolumeKeyAction.VolumeUp:
                    if (_mixerService.IsMasterMuted) _mixerService.IsMasterMuted = false;
                    _mixerService.MasterVolume += 0.02f;
                    break;

                case VolumeKeyAction.VolumeDown:
                    _mixerService.MasterVolume -= 0.02f;
                    break;

                case VolumeKeyAction.VolumeMute:
                    _mixerService.IsMasterMuted = !_mixerService.IsMasterMuted;
                    break;
            }

            _flyoutWindow.ShowFlyout();
        }

        protected override void OnExit(ExitEventArgs e)
        {
            _registeredWait?.Unregister(null);
            _showFlyoutEvent?.Dispose();
            _trayService?.Dispose();
            _hookService?.Dispose();
            _mixerService?.Dispose();

            if (_instanceMutex != null)
            {
                try { _instanceMutex.ReleaseMutex(); } catch { }
                _instanceMutex.Dispose();
            }

            base.OnExit(e);
        }
    }
}