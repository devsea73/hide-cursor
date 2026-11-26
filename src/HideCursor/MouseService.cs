using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace HideCursor
{
    internal sealed class MouseService : NativeWindow, IDisposable
    {
        private readonly Func<Point, bool> _onMove;
        private readonly Action _onDisplaysChanged;
        private readonly NativeMethods.LowLevelHookProc _hookProc;
        private IntPtr _hook;

        public MouseService(Func<Point, bool> onMove, Action onDisplaysChanged)
        {
            _onMove = onMove;
            _onDisplaysChanged = onDisplaysChanged;
            _hookProc = HookCallback;
            CreateHandle(new CreateParams());
            _hook = NativeMethods.SetWindowsHookEx(
                NativeMethods.WH_MOUSE_LL, _hookProc, NativeMethods.GetModuleHandle(null), 0);
        }

        public bool IsTracking
        {
            get { return _hook != IntPtr.Zero; }
        }

        public static Point GetPosition()
        {
            NativeMethods.POINT position;
            NativeMethods.GetCursorPos(out position);
            return new Point(position.X, position.Y);
        }

        public static bool SetPosition(Point position)
        {
            return NativeMethods.SetCursorPos(position.X, position.Y);
        }

        protected override void WndProc(ref Message message)
        {
            base.WndProc(ref message);
            if (message.Msg == NativeMethods.WM_DISPLAYCHANGE)
                _onDisplaysChanged();
        }

        private IntPtr HookCallback(int code, IntPtr message, IntPtr data)
        {
            if (code == NativeMethods.HC_ACTION && message.ToInt32() == NativeMethods.WM_MOUSEMOVE)
            {
                // The first member of MSLLHOOKSTRUCT is the cursor position.
                var position = (NativeMethods.POINT)Marshal.PtrToStructure(data, typeof(NativeMethods.POINT));
                if (_onMove(new Point(position.X, position.Y)))
                    return new IntPtr(1);
            }

            return NativeMethods.CallNextHookEx(_hook, code, message, data);
        }

        public void Dispose()
        {
            if (_hook != IntPtr.Zero)
            {
                NativeMethods.UnhookWindowsHookEx(_hook);
                _hook = IntPtr.Zero;
            }
            DestroyHandle();
        }
    }
}
