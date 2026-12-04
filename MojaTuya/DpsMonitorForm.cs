using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;
using System.Text;

namespace MojaTuya
{
    public partial class DpsMonitorForm : Form
    {
        private readonly Dictionary<int, DataGridViewRow> _rows = new Dictionary<int, DataGridViewRow>();
        private readonly Dictionary<int, byte[]> _previousValues = new Dictionary<int, byte[]>();

        private const int FirstByteColumnIndex = 3;
        private int? _selectedHistoryDpsId = null;

        private DataGridView _dgvHistory;

        private readonly Dictionary<int, long> _readCounts = new Dictionary<int, long>();

        private readonly Color _changedColor = Color.LightGreen;
        private readonly Color _confirmedColor = Color.ForestGreen;
        private readonly Color _hypothesisColor = Color.DarkOrange;

        private Font _normalFont;
        private Font _boldFont;

        private readonly Dictionary<int, List<DpsHistoryEntry>> _dpsHistory = new Dictionary<int, List<DpsHistoryEntry>>();


        public DpsMonitorForm()
        {
            InitializeComponent();
            InitializeMonitorGrid();
            InitializeHistoryGrid();


            btnClearChanges.Click += BtnClearChanges_Click;
            dgvMonitor.CellClick += DgvMonitor_CellClick;
            dgvMonitor.CellMouseEnter += DgvMonitor_CellMouseEnter;
            dgvMonitor.CellMouseLeave += DgvMonitor_CellMouseLeave;

            btnCopyData.Click += BtnCopyData_Click;
        }

        private void DgvMonitor_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0)
                return;

            if (dgvMonitor.Columns[e.ColumnIndex].Name != "DpsId")
                return;

            object value = dgvMonitor.Rows[e.RowIndex].Cells["DpsId"].Value;

            if (value is int dpsId)
                ShowDpsHistory(dpsId);
        }

        private void DgvHistory_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0)
                return;

            if (_dgvHistory.Columns[e.ColumnIndex].Name != "DpsId")
                return;

            ShowLatestDps();
        }

        private void DgvHistory_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0)
                return;

            if (e.ColumnIndex == 0)
            {
                e.CellStyle.Font = _boldFont;
                e.CellStyle.ForeColor = Color.RoyalBlue;
                e.CellStyle.SelectionForeColor = Color.RoyalBlue;
                return;
            }

            if (e.ColumnIndex < FirstByteColumnIndex)
                return;

            if (!_selectedHistoryDpsId.HasValue)
                return;

            if (!_dpsHistory.TryGetValue(_selectedHistoryDpsId.Value, out List<DpsHistoryEntry> history))
                return;

            int historyIndex = _dgvHistory.RowCount - 1 - e.RowIndex;

            if (historyIndex < 0 || historyIndex >= history.Count)
                return;

            e.CellStyle.BackColor = Color.White;

            // Pierwszy chronologicznie odczyt nie ma poprzednika.
            if (historyIndex == 0)
                return;

            byte[] currentData = history[historyIndex].Data;
            byte[] previousData = history[historyIndex - 1].Data;

            int offset = e.ColumnIndex - FirstByteColumnIndex;

            bool currentExists = offset < currentData.Length;
            bool previousExists = offset < previousData.Length;

            bool changed = currentExists != previousExists;

            if (currentExists && previousExists)
                changed = currentData[offset] != previousData[offset];

            if (changed)
                e.CellStyle.BackColor = _changedColor;
        }

        private void DgvHistory_CellMouseEnter(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0 && e.ColumnIndex == 0)
                _dgvHistory.Cursor = Cursors.Hand;
        }

        private void DgvHistory_CellMouseLeave(object sender, DataGridViewCellEventArgs e)
        {
            _dgvHistory.Cursor = Cursors.Default;
        }

        private void DgvMonitor_CellMouseEnter(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0 && e.ColumnIndex == 0)
                dgvMonitor.Cursor = Cursors.Hand;
        }

        private void DgvMonitor_CellMouseLeave(object sender, DataGridViewCellEventArgs e)
        {
            dgvMonitor.Cursor = Cursors.Default;
        }

        private void InitializeHistoryGrid()
        {
            _dgvHistory = new DataGridView
            {
                Name = "dgvHistory",
                Dock = dgvMonitor.Dock,
                Bounds = dgvMonitor.Bounds,
                Anchor = dgvMonitor.Anchor,
                VirtualMode = true,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                AllowUserToOrderColumns = false,
                RowHeadersVisible = false,
                MultiSelect = false,
                SelectionMode = DataGridViewSelectionMode.CellSelect,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None,
                AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.None,
                BackgroundColor = dgvMonitor.BackgroundColor,
                GridColor = dgvMonitor.GridColor,
                Visible = false
            };

            _dgvHistory.DefaultCellStyle = dgvMonitor.DefaultCellStyle.Clone();
            _dgvHistory.ColumnHeadersDefaultCellStyle = dgvMonitor.ColumnHeadersDefaultCellStyle.Clone();
            _dgvHistory.RowTemplate.Height = dgvMonitor.RowTemplate.Height;

            foreach (DataGridViewColumn column in dgvMonitor.Columns)
            {
                DataGridViewColumn historyColumn = (DataGridViewColumn)column.Clone();
                historyColumn.SortMode = DataGridViewColumnSortMode.NotSortable;

                _dgvHistory.Columns.Add(historyColumn);
            }

            _dgvHistory.CellValueNeeded += DgvHistory_CellValueNeeded;
            _dgvHistory.CellClick += DgvHistory_CellClick;
            _dgvHistory.CellFormatting += DgvHistory_CellFormatting;
            _dgvHistory.CellMouseEnter += DgvHistory_CellMouseEnter;
            _dgvHistory.CellMouseLeave += DgvHistory_CellMouseLeave;

            dgvMonitor.Parent.Controls.Add(_dgvHistory);
        }

        private void InitializeMonitorGrid()
        {
            dgvMonitor.SuspendLayout();

            dgvMonitor.Rows.Clear();
            dgvMonitor.Columns.Clear();

            dgvMonitor.ReadOnly = true;
            dgvMonitor.AllowUserToAddRows = false;
            dgvMonitor.AllowUserToDeleteRows = false;
            dgvMonitor.AllowUserToResizeRows = false;
            dgvMonitor.AllowUserToOrderColumns = false;

            dgvMonitor.RowHeadersVisible = false;
            dgvMonitor.MultiSelect = false;
            dgvMonitor.SelectionMode = DataGridViewSelectionMode.CellSelect;
            dgvMonitor.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None;
            dgvMonitor.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.None;

            dgvMonitor.BackgroundColor = Color.White;
            dgvMonitor.GridColor = Color.Gainsboro;

            _normalFont = new Font("Consolas", 10, FontStyle.Regular);
            _boldFont = new Font("Consolas", 10, FontStyle.Bold);

            dgvMonitor.DefaultCellStyle.Font = _normalFont;
            dgvMonitor.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            dgvMonitor.DefaultCellStyle.BackColor = Color.White;
            dgvMonitor.DefaultCellStyle.ForeColor = Color.Black;
            dgvMonitor.DefaultCellStyle.SelectionBackColor = Color.LightSteelBlue;
            dgvMonitor.DefaultCellStyle.SelectionForeColor = Color.Black;

            dgvMonitor.ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;

            dgvMonitor.RowTemplate.Height = 25;

            DataGridViewTextBoxColumn dpsColumn = new DataGridViewTextBoxColumn
            {
                Name = "DpsId",
                HeaderText = "DPS",
                Width = 55,
                Frozen = true,
                SortMode = DataGridViewColumnSortMode.Programmatic,
                ValueType = typeof(int),
            };

            dgvMonitor.Columns.Add(dpsColumn);

            DataGridViewTextBoxColumn countColumn = new DataGridViewTextBoxColumn
            {
                Name = "ReadCount",
                HeaderText = "Odczyty",
                Width = 75,
                Frozen = true,
                ValueType = typeof(long),
                SortMode = DataGridViewColumnSortMode.NotSortable
            };

            dgvMonitor.Columns.Add(countColumn);

            DataGridViewTextBoxColumn timeColumn = new DataGridViewTextBoxColumn
            {
                Name = "ReadTime",
                HeaderText = "ReadTime",
                Width = 125,
                Frozen = true,
                ValueType = typeof(DateTime),
                SortMode = DataGridViewColumnSortMode.NotSortable
            };

            timeColumn.DefaultCellStyle.Format = "HH:mm:ss.fff";

            dgvMonitor.Columns.Add(timeColumn);

            EnsureByteColumns(244);

            dgvMonitor.ResumeLayout();
        }

        private void EnsureByteColumns(int length)
        {
            int existingByteColumns = dgvMonitor.Columns.Count - FirstByteColumnIndex;

            for (int offset = existingByteColumns; offset < length; offset++)
            {
                DataGridViewTextBoxColumn column = new DataGridViewTextBoxColumn
                {
                    Name = $"Byte_{offset:X2}",
                    HeaderText = offset.ToString("X2"),
                    Width = 36,
                    MinimumWidth = 30,
                    SortMode = DataGridViewColumnSortMode.NotSortable
                };

                dgvMonitor.Columns.Add(column);
            }
        }

        public void UpdateDps(string json)
        {
            if (IsDisposed || Disposing || !IsHandleCreated)
                return;

            if (InvokeRequired)
            {
                BeginInvoke(new Action(() => UpdateDps(json)));
                return;
            }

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

                if (dpsId < 101 || dpsId > 140)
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

                UpdateDpsRow(dpsId, data);
            }

            ApplyParameterStyles(json);
        }

        private void UpdateDpsRow(int dpsId, byte[] data)
        {
            EnsureByteColumns(data.Length);

            bool newRow = false;

            if (!_rows.TryGetValue(dpsId, out DataGridViewRow row))
            {
                int rowIndex = dgvMonitor.Rows.Add();

                row = dgvMonitor.Rows[rowIndex];
                row.Cells["DpsId"].Value = dpsId;
                row.Cells["DpsId"].Style.Font = _boldFont;

                row.Cells["DpsId"].Style.ForeColor = Color.RoyalBlue;
                row.Cells["DpsId"].Style.SelectionForeColor = Color.RoyalBlue;
                row.Cells["DpsId"].ToolTipText = "Kliknij, aby przełączyć widok historii.";

                _rows.Add(dpsId, row);

                newRow = true;
            }

            // Licznik odebranych raportów DPS
            _readCounts.TryGetValue(dpsId, out long readCount);

            readCount++;
            DateTime readTime = DateTime.Now;
            _readCounts[dpsId] = readCount;
            row.Cells["ReadCount"].Value = readCount;
            row.Cells["ReadTime"].Value = readTime;
            SaveDpsHistory(dpsId, readCount, readTime, data);
            _previousValues.TryGetValue(dpsId, out byte[] previousData);

            for (int offset = 0; offset < data.Length; offset++)
            {
                DataGridViewCell cell = row.Cells[offset + FirstByteColumnIndex];

                bool changed = previousData != null && (offset >= previousData.Length || previousData[offset] != data[offset]);

                if (changed)
                    cell.Style.BackColor = _changedColor;

                string hex = data[offset].ToString("X2");

                if (!Equals(cell.Value, hex))
                    cell.Value = hex;

                cell.ToolTipText = $"Offset: 0x{offset:X2}\r\nHEX: 0x{hex}\r\nDEC: {data[offset]}";
            }

            if (previousData != null && previousData.Length > data.Length)
            {
                for (int offset = data.Length; offset < previousData.Length; offset++)
                {
                    DataGridViewCell cell = row.Cells[offset + FirstByteColumnIndex];

                    cell.Value = null;
                    cell.Style.BackColor = _changedColor;
                    cell.ToolTipText = "";
                }
            }

            _previousValues[dpsId] = (byte[])data.Clone();

            if (newRow)
                dgvMonitor.Sort(dgvMonitor.Columns["DpsId"], System.ComponentModel.ListSortDirection.Ascending);
        }

        private void ApplyParameterStyles(string json)
        {
            List<HeatPumpParameter> parameters = TuyaHeatPump.DecodeDps(json);

            foreach (HeatPumpParameter parameter in parameters)
            {
                if (!_rows.TryGetValue(parameter.DpsId, out DataGridViewRow row))
                    continue;

                if (parameter.Offset < 0 || parameter.Length <= 0)
                    continue;

                for (int i = 0; i < parameter.Length; i++)
                {
                    int columnIndex = parameter.Offset + i + FirstByteColumnIndex;

                    if (columnIndex >= row.Cells.Count)
                        continue;

                    DataGridViewCell cell = row.Cells[columnIndex];

                    cell.Style.Font = _boldFont;
                    cell.Style.ForeColor = parameter.IsConfirmed ? _confirmedColor : _hypothesisColor;
                    cell.Style.SelectionForeColor = cell.Style.ForeColor;

                    cell.ToolTipText = $"{parameter.Name}\r\nOffset: {parameter.OffsetHex}\r\nDługość: {parameter.Length} B\r\nHEX: {parameter.HexValue}\r\nWartość: {parameter.Value} {parameter.Unit}\r\nStatus: {parameter.Status}";
                }
            }
        }
        private void BtnClearChanges_Click(object sender, EventArgs e)
        {
            ClearChanges();
        }

        private void DgvHistory_CellValueNeeded(object sender, DataGridViewCellValueEventArgs e)
        {
            if (!_selectedHistoryDpsId.HasValue)
                return;

            if (!_dpsHistory.TryGetValue(_selectedHistoryDpsId.Value, out List<DpsHistoryEntry> history))
                return;

            int historyIndex = _dgvHistory.RowCount - 1 - e.RowIndex;

            if (historyIndex < 0 || historyIndex >= history.Count)
                return;

            DpsHistoryEntry entry = history[historyIndex];

            switch (e.ColumnIndex)
            {
                case 0:
                    e.Value = entry.DpsId;
                    break;

                case 1:
                    e.Value = entry.ReadNumber;
                    break;

                case 2:
                    e.Value = entry.ReadTime;
                    break;

                default:
                    int offset = e.ColumnIndex - FirstByteColumnIndex;

                    if (offset >= 0 && offset < entry.Data.Length)
                        e.Value = entry.Data[offset].ToString("X2");

                    break;
            }
        }

        private void ShowDpsHistory(int dpsId)
        {
            if (!_dpsHistory.TryGetValue(dpsId, out List<DpsHistoryEntry> history))
                return;

            _selectedHistoryDpsId = dpsId;

            while (_dgvHistory.Columns.Count < dgvMonitor.Columns.Count)
            {
                DataGridViewColumn column = (DataGridViewColumn)dgvMonitor.Columns[_dgvHistory.Columns.Count].Clone();
                column.SortMode = DataGridViewColumnSortMode.NotSortable;

                _dgvHistory.Columns.Add(column);
            }

            _dgvHistory.RowCount = history.Count;

            dgvMonitor.Visible = false;

            _dgvHistory.Visible = true;
            _dgvHistory.BringToFront();
            _dgvHistory.ClearSelection();
            _dgvHistory.Invalidate();

            Text = $"DpsMonitorForm - Historia DPS {dpsId} ({history.Count} odczytów)";
        }

        private void ShowLatestDps()
        {
            _dgvHistory.Visible = false;
            _dgvHistory.RowCount = 0;

            _selectedHistoryDpsId = null;

            dgvMonitor.Visible = true;
            dgvMonitor.BringToFront();

            Text = "DpsMonitorForm - Ostatnie odczyty";
        }

        public void ClearChanges()
        {
            dgvMonitor.SuspendLayout();

            foreach (DataGridViewRow row in dgvMonitor.Rows)
            {
                for (int i = FirstByteColumnIndex; i < row.Cells.Count; i++)
                {
                    row.Cells[i].Style.BackColor = Color.Empty;
                }
            }

            dgvMonitor.ResumeLayout();
            dgvMonitor.Invalidate();
        }
        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            base.OnFormClosed(e);

            _normalFont?.Dispose();
            _boldFont?.Dispose();
        }

        private void SaveDpsHistory(int dpsId, long readNumber, DateTime readTime, byte[] data)
        {
            if (!_dpsHistory.TryGetValue(dpsId, out List<DpsHistoryEntry> history))
            {
                history = new List<DpsHistoryEntry>();
                _dpsHistory.Add(dpsId, history);
            }

            history.Add(new DpsHistoryEntry
            {
                DpsId = dpsId,
                ReadNumber = readNumber,
                ReadTime = readTime,
                Data = (byte[])data.Clone()
            });

            RefreshHistoryGrid(dpsId);
        }
        private void RefreshHistoryGrid(int dpsId)
        {
            if (!_selectedHistoryDpsId.HasValue || _selectedHistoryDpsId.Value != dpsId)
                return;

            if (!_dpsHistory.TryGetValue(dpsId, out List<DpsHistoryEntry> history))
                return;

            while (_dgvHistory.Columns.Count < dgvMonitor.Columns.Count)
            {
                DataGridViewColumn column = (DataGridViewColumn)dgvMonitor.Columns[_dgvHistory.Columns.Count].Clone();
                column.SortMode = DataGridViewColumnSortMode.NotSortable;

                _dgvHistory.Columns.Add(column);
            }

            int previousRowCount = _dgvHistory.RowCount;
            int firstDisplayedRow = _dgvHistory.FirstDisplayedScrollingRowIndex;

            _dgvHistory.RowCount = history.Count;

            // Zachowanie pozycji podczas przeglądania starszych odczytów.
            if (firstDisplayedRow > 0)
            {
                int addedRows = history.Count - previousRowCount;
                int newFirstRow = Math.Min(firstDisplayedRow + addedRows, history.Count - 1);

                _dgvHistory.FirstDisplayedScrollingRowIndex = newFirstRow;
            }

            _dgvHistory.Invalidate();

            Text = $"DpsMonitorForm - Historia DPS {dpsId} ({history.Count} odczytów)";
        }

        private void BtnCopyData_Click(object sender, EventArgs e)
        {
            DataGridView grid = _selectedHistoryDpsId.HasValue ? _dgvHistory : dgvMonitor;

            CopyGridToClipboard(grid);
        }

        private void CopyGridToClipboard(DataGridView grid)
        {
            if (grid == null || grid.RowCount == 0)
                return;

            StringBuilder sb = new StringBuilder();

            List<DataGridViewColumn> columns = new List<DataGridViewColumn>();

            foreach (DataGridViewColumn column in grid.Columns)
            {
                if (column.Visible)
                    columns.Add(column);
            }

            columns.Sort((a, b) => a.DisplayIndex.CompareTo(b.DisplayIndex));

            // Nagłówki kolumn.
            for (int i = 0; i < columns.Count; i++)
            {
                if (i > 0)
                    sb.Append('\t');

                sb.Append(columns[i].HeaderText);
            }

            sb.AppendLine();

            // Dane wszystkich wierszy.
            foreach (DataGridViewRow row in grid.Rows)
            {
                if (row.IsNewRow || !row.Visible)
                    continue;

                for (int i = 0; i < columns.Count; i++)
                {
                    if (i > 0)
                        sb.Append('\t');

                    object value = row.Cells[columns[i].Index].Value;

                    if (value is DateTime readTime)
                        sb.Append(readTime.ToString("HH:mm:ss.fff"));
                    else
                        sb.Append(value?.ToString() ?? "");
                }

                sb.AppendLine();
            }

            Clipboard.SetText(sb.ToString());
        }

    }

    public class DpsHistoryEntry
    {
        public int DpsId { get; set; }
        public long ReadNumber { get; set; }
        public DateTime ReadTime { get; set; }
        public byte[] Data { get; set; }
    }
}