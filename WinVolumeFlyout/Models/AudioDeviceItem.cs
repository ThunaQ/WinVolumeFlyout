using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace WinVolumeFlyout.Models
{
    public class AudioDeviceItem : INotifyPropertyChanged
    {
        private bool _isDefault;

        public string Id { get; }
        public string Name { get; }
        public string SubName { get; }
        public string DeviceIconType { get; }

        public bool IsDefault
        {
            get => _isDefault;
            set
            {
                if (_isDefault == value) return;
                _isDefault = value;
                OnPropertyChanged();
            }
        }

        public AudioDeviceItem(string id, string name, string subName, string deviceIconType, bool isDefault)
        {
            Id = id;
            Name = name;
            SubName = subName;
            DeviceIconType = deviceIconType;
            _isDefault = isDefault;
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}