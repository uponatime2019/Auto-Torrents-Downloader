using Newtonsoft.Json;
using System.Diagnostics;
using System.Globalization;
using System.Net.Http;
using System.Text;

namespace AutoTorrentsDownloader.Helpers
{
    public static class CommonHelper
    {
        #region String Extensions
        
        public static bool IsNullOrWhiteSpace(this string value)
        {
            return string.IsNullOrWhiteSpace(value);
        }

        public static bool IsNotNullOrWhiteSpace(this string value)
        {
            return !string.IsNullOrWhiteSpace(value);
        }

        public static List<string> SplitToList(this string value, string separator = ",")
        {
            if (string.IsNullOrWhiteSpace(value))
                return new List<string>();
            
            return value.Split(new[] { separator }, StringSplitOptions.RemoveEmptyEntries).ToList();
        }

        public static string JoinList(this IEnumerable<string> values, string separator = "\r\n")
        {
            return string.Join(separator, values);
        }

        public static string RemoveString(this string value, string toRemove)
        {
            return value?.Replace(toRemove, string.Empty) ?? string.Empty;
        }

        public static bool ContainsSkipCase(this string value, string substring)
        {
            return value?.IndexOf(substring, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        public static string GetAlternateIfValid(this string value, string alternate)
        {
            return string.IsNullOrWhiteSpace(value) ? string.Empty : alternate;
        }

        public static string GetRangeOrRemain(this string value, int start, int length)
        {
            if (string.IsNullOrEmpty(value) || start >= value.Length)
                return string.Empty;
            
            return value.Substring(start, Math.Min(length, value.Length - start));
        }

        public static string AddSuffixBlankSpace(this string value, int totalLength)
        {
            return value?.PadRight(totalLength) ?? string.Empty;
        }

        public static string TelegramFormat(this string value, TelegramTextFormat format)
        {
            switch (format)
            {
                case TelegramTextFormat.BlockCode:
                    return $"```{value}```";
                default:
                    return value;
            }
        }

        public static bool IsContainsInListReverse(this List<string> list, string value, string comparisonType)
        {
            return list.Any(item => value.ContainsSkipCase(item));
        }

        #endregion

        #region Numeric Extensions

        public static int GetInt(this string value, int defaultValue = 0)
        {
            return int.TryParse(value, out int result) ? result : defaultValue;
        }

        public static double GetDouble(this string value, double defaultValue = 0.0)
        {
            return double.TryParse(value, out double result) ? result : defaultValue;
        }

        public static decimal GetDecimal(this string value, decimal defaultValue = 0m)
        {
            return decimal.TryParse(value, out decimal result) ? result : defaultValue;
        }

        public static decimal GetDecimal(this double value)
        {
            return Convert.ToDecimal(value);
        }

        public static bool IsInRange(this int value, int min, int max)
        {
            return value >= min && value <= max;
        }

        public static bool IsInRange(this decimal value, decimal min, decimal max)
        {
            return value >= min && value <= max;
        }

        public static string FormatDecimal2(this decimal value, int decimals = 2)
        {
            return value.ToString($"F{decimals}");
        }

        public static string FormatDecimal2(this double value, int decimals = 2)
        {
            return value.ToString($"F{decimals}");
        }

        #endregion

        #region Collection Extensions

        public static T GetRandomItemInList<T>(this List<T> list)
        {
            if (list == null || list.Count == 0)
                return default;
            
            var random = new Random();
            return list[random.Next(list.Count)];
        }

        #endregion

        #region DateTime Extensions

        public static TimeSpan GetTimeSince(this DateTime dateTime)
        {
            return DateTime.Now - dateTime;
        }

        public static TimeSpan GetTimeSpanFromNow(this DateTime dateTime)
        {
            return dateTime - DateTime.Now;
        }

        public static string GetReadableTimeSince(this DateTime dateTime)
        {
            var timeSpan = dateTime.GetTimeSince();
            
            if (timeSpan.TotalDays >= 1)
                return $"{timeSpan.Days}d {timeSpan.Hours}h {timeSpan.Minutes}m";
            else if (timeSpan.TotalHours >= 1)
                return $"{timeSpan.Hours}h {timeSpan.Minutes}m";
            else
                return $"{timeSpan.Minutes}m {timeSpan.Seconds}s";
        }

        #endregion

        #region File Size Extensions

        public static string GetFileSizeSuffix(this long bytes)
        {
            string[] suffixes = { "B", "KB", "MB", "GB", "TB", "PB" };
            int counter = 0;
            decimal number = bytes;
            
            while (Math.Round(number / 1024) >= 1)
            {
                number /= 1024;
                counter++;
            }
            
            return $"{number:F1}{suffixes[counter]}";
        }

        public static long GetLong(this string numberRaw)
        {
            var rs = long.TryParse(numberRaw, out long num);
            if (rs)
                return num;
            return 0;
        }

        #endregion

        #region Console and Debug Extensions

        public static void WriteToDebug(this string message, string category = "")
        {
            var timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            var fullMessage = string.IsNullOrEmpty(category) 
                ? $"[{timestamp}] {message}"
                : $"[{timestamp}] [{category}] {message}";
            
            Console.WriteLine(fullMessage);
            Debug.WriteLine(fullMessage);
        }

        public static void ConsoleWriteLine(this string message, string category = "")
        {
            var timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            var fullMessage = string.IsNullOrEmpty(category) 
                ? $"[{timestamp}] {message}"
                : $"[{timestamp}] [{category}] {message}";
            
            Console.WriteLine(fullMessage);
        }

        public static void ConsoleWriteLine(this Exception ex, string category = "")
        {
            var message = $"ERROR: {ex.Message}";
            if (!string.IsNullOrEmpty(ex.StackTrace))
                message += $"{Environment.NewLine}Stack: {ex.StackTrace}";
            
            message.ConsoleWriteLine(category);
        }

        public static void WriteToDebug(this Exception ex, string category = "")
        {
            var message = $"ERROR: {ex.Message}";
            if (!string.IsNullOrEmpty(ex.StackTrace))
                message += $"{Environment.NewLine}Stack: {ex.StackTrace}";
            
            message.WriteToDebug(category);
        }

        #endregion

        #region JSON Extensions

        public static T JsonToObject<T>(this string json) where T : new()
        {
            try
            {
                if (string.IsNullOrWhiteSpace(json))
                    return new T();

                return JsonConvert.DeserializeObject<T>(json) ?? new T();
            }
            catch
            {
                return new T();
            }
        }

        public static string ToJson<T>(this T obj)
        {
            try
            {
                return JsonConvert.SerializeObject(obj, Formatting.Indented);
            }
            catch
            {
                return string.Empty;
            }
        }

        #endregion

        #region Threading Helper Methods

        public static void RunAfter(double seconds, Action? action, bool isRepeat = false, bool runOnSeparateThread = false, CancellationTokenSource? cancelTokenSource = null)
        {
            RunAfter(TimeSpan.FromSeconds(seconds), action, isRepeat, runOnSeparateThread, cancelTokenSource);
        }

        public static void RunAfter(TimeSpan delay, Action? action, bool isRepeat = false, bool runOnSeparateThread = false, CancellationTokenSource? cancelTokenSource = null)
        {
            var task = Task.Run(async () =>
            {
                try
                {
                    do
                    {
                        if (cancelTokenSource?.Token.IsCancellationRequested == true)
                            break;
                        
                        await Task.Delay(delay, cancelTokenSource?.Token ?? CancellationToken.None);
                        
                        if (cancelTokenSource?.Token.IsCancellationRequested == true)
                            break;
                        
                        if (runOnSeparateThread)
                        {
                            Task.Run(action);
                        }
                        else
                        {
                            action?.Invoke();
                        }
                    }
                    while (isRepeat && cancelTokenSource?.Token.IsCancellationRequested != true);
                }
                catch (OperationCanceledException)
                {
                    // Expected when cancellation is requested
                }
                catch (Exception ex)
                {
                    ex.WriteToDebug(nameof(RunAfter));
                }
            });
        }

        #endregion

        #region Utility Helper Methods



        public static string GetStringIfTrueOtherwiseEmpty(bool condition, string value)
        {
            return condition ? value : string.Empty;
        }

        public static bool IsLuckyLottery(int chanceOutOf)
        {
            var random = new Random();
            return random.Next(1, chanceOutOf + 1) == 1;
        }

        public static DateTime UnixTimeStampToDateTime_Seconds(double unixTimeStamp)
        {
            return DateTimeOffset.FromUnixTimeSeconds((long)unixTimeStamp).DateTime;
        }

        #endregion

        #region Constants

        public const string SEPERATOR = " | ";

        #endregion
    }

    #region Helper Classes

    public static class FileHelper
    {
        public static void WriteToLocalFile(string content, string fileName)
        {
            try
            {
                File.WriteAllText(fileName, content);
            }
            catch (Exception ex)
            {
                ex.WriteToDebug(nameof(WriteToLocalFile));
            }
        }

        public static void AppendToLocalFile(string content, string fileName = "log.txt", bool shouldIncludeTime = false)
        {
            try
            {
                var contentToWrite = shouldIncludeTime 
                    ? $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {content}{Environment.NewLine}"
                    : $"{content}{Environment.NewLine}";
                
                File.AppendAllText(fileName, contentToWrite);
            }
            catch (Exception ex)
            {
                ex.WriteToDebug(nameof(AppendToLocalFile));
            }
        }

        public static string ReadLocalFile(string fileName)
        {
            try
            {
                return File.Exists(fileName) ? File.ReadAllText(fileName) : string.Empty;
            }
            catch (Exception ex)
            {
                ex.WriteToDebug(nameof(ReadLocalFile));
                return string.Empty;
            }
        }

        public static (bool exists, string content) IsLocalFileExists(string fileName)
        {
            try
            {
                bool exists = File.Exists(fileName);
                string content = exists ? File.ReadAllText(fileName) : string.Empty;
                return (exists, content);
            }
            catch (Exception ex)
            {
                ex.WriteToDebug(nameof(IsLocalFileExists));
                return (false, string.Empty);
            }
        }

        public static void WriteObjectToLocalFile<T>(T obj, string fileName)
        {
            try
            {
                var json = obj.ToJson();
                WriteToLocalFile(json, fileName);
            }
            catch (Exception ex)
            {
                ex.WriteToDebug(nameof(WriteObjectToLocalFile));
            }
        }

        public static (long freeSpaceMB, double freePercent, string freeSpaceDisplay) GetDiskFree_CrossPlatform(string path)
        {
            try
            {
                // Handle different path formats and fallback to current directory
                string drivePath;
                
                if (string.IsNullOrWhiteSpace(path) || path == "/")
                {
                    // For Linux-style root path or empty path, use current directory
                    drivePath = Directory.GetCurrentDirectory();
                }
                else
                {
                    drivePath = Path.GetFullPath(path);
                }
                
                var rootPath = Path.GetPathRoot(drivePath);
                if (string.IsNullOrEmpty(rootPath))
                {
                    // Fallback to current directory if we can't get root path
                    rootPath = Path.GetPathRoot(Directory.GetCurrentDirectory()) ?? "C:\\";
                }
                
                var drive = new DriveInfo(rootPath);
                long freeSpaceBytes = drive.AvailableFreeSpace;
                long totalSpaceBytes = drive.TotalSize;
                
                long freeSpaceMB = freeSpaceBytes / (1024 * 1024);
                double freePercent = (double)freeSpaceBytes / totalSpaceBytes * 100;
                string freeSpaceDisplay = freeSpaceBytes.GetFileSizeSuffix();
                
                return (freeSpaceMB, freePercent, freeSpaceDisplay);
            }
            catch (Exception ex)
            {
                ex.WriteToDebug(nameof(GetDiskFree_CrossPlatform));
                
                // Final fallback - try to get current drive info
                try
                {
                    var currentDrive = new DriveInfo(Path.GetPathRoot(Directory.GetCurrentDirectory()) ?? "C:\\");
                    long freeSpaceBytes = currentDrive.AvailableFreeSpace;
                    long totalSpaceBytes = currentDrive.TotalSize;
                    
                    long freeSpaceMB = freeSpaceBytes / (1024 * 1024);
                    double freePercent = (double)freeSpaceBytes / totalSpaceBytes * 100;
                    string freeSpaceDisplay = freeSpaceBytes.GetFileSizeSuffix();
                    
                    return (freeSpaceMB, freePercent, freeSpaceDisplay);
                }
                catch
                {
                    return (0, 0, "0B");
                }
            }
        }
    }

    public static class GeneralHelper
    {
        public static string MachineName => Environment.MachineName;
    }

    public static class ConsoleHelper
    {
        public const string SEPERATOR = CommonHelper.SEPERATOR;
    }

    public static class StringExtensions
    {
        public static string GetStringIfTrueOtherwiseEmpty(bool condition, string value)
        {
            return CommonHelper.GetStringIfTrueOtherwiseEmpty(condition, value);
        }
    }

    public static class DateTimeHelper
    {
        public static DateTime UnixTimeStampToDateTime_Seconds(double unixTimeStamp)
        {
            return CommonHelper.UnixTimeStampToDateTime_Seconds(unixTimeStamp);
        }
    }

    public static class LastActionHelper
    {
        private static readonly Dictionary<string, DateTime> _lastActions = new Dictionary<string, DateTime>();

        public static bool CanDoNextAction(string actionName, int intervalSeconds)
        {
            if (!_lastActions.ContainsKey(actionName))
            {
                _lastActions[actionName] = DateTime.Now;
                return true;
            }

            var timeSinceLastAction = DateTime.Now - _lastActions[actionName];
            if (timeSinceLastAction.TotalSeconds >= intervalSeconds)
            {
                _lastActions[actionName] = DateTime.Now;
                return true;
            }

            return false;
        }
    }

    public static class RandomData
    {
        private static readonly Random _random = new Random();

        public static bool IsLuckyLottery(int chanceOutOf)
        {
            return _random.Next(1, chanceOutOf + 1) == 1;
        }
    }

    public class HistoryManager
    {
        private readonly int _timeoutMinutes;
        private readonly string _fileName;
        private readonly HashSet<string> _items;
        private DateTime _lastSaveTime;

        public HistoryManager(int timeoutMinutes, string fileName)
        {
            _timeoutMinutes = timeoutMinutes;
            _fileName = fileName;
            _items = new HashSet<string>();
            _lastSaveTime = DateTime.Now;
            Load();
        }

        public bool IsItemExist(string item)
        {
            return _items.Contains(item);
        }

        public void AddNewItem(string item)
        {
            _items.Add(item);
            SaveIfNeeded();
        }

        public void ReloadAndSave()
        {
            Load();
            Save();
        }

        private void Load()
        {
            try
            {
                if (File.Exists(_fileName))
                {
                    var lines = File.ReadAllLines(_fileName);
                    _items.Clear();
                    
                    foreach (var line in lines)
                    {
                        if (!string.IsNullOrWhiteSpace(line))
                        {
                            var parts = line.Split('|');
                            if (parts.Length >= 2)
                            {
                                var timestamp = DateTime.Parse(parts[0]);
                                var item = parts[1];
                                
                                if (DateTime.Now - timestamp < TimeSpan.FromMinutes(_timeoutMinutes))
                                {
                                    _items.Add(item);
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                ex.WriteToDebug($"Failed to load history from {_fileName}");
            }
        }

        private void SaveIfNeeded()
        {
            if (DateTime.Now - _lastSaveTime > TimeSpan.FromMinutes(5))
            {
                Save();
            }
        }

        private void Save()
        {
            try
            {
                var lines = _items.Select(item => $"{DateTime.Now:yyyy-MM-dd HH:mm:ss}|{item}");
                File.WriteAllLines(_fileName, lines);
                _lastSaveTime = DateTime.Now;
            }
            catch (Exception ex)
            {
                ex.WriteToDebug($"Failed to save history to {_fileName}");
            }
        }
    }
    #endregion
}