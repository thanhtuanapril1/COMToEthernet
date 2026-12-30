namespace COMToEthernet.Views
{
    partial class SettingsView
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        private void InitializeComponent()
        {
            lblTitle = new Label();
            pnlSeparator = new Panel();
            flpToolbar = new FlowLayoutPanel();
            btFormat = new Button();
            btReset = new Button();
            btSave = new Button();
            lblStatus = new Label();
            rtbJson = new RichTextBox();
            flpPorts = new FlowLayoutPanel();
            lblPorts = new Label();
            tbxPorts = new TextBox();
            btRefresh = new Button();
            flpToolbar.SuspendLayout();
            flpPorts.SuspendLayout();
            SuspendLayout();
            // 
            // lblTitle
            // 
            lblTitle.BackColor = Color.White;
            lblTitle.Dock = DockStyle.Top;
            lblTitle.Font = new Font("Segoe UI", 11F, FontStyle.Bold);
            lblTitle.ForeColor = AppTheme.TextPrimary;
            lblTitle.Name = "lblTitle";
            lblTitle.Padding = new Padding(16, 12, 0, 0);
            lblTitle.Size = new Size(840, 44);
            lblTitle.Text = "Settings";
            // 
            // pnlSeparator
            // 
            pnlSeparator.BackColor = AppTheme.Border;
            pnlSeparator.Dock = DockStyle.Top;
            pnlSeparator.Name = "pnlSeparator";
            pnlSeparator.Size = new Size(840, 1);
            // 
            // flpToolbar
            // 
            flpToolbar.Controls.Add(btFormat);
            flpToolbar.Controls.Add(btReset);
            flpToolbar.Controls.Add(btSave);
            flpToolbar.Controls.Add(lblStatus);
            flpToolbar.Dock = DockStyle.Top;
            flpToolbar.Name = "flpToolbar";
            flpToolbar.Padding = new Padding(12, 7, 12, 7);
            flpToolbar.Size = new Size(840, 42);
            flpToolbar.WrapContents = false;
            // 
            // btFormat
            // 
            btFormat.BackColor = AppTheme.Surface;
            btFormat.Cursor = Cursors.Hand;
            btFormat.FlatAppearance.BorderSize = 1;
            btFormat.FlatStyle = FlatStyle.Flat;
            btFormat.ForeColor = AppTheme.TextPrimary;
            btFormat.Margin = new Padding(0, 0, 8, 0);
            btFormat.Name = "btFormat";
            btFormat.Size = new Size(80, 28);
            btFormat.Text = "Format";
            btFormat.UseVisualStyleBackColor = false;
            btFormat.Click += btFormat_Click;
            // 
            // btReset
            // 
            btReset.BackColor = AppTheme.Surface;
            btReset.Cursor = Cursors.Hand;
            btReset.FlatAppearance.BorderSize = 1;
            btReset.FlatStyle = FlatStyle.Flat;
            btReset.ForeColor = AppTheme.TextPrimary;
            btReset.Margin = new Padding(0, 0, 8, 0);
            btReset.Name = "btReset";
            btReset.Size = new Size(80, 28);
            btReset.Text = "Reset";
            btReset.UseVisualStyleBackColor = false;
            btReset.Click += btReset_Click;
            // 
            // btSave
            // 
            btSave.BackColor = AppTheme.AccentPrimary;
            btSave.Cursor = Cursors.Hand;
            btSave.FlatAppearance.BorderSize = 0;
            btSave.FlatStyle = FlatStyle.Flat;
            btSave.ForeColor = Color.White;
            btSave.Margin = new Padding(0, 0, 16, 0);
            btSave.Name = "btSave";
            btSave.Size = new Size(80, 28);
            btSave.Text = "Save";
            btSave.UseVisualStyleBackColor = false;
            btSave.Click += btSave_Click;
            // 
            // lblStatus
            // 
            lblStatus.AutoSize = true;
            lblStatus.ForeColor = AppTheme.TextSecondary;
            lblStatus.Margin = new Padding(0, 6, 0, 0);
            lblStatus.Name = "lblStatus";
            lblStatus.Text = "";
            // 
            // rtbJson
            // 
            rtbJson.AcceptsTab = true;
            rtbJson.BackColor = Color.White;
            rtbJson.BorderStyle = BorderStyle.None;
            rtbJson.DetectUrls = false;
            rtbJson.Dock = DockStyle.Fill;
            rtbJson.Font = new Font("Consolas", 10F);
            rtbJson.ForeColor = AppTheme.TextPrimary;
            rtbJson.Name = "rtbJson";
            rtbJson.WordWrap = false;
            // 
            // flpPorts
            // 
            flpPorts.Controls.Add(lblPorts);
            flpPorts.Controls.Add(tbxPorts);
            flpPorts.Controls.Add(btRefresh);
            flpPorts.Dock = DockStyle.Bottom;
            flpPorts.Name = "flpPorts";
            flpPorts.Padding = new Padding(12, 7, 12, 7);
            flpPorts.Size = new Size(840, 42);
            flpPorts.WrapContents = false;
            // 
            // lblPorts
            // 
            lblPorts.AutoSize = true;
            lblPorts.ForeColor = AppTheme.TextSecondary;
            lblPorts.Margin = new Padding(0, 6, 8, 0);
            lblPorts.Name = "lblPorts";
            lblPorts.Text = "COM ports on this PC:";
            // 
            // tbxPorts
            // 
            tbxPorts.Margin = new Padding(0, 3, 8, 0);
            tbxPorts.Name = "tbxPorts";
            tbxPorts.ReadOnly = true;
            tbxPorts.Size = new Size(500, 23);
            // 
            // btRefresh
            // 
            btRefresh.BackColor = AppTheme.Surface;
            btRefresh.Cursor = Cursors.Hand;
            btRefresh.FlatAppearance.BorderSize = 1;
            btRefresh.FlatStyle = FlatStyle.Flat;
            btRefresh.ForeColor = AppTheme.TextPrimary;
            btRefresh.Margin = new Padding(0, 0, 8, 0);
            btRefresh.Name = "btRefresh";
            btRefresh.Size = new Size(80, 28);
            btRefresh.Text = "Refresh";
            btRefresh.UseVisualStyleBackColor = false;
            btRefresh.Click += btRefresh_Click;
            // 
            // SettingsView
            // 
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            BackColor = AppTheme.Background;
            Controls.Add(rtbJson);
            Controls.Add(flpPorts);
            Controls.Add(flpToolbar);
            Controls.Add(pnlSeparator);
            Controls.Add(lblTitle);
            Name = "SettingsView";
            Size = new Size(840, 600);
            flpToolbar.ResumeLayout(false);
            flpToolbar.PerformLayout();
            flpPorts.ResumeLayout(false);
            flpPorts.PerformLayout();
            ResumeLayout(false);
        }

        #endregion

        private Label lblTitle;
        private Panel pnlSeparator;
        private FlowLayoutPanel flpToolbar;
        private Button btFormat;
        private Button btReset;
        private Button btSave;
        private Label lblStatus;
        private RichTextBox rtbJson;
        private FlowLayoutPanel flpPorts;
        private Label lblPorts;
        private TextBox tbxPorts;
        private Button btRefresh;
    }
}
