using MojaTuya.Heatmi;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;


namespace MojaTuya
{
    public partial class Form1 : Form
    {
        private readonly Dictionary<int, DataGridViewRow> _dpsRows = new Dictionary<int, DataGridViewRow>();
        private readonly TuyaDiscoveryService discoveryService =            new TuyaDiscoveryService();

        private HeatmiDictionaryStorage _heatmiDictionaryStorage;

        private TuyaDeviceSettingsStorage _deviceSettingsStorage;

        private readonly Dictionary<string, DataGridViewRow> _heatPumpRows = new Dictionary<string, DataGridViewRow>();

        private DpsMonitorForm _dpsMonitorForm;

        private HeatPumpParametersForm _heatPumpParametersForm;

        private TuyaDevice33 _heatPumpDevice;

        private readonly HeatPumpResponseCollector _responseCollector = new HeatPumpResponseCollector();

        public Form1()
        {
            InitializeComponent();

            _responseCollector.PageReceived += ResponseCollector_PageReceived;
            _responseCollector.ResponseCompleted += ResponseCollector_ResponseCompleted;

            InitializeDevicesGrid();
            InitializeDpsGrid();
            InitializeDeviceSettings();
            dgvDevices.SelectionChanged += dgvDevices_SelectionChanged;
            InitializeHeatmiDictionary();
            discoveryService.LogReceived += AppendLog;
            discoveryService.PacketReceived += OnPacketReceived;

            btnStopDiscovery.Enabled = false;
        }


        private void InitializeDevicesGrid()
        {
            dgvDevices.Columns.Clear();

            dgvDevices.AllowUserToAddRows = false;
            dgvDevices.AllowUserToDeleteRows = false;
            dgvDevices.ReadOnly = true;
            dgvDevices.MultiSelect = false;
            dgvDevices.RowHeadersVisible = false;

            dgvDevices.SelectionMode =
                DataGridViewSelectionMode.FullRowSelect;

            dgvDevices.AutoSizeColumnsMode =
                DataGridViewAutoSizeColumnsMode.Fill;

            dgvDevices.Columns.Add("IpAddress", "IP Address");
            dgvDevices.Columns.Add("Port", "UDP Port");
            dgvDevices.Columns.Add("FrameType", "Frame Type");
            dgvDevices.Columns.Add("ProtocolVersion", "Protocol");
            dgvDevices.Columns.Add("DeviceId", "Device ID");
            dgvDevices.Columns.Add("PacketLength", "Length");
            dgvDevices.Columns.Add("PacketCount", "Packets");
            dgvDevices.Columns.Add("LastSeen", "Last Seen");
        }

        private void InitializeDpsGrid()
        {
            dgvDps.Rows.Clear();
            _dpsRows.Clear();
            _heatPumpRows.Clear();

            dgvDps.Columns.Clear();

            dgvDps.Columns.Add("DpsId", "DPS");
            dgvDps.Columns.Add("DpsCode", "Kod");
            dgvDps.Columns.Add("DpsName", "Parametr");
            dgvDps.Columns.Add("RawValue", "RAW");
            dgvDps.Columns.Add("FormattedValue", "Wartość");

            dgvDps.Columns["DpsId"].FillWeight = 35;
            dgvDps.Columns["DpsCode"].FillWeight = 150;
            dgvDps.Columns["DpsName"].FillWeight = 150;
            dgvDps.Columns["RawValue"].FillWeight = 80;
            dgvDps.Columns["FormattedValue"].FillWeight = 100;
        }


        private void InitializeHeatPumpGrid()
        {
            dgvDps.Rows.Clear();
            dgvDps.Columns.Clear();

            _dpsRows.Clear();

            dgvDps.ReadOnly = true;
            dgvDps.AllowUserToAddRows = false;
            dgvDps.AllowUserToDeleteRows = false;
            dgvDps.RowHeadersVisible = false;
            dgvDps.MultiSelect = false;
            dgvDps.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgvDps.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;

            dgvDps.Columns.Add("DpsId", "Nr DPS");
            dgvDps.Columns.Add("Offset", "Offset HEX");
            dgvDps.Columns.Add("ParameterName", "Parametr");
            dgvDps.Columns.Add("HexValue", "Wartość HEX");
            dgvDps.Columns.Add("RealValue", "Wartość rzeczywista");
            dgvDps.Columns.Add("Unit", "Jednostka");
            dgvDps.Columns.Add("Status", "Status");

            dgvDps.Columns["DpsId"].FillWeight = 40;
            dgvDps.Columns["Offset"].FillWeight = 60;
            dgvDps.Columns["ParameterName"].FillWeight = 200;
            dgvDps.Columns["HexValue"].FillWeight = 80;
            dgvDps.Columns["RealValue"].FillWeight = 100;
            dgvDps.Columns["Unit"].FillWeight = 50;
            dgvDps.Columns["Status"].FillWeight = 90;
            _heatPumpRows.Clear();
        }

        private void InitializeHeatmiDictionary()
        {
            string directory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MojaTuya");

            string filePath = Path.Combine(directory, "HeatmiDictionary.json");

            _heatmiDictionaryStorage = new HeatmiDictionaryStorage(filePath);

            _heatmiDictionaryStorage.Load();

            Debug.WriteLine($"HEATMI DICTIONARY: {filePath}");
            Debug.WriteLine($"HEATMI DICTIONARY: Grupy: {_heatmiDictionaryStorage.Dictionary.ParameterGroups.Count}");
            Debug.WriteLine($"HEATMI DICTIONARY: Parametry: {_heatmiDictionaryStorage.Dictionary.ParameterCount}");

            if (_heatmiDictionaryStorage.LastLoadError != null)
                Debug.WriteLine($"HEATMI DICTIONARY ERROR: {_heatmiDictionaryStorage.LastLoadError}");
        }

        private void InitializeDeviceSettings()
        {
            string directory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MojaTuya");
            string filePath = Path.Combine(directory, "TuyaDevices.json");

            _deviceSettingsStorage = new TuyaDeviceSettingsStorage(filePath);

            try
            {
                _deviceSettingsStorage.Load();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"DEVICE SETTINGS: {ex.Message}");
            }
        }

        private void btnDpsMonitor_Click(object sender, EventArgs e)
        {
            if (_dpsMonitorForm == null || _dpsMonitorForm.IsDisposed)
            {
                _dpsMonitorForm = new DpsMonitorForm();
                _dpsMonitorForm.Show(this);
            }
            else
            {
                if (_dpsMonitorForm.WindowState == FormWindowState.Minimized)
                    _dpsMonitorForm.WindowState = FormWindowState.Normal;

                _dpsMonitorForm.Activate();
            }
        }

        private void btnStartDiscovery_Click(
            object sender, EventArgs e)
        {
            discoveryService.Start();

            btnStartDiscovery.Enabled =
                !discoveryService.IsRunning;

            btnStopDiscovery.Enabled =
                discoveryService.IsRunning;
        }

        private async void btnStopDiscovery_Click(
            object sender, EventArgs e)
        {
            btnStopDiscovery.Enabled = false;

            await discoveryService.StopAsync();

            btnStartDiscovery.Enabled = true;
        }

        
        private void OnPacketReceived(    IPAddress ipAddress, int port, byte[] data)
        {
            UpdateDeviceGrid(ipAddress, port, data);

            string hex = BitConverter
                .ToString(data)
                .Replace("-", " ");

            AppendLog(
                $"[RX] IP: {ipAddress}, " +
                $"UDP: {port}, Length: {data.Length}" +
                Environment.NewLine + hex);
        }

        private void AppendLog(string message)
        {
            if (IsDisposed || Disposing || !IsHandleCreated)
                return;

            if (InvokeRequired)
            {
                BeginInvoke(new Action<string>(AppendLog),
                    message);

                return;
            }

            
        }

        private void UpdateDeviceGrid(    IPAddress ipAddress, int port, byte[] data)
        {
            if (IsDisposed || Disposing || !IsHandleCreated)
                return;

            if (InvokeRequired)
            {
                BeginInvoke(new Action(() =>
                    UpdateDeviceGrid(ipAddress, port, data)));

                return;
            }

            if (data.Length < 4)
                return;

            string frameType = BitConverter.ToString(data, 0, 4).Replace("-", "");

            if (frameType != "000055AA" && frameType != "00006699")
                return;

            try
            {
                string json = TuyaDiscoveryDecoder.Decode(data);

                var device = JsonConvert.DeserializeObject<TuyaDevice>(json);

                // Pomijamy klientów wyszukujących urządzenia.
                if (device == null || string.IsNullOrWhiteSpace(device.DeviceId))
                    return;

                DataGridViewRow deviceRow = null;

                foreach (DataGridViewRow row in dgvDevices.Rows)
                {
                    if (Convert.ToString(row.Cells["DeviceId"].Value) == device.DeviceId)
                    {
                        deviceRow = row;
                        break;
                    }
                }

                if (deviceRow == null)
                {
                    int index = dgvDevices.Rows.Add();
                    deviceRow = dgvDevices.Rows[index];

                    deviceRow.Cells["DeviceId"].Value =
                        device.DeviceId;

                    deviceRow.Cells["PacketCount"].Value = 0;

                    AppendLog("[NEW DEVICE] " + json);
                }

                deviceRow.Cells["IpAddress"].Value = ipAddress.ToString();

                deviceRow.Cells["Port"].Value = port;

                deviceRow.Cells["FrameType"].Value = frameType;

                deviceRow.Cells["ProtocolVersion"].Value =device.ProtocolVersion;

                deviceRow.Cells["PacketLength"].Value =data.Length;

                deviceRow.Cells["PacketCount"].Value = Convert.ToInt32(deviceRow.Cells["PacketCount"].Value) + 1;

                deviceRow.Cells["LastSeen"].Value = DateTime.Now.ToString("HH:mm:ss");

                if (dgvDevices.CurrentRow == deviceRow)
                    UpdateSelectedDevice();
            }
            catch (Exception ex)
            {
                AppendLog("[DECODE ERROR] " +
                    ipAddress + ": " + ex.Message);
            }
        }

        private async void btnConnect_Click(object sender, EventArgs e)
        {
            if (!TryGetConnectionSettings(out string ipAddress, out string deviceId, out string localKey))
                return;

            btnConnect.Enabled = false;

            var log = new System.Text.StringBuilder();

            try
            {
                using (var device = new TuyaDevice35(ipAddress, deviceId, localKey))
                {
                    device.Log += message =>
                    {
                        log.AppendLine($"{DateTime.Now:HH:mm:ss.fff} {message}");
                    };

                    await device.ConnectAsync();

                    await device.NegotiateSessionAsync();

                    log.AppendLine();
                    log.AppendLine("Negocjacja zakończona lokalnie.");

                    string dps = await device.GetDpsAsync();

                    // Zapis danych urządzenia po poprawnej komunikacji.
                    try
                    {
                        _deviceSettingsStorage.SaveDevice(deviceId, localKey);
                        log.AppendLine("Zapisano konfigurację urządzenia.");
                    }
                    catch (Exception ex)
                    {
                        log.AppendLine($"Błąd zapisu konfiguracji: {ex.Message}");
                    }

                    UpdateDpsGrid(dps);

                    log.AppendLine();
                    log.AppendLine("Odczytane parametry DPS:");
                    log.AppendLine(dps);

                    MessageBox.Show(log.ToString(), "MojaTuya", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                log.AppendLine();
                log.AppendLine(ex.ToString());

                MessageBox.Show(log.ToString(), "Błąd komunikacji", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                btnConnect.Enabled = true;
            }
        }

        private void UpdateDpsMonitor(string json)
        {
            DpsMonitorForm monitor = _dpsMonitorForm;

            if (monitor != null && !monitor.IsDisposed)
                monitor.UpdateDps(json);
        }

        private void UpdateDpsGrid(string json)
        {
            JObject root = JObject.Parse(json);

            JObject dps = root["dps"] as JObject;

            if (dps == null)
                return;

            foreach (JProperty property in dps.Properties())
            {
                if (!int.TryParse(property.Name, out int id))
                    continue;

                string rawValue = property.Value.ToString();

                TuyaDpsDefinition definition =
                    TuyaEnergyMeter.GetDefinition(id);

                string formattedValue =
                    definition.FormatValue(rawValue);

                if (_dpsRows.TryGetValue(id, out DataGridViewRow row))
                {
                    row.Cells["RawValue"].Value = rawValue;
                    row.Cells["FormattedValue"].Value = formattedValue;
                }
                else
                {
                    int rowIndex = dgvDps.Rows.Add(
                        id,
                        definition.Code,
                        definition.Name,
                        rawValue,
                        formattedValue);

                    _dpsRows[id] = dgvDps.Rows[rowIndex];
                }
            }
        }

        
        private async void btnConnectHeatPump_Click(object sender, EventArgs e)
        {
            btnConnectHeatPump.Enabled = false;

            try
            {
                if (_heatPumpDevice != null)
                {
                    await DisconnectHeatPumpAsync();
                    return;
                }

                if (!TryGetConnectionSettings(out string ipAddress, out string deviceId, out string localKey))
                    return;

                InitializeHeatPumpGrid();

                _responseCollector.Clear();

                _heatPumpDevice = new TuyaDevice33(ipAddress, deviceId, localKey);

                _heatPumpDevice.Log += message => Debug.WriteLine($"{DateTime.Now:HH:mm:ss.fff} {message}");

                _heatPumpDevice.DpsReceived += UpdateHeatPumpGrid;
                _heatPumpDevice.DpsReceived += UpdateDpsMonitor;
                _heatPumpDevice.DpsReceived += _responseCollector.ProcessDps;

                TuyaDevice33 device = _heatPumpDevice;

                // Jednorazowy zapis klucza po odebraniu poprawnych danych.
                Action<string> saveSettingsHandler = null;

                saveSettingsHandler = json =>
                {
                    if (!(JObject.Parse(json)["dps"] is JObject dps) || !dps.HasValues)
                        return;

                    device.DpsReceived -= saveSettingsHandler;

                    try
                    {
                        _deviceSettingsStorage.SaveDevice(deviceId, localKey);
                        Debug.WriteLine("DEVICE SETTINGS: Zapisano konfigurację pompy.");
                    }
                    catch (Exception ex)
                    {
                        Debug.WriteLine($"DEVICE SETTINGS ERROR: {ex.Message}");
                    }
                };

                device.DpsReceived += saveSettingsHandler;

                await device.ConnectAsync();

                device.StartCommunication();

                btnConnectHeatPump.Text = "Rozłącz pompę";

                Debug.WriteLine("Pompa ciepła połączona.");
            }
            catch (Exception ex)
            {
                Debug.WriteLine(ex.ToString());

                await DisconnectHeatPumpAsync();

                MessageBox.Show(ex.Message, "Błąd połączenia", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                btnConnectHeatPump.Enabled = true;
            }
        }

        private async Task DisconnectHeatPumpAsync()
        {
            TuyaDevice33 device = _heatPumpDevice;

            _heatPumpDevice = null;

            if (device != null)
            {
                try
                {
                    await device.StopCommunicationAsync();
                }
                finally
                {
                    device.DpsReceived -= UpdateHeatPumpGrid;
                    device.DpsReceived -= UpdateDpsMonitor;
                    device.DpsReceived -= _responseCollector.ProcessDps;

                    device.Dispose();
                }
            }

            _responseCollector.Clear();

            btnConnectHeatPump.Text = "Połącz z pompą";

            Debug.WriteLine("Pompa ciepła rozłączona.");
        }

        private void DecodeHeatPumpDps(string json, StringBuilder log)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                log.AppendLine("Odpowiedź nie zawiera danych DPS.");
                return;
            }


            JObject root = JObject.Parse(json);

            JObject dps = root["dps"] as JObject;

            if (dps == null)
                return;

            foreach (JProperty property in dps.Properties())
            {
                log.AppendLine();
                log.AppendLine($"DPS: {property.Name}");

                string rawValue = property.Value.ToString();

                log.AppendLine($"RAW: {rawValue}");

                if (property.Value.Type != JTokenType.String)
                    continue;

                if (!int.TryParse(property.Name, out int id))
                    continue;

                if (id < 101 || id > 140)
                    continue;

                try
                {
                    byte[] data = Convert.FromBase64String(rawValue);

                    log.AppendLine($"Długość: {data.Length} bajtów");

                    for (int offset = 0; offset < data.Length; offset += 16)
                    {
                        int count = Math.Min(16, data.Length - offset);

                        string hex = BitConverter.ToString(
                            data, offset, count).Replace("-", " ");

                        log.AppendLine($"{offset:X4}: {hex}");
                    }
                }
                catch (FormatException)
                {
                    log.AppendLine("Nieprawidłowe dane Base64.");
                }
            }
        }

        private void UpdateHeatPumpGrid(string json)
        {
            if (InvokeRequired)
            {
                BeginInvoke(new Action(() => UpdateHeatPumpGrid(json)));
                return;
            }

            List<HeatPumpParameter> parameters = TuyaHeatPump.DecodeDps(json);

            foreach (HeatPumpParameter parameter in parameters)
            {
                string key = $"{parameter.DpsId}:{parameter.Offset}";

                if (!_heatPumpRows.TryGetValue(key, out DataGridViewRow row))
                {
                    int rowIndex = dgvDps.Rows.Add();
                    row = dgvDps.Rows[rowIndex];

                    _heatPumpRows.Add(key, row);
                }

                row.Cells["DpsId"].Value = parameter.DpsId;
                row.Cells["Offset"].Value = parameter.OffsetHex;
                row.Cells["ParameterName"].Value = parameter.Name;
                row.Cells["HexValue"].Value = parameter.HexValue;
                row.Cells["RealValue"].Value = parameter.Value;
                row.Cells["Unit"].Value = parameter.Unit;
                row.Cells["Status"].Value = parameter.Status;

                row.Cells["Status"].Style.ForeColor = parameter.IsConfirmed ? Color.ForestGreen : Color.DarkOrange;
            }
        }

        private void btnHeatPumpParameters_Click(object sender, EventArgs e)
        {
            if (_heatPumpParametersForm == null || _heatPumpParametersForm.IsDisposed)
            {
                _heatPumpParametersForm = new HeatPumpParametersForm();

                _heatPumpParametersForm.SetCommunication(() => _heatPumpDevice, _responseCollector, _heatmiDictionaryStorage);

                _heatPumpParametersForm.Show(this);
            }
            else
            {
                _heatPumpParametersForm.Activate();
            }
        }

        private void ResponseCollector_PageReceived(HeatPumpResponsePage page)
        {
            Debug.WriteLine($"COLLECTOR: TX={page.TransactionIdHex}, Type={page.ResponseTypeHex}, Page={page.PageIndex + 1}/{page.TotalPages}, DPS={page.DpsId}");
        }

        private void ResponseCollector_ResponseCompleted(uint transactionId, byte responseType)
        {
            List<HeatPumpResponsePage> pages = _responseCollector.GetPages(transactionId, responseType);

            Debug.WriteLine($"COLLECTOR COMPLETE: TX={transactionId:X8}, Type={responseType:X2}, Pages={pages.Count}");
        }

        private void PrintSystemStatus(uint transactionId)
        {
            List<HeatPumpStatusParameter> parameters = HeatPumpSystemStatusDecoder.Decode(_responseCollector, transactionId);

            Debug.WriteLine("");
            Debug.WriteLine($"========== STATUS SYSTEMU {transactionId:X8} ==========");

            foreach (HeatPumpStatusParameter parameter in parameters)
            {
                Debug.WriteLine($"{parameter.Index:D2}. {parameter.Name}: {parameter.Value} {parameter.Unit} [Format: {parameter.FormatHex}, RAW: {parameter.RawValueHex}]");
            }

            Debug.WriteLine("====================================================");
            Debug.WriteLine("");
        }

        private void PrintModuleStatusDefinitions(uint transactionId)
        {
            var pages = _responseCollector.GetPages(transactionId, 0x06);

            var definitions = HeatPumpModuleStatusDecoder.DecodeDefinitions(pages.Select(x => x.Data));

            Debug.WriteLine($"========== DEFINICJE MODUŁU {transactionId:X8} ==========");

            foreach (var definition in definitions.OrderBy(x => x.Key))
            {
                Debug.WriteLine($"ID: {definition.Key:X4} | {definition.Value}");
            }

            Debug.WriteLine($"Liczba definicji: {definitions.Count}");
            Debug.WriteLine("========================================================");
        }

        private void PrintModuleStatus(uint transactionId)
        {
            var parameters = HeatPumpModuleStatusDecoder.Decode(_responseCollector, transactionId);

            Debug.WriteLine($"========== STATUS MODUŁU {transactionId:X8} ==========");

            foreach (var parameter in parameters)
            {
                Debug.WriteLine($"{parameter.IdHex} | {parameter.Name}: {parameter.Value} {parameter.Unit} [RAW: {parameter.RawValueHex}, Flags: {parameter.FlagsHex}, Unit: {parameter.UnitCodeHex}]");
            }

            Debug.WriteLine($"Liczba parametrów: {parameters.Count}");
            Debug.WriteLine("========================================================");
        }


        private bool TryGetConnectionSettings(out string ipAddress, out string deviceId, out string localKey)
        {
            ipAddress = txtIpAddress.Text.Trim();
            deviceId = txtDevId.Text.Trim();
            localKey = txtLocalKey.Text;

            if (!System.Net.IPAddress.TryParse(ipAddress, out _))
            {
                MessageBox.Show("Nieprawidłowy adres IP.");
                return false;
            }

            if (string.IsNullOrWhiteSpace(deviceId))
            {
                MessageBox.Show("Nie podano Device ID.");
                return false;
            }

            if (System.Text.Encoding.UTF8.GetByteCount(localKey) != 16)
            {
                MessageBox.Show("LocalKey musi mieć długość 16 bajtów.");
                return false;
            }

            return true;
        }

        private void dgvDevices_SelectionChanged(object sender, EventArgs e)
        {
            UpdateSelectedDevice();
        }

        private void UpdateSelectedDevice()
        {
            var row = dgvDevices.CurrentRow;

            if (row == null || row.IsNewRow)
                return;

            string ipAddress = Convert.ToString(row.Cells["IpAddress"].Value);
            string deviceId = Convert.ToString(row.Cells["DeviceId"].Value);

            if (string.IsNullOrWhiteSpace(deviceId) || string.IsNullOrWhiteSpace(ipAddress))
                return;

            txtIpAddress.Text = ipAddress;

            if (txtDevId.Text != deviceId)
            {
                txtDevId.Text = deviceId;
                txtLocalKey.Text = _deviceSettingsStorage.GetLocalKey(deviceId);
            }
        }

    }

    
}