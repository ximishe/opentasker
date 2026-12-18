using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace OpenTasker.Core
{
    public class GlobalHotkeyHook : IDisposable
    {
        private IntPtr _hookId = IntPtr.Zero;
        private NativeMethods.HookProc _callback;

        public Keys RecordHotkey { get; set; }
        public Keys PlayHotkey { get; set; }
        public bool Enabled { get; set; }

        public event Action RecordHotkeyPressed;
        public event Action PlayHotkeyPressed;
        public event Action EscapePressed;

        public static readonly Keys[] PredefinedHotkeys = new Keys[]
        {
            Keys.F7,
            Keys.F8,
            Keys.F9,
            Keys.F10,
            Keys.F11,
            Keys.F12,
            Keys.Insert,
            Keys.Home,
            Keys.Scroll,
            Keys.Control | Keys.Shift | Keys.R,
            Keys.Control | Keys.Shift | Keys.P
        };

        public static bool IsModifierKey(Keys keyCode)
        {
            return keyCode == Keys.ControlKey || keyCode == Keys.LControlKey || keyCode == Keys.RControlKey
                || keyCode == Keys.ShiftKey || keyCode == Keys.LShiftKey || keyCode == Keys.RShiftKey
                || keyCode == Keys.Menu || keyCode == Keys.LMenu || keyCode == Keys.RMenu
                || keyCode == Keys.LWin || keyCode == Keys.RWin;
        }

        public static bool HotkeyMatches(Keys pressedKey, Keys targetHotkey)
        {
            if (targetHotkey == Keys.None) return false;

            Keys targetKeyCode = targetHotkey & Keys.KeyCode;
            if (pressedKey != targetKeyCode) return false;

            Keys targetMods = targetHotkey & Keys.Modifiers;
            Keys currentMods = Keys.None;

            if ((NativeMethods.GetAsyncKeyState((int)Keys.ControlKey) & 0x8000) != 0)
                currentMods |= Keys.Control;
            if ((NativeMethods.GetAsyncKeyState((int)Keys.ShiftKey) & 0x8000) != 0)
                currentMods |= Keys.Shift;
            if ((NativeMethods.GetAsyncKeyState((int)Keys.Menu) & 0x8000) != 0)
                currentMods |= Keys.Alt;

            return currentMods == targetMods;
        }

        public static string FormatHotkey(Keys hotkey)
        {
            if (hotkey == Keys.None) return Localization.T("hotkey_none");

            List<string> parts = new List<string>();
            if ((hotkey & Keys.Control) == Keys.Control) parts.Add("Ctrl");
            if ((hotkey & Keys.Shift) == Keys.Shift) parts.Add("Shift");
            if ((hotkey & Keys.Alt) == Keys.Alt) parts.Add("Alt");

            Keys keyCode = hotkey & Keys.KeyCode;
            parts.Add(keyCode.ToString());
            return string.Join("+", parts.ToArray());
        }

        public GlobalHotkeyHook()
        {
            _callback = HookProc;
            RecordHotkey = Keys.F8;
            PlayHotkey = Keys.F12;
            Enabled = true;
        }

        public void Install()
        {
            if (_hookId != IntPtr.Zero) return;

            using (Process curProcess = Process.GetCurrentProcess())
            using (ProcessModule curModule = curProcess.MainModule)
            {
                IntPtr hModule = NativeMethods.GetModuleHandle(curModule.ModuleName);
                _hookId = NativeMethods.SetWindowsHookEx(NativeMethods.WH_KEYBOARD_LL, _callback, hModule, 0);
            }
        }

        public void Uninstall()
        {
            if (_hookId != IntPtr.Zero)
            {
                NativeMethods.UnhookWindowsHookEx(_hookId);
                _hookId = IntPtr.Zero;
            }
        }

        private IntPtr HookProc(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0 && Enabled)
            {
                int msg = wParam.ToInt32();
                if (msg == NativeMethods.WM_KEYDOWN || msg == NativeMethods.WM_SYSKEYDOWN)
                {
                    NativeMethods.KBDLLHOOKSTRUCT hookStruct = (NativeMethods.KBDLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(NativeMethods.KBDLLHOOKSTRUCT));
                    Keys key = (Keys)hookStruct.vkCode;

                    if (HotkeyMatches(key, RecordHotkey))
                    {
                        if (RecordHotkeyPressed != null)
                        {
                            RecordHotkeyPressed();
                        }
                        return (IntPtr)1; // przechwyć
                    }
                    else if (HotkeyMatches(key, PlayHotkey))
                    {
                        if (PlayHotkeyPressed != null)
                        {
                            PlayHotkeyPressed();
                        }
                        return (IntPtr)1; // przechwyć
                    }
                    else if (key == Keys.Escape)
                    {
                        if (EscapePressed != null)
                        {
                            EscapePressed();
                        }
                    }
                }
            }

            return NativeMethods.CallNextHookEx(_hookId, nCode, wParam, lParam);
        }

        public void Dispose()
        {
            Uninstall();
        }
    }
}
