using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Media;
using NAudio.CoreAudioApi;
using NAudio.CoreAudioApi.Interfaces;

namespace WinVolumeFlyout.Models
{
    public class AudioSessionItem : INotifyPropertyChanged, IDisposable
    {
        private readonly AudioSessionControl _sessionControl;
        private IAudioSessionEventsHandler? _eventHandler;
        private float _volume;
        private bool _isMuted;
        private float _peakLevel;
        private bool _isInternalUpdate;

        public string SessionId { get; }
        public uint ProcessId { get; }
        public string AppName { get; }
        public ImageSource? AppIcon { get; }

        public float Volume
        {
            get => _volume;
            set
            {
                if (Math.Abs(_volume - value) < 0.001f) return;
                _volume = Math.Clamp(value, 0f, 1f);
                OnPropertyChanged();

                // Değişiklik kullanıcı kaydırmasından geldiyse WASAPI'ye yaz
                if (!_isInternalUpdate)
                    _sessionControl.SimpleAudioVolume.Volume = _volume;
            }
        }

        public bool IsMuted
        {
            get => _isMuted;
            set
            {
                if (_isMuted == value) return;
                _isMuted = value;
                OnPropertyChanged();

                if (!_isInternalUpdate)
                    _sessionControl.SimpleAudioVolume.Mute = _isMuted;
            }
        }

        public float PeakLevel
        {
            get => _peakLevel;
            set
            {
                if (Math.Abs(_peakLevel - value) < 0.005f) return;
                _peakLevel = value;
                OnPropertyChanged();
            }
        }

        public AudioSessionItem(AudioSessionControl sessionControl, string appName, ImageSource? appIcon)
        {
            _sessionControl = sessionControl;
            SessionId = sessionControl.GetSessionInstanceIdentifier;
            ProcessId = sessionControl.GetProcessID;
            AppName = appName;
            AppIcon = appIcon;

            _volume = sessionControl.SimpleAudioVolume.Volume;
            _isMuted = sessionControl.SimpleAudioVolume.Mute;
        }

        public void AttachEventHandler(IAudioSessionEventsHandler handler)
        {
            _eventHandler = handler;
            _sessionControl.RegisterEventClient(handler);
        }

        // Dışarıdan (örn: Windows karıştırıcısından) ses değiştiğinde sonsuz döngüye girmeden UI'ı günceller
        public void SyncFromSystem(float volume, bool isMuted)
        {
            _isInternalUpdate = true;
            Volume = volume;
            IsMuted = isMuted;
            _isInternalUpdate = false;
        }

        public void RefreshPeakMeter()
        {
            try
            {
                PeakLevel = _isMuted ? 0f : _sessionControl.AudioMeterInformation.MasterPeakValue;
            }
            catch
            {
                PeakLevel = 0f;
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? name = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

        public void Dispose()
        {
            if (_eventHandler != null)
                _sessionControl.UnRegisterEventClient(_eventHandler);
            _sessionControl.Dispose();
        }
    }
}