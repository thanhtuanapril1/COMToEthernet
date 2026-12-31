namespace COMToEthernet.Views
{
    public partial class DashboardView : UserControl
    {
        private readonly ChannelManager? _channels;
        private Gateway? _shown;
        private long _tcpPosition;
        private long _comPosition;

        // For the Visual Studio designer
        public DashboardView()
        {
            InitializeComponent();
        }

        public DashboardView(ChannelManager channels, string? warning) : this()
        {
            // The panel only arranges its content when it is resized. That does not happen when the window
            // still has its initial size
            splitContainer1.Panel2.PerformLayout();
            _channels = channels;
            lblWarning.Text = warning;
            RefreshView();
            timer1.Enabled = true;
        }

        private void timer1_Tick(object sender, EventArgs e) => RefreshView();
        private void lvChannels_SelectedIndexChanged(object sender, EventArgs e) => RefreshView();
        private void lvChannels_Resize(object sender, EventArgs e)
        {
            colError.Width = Math.Max(300, lvChannels.ClientSize.Width - colCOM.Width - colTCP.Width - colStatus.Width - colClients.Width);
        }

        private void RefreshView()
        {
            var gateways = _channels!.Gateways;

            while (lvChannels.Items.Count > gateways.Length) lvChannels.Items.RemoveAt(lvChannels.Items.Count - 1);
            while (lvChannels.Items.Count < gateways.Length) lvChannels.Items.Add(new ListViewItem(new string[lvChannels.Columns.Count]));
            for (int i = 0; i < gateways.Length; i++)
            {
                var gateway = gateways[i];
                var item = lvChannels.Items[i];
                var (status, color) = Describe(gateway.State);
                SetText(item.SubItems[0], gateway.Settings.COMPort);
                SetText(item.SubItems[1], gateway.Settings.TCPPort.ToString());
                SetText(item.SubItems[2], status);
                SetText(item.SubItems[3], gateway.ClientCount.ToString());
                SetText(item.SubItems[4], gateway.LastError);
                if (item.ForeColor != color) item.ForeColor = color;
            }

            if (lvChannels.SelectedIndices.Count == 0 && _shown == null && gateways.Length > 0)
                lvChannels.Items[0].Selected = true;
            // A click on another row deselects the old one first, keep showing it until the new one is selected
            int index = lvChannels.SelectedIndices.Count > 0 ? lvChannels.SelectedIndices[0] : Array.IndexOf(gateways, _shown);
            ShowDetails(index >= 0 && index < gateways.Length ? gateways[index] : null);
        }

        private void ShowDetails(Gateway? gateway)
        {
            if (gateway != _shown)
            {
                _shown = gateway;
                _tcpPosition = 0;
                _comPosition = 0;
                txtTCPReceived.Clear();
                txtCOMReceived.Clear();
            }

            lblChannel.Text = gateway == null ? "" : $"{gateway.Settings.COMPort}  →  TCP {gateway.Settings.TCPPort}";
            btStart.Enabled = gateway != null && gateway.CanStart;
            btStop.Enabled = gateway != null && !gateway.CanStart;
            if (gateway == null) return;

            AppendText(txtTCPReceived, gateway.TcpReceived.ReadFrom(ref _tcpPosition));
            AppendText(txtCOMReceived, gateway.ComReceived.ReadFrom(ref _comPosition));
        }

        private static void AppendText(TextBox textBox, string text)
        {
            if (text.Length == 0) return;
            if (textBox.TextLength + text.Length > 60000) textBox.Clear();
            textBox.AppendText(text);
        }

        private static void SetText(ListViewItem.ListViewSubItem item, string text)
        {
            // Setting the same text again would make the list flicker
            if (item.Text != text) item.Text = text;
        }

        private static (string, Color) Describe(GatewayState state) => state switch
        {
            GatewayState.Running => ("Running", AppTheme.StateRunning),
            GatewayState.Starting => ("Starting", AppTheme.TextSecondary),
            GatewayState.NoReply => ("No reply", AppTheme.StateError),
            GatewayState.ComLost => ("COM lost", AppTheme.StateError),
            GatewayState.TcpPortBusy => ("TCP port busy", AppTheme.StateError),
            GatewayState.InvalidSettings => ("Invalid settings", AppTheme.StateError),
            _ => ("Stopped", AppTheme.StateStopped)
        };

        private void btStart_Click(object sender, EventArgs e)
        {
            if (_shown != null) _channels!.Start(_shown);
            RefreshView();
        }

        private void btStop_Click(object sender, EventArgs e)
        {
            if (_shown != null) _ = ChannelManager.StopAsync([_shown]);
        }

        private void btStartAll_Click(object sender, EventArgs e)
        {
            _channels!.StartEnabled();
            RefreshView();
        }

        private void btStopAll_Click(object sender, EventArgs e)
        {
            if (MessageBox.Show("Stop all channels? No data is collected until they are started again.", "COMToEthernet",
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) == DialogResult.Yes)
                _ = ChannelManager.StopAsync(_channels!.Gateways);
        }
    }
}
