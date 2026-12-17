// Project: vtools-core
// Component: Catch Changes
// Purpose: Reads and writes snapshots as plain or compressed JSON.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using VToolsV4.CatchChanges.Models;
using VToolsV4.CatchChanges.Ports;
using VToolsV4.Core.Constants;
using static VToolsV4.Core.LocalizationManager;

namespace VToolsV4.CatchChanges.Services
{
    public sealed class CatchChangesSnapshotStore : ICatchChangesSnapshotStore
    {
        private const string ToolFolderName = "CatchChanges";
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            WriteIndented = true,
            PropertyNameCaseInsensitive = true
        };

        public string BuildDefaultSnapshotPath(string revitVersion, string snapshotName)
        {
            string folder = Path.Combine(
                FolderConstants.UserAddinVersionContentFolderPath(revitVersion),
                ToolFolderName
            );

            Directory.CreateDirectory(folder);
            string safeName = SanitizeFileName(snapshotName);
            return Path.Combine(folder, $"{safeName}.luvcc.gz");
        }

        public async Task SaveAsync(SnapshotFile snapshot, string filePath)
        {
            Guard.ThrowIfNull(snapshot);
            Guard.ThrowIfNullOrWhiteSpace(filePath);

            string? folder = Path.GetDirectoryName(filePath);
            if (!string.IsNullOrWhiteSpace(folder))
            {
                Directory.CreateDirectory(folder);
            }

            if (filePath.EndsWith(".gz", StringComparison.OrdinalIgnoreCase))
            {
                using FileStream fileStream = File.Create(filePath);
                using GZipStream gzipStream = new(fileStream, CompressionLevel.Optimal);
                await JsonSerializer.SerializeAsync(gzipStream, snapshot, JsonOptions);
                return;
            }

            using FileStream stream = File.Create(filePath);
            await JsonSerializer.SerializeAsync(stream, snapshot, JsonOptions);
        }

        public async Task<SnapshotFile> LoadAsync(string filePath)
        {
            Guard.ThrowIfNullOrWhiteSpace(filePath);

            if (!File.Exists(filePath))
            {
                throw new FileNotFoundException(Translate("CatchChanges_FileMissing"), filePath);
            }

            SnapshotFile? snapshot;
            if (filePath.EndsWith(".gz", StringComparison.OrdinalIgnoreCase))
            {
                using FileStream fileStream = File.OpenRead(filePath);
                using GZipStream gzipStream = new(fileStream, CompressionMode.Decompress);
                snapshot = await JsonSerializer.DeserializeAsync<SnapshotFile>(gzipStream, JsonOptions);
            }
            else
            {
                using FileStream stream = File.OpenRead(filePath);
                snapshot = await JsonSerializer.DeserializeAsync<SnapshotFile>(stream, JsonOptions);
            }

            if (snapshot is null)
            {
                throw new InvalidDataException(Translate("CatchChanges_FileInvalid"));
            }

            snapshot.Elements ??= [];
            return snapshot;
        }

        private static string SanitizeFileName(string value)
        {
            string trimmed = string.IsNullOrWhiteSpace(value)
                ? $"LUV_CatchChanges_{DateTime.Now:yyyyMMdd-HHmmss}"
                : value.Trim();

            char[] invalid = Path.GetInvalidFileNameChars();
            string safe = new(trimmed.Select(c => invalid.Contains(c) ? '_' : c).ToArray());
            return string.IsNullOrWhiteSpace(safe)
                ? $"LUV_CatchChanges_{DateTime.Now:yyyyMMdd-HHmmss}"
                : safe;
        }
    }
}
