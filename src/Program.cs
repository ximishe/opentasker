using System;
using System.IO;
using System.Windows.Forms;
using OpenTasker.Core;
using OpenTasker.UI;

namespace OpenTasker
{
    static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            try
            {
                // Zapewniamy dokładność 1:1 współrzędnych ekranu niezależnie od skalowania DPI w Windows
                NativeMethods.SetProcessDPIAware();
            }
            catch
            {
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            string initialFile = (args != null && args.Length > 0 && File.Exists(args[0])) ? args[0] : null;
            Application.Run(new MainForm(initialFile));
        }
    }
}
