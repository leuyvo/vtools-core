// Project: vtools-core
// Component: Logging
// Purpose: Records report messages and exposes log information to the UI.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows.Input;
using VToolsV4.Core.ViewModels;
using static VToolsV4.Core.LocalizationManager;

namespace VToolsV4.Core.Logging
{
    public sealed class ReportLogViewModel : ViewModelBase
    {
        private const int MaxLineCount = 300;

        private readonly ILogManager logManager;
        private readonly string feature;

        public ReportLogViewModel(ILogManager logManager, string feature)
        {
            this.logManager = logManager ?? throw new ArgumentNullException(nameof(logManager));
            this.feature = string.IsNullOrWhiteSpace(feature) ? LogFeatures.App : feature;

            Lines = [];
            RefreshCommand = new RelayCommand(_ => Refresh());
            OpenLogFileCommand = new RelayCommand(_ => OpenLogFile());
            OpenLogFolderCommand = new RelayCommand(_ => OpenLogFolder());

            Refresh();
        }

        public ObservableCollection<string> Lines { get; }
        public ICommand RefreshCommand { get; }
        public ICommand OpenLogFileCommand { get; }
        public ICommand OpenLogFolderCommand { get; }

        public void Info(string message)
        {
            logManager.Info(feature, message);
            AddDisplayLine(LogLevel.Info, message);
        }

        public void Error(string message, Exception? exception = null)
        {
            logManager.Error(feature, message, exception);
            AddDisplayLine(LogLevel.Error, message);
        }

        public void Refresh()
        {
            RunOnUiThread(() =>
            {
                Lines.Clear();
                foreach (string line in logManager.ReadRecent(feature, MaxLineCount).Reverse())
                {
                    Lines.Add(line);
                }
            });
        }

        private void OpenLogFile()
        {
            try
            {
                string filePath = logManager.GetCurrentLogFilePath(feature);
                string? directory = Path.GetDirectoryName(filePath);
                if (!string.IsNullOrWhiteSpace(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                using (File.Open(filePath, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.ReadWrite | FileShare.Delete))
                {
                }

                Process.Start(new ProcessStartInfo(filePath)
                {
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                Error(Translate("Core_CannotOpenLog"), ex);
            }
        }

        private void OpenLogFolder()
        {
            try
            {
                string folderPath = logManager.GetFeatureLogFolderPath(feature);
                Directory.CreateDirectory(folderPath);
                Process.Start(new ProcessStartInfo(folderPath)
                {
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                Error(Translate("Core_CannotOpenLogFolder"), ex);
            }
        }

        private void AddDisplayLine(LogLevel level, string message)
        {
            string line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} [{TranslateReportLabel(level.ToString()).ToUpper(LocalizationManager.Instance.CurrentCulture)}] [{feature}] {NormalizeMessage(message)}";
            RunOnUiThread(() =>
            {
                Lines.Insert(0, line);
                while (Lines.Count > MaxLineCount)
                {
                    Lines.RemoveAt(Lines.Count - 1);
                }
            });
        }

        private static void RunOnUiThread(Action action)
        {
            System.Windows.Application? app = System.Windows.Application.Current;
            if (app?.Dispatcher is null || app.Dispatcher.CheckAccess())
            {
                action();
                return;
            }

            app.Dispatcher.Invoke(action);
        }

        private static string NormalizeMessage(string message)
        {
            return string.IsNullOrWhiteSpace(message)
                ? Translate("Core_EmptyLogMessage")
                : message.Replace("\r", " ").Replace("\n", " ").Trim();
        }
    }
}
