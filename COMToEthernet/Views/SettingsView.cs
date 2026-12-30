using System.IO.Ports;

namespace COMToEthernet.Views
{
    public partial class SettingsView : UserControl
    {
        private readonly ChannelManager? _channels;

        // For the Visual Studio designer
        public SettingsView()
        {
            InitializeComponent();
        }

        public SettingsView(ChannelManager channels) : this()
        {
            _channels = channels;
            rtbJson.Text = channels.Settings.ToJson();
            RefreshPortList();
        }

        private void btFormat_Click(object sender, EventArgs e)
        {
            if (ReadEditor() is not AppSettings settings) return;
            rtbJson.Text = settings.ToJson();
            SetStatus("Formatted.", isError: false);
        }

        private void btReset_Click(object sender, EventArgs e)
        {
            rtbJson.Text = _channels!.Settings.ToJson();
            SetStatus("", isError: false);
        }

        private async void btSave_Click(object sender, EventArgs e)
        {
            if (ReadEditor() is not AppSettings settings) return;

            var interrupted = _channels!.GetInterrupted(settings);
            if (interrupted.Length > 0 && MessageBox.Show(
                $"These running channels will be interrupted:\n\n{string.Join("\n", interrupted.Select(g => g.Settings.Name))}\n\nSave anyway?",
                "COMToEthernet", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                return;

            btSave.Enabled = false;
            try
            {
                ConfigStore.Save(settings);
                rtbJson.Text = settings.ToJson();
                SetStatus("Saving...", isError: false);
                await _channels.Apply(settings);
                Logger.Log("Configuration saved.");
                SetStatus("Saved.", isError: false);
            }
            catch (Exception ex)
            {
                Logger.Log($"Error saving the configuration: {ex.Message}");
                SetStatus($"Save error: {ex.Message}", isError: true);
            }
            btSave.Enabled = true;
        }

        private AppSettings? ReadEditor()
        {
            try
            {
                return AppSettings.FromEditor(rtbJson.Text);
            }
            catch (FormatException ex)
            {
                SetStatus(ex.Message, isError: true);
                return null;
            }
        }

        private void btRefresh_Click(object sender, EventArgs e) => RefreshPortList();

        private void RefreshPortList()
        {
            var ports = SerialPort.GetPortNames().Distinct().OrderBy(p => p.Length).ThenBy(p => p);
            tbxPorts.Text = string.Join(", ", ports);
        }

        private void SetStatus(string message, bool isError)
        {
            lblStatus.Text = message;
            lblStatus.ForeColor = isError ? AppTheme.StateError : AppTheme.StateRunning;
        }
    }
}
