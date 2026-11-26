using System;
using System.Collections.Generic;
using System.Drawing;

namespace HideCursor
{
    internal sealed class CursorController : IDisposable
    {
        private readonly CursorOverlayForm _overlay = new CursorOverlayForm();
        private List<MonitorInfo> _displays;
        private MonitorInfo _primary;
        private Point? _parkedPosition;

        public CursorController(List<MonitorInfo> displays, string selectedDeviceName)
        {
            UpdateDisplays(displays, selectedDeviceName);
        }

        public string PrimaryDeviceName
        {
            get { return _primary.DeviceName; }
        }

        public void UpdateDisplays(List<MonitorInfo> displays, string selectedDeviceName)
        {
            var primary = MonitorService.GetPrimaryDisplay(displays, selectedDeviceName);
            var changed = _primary == null || _primary.DeviceName != primary.DeviceName || _primary.Bounds != primary.Bounds;
            _primary = primary;
            _displays = displays;

            var position = MouseService.GetPosition();
            if (_primary.Contains(position))
                ClearParkedCursor();
            else if (!_parkedPosition.HasValue || changed)
                ParkCursor(_primary.Clamp(position));
        }

        public void Toggle()
        {
            var position = MouseService.GetPosition();
            if (!_primary.Contains(position))
            {
                if (!_parkedPosition.HasValue)
                    ParkCursor(_primary.Clamp(position));
                ReturnToPrimary();
                return;
            }

            var otherDisplay = _displays.Find(display => !_primary.Contains(display.Center));
            if (otherDisplay == null)
                return;

            ParkCursor(position);
            if (!MouseService.SetPosition(otherDisplay.Center) || _primary.Contains(MouseService.GetPosition()))
                ClearParkedCursor();
        }

        // True means the original move was replaced by a move to the parked cursor.
        public bool OnMouseMove(Point position)
        {
            if (_primary.Contains(position))
                return _parkedPosition.HasValue && ReturnToPrimary();

            if (!_parkedPosition.HasValue && _displays.Exists(display => display.Contains(position)))
                ParkCursor(GetExitPoint(MouseService.GetPosition(), position));

            return false;
        }

        private Point GetExitPoint(Point start, Point destination)
        {
            var edge = _primary.Clamp(destination);
            if (!_primary.Contains(start))
                return edge;

            // Intersect the movement with the last pixel inside the display on each crossed axis.
            var fraction = 1.0;
            if (edge.X != destination.X)
                fraction = (edge.X - start.X) / (double)(destination.X - start.X);
            if (edge.Y != destination.Y)
                fraction = Math.Min(fraction, (edge.Y - start.Y) / (double)(destination.Y - start.Y));

            return new Point(
                (int)Math.Round(start.X + (destination.X - start.X) * fraction),
                (int)Math.Round(start.Y + (destination.Y - start.Y) * fraction));
        }

        private void ParkCursor(Point position)
        {
            using (var cursor = CursorCapture.TryCaptureCurrent() ?? CursorCapture.CreateFallbackArrow())
                _overlay.ShowAt(position, cursor, _primary.Bounds);
            _parkedPosition = position;
        }

        private bool ReturnToPrimary()
        {
            if (!MouseService.SetPosition(_parkedPosition.Value) || !_primary.Contains(MouseService.GetPosition()))
                return false;

            ClearParkedCursor();
            return true;
        }

        private void ClearParkedCursor()
        {
            _parkedPosition = null;
            _overlay.Hide();
        }

        public void Dispose()
        {
            _overlay.Dispose();
        }
    }
}
