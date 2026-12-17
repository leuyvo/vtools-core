// Project: vtools-core
// Component: Logging
// Purpose: Defines the interface for feature logging and log path lookup.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System;
using System.Collections.Generic;

namespace VToolsV4.Core.Logging
{
    public interface ILogManager
    {
        void Info(string feature, string message);
        void Error(string feature, string message, Exception? exception = null);
        IReadOnlyList<string> ReadRecent(string feature, int maxLines = 300);
        string GetCurrentLogFilePath(string feature);
        string GetFeatureLogFolderPath(string feature);
    }
}
