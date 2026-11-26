using System;
using System.Threading;
using System.Windows.Forms;

namespace HideCursor
{
    internal static class Program
    {
        private static Mutex _mutex;

        [STAThread]
        private static void Main()
        {
            bool createdNew;
            _mutex = new Mutex(true, @"Global\HideCursor.SingleInstance", out createdNew);
            if (!createdNew)
            {
                MessageBox.Show(
                    "Anti-Virus is already running (check the system tray).",
                    "Anti-Virus",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                return;
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.ApplicationExit += ApplicationExit;

            var settings = AppSettings.Load();
            using (var tray = new AppTray(settings))
            {
                Application.Run();
            }
        }

        private static void ApplicationExit(object sender, EventArgs e)
        {
            if (_mutex != null)
            {
                try { _mutex.ReleaseMutex(); } catch { }
                _mutex.Dispose();
                _mutex = null;
            }
        }
    }
}
