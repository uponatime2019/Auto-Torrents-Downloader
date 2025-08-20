namespace AutoTorrentsDownloader.Helpers
{
    public static class TorrentInfoHelper
    {
        private static readonly string[] MovieTvKeywords = 
        {
            "720p", "1080p", "4k", "bluray", "dvd", "hdtv", "webrip", "web-dl",
            "season", "episode", "s01", "s02", "s03", "s04", "s05", "s06", "s07", "s08", "s09",
            "e01", "e02", "e03", "e04", "e05", "e06", "e07", "e08", "e09",
            "movie", "film", "cinema", "tv", "series", "show"
        };

        public static bool IsMovieOrTvTorrent2(string title)
        {
            if (string.IsNullOrWhiteSpace(title))
                return false;

            var lowerTitle = title.ToLowerInvariant();
            return MovieTvKeywords.Any(keyword => lowerTitle.Contains(keyword));
        }
    }
}