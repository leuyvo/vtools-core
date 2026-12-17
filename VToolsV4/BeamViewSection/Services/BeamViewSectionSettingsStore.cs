// Project: vtools-core
// Component: Section for Beam
// Purpose: Loads and saves beam section profiles in a JSON settings file.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System;
using System.IO;
using System.Text.Json;
using VToolsV4.BeamViewSection.Models;
using VToolsV4.BeamViewSection.Ports;
using VToolsV4.Core.Constants;

namespace VToolsV4.BeamViewSection.Services
{
    public sealed class BeamViewSectionSettingsStore : IBeamViewSectionSettingsStore
    {
        private readonly string _filePath;

        public BeamViewSectionSettingsStore(string revitVersion)
        {
            string folder = Path.Combine(
                FolderConstants.UserAddinVersionContentFolderPath(revitVersion),
                BeamViewSectionConstants.ToolName
            );

            _filePath = Path.Combine(folder, "settings.json");
        }

        public BeamViewSectionSettings Load()
        {
            try
            {
                if (!File.Exists(_filePath))
                {
                    return new BeamViewSectionSettings();
                }

                string json = File.ReadAllText(_filePath);
                return JsonSerializer.Deserialize<BeamViewSectionSettings>(json)
                    ?? new BeamViewSectionSettings();
            }
            catch
            {
                return new BeamViewSectionSettings();
            }
        }

        public void Save(BeamViewSectionSettings settings)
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
