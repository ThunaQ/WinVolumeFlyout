using System.Runtime.InteropServices;

namespace WinVolumeFlyout.Helpers
{
    public static class FullscreenHelper
    {
        private enum QueryUserNotificationState
        {
            NotPresent = 1,
            Busy = 2,
            RunningD3dFullScreen = 3,
            PresentationMode = 4,
            AcceptsNotifications = 5,
            App = 6,
            QuietTime = 7
        }

        [DllImport("shell32.dll")]
        private static extern int SHQueryUserNotificationState(out QueryUserNotificationState pquns);

        public static bool IsExclusiveFullscreen()
        {
            try
            {
                if (SHQueryUserNotificationState(out var state) == 0)
                    return state == QueryUserNotificationState.RunningD3dFullScreen;
            }
            catch
            {
                // API çağrısı başarısız olursa normal moda dön
            }

            return false;
        }
    }
}