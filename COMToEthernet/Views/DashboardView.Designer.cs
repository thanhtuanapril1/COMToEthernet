namespace COMToEthernet.Views
{
    partial class DashboardView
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
            components = new System.ComponentModel.Container();
            timer1 = new System.Windows.Forms.Timer(components);
            lblTitle = new Label();
            pnlSeparator = new Panel();
            flpToolbar = new FlowLayoutPanel();
            btStartAll = new Button();
            btStopAll = new Button();
            lblWarning = new Label();
            splitContainer1 = new SplitContainer();
            lvChannels = new ListView();
            colCOM = new ColumnHeader();
            colTCP = new ColumnHeader();
            colStatus = new ColumnHeader();
            colClients = new ColumnHeader();
            colError = new ColumnHeader();
            flpChannel = new FlowLayoutPanel();
            lblChannel = new Label();
            btStart = new Button();
            btStop = new Button();
            tlpReceived = new TableLayoutPanel();
            lblTCPReceived = new Label();
            lblCOMReceived = new Label();
            txtTCPReceived = new TextBox();
            txtCOMReceived = new TextBox();
            ((System.ComponentModel.ISupportInitialize)splitContainer1).BeginInit();
            splitContainer1.Panel1.SuspendLayout();
            splitContainer1.Panel2.SuspendLayout();
            splitContainer1.SuspendLayout();
            flpToolbar.SuspendLayout();
            flpChannel.SuspendLayout();
            tlpReceived.SuspendLayout();
            SuspendLayout();
            // 
            // timer1
            // 
            timer1.Interval = 500;
            timer1.Tick += timer1_Tick;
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
            lblTitle.Text = "Dashboard";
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
            flpToolbar.Controls.Add(btStartAll);
            flpToolbar.Controls.Add(btStopAll);
            flpToolbar.Controls.Add(lblWarning);
            flpToolbar.Dock = DockStyle.Top;
            flpToolbar.Name = "flpToolbar";
            flpToolbar.Padding = new Padding(12, 7, 12, 7);
            flpToolbar.Size = new Size(840, 42);
            flpToolbar.WrapContents = false;
            // 
            // btStartAll
            // 
            btStartAll.BackColor = AppTheme.AccentPrimary;
            btStartAll.Cursor = Cursors.Hand;
            btStartAll.FlatAppearance.BorderSize = 0;
            btStartAll.FlatStyle = FlatStyle.Flat;
            btStartAll.ForeColor = Color.White;
            btStartAll.Margin = new Padding(0, 0, 8, 0);
            btStartAll.Name = "btStartAll";
            btStartAll.Size = new Size(90, 28);
            btStartAll.Text = "Start all";
            btStartAll.UseVisualStyleBackColor = false;
            btStartAll.Click += btStartAll_Click;
            // 
            // btStopAll
            // 
            btStopAll.BackColor = AppTheme.Surface;
            btStopAll.Cursor = Cursors.Hand;
            btStopAll.FlatAppearance.BorderSize = 1;
            btStopAll.FlatStyle = FlatStyle.Flat;
            btStopAll.ForeColor = AppTheme.TextPrimary;
            btStopAll.Margin = new Padding(0, 0, 8, 0);
            btStopAll.Name = "btStopAll";
            btStopAll.Size = new Size(90, 28);
            btStopAll.Text = "Stop all";
            btStopAll.UseVisualStyleBackColor = false;
            btStopAll.Click += btStopAll_Click;
            // 
            // lblWarning
            // 
            lblWarning.AutoSize = true;
            lblWarning.ForeColor = AppTheme.StateError;
            lblWarning.Margin = new Padding(8, 6, 0, 0);
            lblWarning.Name = "lblWarning";
            lblWarning.Text = "";
            // 
            // splitContainer1
            // 
            splitContainer1.Dock = DockStyle.Fill;
            splitContainer1.Name = "splitContainer1";
            splitContainer1.Orientation = Orientation.Horizontal;
            splitContainer1.Panel1.Controls.Add(lvChannels);
            splitContainer1.Panel1MinSize = 80;
            splitContainer1.Panel2.Controls.Add(tlpReceived);
            splitContainer1.Panel2.Controls.Add(flpChannel);
            splitContainer1.Panel2MinSize = 120;
            splitContainer1.Size = new Size(840, 513);
            splitContainer1.SplitterDistance = 260;
            // 
            // lvChannels
            // 
            lvChannels.BorderStyle = BorderStyle.None;
            lvChannels.Columns.AddRange(new ColumnHeader[] { colCOM, colTCP, colStatus, colClients, colError });
            lvChannels.Dock = DockStyle.Fill;
            lvChannels.FullRowSelect = true;
            lvChannels.HideSelection = false;
            lvChannels.MultiSelect = false;
            lvChannels.Name = "lvChannels";
            lvChannels.UseCompatibleStateImageBehavior = false;
            lvChannels.View = View.Details;
            lvChannels.SelectedIndexChanged += lvChannels_SelectedIndexChanged;
            lvChannels.Resize += lvChannels_Resize;
            // 
            // colCOM
            // 
            colCOM.Text = "COM";
            colCOM.Width = 80;
            // 
            // colTCP
            // 
            colTCP.Text = "TCP port";
            colTCP.Width = 80;
            // 
            // colStatus
            // 
            colStatus.Text = "Status";
            colStatus.Width = 110;
            // 
            // colClients
            // 
            colClients.Text = "Clients";
            colClients.Width = 70;
            // 
            // colError
            // 
            colError.Text = "Last error";
            colError.Width = 470;
            // 
            // flpChannel
            // 
            flpChannel.Controls.Add(lblChannel);
            flpChannel.Controls.Add(btStart);
            flpChannel.Controls.Add(btStop);
            flpChannel.Dock = DockStyle.Top;
            flpChannel.Name = "flpChannel";
            flpChannel.Padding = new Padding(12, 7, 12, 7);
            flpChannel.Size = new Size(840, 42);
            flpChannel.WrapContents = false;
            // 
            // lblChannel
            // 
            lblChannel.AutoSize = true;
            lblChannel.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            lblChannel.ForeColor = AppTheme.TextPrimary;
            lblChannel.Margin = new Padding(0, 6, 16, 0);
            lblChannel.Name = "lblChannel";
            lblChannel.Text = "";
            // 
            // btStart
            // 
            btStart.BackColor = AppTheme.Surface;
            btStart.Cursor = Cursors.Hand;
            btStart.FlatAppearance.BorderSize = 1;
            btStart.FlatStyle = FlatStyle.Flat;
            btStart.ForeColor = AppTheme.TextPrimary;
            btStart.Margin = new Padding(0, 0, 8, 0);
            btStart.Name = "btStart";
            btStart.Size = new Size(70, 28);
            btStart.Text = "Start";
            btStart.UseVisualStyleBackColor = false;
            btStart.Click += btStart_Click;
            // 
            // btStop
            // 
            btStop.BackColor = AppTheme.Surface;
            btStop.Cursor = Cursors.Hand;
            btStop.FlatAppearance.BorderSize = 1;
            btStop.FlatStyle = FlatStyle.Flat;
            btStop.ForeColor = AppTheme.TextPrimary;
            btStop.Margin = new Padding(0, 0, 8, 0);
            btStop.Name = "btStop";
            btStop.Size = new Size(70, 28);
            btStop.Text = "Stop";
            btStop.UseVisualStyleBackColor = false;
            btStop.Click += btStop_Click;
            // 
            // tlpReceived
            // 
            tlpReceived.ColumnCount = 2;
            tlpReceived.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            tlpReceived.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            tlpReceived.Controls.Add(lblTCPReceived, 0, 0);
            tlpReceived.Controls.Add(lblCOMReceived, 1, 0);
            tlpReceived.Controls.Add(txtTCPReceived, 0, 1);
            tlpReceived.Controls.Add(txtCOMReceived, 1, 1);
            tlpReceived.Dock = DockStyle.Fill;
            tlpReceived.Name = "tlpReceived";
            tlpReceived.Padding = new Padding(8, 0, 8, 8);
            tlpReceived.RowCount = 2;
            tlpReceived.RowStyles.Add(new RowStyle());
            tlpReceived.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            // 
            // lblTCPReceived
            // 
            lblTCPReceived.AutoSize = true;
            lblTCPReceived.ForeColor = AppTheme.TextSecondary;
            lblTCPReceived.Margin = new Padding(4, 0, 0, 0);
            lblTCPReceived.Name = "lblTCPReceived";
            lblTCPReceived.Text = "Received from TCP";
            // 
            // lblCOMReceived
            // 
            lblCOMReceived.AutoSize = true;
            lblCOMReceived.ForeColor = AppTheme.TextSecondary;
            lblCOMReceived.Margin = new Padding(4, 0, 0, 0);
            lblCOMReceived.Name = "lblCOMReceived";
            lblCOMReceived.Text = "Received from COM";
            // 
            // txtTCPReceived
            // 
            txtTCPReceived.BackColor = Color.White;
            txtTCPReceived.Dock = DockStyle.Fill;
            txtTCPReceived.Font = new Font("Consolas", 9F);
            txtTCPReceived.ForeColor = AppTheme.TextPrimary;
            txtTCPReceived.Margin = new Padding(4);
            txtTCPReceived.MaxLength = 0;
            txtTCPReceived.Multiline = true;
            txtTCPReceived.Name = "txtTCPReceived";
            txtTCPReceived.ReadOnly = true;
            txtTCPReceived.ScrollBars = ScrollBars.Vertical;
            // 
            // txtCOMReceived
            // 
            txtCOMReceived.BackColor = Color.White;
            txtCOMReceived.Dock = DockStyle.Fill;
            txtCOMReceived.Font = new Font("Consolas", 9F);
            txtCOMReceived.ForeColor = AppTheme.TextPrimary;
            txtCOMReceived.Margin = new Padding(4);
            txtCOMReceived.MaxLength = 0;
            txtCOMReceived.Multiline = true;
            txtCOMReceived.Name = "txtCOMReceived";
            txtCOMReceived.ReadOnly = true;
            txtCOMReceived.ScrollBars = ScrollBars.Vertical;
            // 
            // DashboardView
            // 
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            BackColor = AppTheme.Background;
            Controls.Add(splitContainer1);
            Controls.Add(flpToolbar);
            Controls.Add(pnlSeparator);
            Controls.Add(lblTitle);
            Name = "DashboardView";
            Size = new Size(840, 600);
            splitContainer1.Panel1.ResumeLayout(false);
            splitContainer1.Panel2.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)splitContainer1).EndInit();
            splitContainer1.ResumeLayout(false);
            flpToolbar.ResumeLayout(false);
            flpToolbar.PerformLayout();
            flpChannel.ResumeLayout(false);
            flpChannel.PerformLayout();
            tlpReceived.ResumeLayout(false);
            tlpReceived.PerformLayout();
            ResumeLayout(false);
        }

        #endregion

        private System.Windows.Forms.Timer timer1;
        private Label lblTitle;
        private Panel pnlSeparator;
        private FlowLayoutPanel flpToolbar;
        private Button btStartAll;
        private Button btStopAll;
        private Label lblWarning;
        private SplitContainer splitContainer1;
        private ListView lvChannels;
        private ColumnHeader colCOM;
        private ColumnHeader colTCP;
        private ColumnHeader colStatus;
        private ColumnHeader colClients;
        private ColumnHeader colError;
        private FlowLayoutPanel flpChannel;
        private Label lblChannel;
        private Button btStart;
        private Button btStop;
        private TableLayoutPanel tlpReceived;
        private Label lblTCPReceived;
        private Label lblCOMReceived;
        private TextBox txtTCPReceived;
        private TextBox txtCOMReceived;
    }
}
