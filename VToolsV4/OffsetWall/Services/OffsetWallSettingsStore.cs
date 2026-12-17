// Project: vtools-core
// Component: Offset Wall
// Purpose: Loads and saves wall offset preferences in a JSON settings file.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System;
using System.IO;
using System.Text.Json;
using VToolsV4.Core.Constants;
using VToolsV4.OffsetWall.Models;
using VToolsV4.OffsetWall.Ports;

namespace VToolsV4.OffsetWall.Services
{
    public sealed class OffsetWallSettingsStore : IOffsetWallSettingsStore
    {
        private readonly string _filePath;

        public OffsetWallSettingsStore(string revitVersion)
        {
            string folder = Path.Combine(
                FolderConstants.UserAddinVersionContentFolderPath(revitVersion),
                OffsetWallConstants.ToolName
            );

            _filePath = Path.Combine(folder, "settings.json");
        }

        public OffsetWallSettings Load()
        {
            try
            {
                if (!File.Exists(_filePath))
                {
                    return new OffsetWallSettings();
                }

                string json = File.ReadAllText(_filePath);
                OffsetWallSettings settings = JsonSerializer.Deserialize<OffsetWallSettings>(json) ?? new OffsetWallSettings();
                if (!HasSettingsVersion(json) || settings.SettingsVersion < OffsetWallSettings.CurrentSettingsVersion)
                {
                    return new OffsetWallSettings();
                }

                return Normalize(settings);
            }
            catch
            {
                return new OffsetWallSettings();
            }
        }

        public void Save(OffsetWallSettings settings)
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

        private static OffsetWallSettings Normalize(OffsetWallSettings settings)
        {
            settings.SettingsVersion = OffsetWallSettings.CurrentSettingsVersion;

            if (!Enum.IsDefined(typeof(OffsetWallCalculationMode), settings.CalculationMode))
            {
                settings.CalculationMode = OffsetWallCalculationMode.Smart;
            }

            if (!Enum.IsDefined(typeof(OffsetWallApplyMode), settings.ApplyMode))
            {
                settings.ApplyMode = OffsetWallApplyMode.SetExact;
            }

            return settings;
        }

        private static bool HasSettingsVersion(string json)
        {
            try
            {
                using JsonDocument document = JsonDocument.Parse(json);
                return document.RootElement.TryGetProperty(nameof(OffsetWallSettings.SettingsVersion), out _);
            }
            catch
            {
                return false;
            }
        }
    }
}
