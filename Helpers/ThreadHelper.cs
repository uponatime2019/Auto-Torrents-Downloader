namespace AutoTorrentsDownloader.Helpers
{
    public static class ThreadHelper
    {
        public static void RunAfter(double seconds, Action? action, bool isRepeat = false, bool runOnSeparateThread = false, CancellationTokenSource? cancelTokenSource = null)
        {
            CommonHelper.RunAfter(TimeSpan.FromSeconds(seconds), action, isRepeat, runOnSeparateThread, cancelTokenSource);
        }

        public static void RunAfter(TimeSpan delay, Action? action, bool isRepeat = false, bool runOnSeparateThread = false, CancellationTokenSource? cancelTokenSource = null)
        {
            CommonHelper.RunAfter(delay, action, isRepeat, runOnSeparateThread, cancelTokenSource);
        }
    }
}