using static COMToEthernet.Form1;

namespace COMToEthernet
{
    internal static class Program
    {
        /// <summary>
        ///  The main entry point for the application.
        /// </summary>
        [STAThread]
        static void Main()
        {
            // Only one instance per user session: a second start just shows the window of the first one
            EventWaitHandle showWindow;
            bool isFirstInstance;
            try
            {
                showWindow = new EventWaitHandle(false, EventResetMode.AutoReset, "COMToEthernet.ShowWindow", out isFirstInstance);
            }
            catch (UnauthorizedAccessException)
            {
                // The first instance runs as administrator
                MessageBox.Show("COMToEthernet is already running as administrator.", "COMToEthernet");
                return;
            }
            if (!isFirstInstance)
            {
                showWindow.Set();
                return;
            }

            // Standard Windows Forms initialization
            ApplicationConfiguration.Initialize();

            // ----- Global Exception Handlers -----

            // 1. Catch exceptions on the WinForms UI thread
            Application.ThreadException += (sender, args) =>
            {
                Logger.Log($"[UI Thread Exception] {args.Exception}");
            };

            // 2. Catch exceptions on background threads and tasks
            AppDomain.CurrentDomain.UnhandledException += (sender, args) =>
            {
                var ex = args.ExceptionObject as Exception;
                Logger.Log($"[Non-UI Thread Exception] {ex}");
                // If args.IsTerminating is true, the process will exit after this.
            };

            // ---------------------------------------

            // Start the main form
            Logger.DeleteOldLogs(365);
            Logger.Log($"App {typeof(Program).Assembly.GetName().Version!.ToString(3)} started on {Environment.OSVersion.VersionString}.");
            var form = new Form1();
            ThreadPool.RegisterWaitForSingleObject(showWindow, (_, _) => form.ShowWindow(), null, Timeout.Infinite, false);
            Application.Run(form);
        }
    }
}