using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace MojaTuya.Heatmi
{
   

    public class HeatPumpResponseCollector
    {
        private readonly object _sync = new object();

        private readonly Dictionary<uint, Dictionary<byte, Dictionary<byte, HeatPumpResponsePage>>> _transactions = new Dictionary<uint, Dictionary<byte, Dictionary<byte, HeatPumpResponsePage>>>();

        public event Action<HeatPumpResponsePage> PageReceived;
        public event Action<uint, byte> ResponseCompleted;

        public void ProcessDps(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
                return;

            JObject root = JObject.Parse(json);
            JObject dps = root["dps"] as JObject;

            if (dps == null)
                return;

            foreach (JProperty property in dps.Properties())
            {
                if (!int.TryParse(property.Name, out int dpsId))
                    continue;

                if (dpsId < 118 || dpsId > 123)
                    continue;

                if (property.Value.Type != JTokenType.String)
                    continue;

                byte[] data;

                try
                {
                    data = Convert.FromBase64String(property.Value.ToString());
                }
                catch (FormatException)
                {
                    continue;
                }

                ProcessPage(dpsId, data);
            }
        }

        public void ProcessPage(int dpsId, byte[] data)
        {
            if (dpsId < 118 || dpsId > 123)
                return;

            if (data == null || data.Length < 9)
                return;

            uint transactionId = TuyaPacket33.ReadUInt32(data, 0);

            byte totalPages = data[4];
            byte pageIndex = data[5];
            byte responseType = data[6];

            if (totalPages == 0 || pageIndex >= totalPages)
                return;

            HeatPumpResponsePage page = new HeatPumpResponsePage
            {
                DpsId = dpsId,
                TransactionId = transactionId,
                TotalPages = totalPages,
                PageIndex = pageIndex,
                ResponseType = responseType,
                ReadTime = DateTime.Now,
                Data = (byte[])data.Clone()
            };

            bool responseCompleted;

            lock (_sync)
            {
                if (!_transactions.TryGetValue(transactionId, out var responses))
                {
                    responses = new Dictionary<byte, Dictionary<byte, HeatPumpResponsePage>>();
                    _transactions.Add(transactionId, responses);
                }

                if (!responses.TryGetValue(responseType, out var pages))
                {
                    pages = new Dictionary<byte, HeatPumpResponsePage>();
                    responses.Add(responseType, pages);
                }

                bool wasCompleted = IsComplete(pages);

                pages[pageIndex] = page;

                responseCompleted = !wasCompleted && IsComplete(pages);
            }

            PageReceived?.Invoke(page);

            if (responseCompleted)
                ResponseCompleted?.Invoke(transactionId, responseType);
        }

        private bool IsComplete(Dictionary<byte, HeatPumpResponsePage> pages)
        {
            if (pages.Count == 0)
                return false;

            int totalPages = pages.Values.First().TotalPages;

            if (pages.Count != totalPages)
                return false;

            for (int i = 0; i < totalPages; i++)
            {
                if (!pages.TryGetValue((byte)i, out var page))
                    return false;

                if (page.TotalPages != totalPages)
                    return false;
            }

            return true;
        }

        public bool IsResponseComplete(uint transactionId, byte responseType)
        {
            lock (_sync)
            {
                if (!_transactions.TryGetValue(transactionId, out var responses))
                    return false;

                if (!responses.TryGetValue(responseType, out var pages))
                    return false;

                return IsComplete(pages);
            }
        }

        public List<HeatPumpResponsePage> GetPages(uint transactionId, byte responseType)
        {
            lock (_sync)
            {
                if (!_transactions.TryGetValue(transactionId, out var responses))
                    return new List<HeatPumpResponsePage>();

                if (!responses.TryGetValue(responseType, out var pages))
                    return new List<HeatPumpResponsePage>();

                return pages.Values.OrderBy(x => x.PageIndex).ToList();
            }
        }

        public void RemoveTransaction(uint transactionId)
        {
            lock (_sync)
            {
                _transactions.Remove(transactionId);
            }
        }

        public void Clear()
        {
            lock (_sync)
            {
                _transactions.Clear();
            }
        }

        public bool AreResponsesComplete(uint transactionId, byte[] responseTypes)
        {
            lock (_sync)
            {
                if (!_transactions.TryGetValue(transactionId, out var responses))
                    return false;

                foreach (byte responseType in responseTypes)
                {
                    if (!responses.TryGetValue(responseType, out var pages))
                        return false;

                    if (!IsComplete(pages))
                        return false;
                }

                return true;
            }
        }

        public async Task WaitForResponsesAsync(uint transactionId, byte[] responseTypes, int timeoutMs = 15000, CancellationToken cancellationToken = default)
        {
            if (responseTypes == null || responseTypes.Length == 0)
                throw new ArgumentException("Nie określono typów odpowiedzi.", nameof(responseTypes));

            var completion = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);

            void OnResponseCompleted(uint receivedTransactionId, byte responseType)
            {
                if (receivedTransactionId != transactionId)
                    return;

                if (AreResponsesComplete(transactionId, responseTypes))
                    completion.TrySetResult(true);
            }

            ResponseCompleted += OnResponseCompleted;

            try
            {
                if (AreResponsesComplete(transactionId, responseTypes))
                    return;

                using (var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken))
                {
                    Task timeoutTask = Task.Delay(timeoutMs, timeoutCts.Token);
                    Task completedTask = await Task.WhenAny(completion.Task, timeoutTask);

                    if (completedTask == completion.Task)
                    {
                        timeoutCts.Cancel();
                        await completion.Task;
                        return;
                    }

                    cancellationToken.ThrowIfCancellationRequested();

                    string missingTypes = string.Join(", ", responseTypes.Where(x => !IsResponseComplete(transactionId, x)).Select(x => $"0x{x:X2}"));

                    throw new TimeoutException($"Transaction {transactionId:X8}: brak odpowiedzi typu {missingTypes}.");
                }
            }
            finally
            {
                ResponseCompleted -= OnResponseCompleted;
            }
        }
    }
}
