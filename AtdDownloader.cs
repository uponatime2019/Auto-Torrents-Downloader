using System.Text;
using MonoTorrent;
using MonoTorrent.Client;
using Nito.AsyncEx;
using AutoTorrentsDownloader.Helpers;

namespace AutoTorrentsDownloader
{
    public class AtdDownloader
    {
        const string EXT_TORRENT = ".torrent";
        private const string FILE_STAT = "stat.txt";
        private const int DAYS_RESET_MAX_SPEED = 7;
        readonly AsyncLock Locker = new AsyncLock();
        private readonly long SECONDS_PER_DAY = 60 * 60 * 24;
        static string DownloadsPath = Path.Combine(Environment.CurrentDirectory, "Downloads");
        static string TorrentsPath = Path.Combine(Environment.CurrentDirectory, "Torrents");
        static string CachePath = Path.Combine(Environment.CurrentDirectory, "cache/metadata");
        public DateTime StartTime = DateTime.Now;
        int MetadataSkipped = 0;
        long CurrentMaxUploadSpeed = 0;
        long CurrentMaxDownloadSpeed = 0;
        CancellationTokenSource uploadCts, downloadCts;
        long _Downloaded = 0;
        long _Uploaded = 0;
        TorrentConnectionsTypeCounter TypeCounter = new TorrentConnectionsTypeCounter();

        long CurrentDownloaded => Engine.Torrents.ToList().Sum(o => o.Monitor.DataBytesReceived);
        long CurrentUploaded => Engine.Torrents.ToList().Sum(o => o.Monitor.DataBytesSent);
        ClientEngine Engine { get; }

        TorrentSettingsBuilder DefaultSettingsBuilder = new TorrentSettingsBuilder
        {
            MaximumConnections = 80,
            UploadSlots = 20,
        };
        List<string> AllHashes => Engine.Torrents.ToList().Select(o => o.InfoHashes.V1OrV2.ToHex()).ToList();
        public IList<TorrentManager> Managers => Engine.Torrents;

        public AtdDownloader(ClientEngine engine)
        {
            Engine = engine;
            _Downloaded = AtdSettings.Data.Downloaded;
            _Uploaded = AtdSettings.Data.Uploaded;
        }

        public int MetadataTorrentsCount => Engine.Torrents.ToList().Count(o => o.Torrent == null);

        public bool CanAddMoreTorrent(long newFileSize = 0)
        {
            return TotalSize + newFileSize < AtdSettings.Data.MaxDiskSize_GB * AtdProgram.GB_TO_BYTES;
        }

        public long TotalSize => Engine.Torrents.ToList().Sum(o =>
            o.Torrent == null ? (long)(AtdSettings.Data.MaxTorrentSize_GB * AtdProgram.GB_TO_BYTES) : o.Torrent.Size);

        public bool IsTorrentExisted(string hash)
        {
            return AllHashes.Any(o => o == hash);
        }

        public async void AddTorrent(string hash)
        {
            try
            {
                var fileName = $"{hash}.torrent";
                var torrentFile = await HttpHelper.DownloadFile($"http://itorrents.org/torrent/{fileName}", fileName,
                    TorrentsPath);
                if (torrentFile == null)
                {
                    AddMagnetOrHash(hash);
                }
                else
                {
                    var torrent = Torrent.Load(torrentFile);
                    TorrentManager manager = await AddManager(torrent);

                    await manager.StartAsync();

                    $"New downloader {manager.InfoHashes.V1OrV2.ToHex()}".WriteToDebug();
                    AtdSettings.Data.TotalTorrentsDownloaded++;
                    AtdSettings.Save();
                }
            }
            catch (Exception ex)
            {
                ex.ConsoleWriteLine(nameof(AddTorrent));
            }
        }

        private async Task<TorrentManager> AddManager(Torrent torrent)
        {
            TorrentManager manager;
            if (AtdSettings.Data.IsStreamingMode)
            {
                manager = await Engine.AddStreamingAsync(torrent, DownloadsPath, DefaultSettingsBuilder.ToSettings());
            }
            else
            {
                manager = await Engine.AddAsync(torrent, DownloadsPath, DefaultSettingsBuilder.ToSettings());
            }

            TypeCounter.AddConnectionTypeCount(manager);
            return manager;
        }

        public async void AddMagnetOrHash(string magnet)
        {
            try
            {
                if (!magnet.StartsWith("magnet"))
                {
                    //magnet = ThePirateBayCrawler.GetDefaultMagnetFromHash(magnet);
                    magnet = await TorrentTrackerHelper.GetMagnetFromHash(magnet);
                }

                TorrentManager manager = await AddManager(magnet);

                await manager.StartAsync();

                ThreadHelper.RunAfter(AtdSettings.Data.Seconds_WaitForMetadata, async () =>
                {
                    try
                    {
                        string metadataFile = manager.InfoHashes.V1OrV2.ToHex() + EXT_TORRENT;
                        var metadataPath = Path.Combine(CachePath, metadataFile);
                        if (File.Exists(metadataPath))
                        {
                            var metadataSavePath = Path.Combine(TorrentsPath, metadataFile);
                            File.Copy(metadataPath, metadataSavePath, true);
                            $"New downloader {manager.InfoHashes.V1OrV2.ToHex()}".WriteToDebug();
                            AtdSettings.Data.TotalTorrentsDownloaded++;
                            AtdSettings.Save();
                        }
                        else
                        {
                            await DeleteTorrent(manager);
                            FileHelper.AppendToLocalFile($"Skip metadata {manager.InfoHashes.V1OrV2.ToHex()}",
                                shouldIncludeTime: true);
                            MetadataSkipped++;
                        }
                    }
                    catch (Exception ex)
                    {
                        ex.ConsoleWriteLine(nameof(AddMagnetOrHash));
                    }
                });
                await manager.WaitForMetadataAsync();
            }
            catch (Exception ex)
            {
                ex.ConsoleWriteLine(nameof(AddMagnetOrHash));
            }
        }

        public async Task<bool> DeleteSmallestTorrent()
        {
            try
            {
                TorrentManager smallestTorrent = Managers.Where(o => o.Torrent != null)
                    .OrderBy(o => o.Torrent.Size).OrderByDescending(o => o.Complete).FirstOrDefault();
                if (smallestTorrent != null)
                {
                    await DeleteTorrent(smallestTorrent);
                    return true;
                }
                else
                {
                    AtdProgram.SendTele($"[{GeneralHelper.MachineName}] No smallest torrent to delete, may be all torrents in metadata. Restart now 🔄️🔄️🔄️");
                    Environment.Exit(0);
                }
            }
            catch (Exception ex)
            {
                ex.ConsoleWriteLine(nameof(DeleteSmallestTorrent));
            }

            return false;
        }

        private async Task<TorrentManager> AddManager(string magnet)
        {
            TorrentManager manager;
            if (AtdSettings.Data.IsStreamingMode)
            {
                manager = await Engine.AddStreamingAsync(MagnetLink.Parse(magnet), DownloadsPath,
                    DefaultSettingsBuilder.ToSettings());
            }
            else
            {
                manager = await Engine.AddAsync(MagnetLink.Parse(magnet), DownloadsPath,
                    DefaultSettingsBuilder.ToSettings());
            }

            TypeCounter.AddConnectionTypeCount(manager);
            return manager;
        }

        public async Task PauseAll()
        {
            try
            {
                await Engine.PauseAll();
            }
            catch (Exception)
            {
            }
        }

        public async Task StartAsync()
        {
            if (!Directory.Exists(TorrentsPath))
            {
                Directory.CreateDirectory(TorrentsPath);
            }

            var startMsg = $"Start Atd [{DateTime.Now}] at {GeneralHelper.MachineName}";
            FileHelper.WriteToLocalFile(startMsg, FILE_STAT);

            var countOK = 0;
            string[] files = Directory.GetFiles(TorrentsPath);
            AtdProgram.SendTele(
                $"{startMsg}{Environment.NewLine}Free {FileHelper.GetDiskFree_CrossPlatform(AtdSettings.Data.DataDirLinux).freeSpaceDisplay}{Environment.NewLine}Loading {files.Length} torrents{ConsoleHelper.SEPERATOR}Uploaded {AtdSettings.Data.Uploaded.GetFileSizeSuffix()}{Environment.NewLine}Downloaded {AtdSettings.Data.Downloaded.GetFileSizeSuffix()}");

            foreach (string file in files)
            {
                if (file.EndsWith(EXT_TORRENT, StringComparison.OrdinalIgnoreCase))
                {
                    try
                    {
                        if (Torrent.TryLoad(file, out Torrent? torrent))
                        {
                            if (torrent != null)
                            {
                                await (await AddManager(torrent)).StartAsync();
                                countOK++;
                                string msg = $"[{countOK}/{files.Length}] Loaded {torrent.Name}";
                                msg.ConsoleWriteLine(nameof(AtdDownloader));
                                FileHelper.AppendToLocalFile(msg, FILE_STAT);
                            }
                        }
                        else
                        {
                            File.Delete(file);
                        }
                    }
                    catch (Exception ex)
                    {
                        ex.ConsoleWriteLine(nameof(AtdDownloader));
                    }
                }
            }

            var cts = new CancellationTokenSource();
            cts.CancelAfter(TimeSpan.FromSeconds(30));
            while (!cts.IsCancellationRequested)
            {
                if (!CanAddMoreTorrent())
                {
                    await DeleteSmallestTorrent();
                }
                else
                {
                    break;
                }
            }

            $"Done load {countOK} old torrents".ConsoleWriteLine(nameof(AtdDownloader));
        }

        static int NoActivityCount = 0;

        public async Task WriteTorrentsStat()
        {
            while (true)
            {
                bool shouldSendTele = RandomData.IsLuckyLottery(AtdSettings.Data.ChanceSendTele);
                try
                {
                    #region Write stat and send tele

                    var lastDl = CurrentDownloaded;
                    var lastUl = CurrentUploaded;

                    var torrents = Engine.Torrents.ToList();

                    StringBuilder sb = new StringBuilder();

                    addTorrentsStat(torrents, sb);

                    addGlobalStats(torrents, sb);

                    var content = sb.ToString();

                    content.ConsoleWriteLine(nameof(AtdDownloader));

                    string shortContent =
                        $"{GeneralHelper.MachineName}{ConsoleHelper.SEPERATOR}{content.SplitToList().TakeLast(AtdSettings.Data.MaxShowLines).JoinList()}";

                    FileHelper.WriteToLocalFile(shortContent, FILE_STAT);

                    if (Engine.TotalUploadRate + Engine.TotalDownloadRate <= 50 * 1024)
                    {
                        await AtdProgram.CheckLowStorageAndDeleteSmallestTorrent();
                        if (StartTime.GetTimeSince().TotalHours >= 0.5 && LastActionHelper.CanDoNextAction("NoActivity", 120))
                        {
                            NoActivityCount++;
                            AtdProgram.SendTele($"#{NoActivityCount} [{GeneralHelper.MachineName}] no activity. Run time {StartTime.GetReadableTimeSince()}{ConsoleHelper.SEPERATOR}{getConnectionsCount()}{(NoActivityCount >= AtdSettings.Data.MaxNoActivityToRestart ? $"{ConsoleHelper.SEPERATOR}Restart Atd 🔃🔃🔃🔃🔃" : string.Empty)}");
                            if (NoActivityCount >= AtdSettings.Data.MaxNoActivityToRestart)
                            {
                                Environment.Exit(0);
                            }
                        }
                    }
                    else
                    {
                        if (shouldSendTele)
                        {
                            AtdProgram.SendTele(shortContent);
                        }
                    }

                    #endregion

                    await Task.Delay(5000);

                    #region Re-calculate after delay

                    #region Upload

                    if (CurrentUploaded - lastUl > 0)
                    {
                        AtdSettings.Data.Uploaded += CurrentUploaded - lastUl;
                    }

                    if (Engine.TotalUploadRate > AtdSettings.Data.HighestUploadSpeed || AtdSettings.Data.MaxSpeedUploadSetTime.GetTimeSpanFromNow().TotalDays >= DAYS_RESET_MAX_SPEED)
                    {
                        AtdSettings.Data.HighestUploadSpeed = Engine.TotalUploadRate;
                        AtdSettings.Data.MaxSpeedUploadSetTime = DateTime.Now;
                    }

                    if (Engine.TotalUploadRate > CurrentMaxUploadSpeed)
                    {
                        CurrentMaxUploadSpeed = Engine.TotalUploadRate;
                        try
                        {
                            if (uploadCts != null)
                            {
                                uploadCts.Cancel();
                            }
                        }
                        catch (Exception)
                        {
                        }

                        uploadCts = new CancellationTokenSource();

                        ThreadHelper.RunAfter(TimeSpan.FromHours(AtdSettings.Data.HoursResetSpeed),
                            () => CurrentMaxUploadSpeed = 0, cancelTokenSource: uploadCts);
                    }

                    #endregion

                    #region Download

                    if (CurrentDownloaded - lastDl >
                        0) // avoid torrent got deleted make CurrentDownloaded lower than lastDl
                    {
                        AtdSettings.Data.Downloaded += CurrentDownloaded - lastDl;
                    }

                    if (Engine.TotalDownloadRate > CurrentMaxDownloadSpeed)
                    {
                        CurrentMaxDownloadSpeed = Engine.TotalDownloadRate;
                        try
                        {
                            if (downloadCts != null)
                            {
                                downloadCts.Cancel();
                            }
                        }
                        catch (Exception)
                        {
                        }

                        downloadCts = new CancellationTokenSource();

                        ThreadHelper.RunAfter(TimeSpan.FromHours(AtdSettings.Data.HoursResetSpeed),
                            () => CurrentMaxDownloadSpeed = 0, cancelTokenSource: downloadCts);
                    }

                    if (Engine.TotalDownloadRate > AtdSettings.Data.HighestDownloadSpeed || AtdSettings.Data.MaxSpeedDownloadSetTime.GetTimeSpanFromNow().TotalDays >= DAYS_RESET_MAX_SPEED)
                    {
                        AtdSettings.Data.HighestDownloadSpeed = Engine.TotalDownloadRate;
                        AtdSettings.Data.MaxSpeedDownloadSetTime = DateTime.Now;
                    }

                    #endregion

                    AtdSettings.Save();

                    #endregion
                }
                catch (Exception ex)
                {
                    ex.WriteToDebug(nameof(WriteTorrentsStat));
                }

                void addGlobalStats(List<TorrentManager> torrents, StringBuilder sb)
                {
                    appendFormat(sb,
                        $"{ConsoleHelper.SEPERATOR}Run Time {StartTime.GetReadableTimeSince()} #{AtdSettings.Data.TorrentPolicy} #{AtdSettings.Data.IpPolicy} #MaxDownloading{AtdSettings.Data.MaxTorrentsDownloading} #Size_{AtdSettings.Data.MinTorrentSize_GB}_{AtdSettings.Data.MaxTorrentSize_GB}_GB #Dht{StringExtensions.GetStringIfTrueOtherwiseEmpty(AtdSettings.Data.DhtPort >= 0, $"_Port{AtdSettings.Data.DhtPort}")}_{Engine.Dht.State}_{Engine.Dht.NodeCount}{(AtdSettings.Data.IsStreamingMode ? " #Streaming" : string.Empty)}{AtdProgram.PortStatus}{AtdSettings.Data.Profile.GetAlternateIfValid($" [{AtdSettings.Data.Profile}]")}");

                    appendFormat(sb,
                        $"Transfer Rate:      Up {Engine.TotalUploadRate.GetFileSizeSuffix()}/s ({(Engine.TotalUploadRate * SECONDS_PER_DAY).GetFileSizeSuffix()}/day) Down {Engine.TotalDownloadRate.GetFileSizeSuffix()}/s");

                    appendFormat(sb,
                        $"Current Max Speed:  Up {CurrentMaxUploadSpeed.GetFileSizeSuffix()}/s Down {CurrentMaxDownloadSpeed.GetFileSizeSuffix()}/s");

                    appendFormat(sb,
                        $"Week Max Speed:     Up {AtdSettings.Data.HighestUploadSpeed.GetFileSizeSuffix()}/s Down {AtdSettings.Data.HighestDownloadSpeed.GetFileSizeSuffix()}/s");

                    if (AtdSettings.Data.UploadSpeedLimit_MB > 0 || AtdSettings.Data.DownloadSpeedLimit_MB > 0)
                    {
                        var upPart = StringExtensions.GetStringIfTrueOtherwiseEmpty(AtdSettings.Data.UploadSpeedLimit_MB > 0, $"Up {AtdSettings.Data.UploadSpeedLimit_MB}MB/s");

                        var downPart = StringExtensions.GetStringIfTrueOtherwiseEmpty(AtdSettings.Data.DownloadSpeedLimit_MB > 0, $"Down {AtdSettings.Data.DownloadSpeedLimit_MB}MB/s");

                        appendFormat(sb,
                            $"Speed Limit:        {upPart} {downPart}");
                    }

                    if (AtdSettings.Data.MaximumDiskReadRate_MB > 0 || AtdSettings.Data.MaximumDiskWriteRate_MB > 0)
                    {
                        appendFormat(sb,
                            $"Disk R/W Limit:     Read {AtdSettings.Data.MaximumDiskReadRate_MB}MB / Write {AtdSettings.Data.MaximumDiskWriteRate_MB}MB");
                    }

                    appendFormat(sb,
                        getConnectionsCount());

                    appendFormat(sb,
                        $"Total Size:         {TotalSize.GetFileSizeSuffix()} / {AtdSettings.Data.MaxDiskSize_GB}GB max (free {FileHelper.GetDiskFree_CrossPlatform(AtdSettings.Data.DataDirLinux).freeSpaceDisplay})");

                    appendFormat(sb,
                        $"Total Torrents:     {torrents.Count} - {MetadataTorrentsCount} metadata, {torrents.Count(o => !o.Complete)} downloading{Environment.NewLine}{MetadataSkipped} skipped - {AtdSettings.Data.TotalTorrentsDownloaded} downloaded - {AtdSettings.Data.TotalTorrentsDeleted} deleted");

                    long curUploaded = AtdSettings.Data.Uploaded - _Uploaded;
                    long curDownloaded = AtdSettings.Data.Downloaded - _Downloaded;

                    var avgUploadPerDay = getAvgUploadPerDay(curUploaded);
                    try
                    {
                        appendFormat(sb,
                            $"Current Up/Down:    {curUploaded.GetFileSizeSuffix()}/{curDownloaded.GetFileSizeSuffix()} Ratio {(curDownloaded > 0 ? ((decimal)curUploaded / curDownloaded).FormatDecimal2(1) : string.Empty)} (Avg up {getAvgUpDownPerSecond(curUploaded).GetFileSizeSuffix()}/s {avgUploadPerDay.GetFileSizeSuffix()}/d down {getAvgUpDownPerSecond(curDownloaded).GetFileSizeSuffix()}/s)");
                    }
                    catch (Exception ex)
                    {
                        appendFormat(sb, ex.Message);
                    }

                    appendFormat(sb,
                        $"Total Up/Down:      {AtdSettings.Data.Uploaded.GetFileSizeSuffix()}/{AtdSettings.Data.Downloaded.GetFileSizeSuffix()} Ratio {(AtdSettings.Data.Downloaded > 0 ? ((decimal)AtdSettings.Data.Uploaded / AtdSettings.Data.Downloaded).FormatDecimal2(1) : string.Empty)} (Run since {AtdProgram.MachineStartTime.GetReadableTimeSince()} ago - up avg {Convert.ToInt64(AtdSettings.Data.Uploaded / AtdProgram.MachineStartTime.GetTimeSince().TotalDays).GetFileSizeSuffix()}/d){ConsoleHelper.SEPERATOR}");


                    long getAvgUploadPerDay(long _curUploaded)
                    {
                        var secondsSinceStart = Convert.ToInt64(StartTime.GetTimeSince().TotalSeconds);
                        if (secondsSinceStart > 0)
                        {
                            return (_curUploaded / secondsSinceStart * SECONDS_PER_DAY);
                        }
                        else
                        {
                            return 0;
                        }
                    }

                    long getAvgUpDownPerSecond(long curUpDown)
                    {
                        var secondsSinceStart = Convert.ToInt64(StartTime.GetTimeSince().TotalSeconds);
                        if (secondsSinceStart > 0)
                        {
                            return curUpDown / secondsSinceStart;
                        }
                        else
                        {
                            return 0;
                        }
                    }
                }

                string getConnectionsCount()
                {
                    return $"Uls/Cns/Files:      {Engine.Torrents.Sum(o => o.UploadingTo)}/{Engine.ConnectionManager.OpenConnections}{TypeCounter.Display}/{Engine.DiskManager.OpenFiles}";
                }

                void appendFormat(StringBuilder sb, string str)
                {
                    sb.Append(str);
                    sb.AppendLine();
                }

                void addTorrentsStat(List<TorrentManager> torrents, StringBuilder sb)
                {
                    var index = 1;
                    const int SPACES = 30;
                    foreach (TorrentManager manager in torrents.OrderByDescending(o => o.Progress)
                                 .OrderByDescending(o => o.UploadingTo).ToList())
                    {
                        if (manager.Torrent != null)
                        {
                            appendFormat(sb,
                                $"{index++}. [{manager.UploadingTo}U {manager.Peers.Seeds}S {manager.Peers.Leechs}L] {manager.Torrent.Size.GetFileSizeSuffix()} - {manager.Progress.FormatDecimal2(1)}% - Up {manager.Monitor.DataBytesSent.GetFileSizeSuffix()} {manager.Monitor.UploadRate.GetFileSizeSuffix()}/s - Down {manager.Monitor.DataBytesReceived.GetFileSizeSuffix()} {manager.Monitor.DownloadRate.GetFileSizeSuffix()}/s - {manager.Torrent.Name.GetRangeOrRemain(0, SPACES).AddSuffixBlankSpace(SPACES)}");
                        }
                        else
                        {
                            appendFormat(sb, $"{index++}. Metadata {manager.InfoHashes.V1OrV2.ToHex()}");
                        }
                    }
                }
            }
        }

        internal async Task DeleteTorrent(TorrentManager manager)
        {
            try
            {
                using (await Locker.LockAsync())
                {
                    await manager.StopAsync(TimeSpan.FromSeconds(3));
                    await Engine.RemoveAsync(manager);
                    var torrentFile = Path.Combine(TorrentsPath, manager.InfoHashes.V1OrV2.ToHex() + EXT_TORRENT);

                    if (File.Exists(torrentFile))
                    {
                        var path = manager.ContainingDirectory;
                        bool isDeleteFilesOk = false;
                        if (manager.Files.Count == 1)
                        {
                            if (File.Exists(manager.Files[0].FullPath))
                            {
                                File.Delete(manager.Files[0].FullPath);
                                $"File {manager.Files[0].FullPath} deleted".WriteToDebug();
                                isDeleteFilesOk = true;
                            }
                        }
                        else if (Directory.Exists(path))
                        {
                            Directory.Delete(path, true);
                            $"Directory {path} deleted".WriteToDebug();
                            isDeleteFilesOk = true;
                        }

                        if (isDeleteFilesOk)
                        {
                            File.Delete(torrentFile);
                            $"File {torrentFile} deleted".WriteToDebug();
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                ex.WriteToDebug(nameof(DeleteTorrent));
            }
        }
    }
}