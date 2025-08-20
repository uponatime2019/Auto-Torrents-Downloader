# AutoTorrentsDownloader

A .NET 8 console application for automated torrent downloading and management with intelligent filtering, speed control, and optional Telegram notifications.

## Features

- **Automated Torrent Discovery**: Searches and downloads torrents from The Pirate Bay API
- **Smart Filtering**: 
  - Size-based filtering (configurable min/max torrent sizes)
  - Keyword exclusion
  - Movie/TV content filtering options
  - Seeder/leecher ratio filtering
- **Speed Management**: 
  - Configurable download/upload speed limits
  - Automatic speed adjustments based on profiles
  - Connection and file handle limits
- **Storage Management**:
  - Automatic disk space monitoring
  - Configurable storage limits
  - Old torrent cleanup
- **Telegram Integration**: Optional bot notifications for status updates
- **Cross-Platform**: Runs on Windows and Linux
- **Profile System**: Multiple configuration profiles for different scenarios

## Requirements

- .NET 8.0 Runtime
- Network access for torrent downloading
- Optional: Telegram Bot Token for notifications

## Installation

### Windows
1. Download and install [.NET 8.0 Runtime](https://dotnet.microsoft.com/download/dotnet/8.0)
2. Clone or download this repository
3. Build the project:
   ```bash
   dotnet build -c Release
   ```

### Linux
1. Install .NET 8.0:
   ```bash
   wget https://packages.microsoft.com/config/ubuntu/20.04/packages-microsoft-prod.deb -O packages-microsoft-prod.deb
   dpkg -i packages-microsoft-prod.deb
   rm packages-microsoft-prod.deb
   apt-get update && apt-get install -y dotnet-sdk-8.0
   ```

2. Build and run:
   ```bash
   dotnet build -c Release
   dotnet run
   ```

## Configuration

The application uses a `settings.json` file for configuration. Key settings include:

### Basic Settings
- `MaxDiskSize_GB`: Maximum disk space to use (auto-detected if not set)
- `MaxTorrentSize_GB`: Maximum size per torrent (default: 5.0 GB)
- `MinTorrentSize_GB`: Minimum size per torrent (default: 0.25 GB)
- `MaxTorrentsDownloading`: Maximum concurrent downloads (default: 20)

### Speed Control
- `DownloadSpeedLimit_MB`: Download speed limit in MB/s (0 = unlimited)
- `UploadSpeedLimit_MB`: Upload speed limit in MB/s (0 = unlimited)

### Filtering
- `TorrentPolicy`: Content filtering (NoMovieTv, All, etc.)
- `ExcludeKeywords`: Semicolon-separated keywords to exclude
- `Torrent_TotalLeechSeed`: Minimum total seeders+leechers
- `Torrent_RatioLeechSeed`: Minimum seeder/leecher ratio

### Telegram (Optional)
- `TeleBotToken`: Your Telegram bot token
- `TeleChatId`: Your Telegram chat ID for notifications

### Example Configuration
```json
{
  "MaxDiskSize_GB": 50.0,
  "MaxTorrentSize_GB": 5.0,
  "MinTorrentSize_GB": 0.25,
  "DownloadSpeedLimit_MB": 10.0,
  "UploadSpeedLimit_MB": 5.0,
  "MaxTorrentsDownloading": 15,
  "TorrentPolicy": 1,
  "ExcludeKeywords": "virus;malware;fake",
  "TeleBotToken": "YOUR_BOT_TOKEN",
  "TeleChatId": 0
}
```

## Usage

1. Configure your `settings.json` file
2. Run the application:
   ```bash
   dotnet AutoTorrentsDownloader.dll
   ```

The application will:
- Start monitoring for new torrents based on your criteria
- Download qualifying torrents automatically
- Manage upload ratios and cleanup old torrents
- Send status updates via Telegram (if configured)

## Linux Service Setup

For running as a systemd service on Linux:

1. Copy the service file:
   ```bash
   cp Config/bot.service /etc/systemd/system/autotorrentsdownloader.service
   ```

2. Update the paths in the service file to match your installation

3. Enable and start the service:
   ```bash
   systemctl enable autotorrentsdownloader
   systemctl start autotorrentsdownloader
   ```

## Dependencies

- **MonoTorrent** (3.0.2): Core torrent functionality
- **Telegram.Bot** (22.6.2): Telegram integration
- **Newtonsoft.Json** (13.0.3): JSON configuration handling
- **Nito.AsyncEx** (5.1.2): Async utilities

## Safety and Legal Notice

This software is intended for downloading legally distributable content only. Users are responsible for ensuring compliance with local laws and respecting copyright. The developers are not responsible for any misuse of this software.

## Contributing

1. Fork the repository
2. Create a feature branch
3. Make your changes
4. Test thoroughly
5. Submit a pull request

## License

This project is open source. Please ensure you comply with all applicable laws when using this software.

## Troubleshooting

### Common Issues

1. **Permission Errors**: Ensure the application has write access to the download directory
2. **Network Issues**: Check firewall settings and port availability
3. **High CPU Usage**: Reduce `MaxTorrentsDownloading` or adjust speed limits
4. **Telegram Not Working**: Verify bot token and chat ID are correct

### Log Files
- `log.txt`: General application logs
- `stat.txt`: Current statistics and status
- `torrents_history.txt`: Download history

For more help, check the log files for detailed error messages.