namespace AutoTorrentsDownloader.Helpers
{
    public class TorrentSearchInfo
    {
        public string Name { get; set; } = string.Empty;
        public string Link { get; set; } = string.Empty;
        public string Size { get; set; } = string.Empty;
        public string Seed { get; set; } = "0";
        public string Leech { get; set; } = "0";
    }
}