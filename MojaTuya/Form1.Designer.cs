namespace MojaTuya
{
    partial class Form1
    {
        /// <summary>
        /// Wymagana zmienna projektanta.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Wyczyść wszystkie używane zasoby.
        /// </summary>
        /// <param name="disposing">prawda, jeżeli zarządzane zasoby powinny zostać zlikwidowane; Fałsz w przeciwnym wypadku.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Kod generowany przez Projektanta formularzy systemu Windows

        /// <summary>
        /// Metoda wymagana do obsługi projektanta — nie należy modyfikować
        /// jej zawartości w edytorze kodu.
        /// </summary>
        private void InitializeComponent()
        {
            this.btnStartDiscovery = new System.Windows.Forms.Button();
            this.btnStopDiscovery = new System.Windows.Forms.Button();
            this.dgvDevices = new System.Windows.Forms.DataGridView();
            this.panel1 = new System.Windows.Forms.Panel();
            this.btnHeatPumpParameters = new System.Windows.Forms.Button();
            this.btnDpsMonitor = new System.Windows.Forms.Button();
            this.btnConnect = new System.Windows.Forms.Button();
            this.btnConnectHeatPump = new System.Windows.Forms.Button();
            this.panel3 = new System.Windows.Forms.Panel();
            this.label1 = new System.Windows.Forms.Label();
            this.txtIpAddress = new System.Windows.Forms.TextBox();
            this.splitContainer1 = new System.Windows.Forms.SplitContainer();
            this.dgvDps = new System.Windows.Forms.DataGridView();
            this.label2 = new System.Windows.Forms.Label();
            this.txtDevId = new System.Windows.Forms.TextBox();
            this.label3 = new System.Windows.Forms.Label();
            this.txtLocalKey = new System.Windows.Forms.TextBox();
            ((System.ComponentModel.ISupportInitialize)(this.dgvDevices)).BeginInit();
            this.panel1.SuspendLayout();
            this.panel3.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.splitContainer1)).BeginInit();
            this.splitContainer1.Panel1.SuspendLayout();
            this.splitContainer1.Panel2.SuspendLayout();
            this.splitContainer1.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvDps)).BeginInit();
            this.SuspendLayout();
            // 
            // btnStartDiscovery
            // 
            this.btnStartDiscovery.Dock = System.Windows.Forms.DockStyle.Left;
            this.btnStartDiscovery.Location = new System.Drawing.Point(123, 0);
            this.btnStartDiscovery.Margin = new System.Windows.Forms.Padding(10, 3, 10, 3);
            this.btnStartDiscovery.Name = "btnStartDiscovery";
            this.btnStartDiscovery.Size = new System.Drawing.Size(123, 58);
            this.btnStartDiscovery.TabIndex = 0;
            this.btnStartDiscovery.Text = "Start discovery";
            this.btnStartDiscovery.UseVisualStyleBackColor = true;
            this.btnStartDiscovery.Click += new System.EventHandler(this.btnStartDiscovery_Click);
            // 
            // btnStopDiscovery
            // 
            this.btnStopDiscovery.Dock = System.Windows.Forms.DockStyle.Left;
            this.btnStopDiscovery.Location = new System.Drawing.Point(0, 0);
            this.btnStopDiscovery.Margin = new System.Windows.Forms.Padding(10, 3, 10, 3);
            this.btnStopDiscovery.Name = "btnStopDiscovery";
            this.btnStopDiscovery.Size = new System.Drawing.Size(123, 58);
            this.btnStopDiscovery.TabIndex = 1;
            this.btnStopDiscovery.Text = "Stop discovery";
            this.btnStopDiscovery.UseVisualStyleBackColor = true;
            this.btnStopDiscovery.Click += new System.EventHandler(this.btnStopDiscovery_Click);
            // 
            // dgvDevices
            // 
            this.dgvDevices.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.dgvDevices.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgvDevices.Location = new System.Drawing.Point(0, 0);
            this.dgvDevices.Name = "dgvDevices";
            this.dgvDevices.Size = new System.Drawing.Size(748, 498);
            this.dgvDevices.TabIndex = 3;
            // 
            // panel1
            // 
            this.panel1.Controls.Add(this.btnHeatPumpParameters);
            this.panel1.Controls.Add(this.btnDpsMonitor);
            this.panel1.Controls.Add(this.btnConnect);
            this.panel1.Controls.Add(this.btnStartDiscovery);
            this.panel1.Controls.Add(this.btnStopDiscovery);
            this.panel1.Dock = System.Windows.Forms.DockStyle.Top;
            this.panel1.Location = new System.Drawing.Point(0, 0);
            this.panel1.Name = "panel1";
            this.panel1.Size = new System.Drawing.Size(1468, 58);
            this.panel1.TabIndex = 4;
            // 
            // btnHeatPumpParameters
            // 
            this.btnHeatPumpParameters.Dock = System.Windows.Forms.DockStyle.Left;
            this.btnHeatPumpParameters.Location = new System.Drawing.Point(492, 0);
            this.btnHeatPumpParameters.Margin = new System.Windows.Forms.Padding(10, 3, 10, 3);
            this.btnHeatPumpParameters.Name = "btnHeatPumpParameters";
            this.btnHeatPumpParameters.Size = new System.Drawing.Size(123, 58);
            this.btnHeatPumpParameters.TabIndex = 6;
            this.btnHeatPumpParameters.Text = "Heat Pump Parameters";
            this.btnHeatPumpParameters.UseVisualStyleBackColor = true;
            this.btnHeatPumpParameters.Click += new System.EventHandler(this.btnHeatPumpParameters_Click);
            // 
            // btnDpsMonitor
            // 
            this.btnDpsMonitor.Dock = System.Windows.Forms.DockStyle.Left;
            this.btnDpsMonitor.Location = new System.Drawing.Point(369, 0);
            this.btnDpsMonitor.Margin = new System.Windows.Forms.Padding(10, 3, 10, 3);
            this.btnDpsMonitor.Name = "btnDpsMonitor";
            this.btnDpsMonitor.Size = new System.Drawing.Size(123, 58);
            this.btnDpsMonitor.TabIndex = 5;
            this.btnDpsMonitor.Text = "Monitor DPS";
            this.btnDpsMonitor.UseVisualStyleBackColor = true;
            this.btnDpsMonitor.Click += new System.EventHandler(this.btnDpsMonitor_Click);
            // 
            // btnConnect
            // 
            this.btnConnect.Dock = System.Windows.Forms.DockStyle.Left;
            this.btnConnect.Location = new System.Drawing.Point(246, 0);
            this.btnConnect.Margin = new System.Windows.Forms.Padding(10, 3, 10, 3);
            this.btnConnect.Name = "btnConnect";
            this.btnConnect.Size = new System.Drawing.Size(123, 58);
            this.btnConnect.TabIndex = 3;
            this.btnConnect.Text = "Połącz z licznikiem";
            this.btnConnect.UseVisualStyleBackColor = true;
            this.btnConnect.Click += new System.EventHandler(this.btnConnect_Click);
            // 
            // btnConnectHeatPump
            // 
            this.btnConnectHeatPump.Location = new System.Drawing.Point(615, 0);
            this.btnConnectHeatPump.Margin = new System.Windows.Forms.Padding(10, 3, 10, 3);
            this.btnConnectHeatPump.Name = "btnConnectHeatPump";
            this.btnConnectHeatPump.Size = new System.Drawing.Size(123, 58);
            this.btnConnectHeatPump.TabIndex = 4;
            this.btnConnectHeatPump.Text = "Połącz z pompą ciepła";
            this.btnConnectHeatPump.UseVisualStyleBackColor = true;
            this.btnConnectHeatPump.Click += new System.EventHandler(this.btnConnectHeatPump_Click);
            // 
            // panel3
            // 
            this.panel3.Controls.Add(this.label3);
            this.panel3.Controls.Add(this.txtLocalKey);
            this.panel3.Controls.Add(this.label2);
            this.panel3.Controls.Add(this.txtDevId);
            this.panel3.Controls.Add(this.label1);
            this.panel3.Controls.Add(this.txtIpAddress);
            this.panel3.Controls.Add(this.btnConnectHeatPump);
            this.panel3.Dock = System.Windows.Forms.DockStyle.Top;
            this.panel3.Location = new System.Drawing.Point(0, 58);
            this.panel3.Name = "panel3";
            this.panel3.Size = new System.Drawing.Size(1468, 68);
            this.panel3.TabIndex = 0;
            // 
            // label1
            // 
            this.label1.AutoSize = true;
            this.label1.Location = new System.Drawing.Point(13, 12);
            this.label1.Name = "label1";
            this.label1.Size = new System.Drawing.Size(17, 13);
            this.label1.TabIndex = 2;
            this.label1.Text = "IP";
            // 
            // txtIpAddress
            // 
            this.txtIpAddress.Location = new System.Drawing.Point(36, 8);
            this.txtIpAddress.Name = "txtIpAddress";
            this.txtIpAddress.Size = new System.Drawing.Size(136, 20);
            this.txtIpAddress.TabIndex = 0;
            // 
            // splitContainer1
            // 
            this.splitContainer1.Dock = System.Windows.Forms.DockStyle.Fill;
            this.splitContainer1.Location = new System.Drawing.Point(0, 126);
            this.splitContainer1.Name = "splitContainer1";
            // 
            // splitContainer1.Panel1
            // 
            this.splitContainer1.Panel1.Controls.Add(this.dgvDevices);
            // 
            // splitContainer1.Panel2
            // 
            this.splitContainer1.Panel2.Controls.Add(this.dgvDps);
            this.splitContainer1.Size = new System.Drawing.Size(1468, 498);
            this.splitContainer1.SplitterDistance = 748;
            this.splitContainer1.TabIndex = 6;
            // 
            // dgvDps
            // 
            this.dgvDps.AllowUserToAddRows = false;
            this.dgvDps.AllowUserToDeleteRows = false;
            this.dgvDps.AutoSizeColumnsMode = System.Windows.Forms.DataGridViewAutoSizeColumnsMode.Fill;
            this.dgvDps.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.dgvDps.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgvDps.Location = new System.Drawing.Point(0, 0);
            this.dgvDps.MultiSelect = false;
            this.dgvDps.Name = "dgvDps";
            this.dgvDps.ReadOnly = true;
            this.dgvDps.RowHeadersVisible = false;
            this.dgvDps.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dgvDps.Size = new System.Drawing.Size(716, 498);
            this.dgvDps.TabIndex = 0;
            // 
            // label2
            // 
            this.label2.AutoSize = true;
            this.label2.Location = new System.Drawing.Point(188, 12);
            this.label2.Name = "label2";
            this.label2.Size = new System.Drawing.Size(52, 13);
            this.label2.TabIndex = 6;
            this.label2.Text = "DeviceID";
            // 
            // txtDevId
            // 
            this.txtDevId.Location = new System.Drawing.Point(246, 9);
            this.txtDevId.Name = "txtDevId";
            this.txtDevId.Size = new System.Drawing.Size(136, 20);
            this.txtDevId.TabIndex = 5;
            // 
            // label3
            // 
            this.label3.AutoSize = true;
            this.label3.Location = new System.Drawing.Point(403, 12);
            this.label3.Name = "label3";
            this.label3.Size = new System.Drawing.Size(51, 13);
            this.label3.TabIndex = 8;
            this.label3.Text = "LocalKey";
            // 
            // txtLocalKey
            // 
            this.txtLocalKey.Location = new System.Drawing.Point(461, 9);
            this.txtLocalKey.Name = "txtLocalKey";
            this.txtLocalKey.Size = new System.Drawing.Size(123, 20);
            this.txtLocalKey.TabIndex = 7;
            // 
            // Form1
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(1468, 624);
            this.Controls.Add(this.splitContainer1);
            this.Controls.Add(this.panel3);
            this.Controls.Add(this.panel1);
            this.Name = "Form1";
            this.Text = "Form1";
            ((System.ComponentModel.ISupportInitialize)(this.dgvDevices)).EndInit();
            this.panel1.ResumeLayout(false);
            this.panel3.ResumeLayout(false);
            this.panel3.PerformLayout();
            this.splitContainer1.Panel1.ResumeLayout(false);
            this.splitContainer1.Panel2.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.splitContainer1)).EndInit();
            this.splitContainer1.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.dgvDps)).EndInit();
            this.ResumeLayout(false);

        }

        #endregion

        private System.Windows.Forms.Button btnStartDiscovery;
        private System.Windows.Forms.Button btnStopDiscovery;
        private System.Windows.Forms.DataGridView dgvDevices;
        private System.Windows.Forms.Panel panel1;
        private System.Windows.Forms.Panel panel3;
        private System.Windows.Forms.TextBox txtIpAddress;
        private System.Windows.Forms.Button btnConnect;
        private System.Windows.Forms.SplitContainer splitContainer1;
        private System.Windows.Forms.DataGridView dgvDps;
        private System.Windows.Forms.Button btnConnectHeatPump;
        private System.Windows.Forms.Button btnDpsMonitor;
        private System.Windows.Forms.Button btnHeatPumpParameters;
        private System.Windows.Forms.Label label1;
        private System.Windows.Forms.Label label2;
        private System.Windows.Forms.TextBox txtDevId;
        private System.Windows.Forms.Label label3;
        private System.Windows.Forms.TextBox txtLocalKey;
    }
}

