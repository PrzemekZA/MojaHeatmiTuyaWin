namespace MojaTuya
{
    partial class DpsMonitorForm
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
            this.splitContainer1 = new System.Windows.Forms.SplitContainer();
            this.btnClearChanges = new System.Windows.Forms.Button();
            this.dgvMonitor = new System.Windows.Forms.DataGridView();
            this.btnCopyData = new System.Windows.Forms.Button();
            ((System.ComponentModel.ISupportInitialize)(this.splitContainer1)).BeginInit();
            this.splitContainer1.Panel1.SuspendLayout();
            this.splitContainer1.Panel2.SuspendLayout();
            this.splitContainer1.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvMonitor)).BeginInit();
            this.SuspendLayout();
            // 
            // splitContainer1
            // 
            this.splitContainer1.Dock = System.Windows.Forms.DockStyle.Fill;
            this.splitContainer1.Location = new System.Drawing.Point(0, 0);
            this.splitContainer1.Name = "splitContainer1";
            this.splitContainer1.Orientation = System.Windows.Forms.Orientation.Horizontal;
            // 
            // splitContainer1.Panel1
            // 
            this.splitContainer1.Panel1.Controls.Add(this.btnCopyData);
            this.splitContainer1.Panel1.Controls.Add(this.btnClearChanges);
            // 
            // splitContainer1.Panel2
            // 
            this.splitContainer1.Panel2.Controls.Add(this.dgvMonitor);
            this.splitContainer1.Size = new System.Drawing.Size(1797, 476);
            this.splitContainer1.SplitterDistance = 57;
            this.splitContainer1.TabIndex = 0;
            // 
            // btnClearChanges
            // 
            this.btnClearChanges.Dock = System.Windows.Forms.DockStyle.Left;
            this.btnClearChanges.Location = new System.Drawing.Point(0, 0);
            this.btnClearChanges.Name = "btnClearChanges";
            this.btnClearChanges.Size = new System.Drawing.Size(75, 57);
            this.btnClearChanges.TabIndex = 0;
            this.btnClearChanges.Text = "Clear Changes";
            this.btnClearChanges.UseVisualStyleBackColor = true;
            // 
            // dgvMonitor
            // 
            this.dgvMonitor.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.dgvMonitor.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgvMonitor.Location = new System.Drawing.Point(0, 0);
            this.dgvMonitor.Name = "dgvMonitor";
            this.dgvMonitor.Size = new System.Drawing.Size(1797, 415);
            this.dgvMonitor.TabIndex = 0;
            // 
            // btnCopyData
            // 
            this.btnCopyData.Dock = System.Windows.Forms.DockStyle.Left;
            this.btnCopyData.Location = new System.Drawing.Point(75, 0);
            this.btnCopyData.Name = "btnCopyData";
            this.btnCopyData.Size = new System.Drawing.Size(75, 57);
            this.btnCopyData.TabIndex = 1;
            this.btnCopyData.Text = "Copy Data";
            this.btnCopyData.UseVisualStyleBackColor = true;
            // 
            // DpsMonitorForm
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(1797, 476);
            this.Controls.Add(this.splitContainer1);
            this.Name = "DpsMonitorForm";
            this.Text = "DpsMonitorForm";
            this.splitContainer1.Panel1.ResumeLayout(false);
            this.splitContainer1.Panel2.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.splitContainer1)).EndInit();
            this.splitContainer1.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.dgvMonitor)).EndInit();
            this.ResumeLayout(false);

        }

        #endregion

        private System.Windows.Forms.SplitContainer splitContainer1;
        private System.Windows.Forms.DataGridView dgvMonitor;
        private System.Windows.Forms.Button btnClearChanges;
        private System.Windows.Forms.Button btnCopyData;
    }
}