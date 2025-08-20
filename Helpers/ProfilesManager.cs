using AutoTorrentsDownloader.Helpers;
using System.Text;

namespace AutoTorrentsDownloader
{
    public class ProfilesManager
    {
        static string GetProfilesAsString(string configRaw)
        {
            try
            {
                // Split profiles by double pipe "||"
                var profiles = configRaw.Split("||", StringSplitOptions.RemoveEmptyEntries);

                if (profiles.Length == 0)
                {
                    return "No profiles found.";
                }

                var result = new StringBuilder("Profiles:\n");
                for (int i = 0; i < profiles.Length; i++)
                {
                    var profile = profiles[i];
                    var arr = profile.SplitToList("|");

                    if (arr.Count < 4)
                    {
                        result.AppendLine($"Profile {i + 1}: Invalid format");
                        continue;
                    }

                    var hoursRange = arr[0];
                    var uploadLimitMB = arr[1];
                    var maxOpenFiles = arr[2];
                    var maxConnections = arr[3];

                    result.AppendLine($"Profile {i + 1}:");
                    result.AppendLine($"  Hours Range: {hoursRange}");
                    result.AppendLine($"  Upload Limit (MB): {uploadLimitMB}");
                    result.AppendLine($"  Max Open Files: {maxOpenFiles}");
                    result.AppendLine($"  Max Connections: {maxConnections}");
                }

                return result.ToString();
            }
            catch (Exception ex)
            {
                return $"Error reading profiles: {ex.Message}";
            }
        }

        public static void Start(string configRaw, AtdDownloader downloader)
        {
            try
            {
                // Send the initial profiles list to Telegram
                AtdProgram.SendTele($"[{GeneralHelper.MachineName}]{Environment.NewLine}{GetProfilesAsString(AtdSettings.Data.Profile).TelegramFormat(TelegramTextFormat.BlockCode)}");

                // Run in a loop to continuously check and apply the appropriate profile
                ThreadHelper.RunAfter(60, async () =>
                {
                    try
                    {
                        // Split profiles by double pipe "||"
                        var profiles = configRaw.Split("||", StringSplitOptions.RemoveEmptyEntries);

                        // Parse each profile and find the matching one
                        string selectedProfile = profiles.FirstOrDefault(profile =>
                        {
                            var arr = profile.SplitToList("|");
                            var startHour = arr[0].SplitToList("-").First().GetInt();
                            var endHour = arr[0].SplitToList("-").Last().GetInt();
                            return DateTime.Now.Hour.IsInRange(startHour, endHour);
                        }) ?? profiles.FirstOrDefault() ?? "0-23|0.0|1000|5000"; // Default to the first profile if no match is found

                        // Parse the selected profile
                        var selectedArr = selectedProfile.SplitToList("|");
                        var uploadLimitMB = selectedArr[1].GetDecimal();
                        var maxOpenFiles = selectedArr[2].GetInt();
                        var maxConnections = selectedArr[3].GetInt();

                        // Apply the selected profile if it differs from the current settings
                        if (AtdSettings.Data.UploadSpeedLimit_MB != uploadLimitMB ||
                            AtdSettings.Data.MaximumOpenFiles != maxOpenFiles ||
                            AtdSettings.Data.MaximumConnections != maxConnections)
                        {
                            await downloader.PauseAll();
                            AtdProgram.SendTele($"[{GeneralHelper.MachineName}] Restart Atd with config [Ul {uploadLimitMB} | Of {maxOpenFiles} | Cns {maxConnections}]");
                            AtdSettings.Data.UploadSpeedLimit_MB = uploadLimitMB;
                            AtdSettings.Data.MaximumOpenFiles = maxOpenFiles;
                            AtdSettings.Data.MaximumConnections = maxConnections;
                            AtdSettings.Save();
                            Environment.Exit(0);
                        }
                    }
                    catch (Exception ex)
                    {
                        AtdProgram.SendTele($"[{GeneralHelper.MachineName}] {nameof(ProfilesManager)} {ex.Message}");
                    }
                }, false, true);
            }
            catch (Exception ex)
            {
                AtdProgram.SendTele($"[{GeneralHelper.MachineName}] {nameof(ProfilesManager)} Wrong profile config");
            }
        }
    }
}