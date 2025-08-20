using MonoTorrent.Client;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AutoTorrentsDownloader.Helpers
{
    internal class TorrentConnectionsTypeCounter
    {
        private int countV4 = 0;
        private int countV6 = 0;
        public string Display => IsCountActive ? $"({countV4} v4, {countV6} v6)" : string.Empty;

        private readonly HashSet<string> activePeers = new HashSet<string>();

        bool IsCountActive = false;
        public void ActivateCount()
        {
            IsCountActive = true;
        }

        public void AddConnectionTypeCount(TorrentManager manager)
        {
            if (!IsCountActive)
            {
                return;
            }
            manager.PeerConnected += (o1, e1) =>
            {
                string peerAddress = e1.Peer.Uri.ToString();

                lock (activePeers)
                {
                    if (!activePeers.Contains(peerAddress))
                    {
                        activePeers.Add(peerAddress);

                        if (e1.Peer.Uri.HostNameType == UriHostNameType.IPv4)
                        {
                            countV4++;
                        }
                        else if (e1.Peer.Uri.HostNameType == UriHostNameType.IPv6)
                        {
                            countV6++;
                        }
                    }
                }
            };

            manager.PeerDisconnected += (o1, e1) =>
            {
                string peerAddress = e1.Peer.Uri.ToString();

                lock (activePeers)
                {
                    if (activePeers.Contains(peerAddress))
                    {
                        activePeers.Remove(peerAddress);

                        if (e1.Peer.Uri.HostNameType == UriHostNameType.IPv4 && countV4 > 0)
                        {
                            countV4--;
                        }
                        else if (e1.Peer.Uri.HostNameType == UriHostNameType.IPv6 && countV6 > 0)
                        {
                            countV6--;
                        }
                    }
                }
            };
        }
    }
}
