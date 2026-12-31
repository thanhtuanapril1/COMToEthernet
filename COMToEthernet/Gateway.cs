using Microsoft.Win32;
using System.IO.Ports;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace COMToEthernet
{
    public enum GatewayState { Stopped, InvalidSettings, Starting, Running, NoReply, ComLost, TcpPortBusy }

    // Connects one COM port to one TCP port. Can be started once, a restart needs a new instance.
    // It never touches the UI: the dashboard reads the public properties
    public class Gateway
    {
        private readonly SerialPort _serialPort = new SerialPort();
        private Stream? _serialStream;
        private TcpListener? _tcpListener;
        private readonly List<TcpClient> _connectedClients = new List<TcpClient>();
        // Guards the listener, the client list and the current request
        private readonly object _clientsLock = new object();
        // Buffer to hold incoming data from the serial port
        private readonly List<byte> _buffer = new List<byte>();
        private readonly object _bufferLock = new object();
        // Ensures only one TCP client writes to the serial port at a time (Modbus RTU is half-duplex)
        private readonly object _serialPortWriteLock = new object();
        private readonly System.Timers.Timer _timer = new System.Timers.Timer(); // Interval comes from the FrameTimeout setting
        // Lets one client at a time talk to the device. _requestClient and _requestTime are guarded by _clientsLock
        private readonly SemaphoreSlim _requestLock = new SemaphoreSlim(1, 1);
        private TcpClient? _requestClient;
        private long _requestTime;
        private TaskCompletionSource? _responseReceived;
        // Requests since the last data from the COM port. Both are guarded by _clientsLock
        private int _unansweredRequests;
        private long _firstUnansweredTime;
        private volatile bool _noReply;
        // For the log only, guarded by _clientsLock
        private DateTime? _lastDataTime;
        private int _requestCount;
        private int _messageCount;
        private long _byteCount;
        private readonly Dictionary<SerialError, int> _lineErrors = new Dictionary<SerialError, int>();
        private long _statisticsTime;
        private long _lineErrorsTime;
        private readonly CancellationTokenSource _stop = new CancellationTokenSource();
        private volatile bool _stopped;
        private volatile GatewayState _state = GatewayState.Stopped;
        private volatile string _lastError = "";

        public Gateway(ChannelSettings settings)
        {
            Settings = settings;
        }

        public ChannelSettings Settings { get; }
        public GatewayState State
        {
            get
            {
                if (_stopped) return GatewayState.Stopped;
                if (_state != GatewayState.Running) return _state;
                if (!_serialPort.IsOpen) return GatewayState.ComLost;
                return _noReply ? GatewayState.NoReply : GatewayState.Running;
            }
        }
        // False until Stop() has released the ports
        public bool CanStart => _state is GatewayState.Stopped or GatewayState.InvalidSettings;
        public string LastError => _lastError;
        public RecentText TcpReceived { get; } = new RecentText();
        public RecentText ComReceived { get; } = new RecentText();
        public int ClientCount
        {
            get
            {
                lock (_clientsLock) return _connectedClients.Count;
            }
        }

        public void Start()
        {
            string? error = Settings.GetError();
            if (error != null)
            {
                ReportError($"Invalid settings: {error}");
                _state = GatewayState.InvalidSettings;
                return;
            }

            _serialPort.PortName = Settings.COMPort;
            _serialPort.BaudRate = Settings.BaudRate;
            _serialPort.DataBits = Settings.DataBit;
            _serialPort.Parity = MyHelper.GetParity(Settings.Parity);
            _serialPort.StopBits = MyHelper.GetStopBits(Settings.StopBits);
            _serialPort.WriteTimeout = 1000; // 1 second — prevents infinite hang on blocked serial port
            _serialPort.DataReceived += DataReceivedHandler;
            _serialPort.ErrorReceived += ErrorReceivedHandler;
            _timer.Interval = Settings.FrameTimeout;
            _timer.Elapsed += OnTimedEvent;
            _timer.AutoReset = false;

            Log($"Starting with {Settings}");
            _statisticsTime = Environment.TickCount64;
            _state = GatewayState.Starting;
            Task.Run(KeepRunning);
        }

        public void Stop()
        {
            if (CanStart) return;

            _stopped = true;
            _stop.Cancel();
            _timer.Stop();
            CloseSerialPort();

            // Take a snapshot under lock, then close each client outside the lock
            List<TcpClient> clientsToClose;
            lock (_clientsLock)
            {
                _tcpListener?.Stop();
                clientsToClose = _connectedClients.ToList();
                _connectedClients.Clear();
                _requestClient = null;
            }
            foreach (var client in clientsToClose)
            {
                client.Close();
            }

            _state = GatewayState.Stopped;
            Log("Stopped.");
        }

        // Opens the COM port and the TCP server, and retries every 5 seconds whatever is missing
        private async Task KeepRunning()
        {
            string? lastComError = null;
            string? lastTcpError = null;
            while (!_stopped)
            {
                try
                {
                    lock (_serialPortWriteLock)
                    {
                        if (_stopped) return;
                        bool alive = IsSerialPortAlive();
                        if (!alive || IsReplyMissing())
                        {
                            OpenSerialPort();
                            if (!alive) Log($"COM port opened, device {GetDeviceName()}.");
                        }
                    }
                    lastComError = null;
                }
                catch (Exception ex)
                {
                    // Retries never stop, so log each distinct error only once
                    ReportError($"COM port unavailable: {ex.Message}", ex.Message != lastComError);
                    lastComError = ex.Message;
                }

                try
                {
                    StartTcpServer();
                    lastTcpError = null;
                }
                catch (Exception ex)
                {
                    ReportError($"Cannot start TCP server: {ex.Message}", ex.Message != lastTcpError);
                    lastTcpError = ex.Message;
                }

                lock (_clientsLock)
                {
                    // Stop() may have finished in the meantime
                    if (_stopped) return;
                    _state = lastTcpError != null ? GatewayState.TcpPortBusy : GatewayState.Running;
                }
                LogStatistics();

                try
                {
                    await Task.Delay(5000, _stop.Token);
                }
                catch (OperationCanceledException)
                {
                    return;
                }
            }
        }

        private void StartTcpServer()
        {
            lock (_clientsLock)
            {
                if (_stopped || _tcpListener != null) return;

                var listener = new TcpListener(IPAddress.Any, Settings.TCPPort);
                listener.Start();
                _tcpListener = listener;
                Task.Run(() => ListenForClients(listener));
            }
            Log("TCP server started.");
        }

        private async Task ListenForClients(TcpListener listener)
        {
            while (!_stopped)
            {
                try
                {
                    TcpClient client = await listener.AcceptTcpClientAsync(); //Wait for a client to connect
                    lock (_clientsLock)
                    {
                        if (_stopped)
                        {
                            client.Close();
                            return;
                        }
                        _connectedClients.Add(client);
                    }

                    _ = Task.Run(() => HandleClient(client));
                }
                catch (Exception ex)
                {
                    // If we stopped intentionally, this exception is expected — not a real error
                    if (_stopped) return;
                    ReportError($"Error ListenForClients: {ex.Message}");
                    // One failed accept must not take the TCP server down — keep listening
                    await Task.Delay(1000);
                }
            }
        }

        private async Task HandleClient(TcpClient client)
        {
            EndPoint? address = null;
            try
            {
                address = client.Client.RemoteEndPoint;
                // Detect clients that vanished without closing the connection (power loss, unplugged cable)
                client.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.KeepAlive, true);
                client.Client.SetSocketOption(SocketOptionLevel.Tcp, SocketOptionName.TcpKeepAliveTime, 30);
                client.Client.SetSocketOption(SocketOptionLevel.Tcp, SocketOptionName.TcpKeepAliveInterval, 5);
                client.Client.SetSocketOption(SocketOptionLevel.Tcp, SocketOptionName.TcpKeepAliveRetryCount, 3);

                using (NetworkStream stream = client.GetStream())
                {
                    byte[] buffer = new byte[1024];
                    int bytesRead;

                    while ((bytesRead = await stream.ReadAsync(buffer, 0, buffer.Length)) != 0)
                    {
                        TcpReceived.Append($"({BitConverter.ToString(buffer, 0, bytesRead).Replace("-", " ")}) ");
                        await SendRequest(client, buffer, bytesRead);
                    }
                }
            }
            catch (Exception ex)
            {
                // If we stopped intentionally, the ReadAsync abort is expected — not a real error
                if (!_stopped) ReportError($"Client {address} error: {ex.Message}");
            }

            // After finishing with a client:
            lock (_clientsLock)
            {
                _connectedClients.Remove(client);
            }
            client.Close();
        }

        private async Task SendRequest(TcpClient client, byte[] data, int count)
        {
            long queuedAt = Environment.TickCount64;
            await _requestLock.WaitAsync();
            try
            {
                // A request is not held back while its client is the only one. When another client joins at that moment,
                // its first request has to wait for that answer, otherwise both are lost
                Task? pending = null;
                long remaining = 0;
                lock (_clientsLock)
                {
                    if (_requestClient != null && _requestClient != client)
                    {
                        pending = _responseReceived?.Task;
                        remaining = Settings.ResponseTimeout - (Environment.TickCount64 - _requestTime);
                    }
                }
                if (pending != null && remaining > 0)
                    await Task.WhenAny(pending, Task.Delay((int)remaining));

                // The client has given up on this request long ago. Sending it now would only delay the others
                // and return an outdated reply
                if (Environment.TickCount64 - queuedAt > 2L * Settings.ResponseTimeout) return;

                var response = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                bool otherClients;
                lock (_serialPortWriteLock)
                {
                    if (!_serialPort.IsOpen) return;

                    lock (_clientsLock)
                    {
                        _requestClient = client;
                        _requestTime = Environment.TickCount64;
                        _responseReceived = response;
                        if (_unansweredRequests++ == 0) _firstUnansweredTime = _requestTime;
                        _requestCount++;
                        otherClients = _connectedClients.Count > 1;
                    }
                    _serialPort.Write(data, 0, count);
                    lock (_clientsLock)
                    {
                        // The device only starts to answer once the whole request has been sent
                        _requestTime = Environment.TickCount64;
                    }
                }

                // Hold back the other clients until the device has answered this one. A single client is never delayed
                if (otherClients)
                    await Task.WhenAny(response.Task, Task.Delay(Settings.ResponseTimeout));
            }
            catch (Exception ex)
            {
                if (!_stopped) ReportError($"COM write error: {ex.Message}");
            }
            finally
            {
                _requestLock.Release();
            }
        }

        private void DataReceivedHandler(object sender, SerialDataReceivedEventArgs e)
        {
            try
            {
                int bytesToRead = _serialPort.BytesToRead;

                // Guard: some drivers fire DataReceived with 0 bytes — skip to avoid empty timer resets
                if (bytesToRead <= 0) return;

                byte[] buffer = new byte[bytesToRead];
                // Read() may return fewer bytes than bytesToRead — use the actual count
                // to avoid adding zero-padded garbage that corrupts Modbus RTU frames
                int actualRead = _serialPort.Read(buffer, 0, bytesToRead);
                if (actualRead <= 0) return;

                // Add only the bytes actually read (lock to sync with OnTimedEvent)
                int buffered;
                lock (_bufferLock)
                {
                    _buffer.AddRange(buffer.Take(actualRead));
                    buffered = _buffer.Count;
                }

                // Reset and start the timer. A device that never pauses would reset it forever,
                // so once 4 KB is waiting let the running timer expire and forward the data
                if (buffered < 4096 || !_timer.Enabled)
                {
                    _timer.Stop();
                    _timer.Start();
                }
            }
            catch (Exception ex)
            {
                if (!_stopped) ReportError($"COM read error: {ex.Message}");
            }
        }

        private void OnTimedEvent(object? source, System.Timers.ElapsedEventArgs e)
        {
            try
            {
                // Assume the message is complete if no new data received within the interval
                byte[] completeMessage;
                lock (_bufferLock)
                {
                    if (_buffer.Count == 0) return;
                    completeMessage = _buffer.ToArray();
                    _buffer.Clear();
                }

                ComReceived.Append($"({BitConverter.ToString(completeMessage).Replace("-", " ")}) ");

                // Create a snapshot to avoid collection modification
                List<TcpClient> clientsCopy;
                lock (_clientsLock)
                {
                    _unansweredRequests = 0;
                    if (_noReply)
                    {
                        _noReply = false;
                        Log($"COM port replies again, last data before that: {FormatTime(_lastDataTime)}.");
                    }
                    _lastDataTime = DateTime.Now;
                    _messageCount++;
                    _byteCount += completeMessage.Length;

                    clientsCopy = _connectedClients.ToList();

                    // A reply goes only to the client that asked. Data the device sends on its own goes to everyone
                    if (_requestClient != null && Environment.TickCount64 - _requestTime <= Settings.ResponseTimeout)
                        clientsCopy.RemoveAll(c => c != _requestClient);
                    _responseReceived?.TrySetResult();
                }
                foreach (var client in clientsCopy)
                {
                    try
                    {
                        if (client.Connected)
                        {
                            // Send the complete message to the connected client
                            NetworkStream stream = client.GetStream();
                            stream.WriteTimeout = 1000; // 1 second timeout
                            stream.Write(completeMessage, 0, completeMessage.Length);
                        }
                    }
                    catch (Exception ex)
                    {
                        lock (_clientsLock)
                        {
                            _connectedClients.Remove(client); // Remove from original list under lock
                        }
                        client.Close();
                        if (!_stopped) ReportError($"Client error: {ex.Message}");
                    }
                }
            }
            catch (Exception ex)
            {
                ReportError($"Error processing data: {ex.Message}");
            }
        }

        private bool IsSerialPortAlive()
        {
            if (!_serialPort.IsOpen)
            {
                if (_serialStream != null) ReportError("COM port lost.");
                return false;
            }
            try
            {
                // IsOpen can stay true after the device is unplugged; querying the driver fails in that case
                _ = _serialPort.BytesToRead;
                return true;
            }
            catch (Exception ex)
            {
                ReportError($"COM port lost: {ex.Message}");
                return false;
            }
        }

        // The driver or a USB adapter can stop delivering data while the port stays open and accepts every request.
        // Reopening the port can help, but a hung adapter may have to be replugged or disabled and enabled in Windows
        private bool IsReplyMissing()
        {
            int requests;
            string lastData;
            lock (_clientsLock)
            {
                long silence = Environment.TickCount64 - _firstUnansweredTime;
                if (_unansweredRequests < 3 || silence < Math.Max(30000, 3 * Settings.ResponseTimeout)) return false;
                requests = _unansweredRequests;
                _unansweredRequests = 0;
                lastData = FormatTime(_lastDataTime);
            }

            // Bytes still waiting mean that the device did answer and the driver did not report it
            // Unsent bytes mean that the driver no longer sends the requests
            ReportError($"No reply to the last {requests} requests, reopening the COM port. Last data: {lastData}, " +
                $"{_serialPort.BytesToRead} bytes waiting, {_serialPort.BytesToWrite} bytes unsent, device {GetDeviceName()}.", !_noReply);
            _noReply = true;
            return true;
        }

        private void OpenSerialPort()
        {
            lock (_serialPortWriteLock)
            {
                CloseSerialPort();
                try
                {
                    _serialPort.Open();
                    _serialStream = _serialPort.BaseStream;
                }
                catch
                {
                    // Open() can fail after the device was opened, do not leave it half open
                    CloseSerialPort();
                    throw;
                }
            }
        }

        private void CloseSerialPort()
        {
            lock (_serialPortWriteLock)
            {
                try
                {
                    _serialPort.Close();
                }
                catch (Exception ex)
                {
                    Log($"Error closing serial port: {ex.Message}");
                }

                // SerialPort.Close() does nothing once the device is unplugged (IsOpen is already false).
                // The abandoned stream keeps the port locked and can throw on the finalizer thread, which kills the process.
                try
                {
                    _serialStream?.Close();
                }
                catch (Exception ex)
                {
                    Log($"Error closing serial stream: {ex.Message}");
                }
                _serialStream = null;

                // Drop a partially received message so it is not prepended to the first one after reopening
                lock (_bufferLock)
                {
                    _buffer.Clear();
                }
            }
        }

        // Frame and parity errors come from noise, bad wiring or wrong settings, overruns from the PC
        private void ErrorReceivedHandler(object sender, SerialErrorReceivedEventArgs e)
        {
            lock (_clientsLock)
            {
                _lineErrors[e.EventType] = _lineErrors.GetValueOrDefault(e.EventType) + 1;
            }
        }

        // Line errors are logged at most once a minute, the traffic once an hour
        private void LogStatistics()
        {
            string? lineErrors = null;
            string? traffic = null;
            lock (_clientsLock)
            {
                long now = Environment.TickCount64;
                if (_lineErrors.Count > 0 && now - _lineErrorsTime >= 60000)
                {
                    lineErrors = string.Join(", ", _lineErrors.Select(x => $"{x.Key} {x.Value}"));
                    _lineErrors.Clear();
                    _lineErrorsTime = now;
                }
                if (now - _statisticsTime >= 3600000)
                {
                    traffic = $"{_requestCount} requests, {_messageCount} messages from COM ({_byteCount} bytes), " +
                        $"last at {FormatTime(_lastDataTime)}, {_connectedClients.Count} clients";
                    _requestCount = 0;
                    _messageCount = 0;
                    _byteCount = 0;
                    _statisticsTime = now;
                }
            }
            if (lineErrors != null) Log($"COM line errors: {lineErrors}.");
            if (traffic != null) Log($"Last hour: {State}, {traffic}.");
        }

        private static string FormatTime(DateTime? time)
        {
            return time?.ToString("yyyy-MM-dd HH:mm:ss") ?? "never";
        }

        // For example \Device\USBSER000: tells which driver serves the port
        private string GetDeviceName()
        {
            try
            {
                using var key = Registry.LocalMachine.OpenSubKey(@"HARDWARE\DEVICEMAP\SERIALCOMM");
                return key?.GetValueNames().FirstOrDefault(n => Settings.COMPort.Equals(key.GetValue(n) as string, StringComparison.OrdinalIgnoreCase)) ?? "not found";
            }
            catch (Exception ex)
            {
                return $"unknown ({ex.Message})";
            }
        }

        private void ReportError(string message, bool log = true)
        {
            _lastError = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {message}";
            if (log) Log(message);
        }

        private void Log(string message)
        {
            Logger.Log($"[{Settings.Name}] {message}");
        }
    }

    // The last part of an endless text, for display only
    public class RecentText
    {
        private const int MaxLength = 30000;
        private readonly StringBuilder _text = new StringBuilder();
        private long _total;

        public void Append(string text)
        {
            lock (_text)
            {
                _text.Append(text);
                _total += text.Length;
                if (_text.Length > MaxLength) _text.Remove(0, _text.Length - MaxLength * 2 / 3);
            }
        }

        // Returns what was added since the previous call with the same position
        public string ReadFrom(ref long position)
        {
            lock (_text)
            {
                int length = (int)Math.Min(_total - position, _text.Length);
                position = _total;
                return _text.ToString(_text.Length - length, length);
            }
        }
    }
}
