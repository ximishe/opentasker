using System;
using System.Collections.Generic;

namespace OpenTasker.Model
{
    public class MacroSequenceItem
    {
        public string FilePath { get; set; }
        public int RepeatCount { get; set; }
        public double WaitSeconds { get; set; } // > 0 oznacza krok pauzy "Czekaj X sekund"
        public bool Enabled { get; set; }

        public MacroSequenceItem()
        {
            RepeatCount = 1;
            WaitSeconds = 0.0;
            Enabled = true;
        }
    }

    public class MacroSequence
    {
        public string Version { get; set; }
        public string Title { get; set; }
        public int SequenceLoopCount { get; set; } // 1 = raz, 0 = w kółko, N = N razy
        public int LoopDelayMs { get; set; }
        public bool SkipMissingFiles { get; set; }
        public ScheduleConfig Schedule { get; set; }
        public List<MacroSequenceItem> Items { get; set; }

        public MacroSequence()
        {
            Version = "1.0";
            Title = "OpenTasker Macro Sequence";
            SequenceLoopCount = 1;
            LoopDelayMs = 100;
            SkipMissingFiles = true;
            Items = new List<MacroSequenceItem>();
        }
    }
}
