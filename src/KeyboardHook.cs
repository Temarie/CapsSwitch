using System;
using System.ComponentModel;
using System.Runtime.InteropServices;

namespace CapsSwitch
{
    /// <summary>
    /// Глобальный низкоуровневый хук клавиатуры. Перехватывает физические нажатия
    /// Caps Lock и может "проглатывать" их, чтобы Windows не переключала Caps Lock.
    /// </summary>
    internal sealed class KeyboardHook : IDisposable
    {
        private const int WH_KEYBOARD_LL = 13;
        private const int WM_KEYDOWN = 0x0100;
        private const int WM_KEYUP = 0x0101;
        private const int WM_SYSKEYDOWN = 0x0104;
        private const int WM_SYSKEYUP = 0x0105;
        private const int VK_CAPITAL = 0x14;
        private const uint LLKHF_INJECTED = 0x10;

        private delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);

        [StructLayout(LayoutKind.Sequential)]
        private struct KBDLLHOOKSTRUCT
        {
            public uint vkCode;
            public uint scanCode;
            public uint flags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [DllImport("user32.dll", SetLastError = true)]
        private static extern IntPtr SetWindowsHookEx(
            int idHook,
            LowLevelKeyboardProc lpfn,
            IntPtr hMod,
            uint dwThreadId);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool UnhookWindowsHookEx(IntPtr hhk);

        [DllImport("user32.dll")]
        private static extern IntPtr CallNextHookEx(
            IntPtr hhk,
            int nCode,
            IntPtr wParam,
            IntPtr lParam);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr GetModuleHandle(string lpModuleName);

        private readonly LowLevelKeyboardProc _proc;
        private IntPtr _hookId = IntPtr.Zero;
        private bool _capsDown;

        public bool SuppressCapsLock { get; set; }

        public event EventHandler CapsLockPressed;

        public KeyboardHook()
        {
            _proc = HookCallback;
            _hookId = SetWindowsHookEx(WH_KEYBOARD_LL, _proc, GetModuleHandle(null), 0);
            if (_hookId == IntPtr.Zero)
            {
                throw new Win32Exception(Marshal.GetLastWin32Error());
            }
        }

        private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0)
            {
                KBDLLHOOKSTRUCT data =
                    (KBDLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(KBDLLHOOKSTRUCT));

                if (data.vkCode == VK_CAPITAL && (data.flags & LLKHF_INJECTED) == 0)
                {
                    bool isDown = wParam == new IntPtr(WM_KEYDOWN) || wParam == new IntPtr(WM_SYSKEYDOWN);
                    bool isUp = wParam == new IntPtr(WM_KEYUP) || wParam == new IntPtr(WM_SYSKEYUP);

                    if (isDown)
                    {
                        // Автоповтор удерживаемой клавиши не должен переключать раскладку много раз.
                        if (!_capsDown)
                        {
                            _capsDown = true;
                            if (SuppressCapsLock)
                            {
                                EventHandler handler = CapsLockPressed;
                                if (handler != null)
                                {
                                    try
                                    {
                                        handler(this, EventArgs.Empty);
                                    }
                                    catch
                                    {
                                        // Ошибка обработчика не должна ронять процесс из хука.
                                    }
                                }
                            }
                        }

                        if (SuppressCapsLock)
                        {
                            return new IntPtr(1);
                        }
                    }
                    else if (isUp)
                    {
                        _capsDown = false;
                        if (SuppressCapsLock)
                        {
                            return new IntPtr(1);
                        }
                    }
                }
            }

            return CallNextHookEx(_hookId, nCode, wParam, lParam);
        }

        public void Dispose()
        {
            if (_hookId != IntPtr.Zero)
            {
                UnhookWindowsHookEx(_hookId);
                _hookId = IntPtr.Zero;
            }

            GC.SuppressFinalize(this);
        }
    }
}
