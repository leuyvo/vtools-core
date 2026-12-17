// Project: vtools-core
// Component: Logging
// Purpose: Writes feature logs to disk and resolves their current file locations.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;

namespace VToolsV4.Core.Logging
{
    public sealed class FileLogManager : ILogManager
    {
        private static readonly object Sync = new();
        private static readonly UTF8Encoding Utf8NoBom = new(false);

        private readonly string contentRootPath;

        public FileLogManager(string contentRootPath)
        {
            this.contentRootPath = string.IsNullOrWhiteSpace(contentRootPath)
                ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "VToolsV4", "Content")
                : contentRootPath;
        }

        public void Info(string feature, string message)
        {
            Write(LogLevel.Info, feature, message, null);
        }

        public void Error(string feature, string message, Exception? exception = null)
        {
            Write(LogLevel.Error, feature, message, exception);
        }

        public IReadOnlyList<string> ReadRecent(string feature, int maxLines = 300)
        {
            try
            {
                if (maxLines <= 0)
                {
                    return [];
                }

                string filePath = GetCurrentLogFilePath(feature);
                if (!File.Exists(filePath))
                {
                    return [];
                }

                lock (Sync)
                {
                    Queue<string> recentLines = new(maxLines);
                    using FileStream stream = new(
                        filePath,
                        FileMode.Open,
                        FileAccess.Read,
                        FileShare.ReadWrite | FileShare.Delete
                    );
                    using StreamReader reader = new(stream, Utf8NoBom, detectEncodingFromByteOrderMarks: true);

                    while (reader.ReadLine() is { } line)
                    {
                        if (recentLines.Count == maxLines)
                        {
                            recentLines.Dequeue();
                        }

                        recentLines.Enqueue(line);
                    }

                    return recentLines.ToList();
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Failed to read log file for {feature}: {ex}");
                return [];
            }
        }

        public string GetCurrentLogFilePath(string feature)
        {
            string safeFeature = GetSafeFeatureName(feature);
            return Path.Combine(
                GetFeatureLogFolderPath(safeFeature),
                $"{safeFeature}_{DateTime.Now:yyyyMMdd}.txt"
            );
        }

        public string GetFeatureLogFolderPath(string feature)
        {
            return Path.Combine(contentRootPath, "Logs", GetSafeFeatureName(feature));
        }

        private void Write(LogLevel level, string feature, string message, Exception? exception)
        {
            try
            {
                string safeFeature = GetSafeFeatureName(feature);
                string folderPath = GetFeatureLogFolderPath(safeFeature);
                string filePath = GetCurrentLogFilePath(safeFeature);
                string text = BuildLogText(level, safeFeature, message, exception);

                lock (Sync)
                {
                    Directory.CreateDirectory(folderPath);
                    using FileStream stream = new(
                        filePath,
                        FileMode.Append,
                        FileAccess.Write,
                        FileShare.ReadWrite | FileShare.Delete
                    );
                    using StreamWriter writer = new(stream, Utf8NoBom);
                    writer.Write(text);
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Failed to write log file for {feature}: {ex}");
            }
        }

        private static string BuildLogText(LogLevel level, string feature, string message, Exception? exception)
        {
            StringBuilder builder = new();
            string timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff");
            builder.AppendLine($"{timestamp} [{level.ToString().ToUpperInvariant()}] [{feature}] {NormalizeMessage(message)}");

            if (exception is not null)
            {
                AppendException(builder, exception, 0);
            }

            return builder.ToString();
        }

        private static void AppendException(StringBuilder builder, Exception exception, int depth)
        {
            string label = depth == 0 ? "Exception" : $"Inner exception {depth}";
            builder.AppendLine($"{label}: {exception.GetType().FullName}: {exception.Message}");
            if (!string.IsNullOrWhiteSpace(exception.StackTrace))
            {
                builder.AppendLine(exception.StackTrace);
            }

            if (exception.InnerException is not null)
            {
                AppendException(builder, exception.InnerException, depth + 1);
            }
        }

        private static string NormalizeMessage(string message)
        {
            return string.IsNullOrWhiteSpace(message)
                ? "(empty message)"
                : message.Replace("\r", " ").Replace("\n", " ").Trim();
        }

        private static string GetSafeFeatureName(string feature)
        {
            string name = string.IsNullOrWhiteSpace(feature) ? LogFeatures.App : feature.Trim();
            foreach (char invalidChar in Path.GetInvalidFileNameChars())
            {
                name = name.Replace(invalidChar, '_');
            }

            return name;
        }
    }
}
