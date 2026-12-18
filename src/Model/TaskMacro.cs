using System;
using System.Collections.Generic;

namespace OpenTasker.Model
{
    /// <summary>
    /// Kontener dla całego nagranego makra wraz z metadanymi i rozdzielczością ekranu.
    /// </summary>
    public class TaskMacro
    {
        public string Version { get; set; }
        public string Title { get; set; }
        public string RecordedAt { get; set; }
        public int ScreenWidth { get; set; }
        public int ScreenHeight { get; set; }
        public int TotalDurationMs { get; set; }
        public AppSettings Settings { get; set; }
        public List<TaskAction> Actions { get; set; }

        public TaskMacro()
        {
            Version = "1.0";
            Title = "OpenTasker Macro";
            RecordedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            Actions = new List<TaskAction>();
        }
    }
}
