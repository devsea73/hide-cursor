using System;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;

namespace HideCursor
{
    [DataContract]
    internal sealed class AppSettings
    {
        [DataMember(Name = "recordingMonitorDeviceName")]
        public string PrimaryDisplayDeviceName { get; set; }

        private static readonly string SettingsDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "HideCursor");
        private static readonly string SettingsPath = Path.Combine(SettingsDirectory, "settings.json");

        public static AppSettings Load()
        {
            try
            {
                if (File.Exists(SettingsPath))
                {
                    using (var stream = File.OpenRead(SettingsPath))
                    {
                        var serializer = new DataContractJsonSerializer(typeof(AppSettings));
                        var loaded = serializer.ReadObject(stream) as AppSettings;
                        if (loaded != null)
                            return loaded;
                    }
                }
            }
            catch
            {
            }

            return new AppSettings();
        }

        public void Save()
        {
            Directory.CreateDirectory(SettingsDirectory);
            using (var stream = File.Create(SettingsPath))
            {
                var serializer = new DataContractJsonSerializer(typeof(AppSettings));
                serializer.WriteObject(stream, this);
            }
        }
    }
}
