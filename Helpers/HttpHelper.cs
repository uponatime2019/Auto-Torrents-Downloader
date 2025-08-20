using Newtonsoft.Json;

namespace AutoTorrentsDownloader.Helpers
{
    public static class HttpHelper
    {
        private static readonly HttpClient _httpClient = new HttpClient();

        public static async Task<string> GetText(string url)
        {
            try
            {
                using var response = await _httpClient.GetAsync(url);
                if (response.IsSuccessStatusCode)
                {
                    return await response.Content.ReadAsStringAsync();
                }

                return null;
            }
            catch (Exception ex)
            {
                ex.WriteToDebug(nameof(GetText));
                return null;
            }
        }

        public static async Task<T> GetTextAndDeserialize<T>(string url) where T : class
        {
            try
            {
                var json = await GetText(url);
                if (json != null)
                {
                    return JsonConvert.DeserializeObject<T>(json);
                }

                return null;
            }
            catch (Exception ex)
            {
                ex.WriteToDebug(nameof(GetTextAndDeserialize));
                return null;
            }
        }

        public static async Task<string> DownloadFile(string url, string fileName, string directory)
        {
            try
            {
                if (!Directory.Exists(directory))
                    Directory.CreateDirectory(directory);

                var filePath = Path.Combine(directory, fileName);

                using var response = await _httpClient.GetAsync(url);
                if (response.IsSuccessStatusCode)
                {
                    var content = await response.Content.ReadAsByteArrayAsync();
                    await File.WriteAllBytesAsync(filePath, content);
                    return filePath;
                }

                return null;
            }
            catch (Exception ex)
            {
                ex.WriteToDebug(nameof(DownloadFile));
                return null;
            }
        }
    }
}