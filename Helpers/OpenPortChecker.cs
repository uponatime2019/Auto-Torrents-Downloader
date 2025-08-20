using System.Net.Sockets;

namespace AutoTorrentsDownloader.Helpers
{
    public static class OpenPortChecker
    {
        public static bool IsPortOpen(int port, string host = "localhost", int timeoutMilliseconds = 5000)
        {
            try
            {
                using (TcpClient client = new TcpClient())
                {
                    // Task for connecting asynchronously
                    var connectTask = client.ConnectAsync(host, port);
                    // Wait for the task to complete or timeout
                    var completedTask = Task.WhenAny(connectTask, Task.Delay(timeoutMilliseconds)).Result;

                    if (completedTask == connectTask)
                    {
                        // Connection succeeded within the timeout
                        $"Port Open {host}:{port}".WriteToDebug();
                        return true;
                    }
                    else
                    {
                        // Timeout occurred
                        $"Port Timeout {host}:{port}".WriteToDebug();
                        return false;
                    }
                }
            }
            catch (SocketException)
            {
                $"Port Close {host}:{port}".WriteToDebug();
                return false;
            }
        }
    }
}