using MojaTuya.Heatmi;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace MojaTuya
{
    public partial class HeatPumpParametersForm : Form
    {

        private Func<TuyaDevice33> _deviceProvider;

        private HeatPumpResponseCollector _responseCollector;

        private HeatPumpConfiguration _configuration;

        private bool _isReading;

        private HeatmiDictionaryStorage _dictionaryStorage;

        public HeatPumpParametersForm()
        {
            InitializeComponent();

            InitializeParametersGrid();
            InitializeParameterButtons();
            InitializeStatusButtons();
        }

        private void InitializeParametersGrid()
        {
            dgvParameters.Columns.Clear();
            dgvParameters.AutoGenerateColumns = false;
            dgvParameters.ReadOnly = true;
            dgvParameters.AllowUserToAddRows = false;
            dgvParameters.AllowUserToDeleteRows = false;
            dgvParameters.AllowUserToResizeRows = false;
            dgvParameters.RowHeadersVisible = false;
            dgvParameters.MultiSelect = false;
            dgvParameters.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgvParameters.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None;

            AddParameterColumn("GroupId", "Grupa", 55);
            AddParameterColumn("ParameterNumber", "Nr", 45);
            AddParameterColumn("ParameterId", "ID HEX", 65);
            AddParameterColumn("ParameterName", "Parametr", 300);
            AddParameterColumn("DataType", "Typ", 65);
            AddParameterColumn("Flags", "Flagi", 65);
            AddParameterColumn("RawValue", "RAW", 75);
            AddParameterColumn("RealValue", "Wartość", 150);
            AddParameterColumn("Unit", "Jednostka", 70);
            AddParameterColumn("MinValue", "Min.", 65);
            AddParameterColumn("MaxValue", "Max.", 65);
            AddParameterColumn("IsReadOnly", "ReadOnly", 75);
            AddParameterColumn("IsVisible", "Widoczny", 75);
            AddParameterColumn("ReadTime", "ReadTime", 125);

            dgvParameters.Columns["ReadTime"].DefaultCellStyle.Format = "HH:mm:ss.fff";
        }

        public void SetCommunication(Func<TuyaDevice33> deviceProvider, HeatPumpResponseCollector responseCollector, HeatmiDictionaryStorage dictionaryStorage)
        {
            _deviceProvider = deviceProvider;
            _responseCollector = responseCollector;
            _dictionaryStorage = dictionaryStorage;
        }

        private TuyaDevice33 GetConnectedDevice()
        {
            TuyaDevice33 device = _deviceProvider?.Invoke();

            if (device == null || !device.IsCommunicationRunning)
                throw new InvalidOperationException("Brak aktywnego połączenia z pompą ciepła.");

            return device;
        }

        private void AddParameterColumn(string name, string headerText, int width)
        {
            dgvParameters.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = name,
                HeaderText = headerText,
                Width = width,
                SortMode = DataGridViewColumnSortMode.NotSortable
            });
        }

        private void InitializeParameterButtons()
        {
            flpParameterGroups.Controls.Clear();

            string[] groupNames = new string[]
            {
                "Parametry",
                "Parametry systemu",
                "Ustawienia kompresora",
                "Ustawienia wentylatora",
                "Ustawienia EEV",
                "Ustawienia EEVm",
                "Ustawienia EEV",
                "Ustawienia rozmrażania",
                "Antifreeze & KON",
                "Ustawienia ochrony",
                "Wejście i czujniki",
                "Testowanie",
                "Kontrola energii",
                "Ustawienia inż.",
                "Częstotliwość pracy"
            };

            for (int i = 0; i < groupNames.Length; i++)
            {
                Button button = new Button
                {
                    Name = $"btnParameterGroup{i + 1:D2}",
                    Text = $"{i + 1:D2}. {groupNames[i]}",
                    Tag = i,
                    Width = 210,
                    Height = 32
                };

                button.Click += ParameterGroupButton_Click;
                flpParameterGroups.Controls.Add(button);
            }

            Button btnReadAll = new Button
            {
                Name = "btnReadAllParameters",
                Text = "Odczytaj wszystkie grupy",
                Width = 210,
                Height = 32
            };

            btnReadAll.Click += BtnReadAllParameters_Click;
            flpParameterGroups.Controls.Add(btnReadAll);
        }

        private void InitializeStatusButtons()
        {
            flpStatusGroups.Controls.Clear();

            string[] statusNames = new string[]
            {
                "Status systemu",
                "Status modułu",
                "Statystyki energii",
                "Aktualne błędy",
                "Historia błędów",
                "Odczytaj cały status"
            };

            for (int i = 0; i < statusNames.Length; i++)
            {
                Button button = new Button
                {
                    Name = $"btnStatus{i}",
                    Text = statusNames[i],
                    Tag = i,
                    Width = 210,
                    Height = 32
                };

                button.Click += StatusButton_Click;
                flpStatusGroups.Controls.Add(button);
            }
        }

        private async void ParameterGroupButton_Click(object sender, EventArgs e)
        {
            if (_isReading)
                return;

            if (!(sender is Button button) || !(button.Tag is int groupIndex))
                return;

            SetReadingState(true);

            try
            {
                await ReadParameterGroupAsync(groupIndex);
            }
            catch (Exception ex)
            {
                lblStatus.Text = $"Błąd: {ex.Message}";
                Debug.WriteLine(ex.ToString());
            }
            finally
            {
                _isReading = false;
                flpParameterGroups.Enabled = true;
                flpStatusGroups.Enabled = true;
            }
        }

        private async void BtnReadAllParameters_Click(object sender, EventArgs e)
        {
            if (_isReading)
                return;

            SetReadingState(true);

            try
            {
                await ReadAllParameterGroupsAsync();
            }
            catch (Exception ex)
            {
                lblStatus.Text = $"Błąd: {ex.Message}";
                Debug.WriteLine(ex.ToString());
            }
            finally
            {
                _isReading = false;
                flpParameterGroups.Enabled = true;
                flpStatusGroups.Enabled = true;
            }
        }

        private async void StatusButton_Click(object sender, EventArgs e)
        {
            if (_isReading)
                return;

            if (!(sender is Button button))
                return;

            int statusId = (int)button.Tag;

            SetReadingState(true);

            try
            {
                switch (statusId)
                {
                    case 0:
                        await ReadSystemStatusAsync();
                        break;

                    case 1:
                        await ReadModuleStatusAsync();
                        break;

                    default:
                        lblStatus.Text = "Funkcja jeszcze niezaimplementowana.";
                        break;
                }
            }
            catch (Exception ex)
            {
                lblStatus.Text = $"Błąd: {ex.Message}";
            }
            finally
            {
                _isReading = false;
                flpParameterGroups.Enabled = true;
                flpStatusGroups.Enabled = true;
            }
        }

        private async Task ReadSystemStatusAsync()
        {
            TuyaDevice33 device = GetConnectedDevice();

            lblStatus.Text = "Odczytywanie statusu systemu...";

            Stopwatch stopwatch = Stopwatch.StartNew();

            bool valuesOnly = _dictionaryStorage.Dictionary.HasSystemStatusDefinitions;

            uint transactionId = await device.RequestSystemStatusAsync();

            try
            {
                List<HeatPumpStatusParameter> parameters = null;

                if (valuesOnly)
                {
                    await _responseCollector.WaitForResponsesAsync(transactionId, new byte[] { 0x0C }, 15000);

                    try
                    {
                        parameters = HeatPumpSystemStatusDecoder.DecodeValuesOnly(_responseCollector, transactionId, _dictionaryStorage.Dictionary);

                        Debug.WriteLine("DICTIONARY: Wykorzystano definicje statusu systemu ze słownika.");
                    }
                    catch (InvalidOperationException ex)
                    {
                        Debug.WriteLine($"DICTIONARY: Niezgodność definicji statusu systemu: {ex.Message}");

                        valuesOnly = false;
                    }
                }

                if (!valuesOnly)
                {
                    await _responseCollector.WaitForResponsesAsync(transactionId, new byte[] { 0x0B, 0x0C, 0x0D }, 15000);

                    parameters = HeatPumpSystemStatusDecoder.Decode(_responseCollector, transactionId);

                    var enumDictionary = HeatPumpSystemStatusDecoder.DecodeSystemStatusEnums(_responseCollector, transactionId);

                    _dictionaryStorage.Dictionary.UpdateSystemStatusDefinitions(parameters, enumDictionary);
                    _dictionaryStorage.Save();

                    Debug.WriteLine($"DICTIONARY: Zapisano definicje statusu systemu: {parameters.Count}");
                    Debug.WriteLine($"DICTIONARY: Zapisano ENUM statusu systemu: {enumDictionary.Count}");
                }

                dgvParameters.Rows.Clear();

                string readTime = DateTime.Now.ToString("HH:mm:ss.fff");

                foreach (var parameter in parameters)
                {
                    int rowIndex = dgvParameters.Rows.Add();

                    var row = dgvParameters.Rows[rowIndex];

                    row.Cells["GroupId"].Value = "SYS";
                    row.Cells["ParameterNumber"].Value = parameter.Index;
                    row.Cells["ParameterName"].Value = parameter.Name;
                    row.Cells["DataType"].Value = parameter.FormatHex;
                    row.Cells["RawValue"].Value = parameter.RawValueHex;
                    row.Cells["RealValue"].Value = parameter.Value;
                    row.Cells["Unit"].Value = parameter.Unit;
                    row.Cells["IsReadOnly"].Value = "Tak";
                    row.Cells["IsVisible"].Value = "Tak";
                    row.Cells["ReadTime"].Value = readTime;
                }

                stopwatch.Stop();

                string readMode = valuesOnly ? "definicje ze słownika" : "pełny odczyt";

                lblStatus.Text = $"Odczytano status systemu: {parameters.Count} parametrów w {stopwatch.ElapsedMilliseconds} ms ({readMode}).";

                Debug.WriteLine(lblStatus.Text);
            }
            finally
            {
                _responseCollector.RemoveTransaction(transactionId);
            }
        }

        private async Task ReadModuleStatusAsync()
        {
            TuyaDevice33 device = GetConnectedDevice();

            lblStatus.Text = "Odczytywanie statusu modułu...";

            Stopwatch stopwatch = Stopwatch.StartNew();

            bool valuesOnly = _dictionaryStorage.Dictionary.HasModuleStatusDefinitions;

            uint transactionId = await device.RequestModuleStatusAsync();

            try
            {
                List<HeatPumpModuleStatusParameter> parameters = null;

                if (valuesOnly)
                {
                    await _responseCollector.WaitForResponsesAsync(transactionId, new byte[] { 0x07 }, 30000);

                    try
                    {
                        parameters = HeatPumpModuleStatusDecoder.DecodeValuesOnly(_responseCollector, transactionId, _dictionaryStorage.Dictionary);

                        Debug.WriteLine("DICTIONARY: Wykorzystano definicje statusu modułu ze słownika.");
                    }
                    catch (InvalidOperationException ex)
                    {
                        Debug.WriteLine($"DICTIONARY: Niezgodność definicji statusu modułu: {ex.Message}");

                        valuesOnly = false;
                    }
                }

                if (!valuesOnly)
                {
                    await _responseCollector.WaitForResponsesAsync(transactionId, new byte[] { 0x06, 0x07 }, 30000);

                    parameters = HeatPumpModuleStatusDecoder.Decode(_responseCollector, transactionId);

                    var definitions = HeatPumpModuleStatusDecoder.DecodeModuleStatusDefinitions(_responseCollector, transactionId);

                    _dictionaryStorage.Dictionary.UpdateModuleStatusDefinitions(definitions);
                    _dictionaryStorage.Save();

                    Debug.WriteLine($"DICTIONARY: Zapisano definicje statusu modułu: {definitions.Count}");
                }

                dgvParameters.Rows.Clear();

                string readTime = DateTime.Now.ToString("HH:mm:ss.fff");

                int parameterNumber = 1;

                foreach (var parameter in parameters)
                {
                    int rowIndex = dgvParameters.Rows.Add();

                    var row = dgvParameters.Rows[rowIndex];

                    row.Cells["GroupId"].Value = "MOD";
                    row.Cells["ParameterNumber"].Value = parameterNumber++;
                    row.Cells["ParameterId"].Value = parameter.IdHex;
                    row.Cells["ParameterName"].Value = parameter.Name;
                    row.Cells["DataType"].Value = $"{parameter.Precision:X2}{parameter.UnitCode:X2}";
                    row.Cells["Flags"].Value = parameter.FlagsHex;
                    row.Cells["RawValue"].Value = parameter.RawValueHex;
                    row.Cells["RealValue"].Value = parameter.Value;
                    row.Cells["Unit"].Value = parameter.Unit;
                    row.Cells["IsReadOnly"].Value = "Tak";
                    row.Cells["IsVisible"].Value = "Tak";
                    row.Cells["ReadTime"].Value = readTime;
                }

                stopwatch.Stop();

                string readMode = valuesOnly ? "definicje ze słownika" : "pełny odczyt";

                lblStatus.Text = $"Odczytano status modułu: {parameters.Count} parametrów w {stopwatch.ElapsedMilliseconds} ms ({readMode}).";

                Debug.WriteLine(lblStatus.Text);
            }
            finally
            {
                _responseCollector.RemoveTransaction(transactionId);
            }
        }

        private void SetReadingState(bool isReading)
        {
            _isReading = isReading;

            flpParameterGroups.Enabled = !isReading;
            flpStatusGroups.Enabled = !isReading;

            lblStatus.Text = isReading ? "Odczytywanie danych..." : "Gotowy";
        }

        private async Task TestParameterDefinitionsAsync()
        {
            TuyaDevice33 device = GetConnectedDevice();

            lblStatus.Text = "Odczytywanie definicji parametrów...";

            Stopwatch stopwatch = Stopwatch.StartNew();

            uint transactionId = await device.RequestParameterDefinitionsAsync();

            try
            {
                await _responseCollector.WaitForResponsesAsync(transactionId, new byte[] { 0x01, 0x02, 0x03 }, 60000);

                var groupNames = _responseCollector.GetPages(transactionId, 0x01);
                var groupFlags = _responseCollector.GetPages(transactionId, 0x02);
                var enumValues = _responseCollector.GetPages(transactionId, 0x03);

                Debug.WriteLine($"========== DEFINICJE {transactionId:X8} ==========");
                Debug.WriteLine($"Typ 0x01 - strony nazw grup: {groupNames.Count}");
                Debug.WriteLine($"Typ 0x02 - strony flag grup: {groupFlags.Count}");
                Debug.WriteLine($"Typ 0x03 - strony słownika ENUM: {enumValues.Count}");

                var groups = HeatPumpConfigurationDecoder.DecodeGroups(_responseCollector, transactionId);

                Debug.WriteLine("========== GRUPY PARAMETRÓW ==========");

                foreach (var group in groups)
                {
                    Debug.WriteLine($"{group.Number:D2}. ID: {group.IdHex}, Flags: {group.FlagsHex}, Name: {group.Name}");
                }

                Debug.WriteLine($"Liczba grup: {groups.Count}");
                Debug.WriteLine("======================================");

                var enumPages = _responseCollector.GetPages(transactionId, 0x03);
                var enumDictionaries = HeatPumpConfigurationDecoder.DecodeEnumDictionary(enumPages.Select(x => x.Data));

                Debug.WriteLine("========== SŁOWNIKI ENUM ==========");

                foreach (var dictionary in enumDictionaries.OrderBy(x => x.Key))
                {
                    Debug.WriteLine($"Słownik 0x{dictionary.Key:X2}, liczba pozycji: {dictionary.Value.Count}");

                    foreach (var item in dictionary.Value)
                    {
                        Debug.WriteLine($"    {item.Index:D2}. ID: {item.IdHex}, Name: {item.Name}");
                    }
                }

                Debug.WriteLine($"Liczba słowników: {enumDictionaries.Count}");
                Debug.WriteLine($"Liczba pozycji: {enumDictionaries.Sum(x => x.Value.Count)}");
                Debug.WriteLine("===================================");

                stopwatch.Stop();

                Debug.WriteLine($"Czas odczytu: {stopwatch.ElapsedMilliseconds} ms");
                Debug.WriteLine("================================================");

                lblStatus.Text = $"Odczytano definicje w {stopwatch.ElapsedMilliseconds} ms.";
            }
            finally
            {
                _responseCollector.RemoveTransaction(transactionId);
            }
        }

        private async Task LoadConfigurationAsync(bool forceReload = false)
        {
            if (!forceReload && _configuration != null && _configuration.IsLoaded)
                return;

            Stopwatch stopwatch = Stopwatch.StartNew();

            // Próba odczytu definicji z lokalnego słownika
            if (!forceReload && _dictionaryStorage.Dictionary.HasConfigurationDefinitions)
            {
                _configuration = _dictionaryStorage.Dictionary.CreateConfiguration();

                UpdateParameterGroupButtons();

                stopwatch.Stop();

                Debug.WriteLine($"DICTIONARY: Wczytano {_configuration.Groups.Count} grup i {_configuration.EnumItemCount} elementów ENUM z pliku w {stopwatch.ElapsedMilliseconds} ms.");

                lblStatus.Text = $"Wczytano definicje ze słownika w {stopwatch.ElapsedMilliseconds} ms.";

                return;
            }

            // Brak definicji - pobieranie z pompy
            TuyaDevice33 device = GetConnectedDevice();

            lblStatus.Text = "Pobieranie definicji konfiguracji...";

            uint transactionId = await device.RequestParameterDefinitionsAsync();

            try
            {
                await _responseCollector.WaitForResponsesAsync(transactionId, new byte[] { 0x01, 0x02, 0x03 }, 30000);

                _configuration = HeatPumpConfigurationDecoder.Decode(_responseCollector, transactionId);

                _dictionaryStorage.Dictionary.UpdateConfigurationDefinitions(_configuration);

                _dictionaryStorage.Save();

                UpdateParameterGroupButtons();

                stopwatch.Stop();

                Debug.WriteLine($"DICTIONARY: Pobrano {_configuration.Groups.Count} grup i {_configuration.EnumItemCount} elementów ENUM z pompy w {stopwatch.ElapsedMilliseconds} ms.");

                lblStatus.Text = $"Pobrano definicje konfiguracji w {stopwatch.ElapsedMilliseconds} ms.";
            }
            finally
            {
                _responseCollector.RemoveTransaction(transactionId);
            }
        }

        private void UpdateParameterGroupButtons()
        {
            foreach (Control control in flpParameterGroups.Controls)
            {
                if (!(control is Button button) || !(button.Tag is int groupIndex))
                    continue;

                var group = _configuration.Groups.FirstOrDefault(x => x.Index == groupIndex);

                if (group == null)
                    continue;

                button.Text = $"{group.Number:D2}. {group.Name}";
            }
        }

        private async Task<int> ReadParameterGroupAsync(int groupIndex, bool clearGrid = true, bool forceReload = false)
        {
            TuyaDevice33 device = GetConnectedDevice();

            await LoadConfigurationAsync();

            var group = _configuration.Groups.FirstOrDefault(x => x.Index == groupIndex);

            if (group == null)
                throw new InvalidOperationException("Nie znaleziono grupy parametrów.");

            bool valuesOnly = !forceReload && _dictionaryStorage.Dictionary.HasParameterGroup(groupIndex);

            lblStatus.Text = $"Odczytywanie grupy {group.Number:D2}. {group.Name}...";

            Stopwatch stopwatch = Stopwatch.StartNew();

            uint transactionId = await device.RequestParameterGroupAsync(groupIndex, valuesOnly);

            try
            {
                List<HeatPumpConfigurationParameter> parameters;

                if (valuesOnly)
                {
                    await _responseCollector.WaitForResponsesAsync(transactionId, new byte[] { 0x05 }, 20000);

                    try
                    {
                        parameters = HeatPumpConfigurationDecoder.DecodeParameterGroupValues(_responseCollector, transactionId, groupIndex, _dictionaryStorage.Dictionary);
                    }
                    catch (InvalidOperationException ex)
                    {
                        Debug.WriteLine($"DICTIONARY: Niezgodność definicji grupy {group.Number:D2}: {ex.Message}");

                        _responseCollector.RemoveTransaction(transactionId);

                        lblStatus.Text = $"Odświeżanie definicji grupy {group.Number:D2}...";

                        await Task.Delay(1000);

                        return await ReadParameterGroupAsync(groupIndex, clearGrid, true);
                    }

                    Debug.WriteLine($"DICTIONARY: Wykorzystano definicje grupy {group.Number:D2} ze słownika.");
                }
                else
                {
                    await _responseCollector.WaitForResponsesAsync(transactionId, new byte[] { 0x04, 0x05 }, 20000);

                    parameters = HeatPumpConfigurationDecoder.DecodeParameterGroup(_responseCollector, transactionId, groupIndex);

                    _dictionaryStorage.Dictionary.UpdateParameterGroup(groupIndex, parameters);

                    _dictionaryStorage.Save();

                    Debug.WriteLine($"DICTIONARY: Zapisano grupę {group.Number:D2}, parametrów: {parameters.Count}");
                }

                foreach (var parameter in parameters)
                {
                    HeatPumpConfigurationDecoder.FormatParameter(parameter, _configuration);
                }

                DisplayConfigurationParameters(parameters, clearGrid);

                stopwatch.Stop();

                string readMode = valuesOnly ? "tylko wartości" : "pełny odczyt";

                lblStatus.Text = $"Odczytano grupę {group.Number:D2}. {group.Name}: {parameters.Count} parametrów w {stopwatch.ElapsedMilliseconds} ms ({readMode}).";

                Debug.WriteLine(lblStatus.Text);

                return parameters.Count;
            }
            finally
            {
                _responseCollector.RemoveTransaction(transactionId);
            }
        }

        private async Task ReadAllParameterGroupsAsync()
        {
            GetConnectedDevice();

            Stopwatch stopwatch = Stopwatch.StartNew();

            await LoadConfigurationAsync();

            dgvParameters.Rows.Clear();

            int totalParameters = 0;
            int completedGroups = 0;

            var groups = _configuration.Groups.OrderBy(x => x.Index).ToList();

            foreach (var group in groups)
            {
                lblStatus.Text = $"Odczytywanie grupy {completedGroups + 1}/{groups.Count}: {group.Name}...";

                totalParameters += await ReadParameterGroupAsync(group.Index, false);

                completedGroups++;

                Debug.WriteLine($"Odczytano grupę {group.Number:D2}. {group.Name}. Łącznie parametrów: {totalParameters}");

                if (completedGroups < groups.Count)
                    await Task.Delay(1000);
            }

            stopwatch.Stop();

            lblStatus.Text = $"Odczytano {completedGroups} grup, {totalParameters} parametrów w {stopwatch.Elapsed.TotalSeconds:F1} s.";
        }
        private void DisplayConfigurationParameters(List<HeatPumpConfigurationParameter> parameters, bool clearGrid = true)
        {
            dgvParameters.SuspendLayout();

            try
            {
                if (clearGrid)
                    dgvParameters.Rows.Clear();

                string readTime = DateTime.Now.ToString("HH:mm:ss.fff");

                foreach (var parameter in parameters)
                {
                    int rowIndex = dgvParameters.Rows.Add();
                    DataGridViewRow row = dgvParameters.Rows[rowIndex];

                    row.Cells["GroupId"].Value = parameter.GroupNumber.ToString("D2");
                    row.Cells["ParameterNumber"].Value = parameter.Number;
                    row.Cells["ParameterId"].Value = parameter.IdHex;
                    row.Cells["ParameterName"].Value = parameter.Name;
                    row.Cells["DataType"].Value = parameter.DataTypeHex;
                    row.Cells["Flags"].Value = parameter.FlagsHex;
                    row.Cells["RawValue"].Value = parameter.RawValueHex;
                    row.Cells["RealValue"].Value = parameter.Value;
                    row.Cells["Unit"].Value = parameter.Unit;
                    row.Cells["MinValue"].Value = parameter.MinValue;
                    row.Cells["MaxValue"].Value = parameter.MaxValue;
                    row.Cells["IsReadOnly"].Value = parameter.IsReadOnly ? "Tak" : "Nie";
                    row.Cells["IsVisible"].Value = parameter.IsVisible ? "Tak" : "Nie";
                    row.Cells["ReadTime"].Value = readTime;

                    row.Tag = parameter;

                    if (!parameter.IsVisible)
                    {
                        row.DefaultCellStyle.BackColor = Color.FromArgb(238, 238, 238);
                        row.DefaultCellStyle.ForeColor = Color.Gray;
                    }
                    else if (parameter.IsReadOnly)
                    {
                        row.DefaultCellStyle.BackColor = Color.FromArgb(230, 240, 255);
                    }
                }
            }
            finally
            {
                dgvParameters.ResumeLayout();
            }
        }


    }
}
