using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AutoTorrentsDownloader
{
    public enum TorrentPolicy
    {
        Everything,
        NoMovieTv,
        OnlyMovieTv,
    }


    public enum IpPolicy
    {
        Both46,
        V4Only,
        V6Only,
    }
}
