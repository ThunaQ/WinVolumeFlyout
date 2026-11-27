using System.Windows;
using WinVolumeFlyout.Services;
using WinVolumeFlyout.Views;

namespace WinVolumeFlyout
{
    public partial class App : Application
    {
        private AudioMixerService? _mixerService;
        private MediaSessionService? _mediaService;
        private KeyboardHookService? _hookService;
        private TrayIconService? _trayService;
        private FlyoutWindow? _flyoutWindow;

        protected override async void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            ShutdownMode = ShutdownMode.OnExplicitShutdown;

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

        private void HandleGlobalVolumeKey(VolumeKeyAction action)
        {
            if (_mixerService == null || _flyoutWindow == null) return;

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
            _trayService?.Dispose();
            _hookService?.Dispose();
            _mixerService?.Dispose();
            base.OnExit(e);
        }
    }
}