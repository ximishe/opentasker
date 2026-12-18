using System;
using System.Collections.Generic;

namespace OpenTasker.Model
{
    public enum ScheduleMode
    {
        SpecificTimes = 0,
        Interval = 1
    }

    public class ScheduleConfig
    {
        public bool Enabled { get; set; }
        public ScheduleMode Mode { get; set; }
        public List<string> SpecificTimes { get; set; } // format "HH:mm"
        public int IntervalMinutes { get; set; }
        public bool RunOnce { get; set; }

        public ScheduleConfig()
        {
            Enabled = false;
            Mode = ScheduleMode.SpecificTimes;
            SpecificTimes = new List<string>();
            IntervalMinutes = 15;
            RunOnce = false;
        }

        public ScheduleConfig Clone()
        {
            return new ScheduleConfig
            {
                Enabled = this.Enabled,
                Mode = this.Mode,
                SpecificTimes = (this.SpecificTimes != null) ? new List<string>(this.SpecificTimes) : new List<string>(),
                IntervalMinutes = (this.IntervalMinutes > 0) ? this.IntervalMinutes : 15,
                RunOnce = this.RunOnce
            };
        }

        public void CopyFrom(ScheduleConfig source)
        {
            if (source == null) return;
            Enabled = source.Enabled;
            Mode = source.Mode;
            SpecificTimes = (source.SpecificTimes != null) ? new List<string>(source.SpecificTimes) : new List<string>();
            IntervalMinutes = (source.IntervalMinutes > 0) ? source.IntervalMinutes : 15;
            RunOnce = source.RunOnce;
        }
    }
}
