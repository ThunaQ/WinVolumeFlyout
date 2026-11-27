using System.IO;
using System.Windows.Media.Imaging;
using Windows.Media.Control;
using WinVolumeFlyout.Models;

namespace WinVolumeFlyout.Services
{
    public class MediaSessionService
    {
        private GlobalSystemMediaTransportControlsSessionManager? _sessionManager;
        private GlobalSystemMediaTransportControlsSession? _currentSession;

        // Arayüzün (UI) abone olacağı olay: Medya bilgisi her değiştiğinde tetiklenir
        public event Action<MediaInfo?>? MediaInfoUpdated;

        public async Task InitializeAsync()
        {
            _sessionManager = await GlobalSystemMediaTransportControlsSessionManager.RequestAsync();

            // Aktif medya uygulaması değiştiğinde (örn: Spotify'dan YouTube'a geçildiğinde)
            _sessionManager.CurrentSessionChanged += (s, e) => UpdateCurrentSession();

            UpdateCurrentSession();
        }

        private void UpdateCurrentSession()
        {
            // Eski oturumun event aboneliklerini temizle (Memory leak önlemi)
            if (_currentSession != null)
            {
                _currentSession.MediaPropertiesChanged -= OnMediaPropertiesChanged;
                _currentSession.PlaybackInfoChanged -= OnPlaybackInfoChanged;
            }

            _currentSession = _sessionManager?.GetCurrentSession();

            if (_currentSession != null)
            {
                _currentSession.MediaPropertiesChanged += OnMediaPropertiesChanged;
                _currentSession.PlaybackInfoChanged += OnPlaybackInfoChanged;
                _ = FetchAndNotifyMediaInfoAsync();
            }
            else
            {
                // Hiçbir medya açık değilse arayüze null gönder (medya kartını gizlemek için)
                MediaInfoUpdated?.Invoke(null);
            }
        }

        private void OnMediaPropertiesChanged(GlobalSystemMediaTransportControlsSession sender, MediaPropertiesChangedEventArgs args)
            => _ = FetchAndNotifyMediaInfoAsync();

        private void OnPlaybackInfoChanged(GlobalSystemMediaTransportControlsSession sender, PlaybackInfoChangedEventArgs args)
            => _ = FetchAndNotifyMediaInfoAsync();

        private async Task FetchAndNotifyMediaInfoAsync()
        {
            if (_currentSession == null) return;

            try
            {
                var props = await _currentSession.TryGetMediaPropertiesAsync();
                var playbackInfo = _currentSession.GetPlaybackInfo();

                BitmapImage? albumArt = null;
                if (props.Thumbnail != null)
                {
                    using var streamWithContent = await props.Thumbnail.OpenReadAsync();
                    using var netStream = streamWithContent.AsStreamForRead();

                    albumArt = new BitmapImage();
                    albumArt.BeginInit();
                    albumArt.CacheOption = BitmapCacheOption.OnLoad;
                    albumArt.StreamSource = netStream;
                    albumArt.EndInit();
                    // Kritik: Arka plan thread'inde oluşan görseli WPF UI thread'inin okuyabilmesi için donduruyoruz
                    albumArt.Freeze();
                }

                var info = new MediaInfo
                {
                    Title = props.Title,
                    Artist = props.Artist,
                    SourceApp = _currentSession.SourceAppUserModelId,
                    IsPlaying = playbackInfo.PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing,
                    Thumbnail = albumArt
                };

                MediaInfoUpdated?.Invoke(info);
            }
            catch
            {
                // Uygulama tam kapanırken COM/WinRT nesnesi boşa düşerse çökmeyi engeller
            }
        }

        // Kontrol Metotları
        public async Task TogglePlayPauseAsync()
        {
            if (_currentSession != null)
                await _currentSession.TryTogglePlayPauseAsync();
        }

        public async Task NextTrackAsync()
        {
            if (_currentSession != null)
                await _currentSession.TrySkipNextAsync();
        }

        public async Task PreviousTrackAsync()
        {
            if (_currentSession != null)
                await _currentSession.TrySkipPreviousAsync();
        }
    }
}