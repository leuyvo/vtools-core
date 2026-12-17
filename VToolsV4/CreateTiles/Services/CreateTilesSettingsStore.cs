// Project: vtools-core
// Component: Create Tiles
// Purpose: Loads and saves tile placement preferences in a JSON settings file.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System;
using System.IO;
using System.Text.Json;
using VToolsV4.Core.Constants;
using VToolsV4.CreateTiles.Models;
using VToolsV4.CreateTiles.Ports;

namespace VToolsV4.CreateTiles.Services
{
    public sealed class CreateTilesSettingsStore : ICreateTilesSettingsStore
    {
        private readonly string _filePath;

        public CreateTilesSettingsStore(string revitVersion)
        {
            string folder = Path.Combine(
                FolderConstants.UserAddinVersionContentFolderPath(revitVersion),
                CreateTilesConstants.ToolName
            );

            _filePath = Path.Combine(folder, "settings.json");
        }

        public TileSettings Load()
        {
            try
            {
                if (!File.Exists(_filePath))
                {
                    return new TileSettings();
                }

                string json = File.ReadAllText(_filePath);
                return JsonSerializer.Deserialize<TileSettings>(json) ?? new TileSettings();
            }
            catch
            {
                return new TileSettings();
            }
        }

        public void Save(TileSettings settings)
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
