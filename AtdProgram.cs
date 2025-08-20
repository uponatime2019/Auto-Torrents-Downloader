using MonoTorrent.Client;
using MonoTorrent;
using System.Net;
using Telegram.Bot;
using AutoTorrentsDownloader.Helpers;

namespace AutoTorrentsDownloader
{
    public class AtdProgram
    {
        #region Fields

        public const int MB_TO_BYTES = 1024 * 1024;
        public const long GB_TO_BYTES = MB_TO_BYTES * 1024;

        static List<string> Cats =
            "top100:all top100:48h top100:100 top100:48h_100 top100:101 top100:48h_101 top100:102 top100:48h_102 top100:103 top100:48h_103 top100:104 top100:48h_104 top100:199 top100:48h_199 top100:200 top100:48h_200 top100:201 top100:48h_201 top100:202 top100:48h_202 top100:203 top100:48h_203 top100:204 top100:48h_204 top100:205 top100:48h_205 top100:206 top100:48h_206 top100:207 top100:48h_207 top100:208 top100:48h_208 top100:209 top100:48h_209 top100:210 top100:48h_210 top100:211 top100:48h_211 top100:212 top100:48h_212 top100:299 top100:48h_299 top100:300 top100:48h_400 top100:301 top100:48h_301 top100:302 top100:48h_302 top100:303 top100:48h_303 top100:304 top100:48h_304 top100:305 top100:48h_305 top100:306 top100:48h_306 top100:399 top100:48h_399 top100:400 top100:401 top100:48h_401 top100:402 top100:48h_402 top100:403 top100:48h_403 top100:404 top100:48h_404 top100:405 top100:48h_405 top100:406 top100:48h_406 top100:407 top100:48h_407 top100:408 top100:48h_408 top100:499 top100:48h_499 top100:500 top100:48h_500 top100:501 top100:48h_501 top100:502 top100:48h_502 top100:503 top100:48h_503 top100:504 top100:48h_504 top100:505 top100:48h_505 top100:506 top100:48h_506 top100:507 top100:48h_507 top100:599 top100:48h_599 top100:600 top100:48h_600 top100:601 top100:48h_601 top100:602 top100:48h_602 top100:603 top100:48h_603 top100:604 top100:48h_604 top100:605 top100:48h_605 top100:699 top100:48h_699 top100:recent"
                .SplitToList(" ");

        static HistoryManager TorrentManager =
            new HistoryManager(AtdSettings.Data.Mins_DeleteOldTorrent, "torrents_history.txt");

        static HistoryManager GlobalHistoryManager =
            new HistoryManager(AtdSettings.Data.Mins_GlobalTorrent, "global_history.txt");

        static AtdDownloader Downloader;

        public static DateTime MachineStartTime = DateTime.Now;

        private const string FILE_BACKUP = "settings.json.backup";
        public const decimal DEFAULT_MAX_DISK_SIZE_GB = 10.08m;
        public const int DHT_PORT_DISABLE = -1;

        #endregion

        static async Task Main(string[] args)
        {
            if (AtdSettings.Data.MaxDiskSize_GB == DEFAULT_MAX_DISK_SIZE_GB)
            {
                var diskFree = FileHelper.GetDiskFree_CrossPlatform(AtdSettings.Data.DataDirLinux);
                var totalFreeGB = diskFree.freeSpaceMB / 1024;
                AtdSettings.Data.MaxDiskSize_GB = Math.Round(totalFreeGB * 0.9, 1).GetDecimal();
            }

            if (!AtdSettings.Data.IsEnableProfile)
            {
                AtdSettings.Data.UploadSpeedLimit_MB = 0;
                AtdSettings.Data.MaximumConnections = 5000;
                AtdSettings.Data.MaximumOpenFiles = 1000;
            }

            await Start();

            AtdSettings.Data.StartCount++;
            ThreadHelper.RunAfter(0, async () => await Downloader.WriteTorrentsStat());
            CheckAndDeleteOldTorrents();

            // Use current time as start time instead of database lookup
            MachineStartTime = DateTime.Now;
            //AtdSettings.Data.Profile = "0-19|0.0|1000|5000||20-23|12.5|100|500";

            if (AtdSettings.Data.IsEnableProfile)
            {
                if (AtdSettings.Data.Profile.IsNotNullOrWhiteSpace())
                {
                    ProfilesManager.Start(AtdSettings.Data.Profile, Downloader);
                }
            }

            await DownloadMore();

            Thread.Sleep(Timeout.Infinite);
        }

        private static void CheckAndDeleteOldTorrents()
        {
            ThreadHelper.RunAfter(60, async () =>
            {
                try
                {
                    TorrentManager.ReloadAndSave();
                    var itemsToRemove = Downloader.Managers.ToList().Where(o =>
                        !TorrentManager.IsItemExist(o.InfoHashes.V1OrV2.ToHex())
                        || (o.StartTime.GetTimeSince().TotalHours >= AtdSettings.Data.HoursCheckProgressNotOK &&
                            o.Progress <= AtdSettings.Data.ProgressNotOK)
                        || (o.Complete &&
                            o.StartTime.GetTimeSince().TotalHours >= AtdSettings.Data.HoursCheckUploadRatio &&
                            (o.Monitor.DataBytesSent < AtdSettings.Data.MinUploadGB * GB_TO_BYTES || (o.Monitor.DataBytesReceived > 0 &&
                                (o.Monitor.DataBytesSent / o.Monitor.DataBytesReceived) <= 0.5)))
                    );
                    if (itemsToRemove.Count() > 0)
                    {
                        foreach (var item in itemsToRemove)
                        {
                            await Downloader.DeleteTorrent(item);
                            AtdSettings.Data.TotalTorrentsDeleted++;
                            AtdSettings.Save();
                        }
                    }
                }
                catch (Exception ex)
                {
                    ex.WriteToDebug(nameof(CheckAndDeleteOldTorrents));
                }
            }, false, true);
        }

        static decimal GetTorrentSizeInGB(string size)
        {
            if (size.EndsWith("MB"))
            {
                return size.RemoveString("MB").GetDecimal() / 1000;
            }
            else if (size.EndsWith("GB"))
            {
                return size.RemoveString("GB").GetDecimal();
            }

            return 1000; // to skip
        }

        static async Task DownloadMore()
        {
            while (true)
            {
                try
                {
                    var spaceDisplay = IsNoSpaceAvailable();

                    if (!spaceDisplay.Item1 && Downloader.CanAddMoreTorrent())
                    {
                        string selectedCat = Cats.GetRandomItemInList();
                        var torrents = await ThePirateBayCrawler.SearchTorrentsJson(selectedCat, true);
                        torrents = torrents.Where(o =>
                            GetTorrentSizeInGB(o.Size).IsInRange(AtdSettings.Data.MinTorrentSize_GB,
                                AtdSettings.Data.MaxTorrentSize_GB)).ToList();

                        if (torrents.Count > 0)
                        {
                            foreach (var item in torrents)
                            {
                                var randomItem = item;
                                var newFileSize = (long)(GetTorrentSizeInGB(randomItem.Size) * GB_TO_BYTES);
                                var skipReason = "";

                                var torrentsDownloadingOk = Downloader.Managers.Count(o => !o.Complete) <=
                                                            AtdSettings.Data.MaxTorrentsDownloading;
                                if (!torrentsDownloadingOk && skipReason.IsNullOrWhiteSpace())
                                {
                                    skipReason = nameof(torrentsDownloadingOk);
                                }

                                bool torrentNeverDownload = !GlobalHistoryManager.IsItemExist(randomItem.Link);
                                if (!torrentNeverDownload && skipReason.IsNullOrWhiteSpace())
                                {
                                    skipReason = nameof(torrentNeverDownload);
                                }

                                bool titleOK = !shouldSkipTitle(randomItem.Name);
                                if (!titleOK && skipReason.IsNullOrWhiteSpace())
                                {
                                    skipReason = nameof(titleOK);
                                }

                                bool torrentNotInDownloading = !Downloader.IsTorrentExisted(randomItem.Link);
                                if (!torrentNotInDownloading && skipReason.IsNullOrWhiteSpace())
                                {
                                    skipReason = nameof(torrentNotInDownloading);
                                }

                                bool seedLeechOK = isItemMatchOption(randomItem);
                                if (!seedLeechOK && skipReason.IsNullOrWhiteSpace())
                                {
                                    skipReason = nameof(seedLeechOK);
                                }

                                bool diskSpaceOK = Downloader.CanAddMoreTorrent(newFileSize);
                                if (!diskSpaceOK && skipReason.IsNullOrWhiteSpace())
                                {
                                    skipReason = nameof(diskSpaceOK);
                                }

                                if (torrentsDownloadingOk
                                    && torrentNeverDownload
                                    && titleOK
                                    && torrentNotInDownloading
                                    && seedLeechOK
                                    && diskSpaceOK)
                                {
                                    $"New torrent added: {randomItem.Name}_{randomItem.Seed}S_{randomItem.Leech}L_{randomItem.Size}"
                                        .WriteToDebug();

                                    //Downloader.AddMagnetOrHash(randomItem.Link);
                                    Downloader.AddTorrent(randomItem.Link);

                                    TorrentManager.AddNewItem(randomItem.Link);
                                    GlobalHistoryManager.AddNewItem(randomItem.Link);
                                    break;
                                }
                                else
                                {
                                    if (RandomData.IsLuckyLottery(torrents.Count))
                                    {
                                        $"[{selectedCat}] [not {skipReason}] Skip torrent {randomItem.Name}_{randomItem.Seed}S_{randomItem.Leech}L_{randomItem.Size}"
                                            .WriteToDebug();
                                    }
                                }
                            }
                        }
                    }
                    else
                    {
                        await CheckLowStorageAndDeleteSmallestTorrent();
                    }

                    while (Downloader.MetadataTorrentsCount >= 3)
                    {
                        await Task.Delay(1000);
                    }

                    await Task.Delay(10000);
                }
                catch (Exception ex)
                {
                    ex.WriteToDebug(nameof(DownloadMore));
                }
            }

            bool shouldSkipTitle(string title)
            {
                if (AtdSettings.Data.ExcludeKeywords.SplitToList(";").IsContainsInListReverse(title, "this"))
                {
                    return true;
                }

                switch (AtdSettings.Data.TorrentPolicy)
                {
                    case TorrentPolicy.Everything:
                        return false;
                    case TorrentPolicy.NoMovieTv:
                        if (TorrentInfoHelper.IsMovieOrTvTorrent2(title))
                        {
                            return true;
                        }
                        else
                        {
                            return false;
                        }
                    case TorrentPolicy.OnlyMovieTv:
                        if (TorrentInfoHelper.IsMovieOrTvTorrent2(title))
                        {
                            return false;
                        }
                        else
                        {
                            return true;
                        }
                }

                return false;
            }

            bool isItemMatchOption(TorrentSearchInfo info)
            {
                var seed = info.Seed.GetInt();
                var leech = info.Leech.GetInt();
                if (seed > 0 && leech > 0)
                {
                    return seed + leech >= AtdSettings.Data.Torrent_TotalLeechSeed &&
                           (double)leech / seed >= AtdSettings.Data.Torrent_RatioLeechSeed ||
                           leech >= AtdSettings.Data.Torrent_TotalLeechSeed;
                }

                return false;
            }
        }

        static (bool, string) IsNoSpaceAvailable()
        {
            var spaceDisplay = FileHelper.GetDiskFree_CrossPlatform(AtdSettings.Data.DataDirLinux);
            if (spaceDisplay.freeSpaceMB <= AtdSettings.Data.MinStorage_MB)
            {
                return (true,
                    $"{spaceDisplay.freePercent.FormatDecimal2()}% space left {GeneralHelper.MachineName} {spaceDisplay.freeSpaceDisplay}");
            }

            return (false, string.Empty);
        }

        public static async Task<bool> CheckLowStorageAndDeleteSmallestTorrent()
        {
            try
            {
                var space = IsNoSpaceAvailable();
                if (space.Item1)
                {
                    if (LastActionHelper.CanDoNextAction(nameof(CheckLowStorageAndDeleteSmallestTorrent), 120))
                    {
                        SendTele($"{space.Item2}. Try to delete smallest torrent");
                    }
                    return await Downloader.DeleteSmallestTorrent();
                }
            }
            catch (Exception ex)
            {
                ex.ConsoleWriteLine("Delete smallest torrent");
            }

            return false;
        }

        public static async void SendTele(string msg)
        {
            if (AtdSettings.Data.TeleBotToken.IsNotNullOrWhiteSpace() && AtdSettings.Data.TeleChatId != 0)
            {
                var botClient = new TelegramBotClient(AtdSettings.Data.TeleBotToken);

                await botClient.SendMessage(AtdSettings.Data.TeleChatId, msg.TelegramFormat(TelegramTextFormat.BlockCode), Telegram.Bot.Types.Enums.ParseMode.MarkdownV2);
            }
        }


        public static string PortStatus = AtdSettings.Data.TorrentPort > 0
            ? $" #Port_{AtdSettings.Data.TorrentPort}_{(OpenPortChecker.IsPortOpen(AtdSettings.Data.TorrentPort) ? "Open" : "Closed")}"
            : string.Empty;

        static async Task Start()
        {
            try
            {
                var settingBuilder = new EngineSettingsBuilder
                {
                    MaximumConnections = AtdSettings.Data.MaximumConnections,
                    MaximumOpenFiles = AtdSettings.Data.MaximumOpenFiles,
                    MaximumDownloadRate = Convert.ToInt32(AtdSettings.Data.DownloadSpeedLimit_MB * MB_TO_BYTES),
                    MaximumUploadRate = Convert.ToInt32(AtdSettings.Data.UploadSpeedLimit_MB * MB_TO_BYTES),

                    MaximumDiskReadRate = AtdSettings.Data.MaximumDiskReadRate_MB * MB_TO_BYTES,
                    MaximumDiskWriteRate = AtdSettings.Data.MaximumDiskWriteRate_MB * MB_TO_BYTES,
                    DiskCacheBytes = AtdSettings.Data.DiskCacheBytes_MB * MB_TO_BYTES,
                };

                var listenEndpoints = new Dictionary<string, IPEndPoint>();
                switch (AtdSettings.Data.IpPolicy)
                {
                    case IpPolicy.Both46:
                        listenEndpoints = new Dictionary<string, IPEndPoint>
                        {
                            { "ipv4", new IPEndPoint(IPAddress.Any, AtdSettings.Data.TorrentPort) },
                            { "ipv6", new IPEndPoint(IPAddress.IPv6Any, AtdSettings.Data.TorrentPort) }
                        };
                        break;
                    case IpPolicy.V4Only:
                        listenEndpoints = new Dictionary<string, IPEndPoint>
                            { { "ipv4", new IPEndPoint(IPAddress.Any, AtdSettings.Data.TorrentPort) } };
                        break;
                    case IpPolicy.V6Only:
                        listenEndpoints = new Dictionary<string, IPEndPoint>
                            { { "ipv6", new IPEndPoint(IPAddress.IPv6Any, AtdSettings.Data.TorrentPort) } };
                        break;
                }

                settingBuilder.ListenEndPoints = listenEndpoints;

                var dhtPort = AtdSettings.Data.DhtPort;
                if (dhtPort == DHT_PORT_DISABLE)
                {
                    dhtPort = AtdSettings.Data.TorrentPort;
                }

                settingBuilder.DhtEndPoint = new IPEndPoint(IPAddress.Any, dhtPort);

                FileHelper.AppendToLocalFile($"Start downloader at {GeneralHelper.MachineName}",
                    shouldIncludeTime: true);

                var engine = new ClientEngine(settingBuilder.ToSettings());
                Downloader = new AtdDownloader(engine);
                await Downloader.StartAsync();
            }
            catch (Exception ex)
            {
                ex.WriteToDebug(nameof(Start));
            }
        }

    }
}