using System;
using System.Collections.Generic;
using System.Windows.Forms;

namespace OpenTasker.Model
{
    public class AppSettings
    {
        public double PlaybackSpeed { get; set; } // 1.0 = normal, 0.0 = max/fastest
        public int LoopCount { get; set; }        // 1 = once, 0 = continuous/infinite
        public int LoopDelayMs { get; set; }      // delay between loops in ms
        public Keys RecordHotkey { get; set; }    // default F8
        public Keys PlayHotkey { get; set; }      // default F12
        public bool AlwaysOnTop { get; set; }
        public bool RecordMouseMoves { get; set; } // czy nagrywać ruchy kursora
        public bool RecordKeyboard { get; set; }   // czy nagrywać klawiaturę
        public bool RecordMouse { get; set; }      // czy nagrywać mysz
        public bool IgnoreKeysEnabled { get; set; } // czy ignorować wybrane klawisze podczas nagrywania
        public List<Keys> IgnoredKeys { get; set; } // lista ignorowanych klawiszy
        public string Language { get; set; }        // PL, EN, DE, ES
        public bool ScaleToScreen { get; set; }     // skaluj współrzędne do aktualnej rozdzielczości
        public bool PlaySoundOnFinish { get; set; } // dźwięk po zakończeniu (gdy nie w pętli ∞)
        public bool MinimizeToTray { get; set; }    // minimalizuj do zasobnika systemowego

        public AppSettings()
        {
            PlaybackSpeed = 1.0;
            LoopCount = 1;
            LoopDelayMs = 100;
            RecordHotkey = Keys.F8;
            PlayHotkey = Keys.F12;
            AlwaysOnTop = true;
            RecordMouseMoves = true;
            RecordKeyboard = true;
            RecordMouse = true;
            IgnoreKeysEnabled = false;
            IgnoredKeys = new List<Keys>();
            Language = "PL";
            ScaleToScreen = false;
            PlaySoundOnFinish = true;
            MinimizeToTray = true;
        }

        public AppSettings Clone()
        {
            return new AppSettings
            {
                PlaybackSpeed = this.PlaybackSpeed,
                LoopCount = this.LoopCount,
                LoopDelayMs = this.LoopDelayMs,
                RecordHotkey = this.RecordHotkey,
                PlayHotkey = this.PlayHotkey,
                AlwaysOnTop = this.AlwaysOnTop,
                RecordMouseMoves = this.RecordMouseMoves,
                RecordKeyboard = this.RecordKeyboard,
                RecordMouse = this.RecordMouse,
                IgnoreKeysEnabled = this.IgnoreKeysEnabled,
                IgnoredKeys = (this.IgnoredKeys != null) ? new List<Keys>(this.IgnoredKeys) : new List<Keys>(),
                Language = string.IsNullOrEmpty(this.Language) ? "PL" : this.Language,
                ScaleToScreen = this.ScaleToScreen,
                PlaySoundOnFinish = this.PlaySoundOnFinish,
                MinimizeToTray = this.MinimizeToTray
            };
        }

        public void CopyFrom(AppSettings source)
        {
            if (source == null) return;

            PlaybackSpeed = (source.PlaybackSpeed >= 0.0) ? source.PlaybackSpeed : 1.0;
            LoopCount = (source.LoopCount >= 0) ? source.LoopCount : 1;
            LoopDelayMs = (source.LoopDelayMs >= 0) ? source.LoopDelayMs : 100;
            if (source.RecordHotkey != Keys.None) RecordHotkey = source.RecordHotkey;
            if (source.PlayHotkey != Keys.None) PlayHotkey = source.PlayHotkey;
            AlwaysOnTop = source.AlwaysOnTop;
            RecordMouseMoves = source.RecordMouseMoves;
            RecordKeyboard = source.RecordKeyboard;
            RecordMouse = source.RecordMouse;
            if (!RecordKeyboard && !RecordMouse)
            {
                RecordKeyboard = true;
                RecordMouse = true;
            }
            IgnoreKeysEnabled = source.IgnoreKeysEnabled;
            IgnoredKeys = (source.IgnoredKeys != null) ? new List<Keys>(source.IgnoredKeys) : new List<Keys>();
            Language = string.IsNullOrEmpty(source.Language) ? "PL" : source.Language;
            ScaleToScreen = source.ScaleToScreen;
            PlaySoundOnFinish = source.PlaySoundOnFinish;
            MinimizeToTray = source.MinimizeToTray;
        }
    }
}
