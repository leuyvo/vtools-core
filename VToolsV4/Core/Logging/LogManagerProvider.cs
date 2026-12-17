// Project: vtools-core
// Component: Logging
// Purpose: Provides a log manager for each Revit version.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using VToolsV4.Core.Constants;

namespace VToolsV4.Core.Logging
{
    public static class LogManagerProvider
    {
        private static readonly object Sync = new();
        private static string? currentVersion;
        private static ILogManager? current;

        public static ILogManager Current => GetForVersion(currentVersion);

        public static ILogManager GetForVersion(string? version)
        {
            string normalizedVersion = version is null || string.IsNullOrWhiteSpace(version)
                ? "Unknown"
                : version.Trim();

            lock (Sync)
            {
                if (current is null || currentVersion != normalizedVersion)
                {
                    currentVersion = normalizedVersion;
                    current = new FileLogManager(
                        FolderConstants.UserAddinVersionContentFolderPath(normalizedVersion)
                    );
                }

                return current;
            }
        }
    }
}
