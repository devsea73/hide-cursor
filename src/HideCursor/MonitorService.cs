using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace HideCursor
{
    internal sealed class MonitorInfo
    {
        public string DeviceName { get; set; }
        public string DisplayName { get; set; }
        public Rectangle Bounds { get; set; }
        public bool IsPrimary { get; set; }

        public Point Center
        {
            get
            {
                return new Point(
                    Bounds.Left + Bounds.Width / 2,
                    Bounds.Top + Bounds.Height / 2);
            }
        }

        public bool Contains(Point position)
        {
            return Bounds.Contains(position);
        }

        public Point Clamp(Point position)
        {
            return new Point(
                Math.Max(Bounds.Left, Math.Min(position.X, Bounds.Right - 1)),
                Math.Max(Bounds.Top, Math.Min(position.Y, Bounds.Bottom - 1)));
        }
    }

    internal static class MonitorService
    {
        public static List<MonitorInfo> GetMonitors()
        {
            var displays = new List<MonitorInfo>();
            foreach (var screen in Screen.AllScreens)
            {
                var bounds = screen.Bounds;
                var label = string.Format("Display {0} ({1} x {2})",
                    displays.Count + 1, bounds.Width, bounds.Height);
                if (screen.Primary)
                    label += " - Windows primary";

                displays.Add(new MonitorInfo
                {
                    DeviceName = screen.DeviceName,
                    DisplayName = label,
                    Bounds = bounds,
                    IsPrimary = screen.Primary
                });
            }

            return displays;
        }

        public static MonitorInfo GetPrimaryDisplay(List<MonitorInfo> displays, string selectedDeviceName)
        {
            return displays.Find(display => string.Equals(
                       display.DeviceName, selectedDeviceName, StringComparison.OrdinalIgnoreCase))
                   ?? displays.Find(display => display.IsPrimary)
                   ?? displays[0];
        }
    }
}
