namespace MojaTuya
{
    partial class HeatPumpParametersForm
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            this.flpParameterGroups = new System.Windows.Forms.FlowLayoutPanel();
            this.flpStatusGroups = new System.Windows.Forms.FlowLayoutPanel();
            this.statusStrip = new System.Windows.Forms.StatusStrip();
            this.lblStatus = new System.Windows.Forms.ToolStripStatusLabel();
            this.dgvParameters = new System.Windows.Forms.DataGridView();
            this.statusStrip.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvParameters)).BeginInit();
            this.SuspendLayout();
            // 
            // flpParameterGroups
            // 
            this.flpParameterGroups.AutoSize = true;
            this.flpParameterGroups.Dock = System.Windows.Forms.DockStyle.Top;
            this.flpParameterGroups.Location = new System.Drawing.Point(0, 0);
            this.flpParameterGroups.Name = "flpParameterGroups";
            this.flpParameterGroups.Size = new System.Drawing.Size(1728, 0);
            this.flpParameterGroups.TabIndex = 0;
            // 
            // flpStatusGroups
            // 
            this.flpStatusGroups.Dock = System.Windows.Forms.DockStyle.Top;
            this.flpStatusGroups.Location = new System.Drawing.Point(0, 0);
            this.flpStatusGroups.Name = "flpStatusGroups";
            this.flpStatusGroups.Size = new System.Drawing.Size(1728, 58);
            this.flpStatusGroups.TabIndex = 1;
            // 
            // statusStrip
            // 
            this.statusStrip.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.lblStatus});
            this.statusStrip.Location = new System.Drawing.Point(0, 486);
            this.statusStrip.Name = "statusStrip";
            this.statusStrip.Size = new System.Drawing.Size(1728, 22);
            this.statusStrip.TabIndex = 2;
            this.statusStrip.Text = "statusStrip1";
            // 
            // lblStatus
            // 
            this.lblStatus.Name = "lblStatus";
            this.lblStatus.Size = new System.Drawing.Size(67, 17);
            this.lblStatus.Text = "Rozłączono";
            // 
            // dgvParameters
            // 
            this.dgvParameters.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.dgvParameters.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgvParameters.Location = new System.Drawing.Point(0, 58);
            this.dgvParameters.Name = "dgvParameters";
            this.dgvParameters.Size = new System.Drawing.Size(1728, 428);
            this.dgvParameters.TabIndex = 3;
            // 
            // HeatPumpParametersForm
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(1728, 508);
            this.Controls.Add(this.dgvParameters);
            this.Controls.Add(this.statusStrip);
            this.Controls.Add(this.flpStatusGroups);
            this.Controls.Add(this.flpParameterGroups);
            this.Name = "HeatPumpParametersForm";
            this.Text = "HeatPumpParametersForm";
            this.statusStrip.ResumeLayout(false);
            this.statusStrip.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvParameters)).EndInit();
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.FlowLayoutPanel flpParameterGroups;
        private System.Windows.Forms.FlowLayoutPanel flpStatusGroups;
        private System.Windows.Forms.StatusStrip statusStrip;
        private System.Windows.Forms.ToolStripStatusLabel lblStatus;
        private System.Windows.Forms.DataGridView dgvParameters;
    }
}