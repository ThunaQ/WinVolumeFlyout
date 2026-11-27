using NAudio.CoreAudioApi.Interfaces;
using WinVolumeFlyout.Models;

namespace WinVolumeFlyout.Services
{
    public class SessionEventHandler : IAudioSessionEventsHandler
    {
        private readonly AudioSessionItem _item;
        private readonly Action<AudioSessionItem> _onSessionClosed;

        public SessionEventHandler(AudioSessionItem item, Action<AudioSessionItem> onSessionClosed)
        {
            _item = item;
            _onSessionClosed = onSessionClosed;
        }

        public void OnVolumeChanged(float volume, bool isMuted)
            => _item.SyncFromSystem(volume, isMuted);

        public void OnStateChanged(AudioSessionState state)
        {
            if (state == AudioSessionState.AudioSessionStateExpired)
                _onSessionClosed(_item);
        }

        public void OnSessionDisconnected(AudioSessionDisconnectReason disconnectReason)
            => _onSessionClosed(_item);

        public void OnDisplayNameChanged(string displayName) { }
        public void OnIconPathChanged(string iconPath) { }
        public void OnChannelVolumeChanged(uint channelCount, IntPtr newVolumes, uint channelIndex) { }
        public void OnGroupingParamChanged(ref Guid groupingId) { }
    }
}