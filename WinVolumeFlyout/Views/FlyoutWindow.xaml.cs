using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using WinVolumeFlyout.Models;
using WinVolumeFlyout.Services;
using Color = System.Windows.Media.Color;
using Brushes = System.Windows.Media.Brushes;

namespace WinVolumeFlyout.Views
{
    public partial class FlyoutWindow : Window
    {
        private readonly AudioMixerService _mixerService;
        private readonly MediaSessionService _mediaService;
        private readonly DispatcherTimer _peakTimer;
        private readonly DispatcherTimer _autoHideTimer;
        private bool _isUpdatingMasterUi;

        public FlyoutWindow(AudioMixerService mixerService, MediaSessionService mediaService)
        {
            InitializeComponent();

            _mixerService = mixerService;
            _mediaService = mediaService;

            SessionsList.ItemsSource = _mixerService.Sessions;
            _mixerService.MasterVolumeChanged += OnSystemMasterVolumeChanged;
            _mediaService.MediaInfoUpdated += OnMediaInfoUpdated;

            _peakTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(40) };
            _peakTimer.Tick += (_, _) => _mixerService.UpdateAllPeakMeters();

            _autoHideTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3.5) };
            _autoHideTimer.Tick += (_, _) =>
            {
                if (!IsMouseOver)
                    HideFlyout();
            };

            SyncMasterUi(_mixerService.MasterVolume, _mixerService.IsMasterMuted);
        }

        public void ShowFlyout()
        {
            if (!IsVisible)
            {
                Show();
                _peakTimer.Start();
            }

            PositionBottomRight();
            _autoHideTimer.Stop();
            _autoHideTimer.Start();
        }

        public void HideFlyout()
        {
            _peakTimer.Stop();
            _autoHideTimer.Stop();
            Hide();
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

        private void OnWindowDeactivated(object sender, EventArgs e) => HideFlyout();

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
    }
}