using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using OpenTasker.Model;

namespace OpenTasker.Core
{
    public class MacroRecorder : IDisposable
    {
        private IntPtr _mouseHookId = IntPtr.Zero;
        private IntPtr _keyboardHookId = IntPtr.Zero;

        private NativeMethods.HookProc _mouseHookCallback;
        private NativeMethods.HookProc _keyboardHookCallback;

        private Stopwatch _stopwatch;
        private List<TaskAction> _actions;
        private bool _isRecording;

        private NativeMethods.POINT _startPos;
        private bool _mouseEverMoved;
        private int _lastX = -1;
        private int _lastY = -1;
        private long _lastMoveTimestamp = 0;

        public Keys RecordHotkey { get; set; }
        public Keys PlayHotkey { get; set; }
        public bool RecordMouseMoves { get; set; }
        public bool RecordKeyboard { get; set; }
        public bool RecordMouse { get; set; }
        public bool IgnoreKeysEnabled { get; set; }
        public List<Keys> IgnoredKeys { get; set; }

        private HashSet<Keys> _suppressedKeyUps = new HashSet<Keys>();

        public event Action<int> ActionCountChanged;
        public event Action HotkeyStopTriggered;

        public bool IsRecording
        {
            get { return _isRecording; }
        }

        public MacroRecorder()
        {
            _mouseHookCallback = MouseHookProc;
            _keyboardHookCallback = KeyboardHookProc;
            _stopwatch = new Stopwatch();
            _actions = new List<TaskAction>();

            RecordHotkey = Keys.F8;
            PlayHotkey = Keys.F12;
            RecordMouseMoves = true;
            RecordKeyboard = true;
            RecordMouse = true;
            IgnoreKeysEnabled = false;
            IgnoredKeys = new List<Keys>();
        }

        public void Start()
        {
            if (_isRecording) return;

            _actions.Clear();
            _suppressedKeyUps.Clear();
            _isRecording = true;

            // Pobieramy początkową pozycję kursora w momencie startu
            NativeMethods.GetCursorPos(out _startPos);
            _lastX = _startPos.x;
            _lastY = _startPos.y;
            _mouseEverMoved = false; // dopóki użytkownik nie ruszy myszką, nie rejestrujemy ruchów
            _lastMoveTimestamp = 0;

            _stopwatch.Reset();
            _stopwatch.Start();

            using (Process curProcess = Process.GetCurrentProcess())
            using (ProcessModule curModule = curProcess.MainModule)
            {
                IntPtr hModule = NativeMethods.GetModuleHandle(curModule.ModuleName);
                if (RecordMouse)
                {
                    _mouseHookId = NativeMethods.SetWindowsHookEx(NativeMethods.WH_MOUSE_LL, _mouseHookCallback, hModule, 0);
                }
                _keyboardHookId = NativeMethods.SetWindowsHookEx(NativeMethods.WH_KEYBOARD_LL, _keyboardHookCallback, hModule, 0);
            }
        }

        public TaskMacro Stop()
        {
            if (!_isRecording) return null;

            _isRecording = false;
            _stopwatch.Stop();

            UninstallHooks();

            TaskMacro macro = new TaskMacro();
            macro.ScreenWidth = NativeMethods.GetSystemMetrics(NativeMethods.SM_CXSCREEN);
            macro.ScreenHeight = NativeMethods.GetSystemMetrics(NativeMethods.SM_CYSCREEN);
            macro.TotalDurationMs = (int)_stopwatch.ElapsedMilliseconds;
            macro.Actions = new List<TaskAction>(_actions);

            return macro;
        }

        private void UninstallHooks()
        {
            if (_mouseHookId != IntPtr.Zero)
            {
                NativeMethods.UnhookWindowsHookEx(_mouseHookId);
                _mouseHookId = IntPtr.Zero;
            }

            if (_keyboardHookId != IntPtr.Zero)
            {
                NativeMethods.UnhookWindowsHookEx(_keyboardHookId);
                _keyboardHookId = IntPtr.Zero;
            }
        }

        private int GetDeltaTime()
        {
            int elapsed = (int)_stopwatch.ElapsedMilliseconds;
            _stopwatch.Restart();
            return elapsed;
        }

        private IntPtr MouseHookProc(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0 && _isRecording && RecordMouse)
            {
                int msg = wParam.ToInt32();
                NativeMethods.MSLLHOOKSTRUCT hookStruct = (NativeMethods.MSLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(NativeMethods.MSLLHOOKSTRUCT));

                int x = hookStruct.pt.x;
                int y = hookStruct.pt.y;

                if (msg == NativeMethods.WM_MOUSEMOVE)
                {
                    // Jeśli nagrywanie ruchów jest wyłączone, całkowicie ignorujemy ruchy
                    if (RecordMouseMoves)
                    {
                        long currentMs = _stopwatch.ElapsedMilliseconds;

                        // Sprawdzamy, czy użytkownik faktycznie świadomie ruszył myszką
                        if (!_mouseEverMoved)
                        {
                            int dist = Math.Abs(x - _startPos.x) + Math.Abs(y - _startPos.y);
                            if (dist >= 6)
                            {
                                _mouseEverMoved = true;
                                int delay = GetDeltaTime();
                                _actions.Add(TaskAction.CreateMouseMove(delay, x, y));
                                _lastX = x;
                                _lastY = y;
                                _lastMoveTimestamp = currentMs;
                                NotifyActionAdded();
                            }
                        }
                        else
                        {
                            // Użytkownik rusza myszką - rejestrujemy płynny tor ruchu
                            if (x != _lastX || y != _lastY)
                            {
                                if (currentMs - _lastMoveTimestamp >= 4 || Math.Abs(x - _lastX) > 2 || Math.Abs(y - _lastY) > 2)
                                {
                                    int delay = GetDeltaTime();
                                    _actions.Add(TaskAction.CreateMouseMove(delay, x, y));
                                    _lastX = x;
                                    _lastY = y;
                                    _lastMoveTimestamp = currentMs;
                                    NotifyActionAdded();
                                }
                            }
                        }
                    }
                }
                else
                {
                    // Gdy ruchy myszy są włączone: zapisujemy współrzędne po poruszeniu kursorem.
                    // Gdy ruchy myszy są wyłączone (tylko kliknięcia): zawsze zapisujemy współrzędne kliku (teleportacja kursora).
                    bool hasCoords = !RecordMouseMoves || _mouseEverMoved;

                    if (msg == NativeMethods.WM_LBUTTONDOWN)
                    {
                        _actions.Add(TaskAction.CreateMouseDown(GetDeltaTime(), x, y, MouseButtonType.Left, hasCoords));
                        NotifyActionAdded();
                    }
                    else if (msg == NativeMethods.WM_LBUTTONUP)
                    {
                        _actions.Add(TaskAction.CreateMouseUp(GetDeltaTime(), x, y, MouseButtonType.Left, hasCoords));
                        NotifyActionAdded();
                    }
                    else if (msg == NativeMethods.WM_RBUTTONDOWN)
                    {
                        _actions.Add(TaskAction.CreateMouseDown(GetDeltaTime(), x, y, MouseButtonType.Right, hasCoords));
                        NotifyActionAdded();
                    }
                    else if (msg == NativeMethods.WM_RBUTTONUP)
                    {
                        _actions.Add(TaskAction.CreateMouseUp(GetDeltaTime(), x, y, MouseButtonType.Right, hasCoords));
                        NotifyActionAdded();
                    }
                    else if (msg == NativeMethods.WM_MBUTTONDOWN)
                    {
                        _actions.Add(TaskAction.CreateMouseDown(GetDeltaTime(), x, y, MouseButtonType.Middle, hasCoords));
                        NotifyActionAdded();
                    }
                    else if (msg == NativeMethods.WM_MBUTTONUP)
                    {
                        _actions.Add(TaskAction.CreateMouseUp(GetDeltaTime(), x, y, MouseButtonType.Middle, hasCoords));
                        NotifyActionAdded();
                    }
                    else if (msg == NativeMethods.WM_MOUSEWHEEL)
                    {
                        short delta = (short)((hookStruct.mouseData >> 16) & 0xffff);
                        _actions.Add(TaskAction.CreateMouseWheel(GetDeltaTime(), x, y, delta));
                        NotifyActionAdded();
                    }
                }
            }

            return NativeMethods.CallNextHookEx(_mouseHookId, nCode, wParam, lParam);
        }

        private IntPtr KeyboardHookProc(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0 && _isRecording)
            {
                int msg = wParam.ToInt32();
                NativeMethods.KBDLLHOOKSTRUCT hookStruct = (NativeMethods.KBDLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(NativeMethods.KBDLLHOOKSTRUCT));

                Keys key = (Keys)hookStruct.vkCode;

                if (GlobalHotkeyHook.HotkeyMatches(key, RecordHotkey) || GlobalHotkeyHook.HotkeyMatches(key, PlayHotkey))
                {
                    if (msg == NativeMethods.WM_KEYDOWN || msg == NativeMethods.WM_SYSKEYDOWN)
                    {
                        if (HotkeyStopTriggered != null)
                        {
                            HotkeyStopTriggered();
                        }
                    }
                    return (IntPtr)1;
                }

                if (!RecordKeyboard)
                {
                    return NativeMethods.CallNextHookEx(_keyboardHookId, nCode, wParam, lParam);
                }

                bool isKeyDown = (msg == NativeMethods.WM_KEYDOWN || msg == NativeMethods.WM_SYSKEYDOWN);
                bool isKeyUp = (msg == NativeMethods.WM_KEYUP || msg == NativeMethods.WM_SYSKEYUP);

                if (IgnoreKeysEnabled && IgnoredKeys != null && IgnoredKeys.Count > 0)
                {
                    if (isKeyDown && IsKeyIgnored(key))
                    {
                        _suppressedKeyUps.Add(key);
                        return NativeMethods.CallNextHookEx(_keyboardHookId, nCode, wParam, lParam);
                    }
                    if (isKeyUp && (_suppressedKeyUps.Remove(key) || IsSimpleKeyIgnored(key)))
                    {
                        return NativeMethods.CallNextHookEx(_keyboardHookId, nCode, wParam, lParam);
                    }
                }

                bool isExtended = (hookStruct.flags & 1) != 0;

                if (isKeyDown)
                {
                    _actions.Add(TaskAction.CreateKeyDown(GetDeltaTime(), (int)hookStruct.vkCode, key.ToString(), isExtended));
                    NotifyActionAdded();
                }
                else if (isKeyUp)
                {
                    _actions.Add(TaskAction.CreateKeyUp(GetDeltaTime(), (int)hookStruct.vkCode, key.ToString(), isExtended));
                    NotifyActionAdded();
                }
            }

            return NativeMethods.CallNextHookEx(_keyboardHookId, nCode, wParam, lParam);
        }

        private bool IsKeyIgnored(Keys key)
        {
            foreach (Keys ignored in IgnoredKeys)
            {
                if ((ignored & Keys.Modifiers) == Keys.None)
                {
                    if (key == ignored) return true;
                }
                else
                {
                    if (GlobalHotkeyHook.HotkeyMatches(key, ignored)) return true;
                }
            }
            return false;
        }

        private bool IsSimpleKeyIgnored(Keys key)
        {
            foreach (Keys ignored in IgnoredKeys)
            {
                if ((ignored & Keys.Modifiers) == Keys.None && key == ignored) return true;
            }
            return false;
        }

        private void NotifyActionAdded()
        {
            if (ActionCountChanged != null)
            {
                ActionCountChanged(_actions.Count);
            }
        }

        public void Dispose()
        {
            UninstallHooks();
        }
    }
}
