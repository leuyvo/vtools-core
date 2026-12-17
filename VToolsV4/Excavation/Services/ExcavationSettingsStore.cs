// Project: vtools-core
// Component: Excavation
// Purpose: Loads and saves excavation and backfill preferences in a JSON settings file.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System;
using System.IO;
using System.Text.Json;
using VToolsV4.Core.Constants;
using VToolsV4.Excavation.Models;
using VToolsV4.Excavation.Ports;

namespace VToolsV4.Excavation.Services
{
    public sealed class ExcavationSettingsStore : IExcavationSettingsStore
    {
        private readonly string _filePath;

        public ExcavationSettingsStore(string revitVersion)
        {
            string folder = Path.Combine(
                FolderConstants.UserAddinVersionContentFolderPath(revitVersion),
                ExcavationConstants.ToolName
            );

            _filePath = Path.Combine(folder, "settings.json");
        }

        public ExcavationSettings Load()
        {
            try
            {
                if (!File.Exists(_filePath))
                {
                    return new ExcavationSettings();
                }

                string json = File.ReadAllText(_filePath);
                return JsonSerializer.Deserialize<ExcavationSettings>(json) ?? new ExcavationSettings();
            }
            catch
            {
                return new ExcavationSettings();
            }
        }

        public void Save(ExcavationSettings settings)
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
