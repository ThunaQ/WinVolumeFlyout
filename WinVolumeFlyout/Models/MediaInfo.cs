using System.Windows.Media.Imaging;

namespace WinVolumeFlyout.Models
{
    public class MediaInfo
    {
        public string Title { get; set; } = string.Empty;
        public string Artist { get; set; } = string.Empty;
        public string SourceApp { get; set; } = string.Empty;
        public bool IsPlaying { get; set; }
        public BitmapImage? Thumbnail { get; set; }
    }
}