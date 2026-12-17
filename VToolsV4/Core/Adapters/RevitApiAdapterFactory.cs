// Project: vtools-core
// Component: Revit API compatibility
// Purpose: Chooses the API adapter for the running Revit version.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System;

namespace VToolsV4.Core.Adapters
{
    /// <summary>
    /// Factory for creating the appropriate Revit API adapter based on the Revit version
    /// </summary>
    public static class RevitApiAdapterFactory
    {
        /// <summary>
        /// Creates an adapter instance for the current Revit version
        /// </summary>
        /// <param name="application">The Revit application</param>
        /// <returns>An adapter instance for the current Revit version</returns>
        public static IRevitApiAdapter CreateAdapter(Autodesk.Revit.ApplicationServices.Application application)
        {
            Guard.ThrowIfNull(application);

            var versionNumber = application.VersionNumber;

            return CreateAdapter(versionNumber);
        }

        /// <summary>
        /// Creates an adapter instance for a specific Revit version
        /// </summary>
        /// <param name="versionNumber">The Revit version number (e.g., "2022", "2023", "2024", "2025", "2026", "2027")</param>
        /// <returns>An adapter instance for the specified version</returns>
        /// <exception cref="NotSupportedException">Thrown when the Revit version is not supported</exception>
        public static IRevitApiAdapter CreateAdapter(string versionNumber)
        {
            if (string.IsNullOrEmpty(versionNumber))
                throw new ArgumentException("Version number cannot be null or empty", nameof(versionNumber));

            return versionNumber switch
            {
                "2022" => new RevitApiAdapter2022(),
                "2023" => new RevitApiAdapter2023(),
                "2024" => new RevitApiAdapter2024(),
                "2025" => new RevitApiAdapter2025(),
                "2026" => new RevitApiAdapter2026(),
                "2027" => new RevitApiAdapter2027(),
                _ => throw new NotSupportedException(
                                        $"Revit version {versionNumber} is not supported. " +
                                        $"Supported versions are: 2022, 2023, 2024, 2025, 2026, 2027"),
            };
        }

        /// <summary>
        /// Gets the Revit version number from the application
        /// </summary>
        /// <param name="application">The Revit application</param>
        /// <returns>The version number as a string</returns>
        public static string GetRevitVersion(Autodesk.Revit.ApplicationServices.Application application)
        {
            if (application == null)
                return "Unknown";

            return application.VersionNumber;
        }
    }
}
