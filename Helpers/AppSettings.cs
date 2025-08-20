namespace AutoTorrentsDownloader.Helpers
{
    public abstract class AppSettings<T> where T : AppSettings<T>, new()
    {
        private static readonly object _lockObject = new object();
        private static T _data;
        private static readonly string _settingsFile = "settings.json";

        public static T Data
        {
            get
            {
                if (_data == null)
                {
                    lock (_lockObject)
                    {
                        if (_data == null)
                        {
                            Load();
                        }
                    }
                }
                return _data;
            }
            set
            {
                lock (_lockObject)
                {
                    _data = value;
                }
            }
        }

        private static void Load()
        {
            try
            {
                if (File.Exists(_settingsFile))
                {
                    var json = File.ReadAllText(_settingsFile);
                    _data = json.JsonToObject<T>();
                }
                else
                {
                    _data = new T();
                    Save();
                }
            }
            catch (Exception ex)
            {
                ex.WriteToDebug($"Failed to load settings from {_settingsFile}");
                _data = new T();
            }
        }

        public static void Save()
        {
            try
            {
                lock (_lockObject)
                {
                    if (_data != null)
                    {
                        var json = _data.ToJson();
                        File.WriteAllText(_settingsFile, json);
                    }
                }
            }
            catch (Exception ex)
            {
                ex.WriteToDebug($"Failed to save settings to {_settingsFile}");
            }
        }
    }
}