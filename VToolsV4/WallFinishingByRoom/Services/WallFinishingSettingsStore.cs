// Project: vtools-core
// Component: Wall Finishing By Room
// Purpose: Loads and saves room finish wall preferences in a JSON settings file.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System;
using System.IO;
using System.Text.Json;
using VToolsV4.Core.Constants;
using VToolsV4.WallFinishingByRoom.Models;
using VToolsV4.WallFinishingByRoom.Ports;

namespace VToolsV4.WallFinishingByRoom.Services
{
    public sealed class WallFinishingSettingsStore : IWallFinishingSettingsStore
    {
        private readonly string _filePath;

        public WallFinishingSettingsStore(string revitVersion)
        {
            string folder = Path.Combine(
                FolderConstants.UserAddinVersionContentFolderPath(revitVersion),
                WallFinishingConstants.ToolName
            );

            _filePath = Path.Combine(folder, "settings.json");
        }

        public WallFinishingSettings Load()
        {
            try
            {
                if (!File.Exists(_filePath))
                {
                    return new WallFinishingSettings();
                }

                string json = File.ReadAllText(_filePath);
                return JsonSerializer.Deserialize<WallFinishingSettings>(json) ?? new WallFinishingSettings();
            }
            catch
            {
                return new WallFinishingSettings();
            }
        }

        public void Save(WallFinishingSettings settings)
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
