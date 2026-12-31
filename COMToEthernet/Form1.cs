using COMToEthernet.Views;

namespace COMToEthernet
{
    public partial class Form1 : Form
    {
        private readonly SynchronizationContext _uiContext;
        private readonly ChannelManager _channels;
        private readonly AppSettings _loadedSettings;
        private readonly string? _configWarning;

        public Form1()
        {
            InitializeComponent();
            lblVersion.Text = $"V{typeof(Form1).Assembly.GetName().Version!.ToString(3)}";
            _uiContext = SynchronizationContext.Current!;
            _loadedSettings = ConfigStore.Load(out _configWarning);
            _channels = new ChannelManager(_loadedSettings);
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            ShowDashboard();
            if (_channels.Settings.RunWhenStart) _channels.StartEnabled();
            if (_channels.Settings.HideApp)
            {
                this.ShowInTaskbar = false;
                this.Hide();
            }
        }

        private void btDashboard_Click(object sender, EventArgs e)
        {
            if (!btDashboard.IsActive) ShowDashboard();
        }
        private void btSettings_Click(object sender, EventArgs e)
        {
            if (!btSettings.IsActive && AskSettingsPassword()) ShowView(new SettingsView(_channels), btSettings);
        }
        private void ShowDashboard()
        {
            // Once the user has saved the settings, the warning is outdated
            string? warning = _channels.Settings == _loadedSettings ? _configWarning : null;
            ShowView(new DashboardView(_channels, warning), btDashboard);
        }
        private void ShowView(UserControl view, Controls.SidebarButton button)
        {
            btDashboard.IsActive = button == btDashboard;
            btSettings.IsActive = button == btSettings;

            // Dispose also removes the view from the panel
            while (pnlContent.Controls.Count > 0) pnlContent.Controls[0].Dispose();
            view.Dock = DockStyle.Fill;
            pnlContent.Controls.Add(view);
        }
        // Only prevents accidental changes: the password is stored as plain text in appsettings.json
        private bool AskSettingsPassword()
        {
            using var dialog = new Form
            {
                Text = "Settings - Enter Password",
                ClientSize = new Size(300, 80),
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false,
                ShowInTaskbar = false
            };
            var tbxPassword = new TextBox { UseSystemPasswordChar = true, Location = new Point(12, 12), Width = 276 };
            var btOk = new Button { Text = "OK", DialogResult = DialogResult.OK, Location = new Point(213, 44) };
            dialog.Controls.Add(tbxPassword);
            dialog.Controls.Add(btOk);
            dialog.AcceptButton = btOk;

            if (dialog.ShowDialog(this) != DialogResult.OK) return false;
            if (tbxPassword.Text == _channels.Settings.SettingsPassword) return true;
            MessageBox.Show("Incorrect password.", "COMToEthernet", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }

        private void Form1_Resize(object sender, EventArgs e)
        {
            if (WindowState == FormWindowState.Minimized)
            {
                this.ShowInTaskbar = false;
                this.Hide();
            }
        }
        private void Form1_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true; // Cancel the default close behavior
                this.WindowState = FormWindowState.Minimized; // Minimize the form
            }
            else
            {
                // No such line before the next start: the app crashed, was killed or the PC lost power
                Logger.Log($"App closed ({e.CloseReason}).");
            }
        }
        private void notifyIcon1_MouseDoubleClick(object sender, MouseEventArgs e)
        {
            ShowWindow();
        }
        private void mnuOpen_Click(object sender, EventArgs e)
        {
            ShowWindow();
        }
        private void mnuExit_Click(object sender, EventArgs e)
        {
            // A driver that hangs must not prevent the exit
            ChannelManager.StopAsync(_channels.Gateways).Wait(5000);
            Application.Exit();
        }
        // Called from a background thread when the app is started a second time
        public void ShowWindow()
        {
            _uiContext.Post(_ =>
            {
                if (IsDisposed) return;
                this.Show();
                this.ShowInTaskbar = true;
                this.WindowState = FormWindowState.Normal;
                this.Activate();
            }, null);
        }
    }
}
