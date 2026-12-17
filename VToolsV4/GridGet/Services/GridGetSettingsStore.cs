// Project: vtools-core
// Component: Grid Get
// Purpose: Loads and saves grid location preferences in a JSON settings file.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System;
using System.IO;
using System.Text.Json;
using VToolsV4.Core.Constants;
using VToolsV4.GridGet.Models;
using VToolsV4.GridGet.Ports;

namespace VToolsV4.GridGet.Services
{
    public sealed class GridGetSettingsStore : IGridGetSettingsStore
    {
        private readonly string _filePath;

        public GridGetSettingsStore(string revitVersion)
        {
            string folder = Path.Combine(
                FolderConstants.UserAddinVersionContentFolderPath(revitVersion),
                GridGetConstants.ToolName
            );

            _filePath = Path.Combine(folder, "settings.json");
        }

        public GridGetSettings Load()
        {
            try
            {
                if (!File.Exists(_filePath))
                {
                    return new GridGetSettings();
                }

                string json = File.ReadAllText(_filePath);
                return JsonSerializer.Deserialize<GridGetSettings>(json) ?? new GridGetSettings();
            }
            catch
            {
                return new GridGetSettings();
            }
        }

        public void Save(GridGetSettings settings)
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
