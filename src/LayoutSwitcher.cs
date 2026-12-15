using System;
using System.Runtime.InteropServices;

namespace CapsSwitch
{
    internal enum SwitchMethod
    {
        WinSpace,
        Direct
    }

    internal static class LayoutSwitcher
    {
        private const uint WM_INPUTLANGCHANGEREQUEST = 0x0050;
        private const uint INPUT_KEYBOARD = 1;
        private const uint KEYEVENTF_KEYUP = 0x0002;
        private const ushort VK_LWIN = 0x5B;
        private const ushort VK_SPACE = 0x20;

        [StructLayout(LayoutKind.Sequential)]
        private struct KEYBDINPUT
        {
            public ushort wVk;
            public ushort wScan;
            public uint dwFlags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct MOUSEINPUT
        {
            public int dx;
            public int dy;
            public uint mouseData;
            public uint dwFlags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Explicit)]
        private struct INPUTUNION
        {
            [FieldOffset(0)]
            public MOUSEINPUT mi;

            [FieldOffset(0)]
            public KEYBDINPUT ki;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct INPUT
        {
            public uint type;
            public INPUTUNION u;
        }

        [DllImport("user32.dll", SetLastError = true)]
        private static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("user32.dll")]
        private static extern IntPtr GetKeyboardLayout(uint idThread);

        [DllImport("user32.dll")]
        private static extern int GetKeyboardLayoutList(int nBuff, [Out] IntPtr[] lpList);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool PostMessage(IntPtr hWnd, uint Msg, IntPtr wParam, IntPtr lParam);

        public static bool Switch(SwitchMethod method)
        {
            if (method == SwitchMethod.Direct)
            {
                return SwitchDirect();
            }

            return SwitchWinSpace();
        }

        private static INPUT CreateKey(ushort virtualKey, bool keyUp)
        {
            INPUT input = new INPUT();
            input.type = INPUT_KEYBOARD;
            input.u.ki.wVk = virtualKey;
            input.u.ki.wScan = 0;
            input.u.ki.dwFlags = keyUp ? KEYEVENTF_KEYUP : 0;
            input.u.ki.time = 0;
            input.u.ki.dwExtraInfo = IntPtr.Zero;
            return input;
        }

        /// <summary>
        /// Эмулирует системное сочетание Win+Space — штатное переключение языка в Windows 8/10/11.
        /// </summary>
        private static bool SwitchWinSpace()
        {
            INPUT[] inputs = new INPUT[4];
            inputs[0] = CreateKey(VK_LWIN, false);
            inputs[1] = CreateKey(VK_SPACE, false);
            inputs[2] = CreateKey(VK_SPACE, true);
            inputs[3] = CreateKey(VK_LWIN, true);

            uint sent = SendInput((uint)inputs.Length, inputs, Marshal.SizeOf(typeof(INPUT)));
            return sent == inputs.Length;
        }

        /// <summary>
        /// Просит активное окно переключить раскладку на следующую. Работает без эмуляции клавиш
        /// и без всплывающего индикатора языка, но некоторые окна (UWP-оболочка, игры) могут
        /// игнорировать такое сообщение — для них есть режим Win+Space.
        /// </summary>
        private static bool SwitchDirect()
        {
            IntPtr hwnd = GetForegroundWindow();
            if (hwnd == IntPtr.Zero)
            {
                return false;
            }

            uint processId;
            uint threadId = GetWindowThreadProcessId(hwnd, out processId);
            if (threadId == 0)
            {
                return false;
            }

            IntPtr current = GetKeyboardLayout(threadId);

            int count = GetKeyboardLayoutList(0, null);
            if (count < 2)
            {
                return false;
            }

            IntPtr[] layouts = new IntPtr[count];
            count = GetKeyboardLayoutList(count, layouts);
            if (count < 2)
            {
                return false;
            }

            int index = -1;
            for (int i = 0; i < count; i++)
            {
                if (layouts[i] == current)
                {
                    index = i;
                    break;
                }
            }

            if (index < 0)
            {
                // Иногда HKL текущего потока отличается старшими битами — сравниваем язык.
                long currentLanguage = current.ToInt64() & 0xFFFF;
                for (int i = 0; i < count; i++)
                {
                    if ((layouts[i].ToInt64() & 0xFFFF) == currentLanguage)
                    {
                        index = i;
                        break;
                    }
                }
            }

            if (index < 0)
            {
                index = 0;
            }

            IntPtr next = layouts[(index + 1) % count];
            return PostMessage(hwnd, WM_INPUTLANGCHANGEREQUEST, IntPtr.Zero, next);
        }
    }
}
