namespace COMToEthernet
{
    partial class Form1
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
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(Form1));
            pnlSidebar = new Panel();
            btDashboard = new Controls.SidebarButton();
            btSettings = new Controls.SidebarButton();
            lblAppName = new Label();
            pictureBox1 = new PictureBox();
            lblVersion = new Label();
            pnlContent = new Panel();
            notifyIcon1 = new NotifyIcon(components);
            contextMenuStrip1 = new ContextMenuStrip(components);
            mnuOpen = new ToolStripMenuItem();
            mnuExit = new ToolStripMenuItem();
            pnlSidebar.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)pictureBox1).BeginInit();
            contextMenuStrip1.SuspendLayout();
            SuspendLayout();
            // 
            // pnlSidebar
            // 
            pnlSidebar.BackColor = AppTheme.Sidebar;
            pnlSidebar.Controls.Add(btSettings);
            pnlSidebar.Controls.Add(btDashboard);
            pnlSidebar.Controls.Add(lblAppName);
            pnlSidebar.Controls.Add(pictureBox1);
            pnlSidebar.Controls.Add(lblVersion);
            pnlSidebar.Dock = DockStyle.Left;
            pnlSidebar.Name = "pnlSidebar";
            pnlSidebar.Size = new Size(160, 600);
            // 
            // btDashboard
            // 
            btDashboard.Name = "btDashboard";
            btDashboard.Size = new Size(160, 44);
            btDashboard.TabIndex = 0;
            btDashboard.Text = "Dashboard";
            btDashboard.Click += btDashboard_Click;
            // 
            // btSettings
            // 
            btSettings.Name = "btSettings";
            btSettings.Size = new Size(160, 44);
            btSettings.TabIndex = 1;
            btSettings.Text = "Settings";
            btSettings.Click += btSettings_Click;
            // 
            // lblAppName
            // 
            lblAppName.Dock = DockStyle.Top;
            lblAppName.Font = new Font("Segoe UI", 11F, FontStyle.Bold);
            lblAppName.ForeColor = Color.White;
            lblAppName.Name = "lblAppName";
            lblAppName.Size = new Size(160, 56);
            lblAppName.Text = "COMToEthernet";
            lblAppName.TextAlign = ContentAlignment.MiddleCenter;
            // 
            // pictureBox1
            // 
            pictureBox1.Dock = DockStyle.Bottom;
            pictureBox1.Image = Properties.Resources.PigIconRemoveBg;
            pictureBox1.Name = "pictureBox1";
            pictureBox1.Size = new Size(160, 73);
            pictureBox1.SizeMode = PictureBoxSizeMode.Zoom;
            pictureBox1.TabStop = false;
            // 
            // lblVersion
            // 
            lblVersion.Dock = DockStyle.Bottom;
            lblVersion.ForeColor = AppTheme.SidebarText;
            lblVersion.Name = "lblVersion";
            lblVersion.Size = new Size(160, 28);
            lblVersion.Text = "Version";
            lblVersion.TextAlign = ContentAlignment.MiddleCenter;
            // 
            // pnlContent
            // 
            pnlContent.Dock = DockStyle.Fill;
            pnlContent.Name = "pnlContent";
            pnlContent.Size = new Size(840, 600);
            // 
            // notifyIcon1
            // 
            notifyIcon1.ContextMenuStrip = contextMenuStrip1;
            notifyIcon1.Icon = (Icon)resources.GetObject("notifyIcon1.Icon");
            notifyIcon1.Text = "COMToEthernet";
            notifyIcon1.Visible = true;
            notifyIcon1.MouseDoubleClick += notifyIcon1_MouseDoubleClick;
            // 
            // contextMenuStrip1
            // 
            contextMenuStrip1.Items.AddRange(new ToolStripItem[] { mnuOpen, mnuExit });
            contextMenuStrip1.Name = "contextMenuStrip1";
            contextMenuStrip1.Size = new Size(104, 48);
            // 
            // mnuOpen
            // 
            mnuOpen.Name = "mnuOpen";
            mnuOpen.Size = new Size(103, 22);
            mnuOpen.Text = "Open";
            mnuOpen.Click += mnuOpen_Click;
            // 
            // mnuExit
            // 
            mnuExit.Name = "mnuExit";
            mnuExit.Size = new Size(103, 22);
            mnuExit.Text = "Exit";
            mnuExit.Click += mnuExit_Click;
            // 
            // Form1
            // 
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            BackColor = AppTheme.Background;
            ClientSize = new Size(1000, 600);
            Controls.Add(pnlContent);
            Controls.Add(pnlSidebar);
            Icon = (Icon)resources.GetObject("$this.Icon");
            MinimumSize = new Size(800, 450);
            Name = "Form1";
            StartPosition = FormStartPosition.CenterScreen;
            Text = "COMToEthernet";
            FormClosing += Form1_FormClosing;
            Load += Form1_Load;
            Resize += Form1_Resize;
            pnlSidebar.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)pictureBox1).EndInit();
            contextMenuStrip1.ResumeLayout(false);
            ResumeLayout(false);
        }

        #endregion

        private Panel pnlSidebar;
        private Controls.SidebarButton btDashboard;
        private Controls.SidebarButton btSettings;
        private Label lblAppName;
        private PictureBox pictureBox1;
        private Label lblVersion;
        private Panel pnlContent;
        private NotifyIcon notifyIcon1;
        private ContextMenuStrip contextMenuStrip1;
        private ToolStripMenuItem mnuOpen;
        private ToolStripMenuItem mnuExit;
    }
}
