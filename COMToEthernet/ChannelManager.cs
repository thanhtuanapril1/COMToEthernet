namespace COMToEthernet
{
    // Holds one Gateway per configured channel. All methods can be called from any thread
    public class ChannelManager
    {
        private readonly object _lock = new object();
        private readonly SemaphoreSlim _applyLock = new SemaphoreSlim(1, 1);
        private volatile Gateway[] _gateways;

        public ChannelManager(AppSettings settings)
        {
            Settings = settings;
            _gateways = settings.Channels.Select(c => new Gateway(c)).ToArray();
        }

        public AppSettings Settings { get; private set; }
        public Gateway[] Gateways => _gateways;

        // Every start uses a new Gateway, so nothing is left over from the previous run
        public void Start(Gateway gateway)
        {
            lock (_lock)
            {
                int index = Array.IndexOf(_gateways, gateway);
                if (index < 0 || !gateway.CanStart) return;

                var gateways = (Gateway[])_gateways.Clone();
                gateways[index] = new Gateway(gateway.Settings);
                gateways[index].Start();
                _gateways = gateways;
            }
        }

        public void StartEnabled()
        {
            foreach (var gateway in _gateways.Where(g => g.Settings.Enable)) Start(gateway);
        }

        // Closing a port can block, so channels are stopped in parallel and never on the UI thread
        public static Task StopAsync(IEnumerable<Gateway> gateways)
        {
            return Task.WhenAll(gateways.Select(g => Task.Run(g.Stop)));
        }

        // Running channels that Apply would interrupt
        public Gateway[] GetInterrupted(AppSettings settings)
        {
            return _gateways.Where(g => !g.CanStart && !settings.Channels.Contains(g.Settings)).ToArray();
        }

        // Channels whose settings did not change keep running
        public async Task Apply(AppSettings settings)
        {
            await _applyLock.WaitAsync();
            try
            {
                Gateway[] removed, added;
                lock (_lock)
                {
                    var old = _gateways;
                    _gateways = settings.Channels
                        .Select(c => old.FirstOrDefault(g => g.Settings == c) ?? new Gateway(c)).ToArray();
                    removed = old.Except(_gateways).ToArray();
                    added = _gateways.Except(old).ToArray();
                    Settings = settings;
                }

                // Stop first: a new channel may use the COM or TCP port of an old one
                await StopAsync(removed);
                foreach (var gateway in added.Where(g => g.Settings.Enable)) Start(gateway);
            }
            finally
            {
                _applyLock.Release();
            }
        }
    }
}
