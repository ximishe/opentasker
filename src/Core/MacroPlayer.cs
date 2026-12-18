using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using OpenTasker.Model;

namespace OpenTasker.Core
{
    public class MacroPlayer
    {
        private volatile bool _stopRequested;
        private Thread _playbackThread;
        private bool _isPlaying;

        // Śledzimy wyłącznie przyciski/klawisze faktycznie wciśnięte podczas odtwarzania,
        // aby na końcu nie wysyłać zbędnego RIGHTUP (co powodowało fałszywy prawy klik).
        private bool _leftMouseDown;
        private bool _rightMouseDown;
        private bool _middleMouseDown;
        private readonly HashSet<ushort> _pressedKeys = new HashSet<ushort>();

        public event Action PlaybackStarted;
        public event Action<int, int, int, int> ProgressChanged; // currentLoop, totalLoops, currentAction, totalActions
        public event Action<string> SequenceStatusChanged;
        public event Action<bool> PlaybackFinished; // cancelled

        public bool IsPlaying
        {
            get { return _isPlaying; }
        }

        public void Play(TaskMacro macro, double speed, int loopCount, int loopDelayMs)
        {
            Play(macro, speed, loopCount, loopDelayMs, false);
        }

        public void Play(TaskMacro macro, double speed, int loopCount, int loopDelayMs, bool scaleToScreen)
        {
            if (macro == null || macro.Actions == null || macro.Actions.Count == 0)
            {
                if (PlaybackFinished != null) PlaybackFinished(false);
                return;
            }

            if (_isPlaying) return;

            _stopRequested = false;
            _isPlaying = true;
            ResetTrackedInputs();
            if (PlaybackStarted != null) PlaybackStarted();

            _playbackThread = new Thread(new ThreadStart(delegate
            {
                RunPlayback(macro, speed, loopCount, loopDelayMs, scaleToScreen);
            }));
            _playbackThread.IsBackground = true;
            _playbackThread.Start();
        }

        public void PlaySequence(MacroSequence sequence, double defaultSpeed, int defaultLoopDelayMs)
        {
            PlaySequence(sequence, defaultSpeed, defaultLoopDelayMs, false);
        }

        public void PlaySequence(MacroSequence sequence, double defaultSpeed, int defaultLoopDelayMs, bool scaleToScreen)
        {
            if (sequence == null || sequence.Items == null || sequence.Items.Count == 0)
            {
                if (PlaybackFinished != null) PlaybackFinished(false);
                return;
            }

            if (_isPlaying) return;

            _stopRequested = false;
            _isPlaying = true;
            ResetTrackedInputs();
            if (PlaybackStarted != null) PlaybackStarted();

            _playbackThread = new Thread(new ThreadStart(delegate
            {
                RunSequencePlayback(sequence, defaultSpeed, defaultLoopDelayMs, scaleToScreen);
            }));
            _playbackThread.IsBackground = true;
            _playbackThread.Start();
        }

        public void Stop()
        {
            _stopRequested = true;
            if (_playbackThread != null && _playbackThread.IsAlive)
            {
                _playbackThread.Join(500);
            }
            ReleaseAllInputs();
            _isPlaying = false;
        }

        private void RunPlayback(TaskMacro macro, double speed, int loopCount, int loopDelayMs, bool scaleToScreen)
        {
            bool cancelled = false;
            int totalLoops = (loopCount <= 0) ? -1 : loopCount;
            int currentLoop = 1;

            try
            {
                while (!_stopRequested)
                {
                    if (!PlayActionsOnce(macro, speed, currentLoop, totalLoops, null, scaleToScreen))
                    {
                        cancelled = true;
                        break;
                    }

                    if (totalLoops > 0 && currentLoop >= totalLoops)
                    {
                        break;
                    }

                    currentLoop++;

                    if (loopDelayMs > 0 && !_stopRequested)
                    {
                        PrecisionDelay(loopDelayMs);
                    }
                }
            }
            catch
            {
                cancelled = true;
            }
            finally
            {
                ReleaseAllInputs();
                _isPlaying = false;
                if (PlaybackFinished != null)
                {
                    PlaybackFinished(cancelled);
                }
            }
        }

        private void RunSequencePlayback(MacroSequence sequence, double defaultSpeed, int defaultLoopDelayMs, bool scaleToScreen)
        {
            bool cancelled = false;
            int totalSeqLoops = (sequence.SequenceLoopCount <= 0) ? -1 : sequence.SequenceLoopCount;
            int currentSeqLoop = 1;
            int seqDelayMs = (sequence.LoopDelayMs >= 0) ? sequence.LoopDelayMs : defaultLoopDelayMs;

            try
            {
                while (!_stopRequested)
                {
                    bool anyExecutedInPass = false;
                    int totalItems = sequence.Items.Count;

                    for (int idx = 0; idx < totalItems; idx++)
                    {
                        if (_stopRequested)
                        {
                            cancelled = true;
                            break;
                        }

                        MacroSequenceItem item = sequence.Items[idx];
                        if (item == null || !item.Enabled) continue;

                        if (item.WaitSeconds > 0)
                        {
                            anyExecutedInPass = true;
                            string seqLoopStr = (totalSeqLoops < 0)
                                ? Localization.Tf("seq_prefix_inf", currentSeqLoop)
                                : Localization.Tf("seq_prefix_cnt", currentSeqLoop, totalSeqLoops);
                            NotifySequenceStatus(Localization.Tf("seq_waiting", seqLoopStr, item.WaitSeconds));
                            int waitMs = (int)Math.Round(item.WaitSeconds * 1000.0);
                            PrecisionDelay(waitMs);
                            if (_stopRequested)
                            {
                                cancelled = true;
                                break;
                            }
                            continue;
                        }

                        string fileName = string.IsNullOrEmpty(item.FilePath) ? "(brak nazwy)" : Path.GetFileName(item.FilePath);
                        if (string.IsNullOrEmpty(item.FilePath) || !File.Exists(item.FilePath))
                        {
                            if (sequence.SkipMissingFiles)
                            {
                                NotifySequenceStatus(Localization.Tf("seq_skip_missing", fileName));
                                continue;
                            }
                            else
                            {
                                NotifySequenceStatus(Localization.Tf("seq_err_missing", fileName));
                                cancelled = true;
                                break;
                            }
                        }

                        TaskMacro macro = null;
                        try
                        {
                            macro = Storage.LoadFromFile(item.FilePath);
                        }
                        catch
                        {
                            if (sequence.SkipMissingFiles)
                            {
                                NotifySequenceStatus(Localization.Tf("seq_skip_corrupt", fileName));
                                continue;
                            }
                            cancelled = true;
                            break;
                        }

                        if (macro == null || macro.Actions == null || macro.Actions.Count == 0)
                        {
                            if (sequence.SkipMissingFiles)
                            {
                                NotifySequenceStatus(Localization.Tf("seq_skip_empty", fileName));
                                continue;
                            }
                            cancelled = true;
                            break;
                        }

                        anyExecutedInPass = true;
                        double speed = (macro.Settings != null) ? macro.Settings.PlaybackSpeed : defaultSpeed;
                        int itemDelayMs = (macro.Settings != null) ? macro.Settings.LoopDelayMs : defaultLoopDelayMs;
                        bool itemScale = (macro.Settings != null) ? macro.Settings.ScaleToScreen : scaleToScreen;
                        int repeats = (item.RepeatCount > 0) ? item.RepeatCount : 1;

                        for (int r = 1; r <= repeats; r++)
                        {
                            if (_stopRequested)
                            {
                                cancelled = true;
                                break;
                            }

                            string seqLoopStr = (totalSeqLoops < 0)
                                ? Localization.Tf("seq_prefix_inf", currentSeqLoop)
                                : Localization.Tf("seq_prefix_cnt", currentSeqLoop, totalSeqLoops);
                            string statusPrefix = string.Format("{0} | [{1}/{2}] {3} ({4}/{5})", seqLoopStr, idx + 1, totalItems, fileName, r, repeats);

                            if (!PlayActionsOnce(macro, speed, r, repeats, statusPrefix, itemScale))
                            {
                                cancelled = true;
                                break;
                            }

                            if (r < repeats && itemDelayMs > 0 && !_stopRequested)
                            {
                                PrecisionDelay(itemDelayMs);
                            }
                        }

                        if (cancelled) break;

                        if (idx < totalItems - 1 && seqDelayMs > 0 && !_stopRequested)
                        {
                            PrecisionDelay(seqDelayMs);
                        }
                    }

                    if (cancelled || !anyExecutedInPass) break;

                    if (totalSeqLoops > 0 && currentSeqLoop >= totalSeqLoops)
                    {
                        break;
                    }

                    currentSeqLoop++;

                    if (seqDelayMs > 0 && !_stopRequested)
                    {
                        PrecisionDelay(seqDelayMs);
                    }
                }
            }
            catch
            {
                cancelled = true;
            }
            finally
            {
                ReleaseAllInputs();
                _isPlaying = false;
                if (PlaybackFinished != null)
                {
                    PlaybackFinished(cancelled);
                }
            }
        }

        private bool PlayActionsOnce(TaskMacro macro, double speed, int currentLoop, int totalLoops, string sequencePrefix, bool scaleToScreen)
        {
            int totalActions = macro.Actions.Count;
            double scaleX = 1.0;
            double scaleY = 1.0;
            if (scaleToScreen && macro.ScreenWidth > 0 && macro.ScreenHeight > 0)
            {
                int curW = NativeMethods.GetSystemMetrics(NativeMethods.SM_CXSCREEN);
                int curH = NativeMethods.GetSystemMetrics(NativeMethods.SM_CYSCREEN);
                if (curW > 0 && curH > 0)
                {
                    scaleX = (double)curW / macro.ScreenWidth;
                    scaleY = (double)curH / macro.ScreenHeight;
                }
            }

            for (int i = 0; i < totalActions; i++)
            {
                if (_stopRequested) return false;

                TaskAction action = macro.Actions[i];

                // Odczekaj wymagany czas z uwzględnieniem prędkości
                if (speed > 0 && action.DelayMs > 0)
                {
                    int targetDelay = (int)Math.Round(action.DelayMs / speed);
                    PrecisionDelay(targetDelay);
                }

                if (_stopRequested) return false;

                ExecuteAction(action, scaleX, scaleY);

                if (sequencePrefix != null)
                {
                    NotifySequenceStatus(string.Format("{0} [{1}/{2}]", sequencePrefix, i + 1, totalActions));
                }
                else if (ProgressChanged != null)
                {
                    ProgressChanged(currentLoop, totalLoops, i + 1, totalActions);
                }
            }

            return true;
        }

        private void NotifySequenceStatus(string text)
        {
            if (SequenceStatusChanged != null)
            {
                SequenceStatusChanged(text);
            }
        }

        private void PrecisionDelay(int ms)
        {
            if (ms <= 0) return;

            Stopwatch sw = Stopwatch.StartNew();

            if (ms > 15)
            {
                int sleepPart = ms - 10;
                while (sw.ElapsedMilliseconds < sleepPart && !_stopRequested)
                {
                    int remaining = sleepPart - (int)sw.ElapsedMilliseconds;
                    Thread.Sleep(remaining > 10 ? 10 : remaining);
                }
            }

            while (sw.ElapsedMilliseconds < ms && !_stopRequested)
            {
                Thread.SpinWait(10);
            }
        }

        private void ExecuteAction(TaskAction action, double scaleX, double scaleY)
        {
            int targetX = (scaleX == 1.0) ? action.X : (int)Math.Round(action.X * scaleX);
            int targetY = (scaleY == 1.0) ? action.Y : (int)Math.Round(action.Y * scaleY);

            switch (action.Type)
            {
                case ActionType.MouseMove:
                    if (action.HasCoordinates)
                    {
                        NativeMethods.SetCursorPos(targetX, targetY);
                    }
                    break;

                case ActionType.MouseDown:
                    if (action.HasCoordinates)
                    {
                        NativeMethods.SetCursorPos(targetX, targetY);
                    }
                    TrackMouseButton(action.Button, true);
                    SendMouseButton(action.Button, true);
                    break;

                case ActionType.MouseUp:
                    if (action.HasCoordinates)
                    {
                        NativeMethods.SetCursorPos(targetX, targetY);
                    }
                    TrackMouseButton(action.Button, false);
                    SendMouseButton(action.Button, false);
                    break;

                case ActionType.MouseWheel:
                    SendMouseWheel(action.WheelDelta);
                    break;

                case ActionType.KeyDown:
                    {
                        ushort vk = (ushort)action.KeyCode;
                        _pressedKeys.Add(vk);
                        SendKey(vk, action.IsExtended, false);
                    }
                    break;

                case ActionType.KeyUp:
                    {
                        ushort vk = (ushort)action.KeyCode;
                        _pressedKeys.Remove(vk);
                        SendKey(vk, action.IsExtended, true);
                    }
                    break;
            }
        }

        private void ResetTrackedInputs()
        {
            _leftMouseDown = false;
            _rightMouseDown = false;
            _middleMouseDown = false;
            _pressedKeys.Clear();
        }

        private void TrackMouseButton(MouseButtonType button, bool isDown)
        {
            switch (button)
            {
                case MouseButtonType.Left: _leftMouseDown = isDown; break;
                case MouseButtonType.Right: _rightMouseDown = isDown; break;
                case MouseButtonType.Middle: _middleMouseDown = isDown; break;
            }
        }

        private void SendMouseButton(MouseButtonType button, bool isDown)
        {
            uint flag = 0;
            switch (button)
            {
                case MouseButtonType.Left:
                    flag = isDown ? NativeMethods.MOUSEEVENTF_LEFTDOWN : NativeMethods.MOUSEEVENTF_LEFTUP;
                    break;
                case MouseButtonType.Right:
                    flag = isDown ? NativeMethods.MOUSEEVENTF_RIGHTDOWN : NativeMethods.MOUSEEVENTF_RIGHTUP;
                    break;
                case MouseButtonType.Middle:
                    flag = isDown ? NativeMethods.MOUSEEVENTF_MIDDLEDOWN : NativeMethods.MOUSEEVENTF_MIDDLEUP;
                    break;
                default:
                    return;
            }

            NativeMethods.INPUT[] inputs = new NativeMethods.INPUT[1];
            inputs[0].type = NativeMethods.INPUT_MOUSE;
            inputs[0].u.mi.dwFlags = flag;
            NativeMethods.SendInput(1, inputs, Marshal.SizeOf(typeof(NativeMethods.INPUT)));
        }

        private void SendMouseWheel(int delta)
        {
            NativeMethods.INPUT[] inputs = new NativeMethods.INPUT[1];
            inputs[0].type = NativeMethods.INPUT_MOUSE;
            inputs[0].u.mi.dwFlags = NativeMethods.MOUSEEVENTF_WHEEL;
            inputs[0].u.mi.mouseData = (uint)delta;
            NativeMethods.SendInput(1, inputs, Marshal.SizeOf(typeof(NativeMethods.INPUT)));
        }

        private void SendKey(ushort vkCode, bool isExtended, bool isUp)
        {
            NativeMethods.INPUT[] inputs = new NativeMethods.INPUT[1];
            inputs[0].type = NativeMethods.INPUT_KEYBOARD;
            inputs[0].u.ki.wVk = vkCode;
            inputs[0].u.ki.wScan = (ushort)NativeMethods.MapVirtualKey(vkCode, 0);

            uint flags = isUp ? NativeMethods.KEYEVENTF_KEYUP : 0;
            if (isExtended)
            {
                flags |= NativeMethods.KEYEVENTF_EXTENDEDKEY;
            }
            inputs[0].u.ki.dwFlags = flags;

            NativeMethods.SendInput(1, inputs, Marshal.SizeOf(typeof(NativeMethods.INPUT)));
        }

        private void ReleaseAllInputs()
        {
            try
            {
                if (_leftMouseDown)
                {
                    SendMouseButton(MouseButtonType.Left, false);
                    _leftMouseDown = false;
                }
                if (_rightMouseDown)
                {
                    SendMouseButton(MouseButtonType.Right, false);
                    _rightMouseDown = false;
                }
                if (_middleMouseDown)
                {
                    SendMouseButton(MouseButtonType.Middle, false);
                    _middleMouseDown = false;
                }

                if (_pressedKeys.Count > 0)
                {
                    ushort[] toRelease = new ushort[_pressedKeys.Count];
                    _pressedKeys.CopyTo(toRelease);
                    foreach (ushort k in toRelease)
                    {
                        SendKey(k, false, true);
                    }
                    _pressedKeys.Clear();
                }
            }
            catch
            {
            }
        }
    }
}
