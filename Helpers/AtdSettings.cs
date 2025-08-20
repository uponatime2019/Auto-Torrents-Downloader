
using AutoTorrentsDownloader.Helpers;

namespace AutoTorrentsDownloader
{
    public class AtdSettings : AppSettings<AtdSettings>
    {
        public decimal MaxDiskSize_GB { get; set; } = AtdProgram.DEFAULT_MAX_DISK_SIZE_GB;
        public decimal MaxTorrentSize_GB { get; set; } = 5.0m;
        public decimal MinTorrentSize_GB { get; set; } = 0.25m;

        public decimal DownloadSpeedLimit_MB { get; set; } = 0.0m;
        public decimal UploadSpeedLimit_MB { get; set; } = 0.0m;

        public double HoursCheckUploadRatio { get; set; } = 3.0;
        public decimal MinUploadGB { get; set; } = 0.5m;
        public double HoursCheckProgressNotOK { get; set; } = 0.5;
        public double ProgressNotOK { get; set; } = 10.0;
        public int MaxTorrentsDownloading { get; set; } = 20;
        public int MaxNoActivityToRestart { get; set; } = 3;
        public TorrentPolicy TorrentPolicy { get; set; } = TorrentPolicy.NoMovieTv;
        public IpPolicy IpPolicy { get; set; }
        public int TorrentPort { get; set; } = 0;
        public int DhtPort { get; set; } = AtdProgram.DHT_PORT_DISABLE;
        public string ExcludeKeywords { get; set; } = "";

        public int Torrent_TotalLeechSeed { get; set; } = 20;
        public double Torrent_RatioLeechSeed { get; set; } = 0.0;

        public long Downloaded { get; set; }
        public long Uploaded { get; set; }

        public int ChanceSendTele { get; set; } = 240;

        public long TotalTorrentsDownloaded { get; set; }
        public long TotalTorrentsDeleted { get; set; }
        public int Mins_DeleteOldTorrent { get; set; } = 2880; // 2 days
        public int Mins_GlobalTorrent { get; set; } = 5760; // 4 days
        public int MaximumConnections { get; set; } = 500;
        public int MaximumOpenFiles { get; set; } = 100;
        public double Seconds_WaitForMetadata { get; set; } = 180;

        public long HighestUploadSpeed { get; set; }
        public long HighestDownloadSpeed { get; set; }

        public DateTime MaxSpeedUploadSetTime { get; set; }
        public DateTime MaxSpeedDownloadSetTime { get; set; }

        public int MaxShowLines { get; set; } = 15;
        public double HoursResetSpeed { get; set; } = 4.0;

        public double MinStorage_MB { get; set; } = 500.0;
        public string DataDirLinux { get; set; } = "/";
        public int MaximumDiskWriteRate_MB { get; set; } = 0;
        public int MaximumDiskReadRate_MB { get; set; } = 0;
        public bool IsStreamingMode { get; set; } = false;

        public int DiskCacheBytes_MB { get; set; } = 5;

        public string Profile { get; set; }

        public int StartCount { get; set; } = 0;

        public bool IsEnableProfile { get; set; } = false;
        public long TeleChatId { get; set; }
        public string TeleBotToken { get; set; }
    }
}