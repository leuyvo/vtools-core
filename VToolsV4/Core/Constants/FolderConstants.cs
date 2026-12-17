// Project: vtools-core
// Component: Add-in file system
// Purpose: Resolves version-specific add-in and content directories.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System;
using System.IO;

namespace VToolsV4.Core.Constants
{
    public static class FolderConstants
    {
        public const string AddinFolderName = "VTools Core";
        /// <summary>
        /// C:\ProgramData\Autodesk\Revit\Addins
        /// </summary>
        public static string AddinFolderPath => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
            "Autodesk",
            "Revit",
            "Addins"
        );
        /// <summary>
        /// C:\ProgramData\Autodesk\Revit\Addins\{version}
        /// </summary>
        public static string AddinVersionFolderPath(string version) => Path.Combine(AddinFolderPath, version);

        /// <summary>
        /// C:\Users\{user}\AppData\Roaming\Autodesk\Revit\Addins
        /// </summary>
        public static string UserAddinFolderPath => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), 
            "Autodesk",
            "Revit",
            "Addins"
        );

        /// <summary>
        /// C:\Users\{user}\AppData\Roaming\Autodesk\Revit\Addins\{version}
        /// </summary>
        public static string UserAddinVersionFolderPath(string version) => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "Autodesk",
            "Revit",
            "Addins",
            version
        );

        /// <summary>
        /// C:\Users\{user}\AppData\Roaming\Autodesk\Revit\Addins\{version}\{AddinFolderName}\Content
        /// </summary>
        public static string UserAddinVersionContentFolderPath(string version) => Path.Combine(
            UserAddinVersionFolderPath(version),
            AddinFolderName,
            "Content"
        );
    }
}
