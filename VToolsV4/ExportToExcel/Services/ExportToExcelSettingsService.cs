// Project: vtools-core
// Component: Export to Excel
// Purpose: Loads and saves Excel export preferences in a JSON settings file.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System;
using System.IO;
using System.Text.Json;
using VToolsV4.ExportToExcel.Models;

namespace VToolsV4.ExportToExcel.Services
{
    public sealed class ExportToExcelSettingsService : IExportToExcelSettingsService
    {
        private readonly string settingsFilePath;

        public ExportToExcelSettingsService()
        {
            string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            settingsFilePath = Path.Combine(appData, "VToolsV4", "ExportToExcel", "settings.json");
        }

        public ExportToExcelSettings Load()
        {
            try
            {
                if (!File.Exists(settingsFilePath))
                {
                    return ExportToExcelSettings.CreateDefault();
                }

                string json = File.ReadAllText(settingsFilePath);
                return JsonSerializer.Deserialize<ExportToExcelSettings>(json)
                    ?? ExportToExcelSettings.CreateDefault();
            }
            catch
            {
                return ExportToExcelSettings.CreateDefault();
            }
        }

        public void Save(ExportToExcelSettings settings)
        {
            Guard.ThrowIfNull(settings);

            string? directory = Path.GetDirectoryName(settingsFilePath);
            if (!string.IsNullOrWhiteSpace(directory))
            {
                Directory.CreateDirectory(directory);
            }

            var json = JsonSerializer.Serialize(settings, new JsonSerializerOptions
            {
                WriteIndented = true
            });
            File.WriteAllText(settingsFilePath, json);
        }
    }
}
