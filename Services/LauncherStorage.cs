using System;
using System.Collections.Generic;
using System.IO;
using DoomsLauncher.Models;
using Newtonsoft.Json;

namespace DoomsLauncher.Services
{
    public sealed class LauncherStorage
    {
        private readonly string _root;
        private readonly string _settingsFile;
        private readonly string _profilesFile;

        public LauncherStorage()
        {
            _root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "DoomsLauncher");
            _settingsFile = Path.Combine(_root, "settings.json");
            _profilesFile = Path.Combine(_root, "profiles.json");
            Directory.CreateDirectory(_root);
        }

        public string RootDirectory { get { return _root; } }

        public LauncherSettings LoadSettings()
        {
            try
            {
                if (File.Exists(_settingsFile))
                {
                    LauncherSettings settings = JsonConvert.DeserializeObject<LauncherSettings>(File.ReadAllText(_settingsFile));
                    if (settings != null)
                    {
                        if (string.IsNullOrWhiteSpace(settings.DataRoot)) settings.DataRoot = _root;
                        if (settings.RamMb < 1024) settings.RamMb = 4096;
                        Directory.CreateDirectory(settings.DataRoot);
                        return settings;
                    }
                }
            }
            catch { }

            LauncherSettings defaults = LauncherSettings.CreateDefault();
            SaveSettings(defaults);
            return defaults;
        }

        public void SaveSettings(LauncherSettings settings)
        {
            Directory.CreateDirectory(_root);
            File.WriteAllText(_settingsFile, JsonConvert.SerializeObject(settings, Formatting.Indented));
        }

        public List<LauncherProfile> LoadProfiles()
        {
            try
            {
                if (File.Exists(_profilesFile))
                {
                    List<LauncherProfile> result = JsonConvert.DeserializeObject<List<LauncherProfile>>(File.ReadAllText(_profilesFile));
                    if (result != null) return result;
                }
            }
            catch { }
            return new List<LauncherProfile>();
        }

        public void SaveProfiles(IEnumerable<LauncherProfile> profiles)
        {
            Directory.CreateDirectory(_root);
            File.WriteAllText(_profilesFile, JsonConvert.SerializeObject(profiles, Formatting.Indented));
        }
    }
}
