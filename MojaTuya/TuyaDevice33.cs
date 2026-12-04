using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.IO;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace MojaTuya
{
	public class TuyaDevice33 : IDisposable
	{
		private readonly SemaphoreSlim _sendLock = new SemaphoreSlim(1, 1);
		public event Action<string> DpsReceived;
		private readonly string _ipAddress;
		private readonly int _port;
		private readonly string _deviceId;
		private readonly byte[] _localKey;

		private TcpClient _tcpClient;
		private NetworkStream _stream;

		private uint _sequence = 1;

        private CancellationTokenSource _communicationCts;
        private Task _receiveTask;
        private Task _heartbeatTask;

        public bool IsCommunicationRunning => _receiveTask != null && !_receiveTask.IsCompleted;

        public event Action<Exception> CommunicationError;

        public event Action<string> Log;

		public TuyaDevice33(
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
			{
				throw new ArgumentException(
					"Local Key musi mieć dokładnie 16 bajtów.");
			}
		}

		public async Task ConnectAsync(
			int timeoutMs = 3000)
		{
			Disconnect();

			_tcpClient = new TcpClient();
			_tcpClient.NoDelay = true;

			try
			{
				Log?.Invoke(
					$"Łączenie z {_ipAddress}:{_port}");

				await WaitWithTimeoutAsync(
					_tcpClient.ConnectAsync(
						_ipAddress, _port),
					timeoutMs);

				_stream = _tcpClient.GetStream();

				_sequence = 1;

				Log?.Invoke("Połączenie TCP nawiązane.");
			}
			catch
			{
				Disconnect();
				throw;
			}
		}

		public async Task<string> GetDpsAsync(
			int timeoutMs = 5000)
		{
			if (_stream == null)
			{
				throw new InvalidOperationException(
					"Brak połączenia z urządzeniem.");
			}

			var request = new JObject
			{
				["gwId"] = _deviceId,
				["devId"] = _deviceId,
				["uid"] = _deviceId,
				["t"] = DateTimeOffset.UtcNow
					.ToUnixTimeSeconds().ToString()
			};

			string json = request.ToString(
				Formatting.None);

			Log?.Invoke($"TX JSON: {json}");

			byte[] data = Encoding.UTF8.GetBytes(json);

			byte[] encrypted = TuyaCrypto.EncryptEcb(
				_localKey, data);

			await SendPacketAsync(
				0x0A, encrypted, timeoutMs);

			TuyaPacket33 response =
				await ReceivePacketAsync(timeoutMs);

			return DecodeResponse(response);
		}

		private string DecodeResponse(
			TuyaPacket33 packet)
		{
			byte[] payload = packet.Payload;

			Log?.Invoke(
				$"RX Payload HEX: " +
				BitConverter.ToString(payload));

			if (payload.Length < 4)
			{
				throw new InvalidDataException(
					"Odpowiedź nie zawiera Return Code.");
			}

			uint returnCode = TuyaPacket33.ReadUInt32(
				payload, 0);

			Log?.Invoke(
				$"Return Code: {returnCode}");

			if (returnCode != 0)
			{
				throw new InvalidDataException(
					$"Urządzenie zwróciło błąd: {returnCode}");
			}

			int offset = 4;

			// Opcjonalny nagłówek wersji 3.3
			// 3 bajty wersji + 12 bajtów dodatkowych.

			if (payload.Length >= offset + 15 &&
				payload[offset] == (byte)'3' &&
				payload[offset + 1] == (byte)'.' &&
				payload[offset + 2] == (byte)'3')
			{
				offset += 15;

				Log?.Invoke(
					"Wykryto nagłówek wersji 3.3.");
			}

			int dataLength = payload.Length - offset;

			if (dataLength == 0)
				return string.Empty;

			byte[] data = new byte[dataLength];

			Buffer.BlockCopy(
				payload, offset,
				data, 0,
				dataLength);

			string result;

			// Niektóre odpowiedzi mogą być nieszyfrowane.

			if (data[0] == (byte)'{')
			{
				result = Encoding.UTF8.GetString(data);
			}
			else
			{
				byte[] decrypted =
					TuyaCrypto.DecryptEcb(
						_localKey, data);

				Log?.Invoke(
					$"RX Decrypted HEX: " +
					BitConverter.ToString(decrypted));

				result = Encoding.UTF8.GetString(
					decrypted);
			}

			Log?.Invoke($"RX JSON: {result}");

			return result;
		}

		private async Task SendPacketAsync(uint command, byte[] payload, int timeoutMs)
		{
			await _sendLock.WaitAsync();

			try
			{
				NetworkStream stream = _stream;

				if (stream == null)
					throw new InvalidOperationException("Brak aktywnego połączenia TCP.");

				uint sequence = _sequence++;

				byte[] packet = TuyaPacket33.Build(sequence, command, payload);

				Log?.Invoke($"TX CMD: 0x{command:X2}, SEQ: {sequence}, LEN: {packet.Length}");
				Log?.Invoke($"TX HEX: {BitConverter.ToString(packet)}");

				await WaitWithTimeoutAsync(stream.WriteAsync(packet, 0, packet.Length), timeoutMs);
			}
			finally
			{
				_sendLock.Release();
			}
		}

		private async Task<TuyaPacket33> ReceivePacketAsync(
			int timeoutMs)
		{
			Task<TuyaPacket33> readTask =
				TuyaPacket33.ReadAsync(_stream);

			await WaitWithTimeoutAsync(
				readTask, timeoutMs);

			TuyaPacket33 packet = await readTask;

			Log?.Invoke(
				$"RX CMD: 0x{packet.Command:X2}, " +
				$"SEQ: {packet.Sequence}, " +
				$"LEN: {packet.Payload.Length}");

			return packet;
		}

		private async Task WaitWithTimeoutAsync(
			Task task,
			int timeoutMs)
		{
			Task completed = await Task.WhenAny(
				task,
				Task.Delay(timeoutMs));

			if (completed != task)
			{
				Disconnect();

				_ = task.ContinueWith(
					t =>
					{
						var ignored = t.Exception;
					},
					TaskContinuationOptions.OnlyOnFaulted);

				throw new TimeoutException(
					$"Przekroczono czas oczekiwania " +
					$"{timeoutMs} ms.");
			}

			await task;
		}

		public async Task SetDpsAsync(int dpsId, JToken value, int timeoutMs = 5000)
		{
			if (_stream == null)
				throw new InvalidOperationException("Brak aktywnego połączenia TCP.");

			JObject request = new JObject
			{
				["devId"] = _deviceId,
				["uid"] = _deviceId,
				["t"] = DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString(),
				["dps"] = new JObject
				{
					[dpsId.ToString()] = value
				}
			};

			string json = request.ToString(Formatting.None);

			Log?.Invoke($"TX Set DPS {dpsId}: {json}");

			byte[] data = Encoding.UTF8.GetBytes(json);
			byte[] encrypted = TuyaCrypto.EncryptEcb(_localKey, data);

			byte[] payload = new byte[15 + encrypted.Length];

			payload[0] = (byte)'3';
			payload[1] = (byte)'.';
			payload[2] = (byte)'3';

			Buffer.BlockCopy(encrypted, 0, payload, 15, encrypted.Length);

			await SendPacketAsync(0x07, payload, timeoutMs);
		}

		public async Task<uint> RequestParametersAsync(int timeoutMs = 5000)
		{
			byte[] data = new byte[244];

			byte[] random = TuyaCrypto.RandomBytes(3);

			data[0] = 0x01;
			data[1] = random[0];
			data[2] = random[1];
			data[3] = random[2];

			data[4] = 0x03;
			data[5] = 0x04;

			uint transactionId = TuyaPacket33.ReadUInt32(data, 0);

			string base64 = Convert.ToBase64String(data);

			Log?.Invoke($"Żądanie odczytu parametrów DPS 140");
			Log?.Invoke($"Transaction ID: 0x{transactionId:X8}");
			Log?.Invoke($"Request HEX: {BitConverter.ToString(data)}");
			Log?.Invoke($"Request Base64: {base64}");

			await SetDpsAsync(140, new JValue(base64), timeoutMs);

			return transactionId;
		}

		public void Disconnect()
		{
			try
			{
				_stream?.Dispose();
			}
			catch
			{
			}

			try
			{
				_tcpClient?.Close();
			}
			catch
			{
			}

			_stream = null;
			_tcpClient = null;
		}

		public void Dispose()
		{
			Disconnect();
		}

		private async Task HeartbeatLoopAsync(CancellationToken cancellationToken)
		{
			while (!cancellationToken.IsCancellationRequested)
			{
				await Task.Delay(10000, cancellationToken);

				if (cancellationToken.IsCancellationRequested || _stream == null)
					return;

				await SendHeartbeatAsync();
			}
		}

		public async Task<string> RequestDpsAsync(int[] dpsIds, int timeoutMs = 5000)
		{
			if (_stream == null)
				throw new InvalidOperationException("Brak połączenia z urządzeniem.");

			JObject collectedDps = new JObject();
			var stopwatch = System.Diagnostics.Stopwatch.StartNew();
			int packetCount = 0;

			using (var heartbeatCts = new CancellationTokenSource())
			{
				Task heartbeatTask = HeartbeatLoopAsync(heartbeatCts.Token);

				try
				{
                    //uint transactionId = await RequestParametersAsync();
                    uint transactionId = await RequestSystemStatusAsync();

                    Log?.Invoke($"Oczekiwanie na odpowiedź transakcji 0x{transactionId:X8}");

					while (stopwatch.ElapsedMilliseconds < timeoutMs)
					{
						int remainingTime = timeoutMs - (int)stopwatch.ElapsedMilliseconds;

						if (remainingTime <= 0)
							break;

						TuyaPacket33 response;

						try
						{
							response = await ReceivePacketAsync(remainingTime);
						}
						catch (TimeoutException)
						{
							Log?.Invoke("Zakończono oczekiwanie na dane.");
							break;
						}

						packetCount++;

						if (response.Command == 0x09)
						{
							Log?.Invoke("Odebrano odpowiedź HEARTBEAT.");
							continue;
						}

						// Tutaj znajduje się właściwe miejsce.
						if (response.Command == 0x07)
						{
							Log?.Invoke("Odebrano odpowiedź na polecenie CONTROL.");
						}

						string responseJson = DecodeResponse(response);

						if (string.IsNullOrWhiteSpace(responseJson))
							continue;

						JObject root = JObject.Parse(responseJson);
						JObject dps = root["dps"] as JObject;

						if (dps == null)
							continue;

						DpsReceived?.Invoke(responseJson);

						foreach (JProperty property in dps.Properties())
						{
							collectedDps[property.Name] = property.Value.DeepClone();
							Log?.Invoke($"Odebrano DPS {property.Name}");
						}
					}
				}
				finally
				{
					heartbeatCts.Cancel();

					try
					{
						await heartbeatTask;
					}
					catch (OperationCanceledException)
					{
						// Prawidłowe zakończenie zadania heartbeat.
					}
					catch (Exception ex)
					{
						Log?.Invoke($"Błąd HEARTBEAT: {ex.Message}");
					}
				}
			}

			Log?.Invoke($"Odebrano ramek: {packetCount}");
			Log?.Invoke($"Odebrano DPS: {collectedDps.Count}");

			return new JObject { ["dps"] = collectedDps }.ToString(Formatting.None);
		}

		public async Task SendHeartbeatAsync(int timeoutMs = 3000)
		{
			await SendPacketAsync(0x09, new byte[0], timeoutMs);
		}

		public async Task RefreshDpsAsync(int[] dpsIds, int timeoutMs = 5000)
		{
			if (_stream == null)
				throw new InvalidOperationException("Brak aktywnego połączenia TCP.");

			JObject request = new JObject
			{
				["dpId"] = new JArray(dpsIds)
			};

			string json = request.ToString(Newtonsoft.Json.Formatting.None);

			Log?.Invoke($"TX Refresh DPS: {json}");

			byte[] payload = Encoding.UTF8.GetBytes(json);
			byte[] encrypted = TuyaCrypto.EncryptEcb(_localKey, payload);

			await SendPacketAsync(0x12, encrypted, timeoutMs);
		}

        public async Task<uint> RequestSystemStatusAsync(int timeoutMs = 5000)
        {
            byte[] data = new byte[244];
            byte[] random = TuyaCrypto.RandomBytes(3);

            data[0] = 0x02;
            data[1] = random[0];
            data[2] = random[1];
            data[3] = random[2];

            data[4] = 0x08;

            uint transactionId = TuyaPacket33.ReadUInt32(data, 0);
            string base64 = Convert.ToBase64String(data);

            Log?.Invoke($"Request system status, Transaction ID: {transactionId:X8}");
            Log?.Invoke($"DPS 137 RAW: {BitConverter.ToString(data)}");

            await SetDpsAsync(137, new JValue(base64), timeoutMs);

            return transactionId;
        }

        public async Task<uint> RequestModuleStatusAsync(int timeoutMs = 5000)
        {
            byte[] data = new byte[244];
            byte[] random = TuyaCrypto.RandomBytes(3);

            data[0] = 0x02;
            data[1] = random[0];
            data[2] = random[1];
            data[3] = random[2];
            data[4] = 0x05;

            uint transactionId = TuyaPacket33.ReadUInt32(data, 0);
            string base64 = Convert.ToBase64String(data);

            Log?.Invoke($"Request module status, Transaction ID: {transactionId:X8}");
            Log?.Invoke($"DPS 117 RAW: {BitConverter.ToString(data)}");

            await SetDpsAsync(117, new JValue(base64), timeoutMs);

            return transactionId;
        }

        public async Task<uint> RequestParameterDefinitionsAsync(int timeoutMs = 5000)
        {
            byte[] data = new byte[244];
            byte[] random = TuyaCrypto.RandomBytes(3);

            data[0] = 0x01;

            Buffer.BlockCopy(random, 0, data, 1, 3);

            uint transactionId = TuyaPacket33.ReadUInt32(data, 0);

            Log?.Invoke($"Request parameter definitions, Transaction ID: {transactionId:X8}");

            data[4] = 0x01;

            Log?.Invoke($"DPS 140 RAW: {BitConverter.ToString(data)}");

            await SetDpsAsync(140, new JValue(Convert.ToBase64String(data)), timeoutMs);

            await Task.Delay(1000);

            data[4] = 0x02;

            Log?.Invoke($"DPS 140 RAW: {BitConverter.ToString(data)}");

            await SetDpsAsync(140, new JValue(Convert.ToBase64String(data)), timeoutMs);

            return transactionId;
        }

        private async Task ReceiveLoopAsync(CancellationToken cancellationToken)
        {
            try
            {
                while (!cancellationToken.IsCancellationRequested)
                {
                    TuyaPacket33 response = await ReceivePacketAsync(30000).ConfigureAwait(false);

                    if (response.Command == 0x09)
                    {
                        Log?.Invoke("Odebrano odpowiedź HEARTBEAT.");
                        continue;
                    }

                    if (response.Command == 0x07)
                    {
                        Log?.Invoke("Odebrano odpowiedź CONTROL.");
                    }

                    string json = DecodeResponse(response);

                    if (string.IsNullOrWhiteSpace(json))
                        continue;

                    DpsReceived?.Invoke(json);
                }
            }
            catch (Exception ex)
            {
                if (!cancellationToken.IsCancellationRequested)
                {
                    Log?.Invoke($"ReceiveLoop error: {ex.Message}");
                    CommunicationError?.Invoke(ex);
                    _communicationCts?.Cancel();
                }
            }
            finally
            {
                Log?.Invoke("Zakończono ReceiveLoop.");
            }
        }

        public void StartCommunication()
        {
            if (_stream == null)
                throw new InvalidOperationException("Brak połączenia TCP.");

            if (_communicationCts != null)
                throw new InvalidOperationException("Komunikacja została już uruchomiona.");

            _communicationCts = new CancellationTokenSource();

            CancellationToken token = _communicationCts.Token;

            _receiveTask = Task.Run(() => ReceiveLoopAsync(token));
            _heartbeatTask = Task.Run(() => HeartbeatLoopAsync(token));

            Log?.Invoke("Uruchomiono komunikację z pompą ciepła.");
        }

        public async Task StopCommunicationAsync()
        {
            CancellationTokenSource cts = _communicationCts;

            if (cts == null)
                return;

            cts.Cancel();

            Disconnect();

            try
            {
                if (_receiveTask != null)
                    await _receiveTask.ConfigureAwait(false);

                if (_heartbeatTask != null)
                    await _heartbeatTask.ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception ex)
            {
                Log?.Invoke($"StopCommunication error: {ex.Message}");
            }
            finally
            {
                _receiveTask = null;
                _heartbeatTask = null;
                _communicationCts = null;

                cts.Dispose();
            }

            Log?.Invoke("Komunikacja została zatrzymana.");
        }

        public async Task<uint> RequestParameterGroupAsync(int groupIndex, bool valuesOnly = false, int timeoutMs = 5000)
        {
            if (groupIndex < 0 || groupIndex > 14)
                throw new ArgumentOutOfRangeException(nameof(groupIndex));

            byte[] data = new byte[244];
            byte[] random = TuyaCrypto.RandomBytes(3);

            data[0] = 0x01;

            Buffer.BlockCopy(random, 0, data, 1, 3);

            data[4] = 0x03;
            data[5] = valuesOnly ? (byte)0x04 : (byte)0x00;
            data[7] = (byte)groupIndex;

            uint transactionId = TuyaPacket33.ReadUInt32(data, 0);

            Log?.Invoke($"Request parameter group {groupIndex + 1:D2}, Transaction ID: {transactionId:X8}, ValuesOnly: {valuesOnly}");
            Log?.Invoke($"DPS 140 RAW: {BitConverter.ToString(data)}");

            await SetDpsAsync(140, new JValue(Convert.ToBase64String(data)), timeoutMs);

            return transactionId;
        }
    }

	
	}