using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Threading.Tasks;

namespace MojaTuya
{
    public class TuyaDiscoveryService
    {
        private readonly int[] ports = { 6666, 6667, 7000 };

        private readonly List<UdpClient> clients =
            new List<UdpClient>();

        private readonly List<Task> listenerTasks =
            new List<Task>();

        private volatile bool isRunning;

        public bool IsRunning => isRunning;

        public event Action<string> LogReceived;

        public event Action<IPAddress, int, byte[]> PacketReceived;

        public void Start()
        {
            if (isRunning)
                return;

            isRunning = true;

            foreach (int port in ports)
            {
                UdpClient client = null;

                try
                {
                    client = new UdpClient();

                    client.Client.SetSocketOption(
                        SocketOptionLevel.Socket,
                        SocketOptionName.ReuseAddress,
                        true);

                    client.Client.Bind(
                        new IPEndPoint(IPAddress.Any, port));

                    clients.Add(client);

                    LogReceived?.Invoke(
                        $"Listening on UDP port {port}");

                    listenerTasks.Add(
                        ListenAsync(client, port));
                }
                catch (Exception ex)
                {
                    client?.Close();

                    LogReceived?.Invoke(
                        $"UDP {port} error: {ex.Message}");
                }
            }

            if (clients.Count == 0)
                isRunning = false;
        }

        public async Task StopAsync()
        {
            isRunning = false;

            foreach (var client in clients)
                client.Close();

            await Task.WhenAll(listenerTasks);

            clients.Clear();
            listenerTasks.Clear();

            LogReceived?.Invoke("Discovery stopped");
        }

        private async Task ListenAsync(
            UdpClient client, int port)
        {
            try
            {
                while (isRunning)
                {
                    var result = await client
                        .ReceiveAsync()
                        .ConfigureAwait(false);

                    PacketReceived?.Invoke(
                        result.RemoteEndPoint.Address,
                        port,
                        result.Buffer);
                }
            }
            catch (ObjectDisposedException)
                when (!isRunning)
            {
                // Normalne zatrzymanie nasłuchiwania.
            }
            catch (SocketException)
                when (!isRunning)
            {
                // Gniazdo zostało zamknięte.
            }
            catch (Exception ex)
            {
                LogReceived?.Invoke(
                    $"UDP {port} error: {ex.Message}");
            }
            finally
            {
                client.Close();

                LogReceived?.Invoke(
                    $"UDP {port} listener stopped");
            }
        }
    }
}