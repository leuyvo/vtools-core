// Project: vtools-core
// Component: Mass By Zone
// Purpose: Loads and saves zone division preferences in a JSON settings file.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System;
using System.IO;
using System.Text.Json;
using VToolsV4.Core.Constants;
using VToolsV4.MassByZone.Models;
using VToolsV4.MassByZone.Ports;

namespace VToolsV4.MassByZone.Services
{
    public sealed class MassByZoneSettingsStore : IMassByZoneSettingsStore
    {
        private readonly string _filePath;

        public MassByZoneSettingsStore(string revitVersion)
        {
            string folder = Path.Combine(
                FolderConstants.UserAddinVersionContentFolderPath(revitVersion),
                "MassByZone"
            );

            _filePath = Path.Combine(folder, "settings.json");
        }

        public MassByZoneSettings Load()
        {
            try
            {
                if (!File.Exists(_filePath))
                {
                    return new MassByZoneSettings();
                }

                string json = File.ReadAllText(_filePath);
                return JsonSerializer.Deserialize<MassByZoneSettings>(json) ?? new MassByZoneSettings();
            }
            catch
            {
                return new MassByZoneSettings();
            }
        }

        public void Save(MassByZoneSettings settings)
        {
            Guard.ThrowIfNull(settings);

            string? directory = Path.GetDirectoryName(_filePath);
            if (!string.IsNullOrWhiteSpace(directory))
            {
                Directory.CreateDirectory(directory);
            }

            string json = JsonSerializer.Serialize(settings, new JsonSerializerOptions
            {
                WriteIndented = true
            });

            File.WriteAllText(_filePath, json);
        }
    }
}
