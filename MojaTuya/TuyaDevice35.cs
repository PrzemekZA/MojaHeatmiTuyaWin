using System;
using System.IO;
using System.Net.Sockets;
using System.Threading.Tasks;
using System.Text;

namespace MojaTuya
{
    public class TuyaDevice35 : IDisposable
    {
        private readonly string _ipAddress;
        private readonly int _port;
        private readonly string _deviceId;
        private readonly byte[] _localKey;

        private TcpClient _tcpClient;
        private NetworkStream _stream;

        private byte[] _sessionKey;
        private uint _sequence = 1;

        public event Action<string> Log;

        public bool IsSessionEstablished
        {
            get { return _sessionKey != null; }
        }

        public TuyaDevice35(
            string ipAddress,
            string deviceId,
            string localKey,
            int port = 6668)
        {
            _ipAddress = ipAddress;
            _deviceId = deviceId;
            _port = port;

            _localKey = Encoding.UTF8.GetBytes(localKey);

            if (_localKey.Length != 16)
                throw new ArgumentException(
                    "Local Key musi mieć 16 bajtów.");
        }

        public async Task ConnectAsync(int timeoutMs = 3000)
        {
            Disconnect();

            _tcpClient = new TcpClient();
            _tcpClient.NoDelay = true;

            try
            {
                WriteLog("Łączenie TCP...");

                Task connectTask = _tcpClient.ConnectAsync(
                    _ipAddress, _port);

                Task completedTask = await Task.WhenAny(
                    connectTask,
                    Task.Delay(timeoutMs));

                if (completedTask != connectTask)
                    throw new TimeoutException(
                        "Przekroczono czas połączenia TCP.");

                await connectTask;

                _stream = _tcpClient.GetStream();
                _sequence = 1;

                WriteLog("Połączenie TCP nawiązane.");
            }
            catch
            {
                Disconnect();
                throw;
            }
        }

        public async Task NegotiateSessionAsync(
            int timeoutMs = 5000)
        {
            if (_stream == null)
                throw new InvalidOperationException(
                    "Brak połączenia TCP.");

            _sessionKey = null;

            try
            {
                // 1. Generowanie lokalnego nonce
                byte[] localNonce =
                    TuyaCrypto.RandomBytes(16);

                WriteLog("Rozpoczęcie negocjacji sesji.");

                // 2. Wysłanie polecenia 0x03
                await SendPacketAsync(
                    0x03,
                    localNonce,
                    _localKey,
                    timeoutMs);

                // 3. Oczekiwanie na odpowiedź 0x04
                TuyaPacket35 response =
                    await ReceivePacketAsync(
                        _localKey,
                        timeoutMs);

                if (response.Command != 0x04)
                {
                    throw new InvalidDataException(
                        $"Oczekiwano 0x04, " +
                        $"otrzymano 0x{response.Command:X2}.");
                }

                byte[] payload = response.Payload;

                WriteLog(
                    $"Długość odpowiedzi: {payload.Length} B");

                // Odpowiedź może zawierać 4-bajtowy
                // kod zwrotny przed właściwymi danymi.
                int offset;

                if (payload.Length == 52)
                {
                    uint returnCode =
                        TuyaPacket35.ReadUInt32(payload, 0);

                    if (returnCode != 0)
                    {
                        throw new InvalidDataException(
                            $"Kod odpowiedzi: {returnCode}");
                    }

                    offset = 4;
                }
                else if (payload.Length == 48)
                {
                    offset = 0;
                }
                else
                {
                    throw new InvalidDataException(
                        "Nieprawidłowa długość " +
                        "odpowiedzi negocjacji.");
                }

                // 4. Pobranie remoteNonce
                byte[] remoteNonce = new byte[16];

                Buffer.BlockCopy(
                    payload, offset,
                    remoteNonce, 0, 16);

                // Pobranie HMAC z odpowiedzi
                byte[] receivedHmac = new byte[32];

                Buffer.BlockCopy(
                    payload, offset + 16,
                    receivedHmac, 0, 32);

                // Weryfikacja HMAC lokalnego nonce
                byte[] expectedHmac =
                    TuyaCrypto.HmacSha256(
                        _localKey,
                        localNonce);

                if (!BytesEqual(
                    receivedHmac, expectedHmac))
                {
                    throw new InvalidDataException(
                        "Weryfikacja HMAC nie powiodła się.");
                }

                WriteLog("HMAC zweryfikowany prawidłowo.");

                // 5. Zakończenie negocjacji
                byte[] finishHmac =
                    TuyaCrypto.HmacSha256(
                        _localKey,
                        remoteNonce);

                await SendPacketAsync(
                    0x05,
                    finishHmac,
                    _localKey,
                    timeoutMs);

                // 6. Wyznaczenie klucza sesji
                byte[] sessionMaterial =
                    TuyaCrypto.Xor(
                        localNonce,
                        remoteNonce);

                byte[] nonce = new byte[12];

                Buffer.BlockCopy(
                    localNonce, 0,
                    nonce, 0, 12);

                byte[] encrypted =
                    TuyaCrypto.EncryptGcm(
                        _localKey,
                        nonce,
                        sessionMaterial);

                // EncryptGcm zwraca ciphertext + GCM Tag.
                // Klucz sesji to pierwsze 16 bajtów.
                _sessionKey = new byte[16];

                Buffer.BlockCopy(
                    encrypted, 0,
                    _sessionKey, 0, 16);

                WriteLog("Klucz sesji został wyznaczony.");
            }
            catch
            {
                Disconnect();
                throw;
            }
        }

        private async Task SendPacketAsync(
            uint command,
            byte[] payload,
            byte[] key,
            int timeoutMs)
        {
            byte[] packet = TuyaPacket35.Build(
                _sequence++,
                command,
                payload,
                key);

            WriteLog(
                $"TX: 0x{command:X2}, {packet.Length} B");

            Task writeTask = _stream.WriteAsync(
                packet, 0, packet.Length);

            await WaitWithTimeoutAsync(
                writeTask,
                timeoutMs,
                "Timeout wysyłania danych.");
        }

        private async Task<TuyaPacket35> ReceivePacketAsync(
            byte[] key,
            int timeoutMs)
        {
            Task<TuyaPacket35> readTask =
                TuyaPacket35.ReadAsync(_stream, key);

            await WaitWithTimeoutAsync(
                readTask,
                timeoutMs,
                "Timeout odbierania danych.");

            TuyaPacket35 packet = await readTask;

            WriteLog(
                $"RX: 0x{packet.Command:X2}, " +
                $"Payload: {packet.Payload.Length} B");

            return packet;
        }

        private async Task WaitWithTimeoutAsync(
            Task task,
            int timeoutMs,
            string errorMessage)
        {
            Task completedTask = await Task.WhenAny(
                task,
                Task.Delay(timeoutMs));

            if (completedTask != task)
            {
                Disconnect();

                // Obserwacja ewentualnego wyjątku
                // przerwanej operacji sieciowej.
                _ = task.ContinueWith(
                    t => { var ignored = t.Exception; },
                    TaskContinuationOptions.OnlyOnFaulted);

                throw new TimeoutException(errorMessage);
            }

            await task;
        }

        private static bool BytesEqual(
            byte[] first,
            byte[] second)
        {
            if (first.Length != second.Length)
                return false;

            int difference = 0;

            for (int i = 0; i < first.Length; i++)
            {
                difference |= first[i] ^ second[i];
            }

            return difference == 0;
        }

        private void WriteLog(string message)
        {
            Log?.Invoke(message);
        }

        public void Disconnect()
        {
            _stream?.Dispose();
            _tcpClient?.Close();

            _stream = null;
            _tcpClient = null;

            if (_sessionKey != null)
            {
                Array.Clear(
                    _sessionKey, 0,
                    _sessionKey.Length);

                _sessionKey = null;
            }
        }

        public async Task<string> GetDpsAsync(
    int timeoutMs = 5000)
        {
            if (_stream == null)
                throw new InvalidOperationException(
                    "Brak połączenia TCP.");

            if (_sessionKey == null)
                throw new InvalidOperationException(
                    "Nie wynegocjowano klucza sesji.");

            try
            {
                WriteLog("Pobieranie parametrów DPS...");

                string json = "{}";

                byte[] requestPayload =
                    Encoding.UTF8.GetBytes(json);

                WriteLog($"DPS TX JSON: {json}");

                await SendPacketAsync(
                    0x10,
                    requestPayload,
                    _sessionKey,
                    timeoutMs);

                TuyaPacket35 response =
                    await ReceivePacketAsync(
                        _sessionKey,
                        timeoutMs);

                byte[] payload = response.Payload;

                WriteLog(
                    $"DPS RX: 0x{response.Command:X2}");

                WriteLog(
                    $"DPS HEX: {BitConverter.ToString(payload)}");

                string text = Encoding.UTF8.GetString(payload);

                // Usunięcie znaków sterujących z odpowiedzi.
                var cleanText = new StringBuilder();

                foreach (char c in text)
                {
                    if (!char.IsControl(c))
                        cleanText.Append(c);
                }

                text = cleanText.ToString();

                WriteLog($"DPS RX TEXT: {text}");

                int jsonStart = text.IndexOf('{');

                if (jsonStart >= 0)
                {
                    text = text.Substring(jsonStart);
                }

                return text;
            }
            catch
            {
                Disconnect();
                throw;
            }
        }

        public void Dispose()
        {
            Disconnect();
        }

    }
}