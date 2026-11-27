using NAudio.CoreAudioApi;
using NAudio.CoreAudioApi.Interfaces;
using System.Collections.ObjectModel;
using System.Runtime.InteropServices;
using System.Windows;
using WinVolumeFlyout.Helpers;
using WinVolumeFlyout.Models;

namespace WinVolumeFlyout.Services
{
    [ComVisible(true)]
    [Guid("7991EEC9-7E89-4D85-8390-6C703CEC60C0")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IMMNotificationClientCom
    {
        void OnDeviceStateChanged([MarshalAs(UnmanagedType.LPWStr)] string pwstrDeviceId, DeviceState dwNewState);
        void OnDeviceAdded([MarshalAs(UnmanagedType.LPWStr)] string pwstrDeviceId);
        void OnDeviceRemoved([MarshalAs(UnmanagedType.LPWStr)] string pwstrDeviceId);
        void OnDefaultDeviceChanged(DataFlow flow, Role role, [MarshalAs(UnmanagedType.LPWStr)] string pwstrDefaultDeviceId);
        void OnPropertyValueChanged([MarshalAs(UnmanagedType.LPWStr)] string pwstrDeviceId, PropertyKey key);
    }

    [ComVisible(true)]
    public class AudioMixerService : IMMNotificationClientCom, IDisposable
    {
        private readonly MMDeviceEnumerator _deviceEnumerator;
        private readonly IMMDeviceEnumeratorCom? _comEnumerator;
        private MMDevice? _activeDevice;

        public ObservableCollection<AudioSessionItem> Sessions { get; } = new();
        public event Action<float, bool>? MasterVolumeChanged;

        public float MasterVolume
        {
            get => _activeDevice?.AudioEndpointVolume.MasterVolumeLevelScalar ?? 0f;
            set
            {
                if (_activeDevice != null)
                    _activeDevice.AudioEndpointVolume.MasterVolumeLevelScalar = Math.Clamp(value, 0f, 1f);
            }
        }

        public bool IsMasterMuted
        {
            get => _activeDevice?.AudioEndpointVolume.Mute ?? false;
            set
            {
                if (_activeDevice != null)
                    _activeDevice.AudioEndpointVolume.Mute = value;
            }
        }

        public AudioMixerService()
        {
            _deviceEnumerator = new MMDeviceEnumerator();
            _comEnumerator = (IMMDeviceEnumeratorCom)new MMDeviceEnumeratorComObject();
            _comEnumerator.RegisterEndpointNotificationCallback(this);
            BindDefaultDevice();
        }

        private void BindDefaultDevice()
        {
            CleanupActiveDevice();

            try
            {
                _activeDevice = _deviceEnumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
                _activeDevice.AudioEndpointVolume.OnVolumeNotification += OnMasterVolumeNotification;
                _activeDevice.AudioSessionManager.OnSessionCreated += OnNewSessionCreated;

                LoadInitialSessions();
                MasterVolumeChanged?.Invoke(MasterVolume, IsMasterMuted);
            }
            catch
            {
                // Sistemde aktif ses çıkış cihazı yoksa
            }
        }

        private void LoadInitialSessions()
        {
            if (_activeDevice == null) return;

            var sessionCollection = _activeDevice.AudioSessionManager.Sessions;
            for (int i = 0; i < sessionCollection.Count; i++)
            {
                RegisterSession(sessionCollection[i]);
            }
        }

        private void OnNewSessionCreated(object sender, AudioSessionControl newSession)
        {
            RegisterSession(newSession);
        }

        private void RegisterSession(AudioSessionControl control)
        {
            if (control.State == AudioSessionState.AudioSessionStateExpired)
            {
                control.Dispose();
                return;
            }

            var (appName, appIcon) = ProcessIconHelper.GetProcessMetadata(
                control.GetProcessID,
                control.IsSystemSoundsSession);

            var item = new AudioSessionItem(control, appName, appIcon);
            var handler = new SessionEventHandler(item, RemoveSession);
            item.AttachEventHandler(handler);

            Application.Current?.Dispatcher.Invoke(() =>
            {
                if (!Sessions.Any(s => s.SessionId == item.SessionId))
                    Sessions.Add(item);
                else
                    item.Dispose();
            });
        }

        private void RemoveSession(AudioSessionItem item)
        {
            Application.Current?.Dispatcher.Invoke(() =>
            {
                if (Sessions.Remove(item))
                    item.Dispose();
            });
        }

        private void OnMasterVolumeNotification(AudioVolumeNotificationData data)
            => MasterVolumeChanged?.Invoke(data.MasterVolume, data.Muted);

        public void UpdateAllPeakMeters()
        {
            foreach (var session in Sessions)
                session.RefreshPeakMeter();
        }

        public void OnDefaultDeviceChanged(DataFlow flow, Role role, string pwstrDefaultDeviceId)
        {
            if (flow == DataFlow.Render && role == Role.Multimedia)
                BindDefaultDevice();
        }

        public void OnDeviceStateChanged(string pwstrDeviceId, DeviceState dwNewState) { }
        public void OnDeviceAdded(string pwstrDeviceId) { }
        public void OnDeviceRemoved(string pwstrDeviceId) { }
        public void OnPropertyValueChanged(string pwstrDeviceId, PropertyKey key) { }

        private void CleanupActiveDevice()
        {
            Application.Current?.Dispatcher.Invoke(() =>
            {
                foreach (var session in Sessions)
                    session.Dispose();
                Sessions.Clear();
            });

            if (_activeDevice != null)
            {
                _activeDevice.AudioEndpointVolume.OnVolumeNotification -= OnMasterVolumeNotification;
                _activeDevice.AudioSessionManager.OnSessionCreated -= OnNewSessionCreated;
                _activeDevice.Dispose();
                _activeDevice = null;
            }
        }

        public void Dispose()
        {
            if (_comEnumerator != null)
            {
                _comEnumerator.UnregisterEndpointNotificationCallback(this);
                Marshal.ReleaseComObject(_comEnumerator);
            }
            CleanupActiveDevice();
            _deviceEnumerator.Dispose();
        }

        [ComImport]
        [Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
        private class MMDeviceEnumeratorComObject { }

        [ComImport]
        [Guid("A95664D2-9614-4F35-A746-DE8DB63617E6")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMMDeviceEnumeratorCom
        {
            [PreserveSig]
            int EnumAudioEndpoints(DataFlow dataFlow, DeviceState dwStateMask, out IntPtr ppDevices);

            [PreserveSig]
            int GetDefaultAudioEndpoint(DataFlow dataFlow, Role role, out IntPtr ppEndpoint);

            [PreserveSig]
            int GetDevice([MarshalAs(UnmanagedType.LPWStr)] string pwstrId, out IntPtr ppDevice);

            [PreserveSig]
            int RegisterEndpointNotificationCallback(IMMNotificationClientCom pClient);

            [PreserveSig]
            int UnregisterEndpointNotificationCallback(IMMNotificationClientCom pClient);
        }
    }
}