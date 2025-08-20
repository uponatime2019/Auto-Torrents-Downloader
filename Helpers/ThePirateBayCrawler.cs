using Newtonsoft.Json;
using System.Collections.Generic;
using System.Net;

namespace AutoTorrentsDownloader.Helpers
{
    public static class ThePirateBayCrawler
    {
        private static readonly Dictionary<string, (DateTime cachedAt, List<TorrentSearchInfo> data)> _cache
        = new Dictionary<string, (DateTime, List<TorrentSearchInfo>)>();

        public static async Task<List<TorrentSearchInfo>> SearchTorrentsJson(string keyword, bool isCategory = false)
        {
            var cacheKey = $"{keyword}_{isCategory}";

            // Check if we have cached data that's less than 60 minutes old
            if (_cache.ContainsKey(cacheKey))
            {
                var cached = _cache[cacheKey];
                if (DateTime.Now - cached.cachedAt < TimeSpan.FromMinutes(60))
                {
                    return cached.data;
                }
            }

            // Fetch fresh data
            var linkSearch = $"https://apibay.org/q.php?q={WebUtility.UrlEncode(keyword)}&cat=";
            if (isCategory)
            {
                linkSearch = $"https://apibay.org/precompiled/data_{keyword.Replace(":", "_")}.json";
            }

            var data = await HttpHelper.GetTextAndDeserialize<List<TPBRoot>>(linkSearch);

            List<TorrentSearchInfo> result;
            if (data.Count == 1)
            {
                result = new List<TorrentSearchInfo>();
            }
            else
            {
                result = data.Select(o => new TorrentSearchInfo
                {
                    Name = o.Name,
                    Link = o.InfoHash,
                    Seed = o.Seeders,
                    Leech = o.Leechers,
                    Size = o.Size.GetLong().GetFileSizeSuffix()
                }).ToList();
            }

            // Cache the result with current timestamp
            _cache[cacheKey] = (DateTime.Now, result);

            return result;
        }

        class TPBRoot
        {
            [JsonProperty("id")]
            public string Id { get; set; }

            [JsonProperty("name")]
            public string Name { get; set; }

            [JsonProperty("info_hash")]
            public string InfoHash { get; set; }

            [JsonProperty("leechers")]
            public string Leechers { get; set; }

            [JsonProperty("seeders")]
            public string Seeders { get; set; }

            [JsonProperty("num_files")]
            public string NumFiles { get; set; }

            [JsonProperty("size")]
            public string Size { get; set; }

            [JsonProperty("username")]
            public string Username { get; set; }

            [JsonProperty("added")]
            public string Added { get; set; }

            [JsonProperty("status")]
            public string Status { get; set; }

            [JsonProperty("category")]
            public string Category { get; set; }

            [JsonProperty("imdb")]
            public string Imdb { get; set; }
        }
    }
}