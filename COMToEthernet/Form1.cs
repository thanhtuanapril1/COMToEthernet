using System.IO.Ports;
using System.Net;
using System.Net.Sockets;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace COMToEthernet
{
    public partial class Form1 : Form
    {
        SerialPort _serialPort = new SerialPort();
        Stream? _serialStream;
        TcpListener _tcpListener;
        List<TcpClient> _connectedClients = new List<TcpClient>();
        // Ensures all threads synchronize on this single object
        private readonly object _clientsLock = new object();
        // Buffer to hold incoming data from the serial port
        List<byte> _buffer = new List<byte>();
        private readonly object _bufferLock = new object();
        // Ensures only one TCP client writes to the serial port at a time (Modbus RTU is half-duplex)
        private readonly object _serialPortWriteLock = new object();
        System.Timers.Timer _timer = new System.Timers.Timer(); // Interval comes from the FrameTimeout setting
        // Lets one client at a time talk to the device. _requestClient and _requestTime are guarded by _clientsLock
        private readonly SemaphoreSlim _requestLock = new SemaphoreSlim(1, 1);
        private TcpClient? _requestClient;
        private long _requestTime;
        private TaskCompletionSource? _responseReceived;
        private int _responseTimeout;
        bool _listening;
        // Waiting for the TCP port at startup, see RetryStart
        bool _startPending;
        // Display updates queued for the UI thread, see AppendLog
        private int _pendingLogLines;
        private readonly SynchronizationContext _uiContext;
        private readonly int _uiThreadId = Environment.CurrentManagedThreadId;

        public Form1()
        {
            InitializeComponent();
            label10.Text = $"V{typeof(Form1).Assembly.GetName().Version!.ToString(3)}";
            _uiContext = SynchronizationContext.Current!;
            _timer.Elapsed += OnTimedEvent;
            _timer.AutoReset = false;

            //Get available port list from PC
            RefreshPortList(_serialPort, cbxCOM);
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            try
            {
                var settings = ConfigStore.Load();
                if (settings.Count == 0)
                    lblStatusContent.Text = "Configuration could not be loaded. Using defaults.";

                string comPort = settings.GetValueOrDefault("COMPort") ?? string.Empty;
                string baudRate = settings.GetValueOrDefault("BaudRate") ?? "9600";
                string dataBit = settings.GetValueOrDefault("DataBit") ?? "8";
                string parity = settings.GetValueOrDefault("Parity") ?? "None";
                string stopBits = settings.GetValueOrDefault("StopBits") ?? "1";
                string tcpPort = settings.GetValueOrDefault("TCPPort") ?? "8000";

                bool.TryParse(settings.GetValueOrDefault("HideApp"), out bool hideApp);
                bool.TryParse(settings.GetValueOrDefault("RunWhenStart"), out bool runWhenStart);
                chkHideApp.Checked = hideApp;
                chkRunWhenStart.Checked = runWhenStart;

                cbxCOM.Text = comPort;
                cbxBaudrate.Text = baudRate;
                cbxDataBit.Text = dataBit;
                cbxParity.Text = parity;
                cbxStopBit.Text = stopBits;
                tbxPort.Text = tcpPort;

                if (runWhenStart) Connect(waitForCom: true);
                if (hideApp)
                {
                    this.ShowInTaskbar = false;
                    this.Hide();
                }
            }
            catch (Exception ex)
            {
                lblStatusContent.Text = $"Error loading settings: {ex.Message}";
                Logger.Log($"[{DateTime.Now}] Error in Form1_Load: {ex.Message}");
            }
        }
        private void btConnect_Click(object sender, EventArgs e)
        {
            Connect(waitForCom: false);
        }
        // waitForCom: start even if the COM port cannot be opened yet, MonitorSerialPort keeps retrying
        private void Connect(bool waitForCom)
        {
            _startPending = false;

            // Validate before opening the COM port, otherwise it stays open with the old settings
            if (!int.TryParse(tbxPort.Text, out int tcpPort))
            {
                SafeUI(() =>
                {
                    lblStatusContent.Text = "[" + DateTime.Now.ToString() + "]" + "Invalid port number.";
                });
                Logger.Log($"[{DateTime.Now.ToString()}] Error: Invalid port number.");
                return;
            }

            var settings = ConfigStore.Load();
            int frameTimeout = MyHelper.GetMilliseconds(settings.GetValueOrDefault("FrameTimeout"), 20);
            _timer.Interval = frameTimeout;
            _responseTimeout = MyHelper.GetMilliseconds(settings.GetValueOrDefault("ResponseTimeout"), 1000);

            if (!_serialPort.IsOpen)
            {
                try
                {
                    _serialPort.PortName = cbxCOM.Text;
                    _serialPort.BaudRate = int.Parse(cbxBaudrate.Text);
                    _serialPort.DataBits = int.Parse(cbxDataBit.Text);
                    _serialPort.Parity = MyHelper.GetParity(cbxParity.Text);
                    _serialPort.StopBits = MyHelper.GetStopBits(cbxStopBit.Text);
                    _serialPort.WriteTimeout = 1000; // 1 second — prevents infinite hang on blocked serial port
                    // Unsubscribe first to prevent duplicate handlers on reconnect
                    _serialPort.DataReceived -= DataReceivedHandler;
                    _serialPort.DataReceived += DataReceivedHandler;
                }
                catch (Exception ex)
                {
                    SafeUI(() =>
                    {
                        lblStatusContent.Text = $"[{DateTime.Now.ToString()}] Error: {ex.Message}";
                    });
                    Logger.Log($"[{DateTime.Now.ToString()}] Error: Invalid COM settings: {ex.Message}");
                    return;
                }

                try
                {
                    OpenSerialPort();
                    Logger.Log($"[{DateTime.Now}] Serial port {cbxCOM.Text} opened.");
                }
                catch (Exception ex)
                {
                    lblStatusContent.Text = $"[{DateTime.Now}] Error: {ex.Message}";
                    Logger.Log($"[{DateTime.Now}] Error opening serial port {cbxCOM.Text}: {ex.Message}");
                    if (!waitForCom) return;
                }
            }

            if (_tcpListener == null || !_listening)
            {
                try
                {
                    _tcpListener = new TcpListener(IPAddress.Any, tcpPort);
                    _tcpListener.Start();
                }
                catch (Exception ex)
                {
                    CloseSerialPort();
                    lblStatusContent.Text = $"[{DateTime.Now}] Error: Cannot start TCP server: {ex.Message}";
                    Logger.Log($"[{DateTime.Now}] Error: Cannot start TCP server on port {tcpPort}: {ex.Message}");
                    if (waitForCom)
                    {
                        _startPending = true;
                        panel1.Enabled = false;
                        panel2.Enabled = false;
                        btConnect.Enabled = false;
                        btDisconnect.Enabled = true;
                        _ = RetryStart(tcpPort);
                    }
                    return;
                }
                _listening = true;
                Logger.Log($"[{DateTime.Now.ToString()}] TCP server started on port {tcpPort}.");

                TcpListener listener = _tcpListener;
                Task.Run(() => ListenForClients(listener));
                Task.Run(() => MonitorSerialPort(listener));
            }

            if (_listening)
            {
                try
                {
                    lblCOMStatus.Text = _serialPort.IsOpen ? "Connected" : "Disconnected";
                    lblClients.Text = "Clients: " + _connectedClients.Count.ToString();
                    panel1.Enabled = false;
                    panel2.Enabled = false;
                    btConnect.Enabled = false;
                    btDisconnect.Enabled = true;

                    settings["COMPort"] = cbxCOM.Text;
                    settings["BaudRate"] = cbxBaudrate.Text;
                    settings["DataBit"] = cbxDataBit.Text;
                    settings["Parity"] = cbxParity.Text;
                    settings["StopBits"] = cbxStopBit.Text;
                    settings["TCPPort"] = tbxPort.Text;
                    settings.TryAdd("RunWhenStart", chkRunWhenStart.Checked.ToString());
                    settings.TryAdd("HideApp", chkHideApp.Checked.ToString());
                    settings["FrameTimeout"] = frameTimeout.ToString();
                    settings["ResponseTimeout"] = _responseTimeout.ToString();
                    ConfigStore.Save(settings);

                    SafeUI(() =>
                    {
                        lblSaveStatus.Text = "Save successful.";
                    });
                    Logger.Log($"[{DateTime.Now.ToString()}] Configuration saved.");
                }
                catch (Exception ex)
                {
                    SafeUI(() =>
                    {
                        lblSaveStatus.Text = $"[{DateTime.Now.ToString()}] Error: {ex.Message}";
                    });
                    Logger.Log($"[{DateTime.Now.ToString()}] Error: {ex.Message}");
                }

            }
        }
        // The TCP port was in use at startup: wait until it is free, then start as usual
        private async Task RetryStart(int tcpPort)
        {
            while (_startPending)
            {
                await Task.Delay(5000);
                try
                {
                    var probe = new TcpListener(IPAddress.Any, tcpPort);
                    probe.Start();
                    probe.Stop();
                }
                catch (SocketException)
                {
                    continue;
                }
                if (_startPending) Connect(waitForCom: true);
                return;
            }
        }
        private void btDisconnect_Click(object sender, EventArgs e)
        {
            try
            {
                _startPending = false;
                _listening = false;
                _timer.Stop(); // Stop the timer to prevent it firing after disconnect
                CloseSerialPort();

                // Null-guard: _tcpListener may be null if Connect never fully succeeded
                _tcpListener?.Stop();

                // Take a snapshot under lock, then close each client outside the lock
                List<TcpClient> clientsToClose;
                lock (_clientsLock)
                {
                    clientsToClose = _connectedClients.ToList();
                    _connectedClients.Clear();
                    _requestClient = null;
                }

                foreach (var client in clientsToClose)
                {
                    client.Close();
                }

                lblClients.Text = "Clients: 0";

                Logger.Log($"[{DateTime.Now.ToString()}] Serial port {cbxCOM.Text} closed.");
                Logger.Log($"[{DateTime.Now.ToString()}] TCP server stopped.");

                if (_serialPort.IsOpen)
                {
                    lblCOMStatus.Text = "Connected";
                    panel1.Enabled = false;
                    panel2.Enabled = false;
                    btConnect.Enabled = false;
                    btDisconnect.Enabled = true;
                }
                else
                {
                    lblCOMStatus.Text = "Disconnected";
                    panel1.Enabled = true;
                    panel2.Enabled = true;
                    btConnect.Enabled = true;
                    btDisconnect.Enabled = false;
                }
            }
            catch (Exception ex)
            {
                SafeUI(() =>
                {
                    lblSaveStatus.Text = $"[{DateTime.Now.ToString()}] Error: {ex.Message}";
                });
                Logger.Log($"[{DateTime.Now.ToString()}] Error: {ex.Message}");
            }
        }
        private void btRefresh_Click(object sender, EventArgs e)
        {
            //Get available port list from PC
            RefreshPortList(_serialPort, cbxCOM);
        }
        public void RefreshPortList(SerialPort serialPort, ComboBox comboBox)
        {
            string[] ports = SerialPort.GetPortNames();

            // Clear the existing items in the ComboBox
            comboBox.Items.Clear();
            // Populate the ComboBox with the available COM ports
            comboBox.Items.AddRange(ports);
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
            if (_listening || _startPending) btDisconnect_Click(sender, e);
            Application.Exit();
        }
        private void chkStartup_Click(object sender, EventArgs e)
        {
            try
            {
                var settings = ConfigStore.Load();
                settings["RunWhenStart"] = chkRunWhenStart.Checked.ToString();
                settings["HideApp"] = chkHideApp.Checked.ToString();
                ConfigStore.Save(settings);
                lblSaveStatus.Text = "Save successful.";
            }
            catch (Exception ex)
            {
                lblSaveStatus.Text = $"[{DateTime.Now}] Error: {ex.Message}";
                Logger.Log($"[{DateTime.Now}] Error saving startup options: {ex.Message}");
            }
        }
        public void ShowWindow()
        {
            SafeUI(() =>
            {
                this.Show();
                this.ShowInTaskbar = true;
                this.WindowState = FormWindowState.Normal;
                this.Activate();
            });
        }
        public async Task ListenForClients(TcpListener listener)
        {
            // Stop when disconnected, or when a reconnect has replaced this listener
            while (_listening && listener == _tcpListener)
            {
                try
                {
                    TcpClient client = await listener.AcceptTcpClientAsync(); //Wait for a client to connect
                    lock (_clientsLock)
                    {
                        _connectedClients.Add(client);
                    }

                    SafeUI(() =>
                    {
                        lblClients.Text = "Clients: " + _connectedClients.Count.ToString();
                    });

                    _ = Task.Run(() => HandleClient(client));
                }
                catch (Exception ex)
                {
                    // If we stopped intentionally, this exception is expected — not a real error
                    if (!_listening || listener != _tcpListener) return;
                    Logger.Log($"[{DateTime.Now}] Error ListenForClients: {ex.Message}");
                    SafeUI(() =>
                    {
                        lblStatusContent.Text = $"[{DateTime.Now}] Error ListenForClients: {ex.Message}";
                    });
                    // One failed accept must not take the TCP server down — keep listening
                    await Task.Delay(1000);
                }
            }
        }
        public async Task HandleClient(TcpClient client)
        {
            try
            {
                // Detect clients that vanished without closing the connection (power loss, unplugged cable)
                client.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.KeepAlive, true);
                client.Client.SetSocketOption(SocketOptionLevel.Tcp, SocketOptionName.TcpKeepAliveTime, 30);
                client.Client.SetSocketOption(SocketOptionLevel.Tcp, SocketOptionName.TcpKeepAliveInterval, 5);
                client.Client.SetSocketOption(SocketOptionLevel.Tcp, SocketOptionName.TcpKeepAliveRetryCount, 3);

                using (NetworkStream stream = client.GetStream())
                {
                    SafeUI(() =>
                    {
                        if (_serialPort.IsOpen) lblCOMStatus.Text = "Connected";
                        else lblCOMStatus.Text = "Disconnected";
                    });

                    byte[] buffer = new byte[1024];
                    int bytesRead;

                    while ((bytesRead = await stream.ReadAsync(buffer, 0, buffer.Length)) != 0)
                    {
                        string data = BitConverter.ToString(buffer, 0, bytesRead).Replace("-", " ");

                        if (data == "73 74 6F 70") //"stop" ASCII: 0x73 0x74 0x6F 0x70
                        {
                            SafeUI(() =>
                            {
                                btDisconnect_Click(null, null);
                            });
                            break;
                        }

                        AppendLog(txtTCPReceived, $"({data}) ");

                        // Log received TCP data
                        //Logger.Log($"TCP Received: {data}");

                        await SendRequest(client, buffer, bytesRead);
                    }
                }
            }
            catch (Exception ex)
            {
                // If we stopped intentionally, the ReadAsync abort is expected — not a real error
                if (_listening)
                {
                    SafeUI(() =>
                    {
                        lblStatusContent.Text = $"[{DateTime.Now.ToString()}] Error: {ex.Message}";
                        Logger.Log($"[{DateTime.Now.ToString()}] Error: {ex.Message}");
                    });
                }
            }

            // After finishing with a client:
            lock (_clientsLock)
            {
                _connectedClients.Remove(client);
            }
            client.Close();
            SafeUI(() => lblClients.Text = "Clients: " + _connectedClients.Count);
        }
        private async Task SendRequest(TcpClient client, byte[] data, int count)
        {
            long queuedAt = Environment.TickCount64;
            await _requestLock.WaitAsync();
            try
            {
                // The client has given up on this request long ago. Sending it now would only delay the others
                // and return an outdated reply
                if (Environment.TickCount64 - queuedAt > 2L * _responseTimeout) return;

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
                    await Task.WhenAny(response.Task, Task.Delay(_responseTimeout));
            }
            catch (Exception ex)
            {
                SafeUI(() =>
                {
                    lblStatusContent.Text = $"[{DateTime.Now}] COM write error: {ex.Message}";
                    Logger.Log($"[{DateTime.Now}] COM write error: {ex.Message}");
                });
            }
            finally
            {
                _requestLock.Release();
            }
        }
        public void DataReceivedHandler(object sender, SerialDataReceivedEventArgs e)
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
                SafeUI(() =>
                {
                    lblStatusContent.Text = $"[{DateTime.Now.ToString()}] Error DataReceivedHandler: {ex.Message}";
                    Logger.Log($"[{DateTime.Now.ToString()}] Error DataReceivedHandler: {ex.Message}");
                });
            }
        }
        public void OnTimedEvent(System.Object source, System.Timers.ElapsedEventArgs e)
        {
            try
            {
                if (_buffer == null)
                {
                    return;
                }
                // Assume the message is complete if no new data received within the interval
                byte[] completeMessage = null;
                lock (_bufferLock)
                {
                    if (_buffer.Count > 0)
                    {
                        completeMessage = _buffer.ToArray();
                        _buffer.Clear();
                    }
                }

                if (completeMessage != null)
                {
                    try
                    {

                        string data = BitConverter.ToString(completeMessage).Replace("-", " ");
                        AppendLog(txtCOMReceived, $"({data}) ");

                        // Create a snapshot to avoid collection modification
                        List<TcpClient> clientsCopy;
                        lock (_clientsLock)
                        {
                            // Create a copy so you can iterate outside the lock
                            clientsCopy = _connectedClients.ToList();

                            // A reply goes only to the client that asked. Data the device sends on its own goes to everyone
                            if (_requestClient != null && Environment.TickCount64 - _requestTime <= _responseTimeout)
                                clientsCopy.RemoveAll(c => c != _requestClient);
                            _responseReceived?.TrySetResult();
                        }
                        foreach (var client in clientsCopy)
                        {
                            if (client != null)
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
                                    SafeUI(() =>
                                    {
                                        lblStatusContent.Text = $"[{DateTime.Now.ToString()}] Error: {ex.Message}";
                                        Logger.Log($"[{DateTime.Now.ToString()}] Error: {ex.Message}");
                                    });
                                }
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        SafeUI(() =>
                        {
                            lblStatusContent.Text = $"[{DateTime.Now.ToString()}] Error processing data: {ex.Message}";
                            Logger.Log($"[{DateTime.Now.ToString()}] Error processing data: {ex.Message}");
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.Log($"[{DateTime.Now.ToString()}] OnTimedEvent Error: {ex.Message}");
                SafeUI(() =>
                    lblStatusContent.Text = $"[{DateTime.Now.ToString()}] OnTimedEvent Error: {ex.Message}"
                );
            }
        }
        private async Task MonitorSerialPort(TcpListener listener)
        {
            string? lastError = null;
            while (true)
            {
                await Task.Delay(5000);
                try
                {
                    lock (_serialPortWriteLock)
                    {
                        // Disconnected by the user, or a reconnect has started its own monitor
                        if (!_listening || listener != _tcpListener) return;
                        if (IsSerialPortAlive()) continue;
                        OpenSerialPort();
                    }

                    lastError = null;
                    Logger.Log($"[{DateTime.Now}] Successfully reconnected to COM port");
                    SafeUI(() =>
                    {
                        if (!_listening) return;
                        lblCOMStatus.Text = "Reconnected";
                        lblStatusContent.Text = $"[{DateTime.Now}] Successfully reconnected to COM port";
                    });
                }
                catch (Exception ex)
                {
                    // Retries never stop, so log each distinct error only once
                    if (ex.Message != lastError)
                        Logger.Log($"[{DateTime.Now}] Error: COM port unavailable, retrying every 5 seconds: {ex.Message}");
                    lastError = ex.Message;
                    SafeUI(() =>
                    {
                        if (!_listening) return;
                        lblCOMStatus.Text = "Disconnected";
                        lblStatusContent.Text = $"[{DateTime.Now}] COM port unavailable, retrying: {ex.Message}";
                    });
                }
            }
        }

        private bool IsSerialPortAlive()
        {
            if (!_serialPort.IsOpen) return false;
            try
            {
                // IsOpen can stay true after the device is unplugged; querying the driver fails in that case
                _ = _serialPort.BytesToRead;
                return true;
            }
            catch (Exception ex)
            {
                Logger.Log($"[{DateTime.Now}] COM port lost: {ex.Message}");
                return false;
            }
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
                    Logger.Log($"[{DateTime.Now}] Error closing serial port: {ex.Message}");
                }

                // SerialPort.Close() does nothing once the device is unplugged (IsOpen is already false).
                // The abandoned stream keeps the port locked and can throw on the finalizer thread, which kills the process.
                try
                {
                    _serialStream?.Close();
                }
                catch (Exception ex)
                {
                    Logger.Log($"[{DateTime.Now}] Error closing serial stream: {ex.Message}");
                }
                _serialStream = null;

                // Drop a partially received message so it is not prepended to the first one after reopening
                lock (_bufferLock)
                {
                    _buffer.Clear();
                }
            }
        }

        // Skips display lines when the UI cannot keep up. Queueing them all would exhaust the memory
        private void AppendLog(TextBox textBox, string text)
        {
            if (Interlocked.Increment(ref _pendingLogLines) > 50)
            {
                Interlocked.Decrement(ref _pendingLogLines);
                return;
            }

            SafeUI(() =>
            {
                Interlocked.Decrement(ref _pendingLogLines);
                if (textBox.TextLength > 30000) textBox.Clear();
                textBox.AppendText(text);
            });
        }

        private void SafeUI(Action action)
        {
            if (IsDisposed)
                return;

            // Do not use InvokeRequired here: while the window handle is being recreated (ShowInTaskbar changes),
            // it can create the handle on the background thread and throw, which kills the process
            if (Environment.CurrentManagedThreadId == _uiThreadId)
            {
                action();
                return;
            }

            try
            {
                _uiContext.Post(_ =>
                {
                    if (!IsDisposed) action();
                }, null);
            }
            catch
            {
                // The UI thread is shutting down
            }
        }
        private void timer1_Tick(object sender, EventArgs e)
        {
            // Clear the text boxes to release memory
            txtCOMReceived.Text = "";
            txtTCPReceived.Text = "";

            //Logger.Log($"[{DateTime.Now.ToString()}] Clearing text boxes to release memory");
        }

        private void label10_Click(object sender, EventArgs e)
        {

        }
    }
}
