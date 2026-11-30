using System;
using System.IO;

namespace DoomsLauncher.Models
{
    public class LauncherSettings
    {
        public string JavaPath { get; set; }
        public int RamMb { get; set; }
        public string DataRoot { get; set; }

        public static LauncherSettings CreateDefault()
        {
            string root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "DoomsLauncher");
            return new LauncherSettings
            {
                JavaPath = string.Empty,
                RamMb = 4096,
                DataRoot = root
            };
        }
    }
}
