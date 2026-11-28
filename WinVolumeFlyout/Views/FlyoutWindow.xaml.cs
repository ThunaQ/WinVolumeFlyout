using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;
using WinVolumeFlyout.Helpers;
using WinVolumeFlyout.Models;
using WinVolumeFlyout.Services;
using Color = System.Windows.Media.Color;
using Brushes = System.Windows.Media.Brushes;
using Point = System.Windows.Point;

namespace WinVolumeFlyout.Views
{
    public partial class FlyoutWindow : Window
    {
        private const int GwlExstyle = -20;
        private const int WsExToolwindow = 0x00000080;
        private const int WsExNoactivate = 0x08000000;
        private const string SettingsRegistryPath = @"SOFTWARE\WinVolumeFlyout";
        private const string MixerExpandedValueName = "MixerExpanded";

        private readonly AudioMixerService _mixerService;
        private readonly MediaSessionService _mediaService;
        private readonly OutsideClickHook _outsideClickHook;
        private readonly DispatcherTimer _peakTimer;
        private readonly DispatcherTimer _autoHideTimer;
        private bool _isUpdatingMasterUi;
        private bool _isMixerExpanded;

        [DllImport("user32.dll")]
        private static extern int GetWindowLong(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll")]
        private static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);

        public FlyoutWindow(AudioMixerService mixerService, MediaSessionService mediaService)
        {
            InitializeComponent();

            _mixerService = mixerService;
            _mediaService = mediaService;

            _outsideClickHook = new OutsideClickHook();
            _outsideClickHook.MouseClicked += OnGlobalMouseClicked;

            SessionsList.ItemsSource = _mixerService.Sessions;
            OutputDevicesList.ItemsSource = _mixerService.OutputDevices;

            _mixerService.MasterVolumeChanged += OnSystemMasterVolumeChanged;
            _mixerService.ActiveDeviceChanged += OnActiveDeviceChanged;
            _mediaService.MediaInfoUpdated += OnMediaInfoUpdated;

            _peakTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(40) };
            _peakTimer.Tick += (_, _) => _mixerService.UpdateAllPeakMeters();

            _autoHideTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3.5) };
            _autoHideTimer.Tick += (_, _) =>
            {
                if (!IsMouseOver && DeviceListPanel.Visibility != Visibility.Visible)
                    HideFlyout();
            };

            SetMixerExpanded(LoadMixerExpandedPreference(), savePreference: false);
            SyncMasterUi(_mixerService.MasterVolume, _mixerService.IsMasterMuted);
            UpdateActiveDeviceHeader(_mixerService.OutputDevices.FirstOrDefault(d => d.IsDefault));
        }

        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);
            IntPtr hwnd = new WindowInteropHelper(this).Handle;
            int exStyle = GetWindowLong(hwnd, GwlExstyle);
            SetWindowLong(hwnd, GwlExstyle, exStyle | WsExNoactivate | WsExToolwindow);
        }

        public void ShowFlyout()
        {
            // CS2 gibi özel tam ekran (Exclusive Fullscreen) oyunlarda pencereyi çizme
            if (FullscreenHelper.IsExclusiveFullscreen())
                return;

            if (!IsVisible)
            {
                Show();
                _outsideClickHook.Start();
                if (_isMixerExpanded)
                    _peakTimer.Start();
            }

            PositionBottomRight();
            ResetHideTimer();
        }

        public void HideFlyout()
        {
            _outsideClickHook.Stop();
            _peakTimer.Stop();
            _autoHideTimer.Stop();
            SetDeviceDrawerExpanded(false);
            Hide();
        }

        private void OnGlobalMouseClicked(int screenX, int screenY)
        {
            if (!IsVisible) return;

            try
            {
                // DPI ölçeklemesini otomatik hesaba katarak tıklamanın pencere içinde olup olmadığını kontrol et
                Point localPoint = PointFromScreen(new Point(screenX, screenY));
                bool isInside = localPoint.X >= 0 && localPoint.X <= ActualWidth &&
                                localPoint.Y >= 0 && localPoint.Y <= ActualHeight;

                if (!isInside)
                    HideFlyout();
            }
            catch
            {
                HideFlyout();
            }
        }

        private void OnToggleMixerClick(object sender, RoutedEventArgs e)
        {
            SetMixerExpanded(!_isMixerExpanded, savePreference: true);
            ResetHideTimer();
        }

        private void SetMixerExpanded(bool expanded, bool savePreference)
        {
            _isMixerExpanded = expanded;
            MixerSection.Visibility = expanded ? Visibility.Visible : Visibility.Collapsed;
            MixerChevronRotate.Angle = expanded ? 180 : 0;

            if (IsVisible)
            {
                if (expanded)
                    _peakTimer.Start();
                else
                    _peakTimer.Stop();
            }

            if (savePreference)
                SaveMixerExpandedPreference(expanded);
        }

        private static bool LoadMixerExpandedPreference()
        {
            using var key = Registry.CurrentUser.OpenSubKey(SettingsRegistryPath, false);
            object? val = key?.GetValue(MixerExpandedValueName);
            return val is not int intVal || intVal != 0;
        }

        private static void SaveMixerExpandedPreference(bool expanded)
        {
            using var key = Registry.CurrentUser.CreateSubKey(SettingsRegistryPath, true);
            key?.SetValue(MixerExpandedValueName, expanded ? 1 : 0, RegistryValueKind.DWord);
        }

        private void PositionBottomRight()
        {
            var workArea = SystemParameters.WorkArea;
            Left = workArea.Right - ActualWidth - 8;
            Top = workArea.Bottom - ActualHeight - 8;
        }

        private void OnWindowSizeChanged(object sender, SizeChangedEventArgs e)
        {
            if (IsVisible)
                PositionBottomRight();
        }

        private void OnDeviceHeaderClick(object sender, RoutedEventArgs e)
        {
            bool willExpand = DeviceListPanel.Visibility != Visibility.Visible;
            SetDeviceDrawerExpanded(willExpand);
            ResetHideTimer();
        }

        private void OnDeviceItemClick(object sender, RoutedEventArgs e)
        {
            if (sender is FrameworkElement { Tag: string deviceId })
            {
                _mixerService.SwitchOutputDevice(deviceId);
                SetDeviceDrawerExpanded(false);
                ResetHideTimer();
            }
        }

        private void SetDeviceDrawerExpanded(bool expanded)
        {
            DeviceListPanel.Visibility = expanded ? Visibility.Visible : Visibility.Collapsed;
            ChevronRotate.Angle = expanded ? 180 : 0;
        }

        private void OnActiveDeviceChanged(AudioDeviceItem? device)
            => Dispatcher.BeginInvoke(() => UpdateActiveDeviceHeader(device));

        private void UpdateActiveDeviceHeader(AudioDeviceItem? device)
        {
            if (device == null)
            {
                ActiveDeviceNameText.Text = "Ses Çıkış Cihazı Yok";
                ActiveDeviceIcon.Data = (Geometry)FindResource("IconSpeakerMute");
                return;
            }

            ActiveDeviceNameText.Text = device.Name;
            string iconKey = device.DeviceIconType switch
            {
                "Headphones" => "IconHeadphones",
                "Monitor" => "IconMonitor",
                _ => "IconSpeakerOn"
            };
            ActiveDeviceIcon.Data = (Geometry)FindResource(iconKey);
        }

        private void OnSystemMasterVolumeChanged(float volume, bool isMuted)
            => Dispatcher.BeginInvoke(() => SyncMasterUi(volume, isMuted));

        private void SyncMasterUi(float volume, bool isMuted)
        {
            _isUpdatingMasterUi = true;
            MasterSlider.Value = volume;
            MasterPercentText.Text = isMuted ? "Sessiz" : $"{Math.Round(volume * 100)}%";

            bool mutedState = isMuted || volume <= 0.001f;
            MasterSpeakerIcon.Data = (Geometry)FindResource(mutedState ? "IconSpeakerMute" : "IconSpeakerOn");
            MasterSpeakerIcon.Fill = mutedState
                ? new SolidColorBrush(Color.FromRgb(255, 107, 107))
                : Brushes.White;

            _isUpdatingMasterUi = false;
        }

        private void OnMasterSliderChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (_isUpdatingMasterUi) return;
            _mixerService.MasterVolume = (float)e.NewValue;
            MasterPercentText.Text = $"{Math.Round(e.NewValue * 100)}%";
            ResetHideTimer();
        }

        private void OnMasterMuteClick(object sender, RoutedEventArgs e)
        {
            _mixerService.IsMasterMuted = !_mixerService.IsMasterMuted;
            ResetHideTimer();
        }

        private void OnSliderMouseWheel(object sender, MouseWheelEventArgs e)
        {
            if (sender is Slider slider)
            {
                double step = e.Delta > 0 ? 0.04 : -0.04;
                slider.Value = Math.Clamp(slider.Value + step, 0, 1);
                e.Handled = true;
                ResetHideTimer();
            }
        }

        private void OnMediaInfoUpdated(MediaInfo? info)
        {
            Dispatcher.BeginInvoke(() =>
            {
                if (info == null || string.IsNullOrWhiteSpace(info.Title))
                {
                    MediaSection.Visibility = Visibility.Collapsed;
                    return;
                }

                MediaSection.Visibility = Visibility.Visible;
                TrackTitleText.Text = info.Title;
                TrackArtistText.Text = string.IsNullOrWhiteSpace(info.Artist) ? "Bilinmeyen Sanatçı" : info.Artist;
                AlbumArtImage.Source = info.Thumbnail;
                PlayPauseIcon.Data = (Geometry)FindResource(info.IsPlaying ? "IconPause" : "IconPlay");
            });
        }

        private async void OnPrevClick(object sender, RoutedEventArgs e)
        {
            await _mediaService.PreviousTrackAsync();
            ResetHideTimer();
        }

        private async void OnPlayPauseClick(object sender, RoutedEventArgs e)
        {
            await _mediaService.TogglePlayPauseAsync();
            ResetHideTimer();
        }

        private async void OnNextClick(object sender, RoutedEventArgs e)
        {
            await _mediaService.NextTrackAsync();
            ResetHideTimer();
        }

        private void ResetHideTimer()
        {
            _autoHideTimer.Stop();
            _autoHideTimer.Start();
        }

        protected override void OnClosed(EventArgs e)
        {
            _outsideClickHook.Dispose();
            base.OnClosed(e);
        }
    }
}