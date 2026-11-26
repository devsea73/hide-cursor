using System;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace HideCursor
{
    internal sealed class AppTray : IDisposable
    {
        private readonly NotifyIcon _tray;
        private readonly ContextMenuStrip _menu;
        private readonly ToolStripMenuItem _primaryMenu;
        private readonly CursorController _controller;
        private readonly HotkeyService _hotkeys;
        private readonly MouseService _mouse;
        private AppSettings _settings;

        public AppTray(AppSettings settings)
        {
            _settings = settings;
            _controller = new CursorController(MonitorService.GetMonitors(), settings.PrimaryDisplayDeviceName);
            _mouse = new MouseService(_controller.OnMouseMove, RefreshDisplays);
            _hotkeys = new HotkeyService(_controller.Toggle);

            _primaryMenu = new ToolStripMenuItem("Primary display");
            _menu = new ContextMenuStrip();
            _menu.Items.Add(_primaryMenu);
            _menu.Items.Add("Quit", null, (sender, args) => Application.Exit());
            _menu.Opening += PopulateDisplayMenu;

            _tray = new NotifyIcon
            {
                Icon = SystemIcons.Shield,
                Text = "Anti-Virus",
                ContextMenuStrip = _menu,
                Visible = true
            };

            if (!_mouse.IsTracking)
                ShowWarning("Could not start mouse tracking. Automatic display handoff is unavailable.");
            if (!_hotkeys.IsRegistered)
                ShowWarning("Could not enable the Ctrl+Alt shortcut.");
        }

        private void PopulateDisplayMenu(object sender, CancelEventArgs args)
        {
            while (_primaryMenu.DropDownItems.Count > 0)
            {
                var oldItem = _primaryMenu.DropDownItems[0];
                _primaryMenu.DropDownItems.RemoveAt(0);
                oldItem.Dispose();
            }

            var displays = MonitorService.GetMonitors();
            _controller.UpdateDisplays(displays, _settings.PrimaryDisplayDeviceName);
            foreach (var display in displays)
            {
                var item = new ToolStripMenuItem(display.DisplayName);
                item.Checked = display.DeviceName == _controller.PrimaryDeviceName;
                item.Click += (source, click) => SelectPrimary(display.DeviceName);
                _primaryMenu.DropDownItems.Add(item);
            }
        }

        private void SelectPrimary(string deviceName)
        {
            var settings = new AppSettings { PrimaryDisplayDeviceName = deviceName };
            try
            {
                settings.Save();
            }
            catch (IOException)
            {
                ShowWarning("The primary display selection could not be saved.");
            }
            catch (UnauthorizedAccessException)
            {
                ShowWarning("The primary display selection could not be saved.");
            }

            _settings = settings;
            RefreshDisplays();
        }

        private void RefreshDisplays()
        {
            _controller.UpdateDisplays(MonitorService.GetMonitors(), _settings.PrimaryDisplayDeviceName);
        }

        private static void ShowWarning(string message)
        {
            MessageBox.Show(message, "Anti-Virus", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        public void Dispose()
        {
            _hotkeys.Dispose();
            _mouse.Dispose();
            _controller.Dispose();
            _tray.Visible = false;
            _tray.Dispose();
            _menu.Dispose();
        }
    }
}
