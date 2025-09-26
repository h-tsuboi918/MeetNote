using Newtonsoft.Json;
using System;
using System.IO;

namespace MeetNoteSample
{
    public class SettingsService
    {
        private static readonly string AppDataFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MeetNote");
        private static readonly string SettingsFilePath = Path.Combine(AppDataFolder, "settings.json");

        public static SettingsService Instance { get; } = new SettingsService();

        public AppSettings Settings { get; private set; }

        private SettingsService()
        {
            Settings = Load();
        }

        public void SaveSettings(AppSettings newSettings)
        {
            Settings = newSettings;
            try
            {
                Directory.CreateDirectory(AppDataFolder);
                string json = JsonConvert.SerializeObject(Settings, Formatting.Indented);
                File.WriteAllText(SettingsFilePath, json);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Failed to save settings: {ex.Message}");
            }
        }

        private AppSettings Load()
        {
            try
            {
                if (File.Exists(SettingsFilePath))
                {
                    string json = File.ReadAllText(SettingsFilePath);
                    return JsonConvert.DeserializeObject<AppSettings>(json) ?? new AppSettings();
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Failed to load settings: {ex.Message}");
            }

            return new AppSettings();
        }
    }
}