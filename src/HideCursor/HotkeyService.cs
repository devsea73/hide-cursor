using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace HideCursor
{
    internal sealed class HotkeyService : NativeWindow, IDisposable
    {
        private const int WM_KEYDOWN = 0x0100;
        private const int WM_SYSKEYDOWN = 0x0104;
        private const int VK_LCONTROL = 0xA2;
        private const int VK_RCONTROL = 0xA3;
        private const int VK_LMENU = 0xA4;
        private const int VK_RMENU = 0xA5;

        [Flags]
        private enum Modifiers
        {
            None = 0,
            LeftCtrl = 1,
            RightCtrl = 2,
            LeftAlt = 4,
            RightAlt = 8,
            Ctrl = LeftCtrl | RightCtrl,
            Alt = LeftAlt | RightAlt
        }

        private readonly Action _onHotkey;
        private readonly NativeMethods.LowLevelHookProc _hookProc;
        private IntPtr _hook;
        private Modifiers _held;

        public HotkeyService(Action onHotkey)
        {
            _onHotkey = onHotkey;
            _hookProc = HookCallback;
            CreateHandle(new CreateParams());
            _hook = NativeMethods.SetWindowsHookEx(
                NativeMethods.WH_KEYBOARD_LL, _hookProc, NativeMethods.GetModuleHandle(null), 0);
        }

        public bool IsRegistered
        {
            get { return _hook != IntPtr.Zero; }
        }

        protected override void WndProc(ref Message message)
        {
            if (message.Msg == NativeMethods.WM_HOTKEY)
            {
                _onHotkey();
                return;
            }

            base.WndProc(ref message);
        }

        private IntPtr HookCallback(int code, IntPtr message, IntPtr data)
        {
            if (code == NativeMethods.HC_ACTION)
            {
                // The first member of KBDLLHOOKSTRUCT is the virtual key code.
                var modifier = GetModifier(Marshal.ReadInt32(data));
                var wasHeld = ChordIsHeld();
                var isDown = message.ToInt32() == WM_KEYDOWN || message.ToInt32() == WM_SYSKEYDOWN;
                _held = isDown ? _held | modifier : _held & ~modifier;

                if (!wasHeld && ChordIsHeld())
                    NativeMethods.PostMessage(Handle, NativeMethods.WM_HOTKEY, IntPtr.Zero, IntPtr.Zero);
            }

            return NativeMethods.CallNextHookEx(_hook, code, message, data);
        }

        private bool ChordIsHeld()
        {
            return (_held & Modifiers.Ctrl) != 0 && (_held & Modifiers.Alt) != 0;
        }

        private static Modifiers GetModifier(int vk)
        {
            switch (vk)
            {
                case VK_LCONTROL: return Modifiers.LeftCtrl;
                case VK_RCONTROL: return Modifiers.RightCtrl;
                case VK_LMENU: return Modifiers.LeftAlt;
                case VK_RMENU: return Modifiers.RightAlt;
                default: return Modifiers.None;
            }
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
