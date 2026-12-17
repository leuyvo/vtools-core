// Project: vtools-core
// Component: Localization
// Purpose: Manages the active English or Vietnamese culture and resolves localized strings.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System;
using System.ComponentModel;
using System.Globalization;
using System.Resources;
using System.Threading;
using VToolsV4.Resources;

namespace VToolsV4.Core
{
    /// <summary>
    /// Manages localization for the application.
    /// Supports switching between English and Vietnamese languages at runtime.
    /// </summary>
    public sealed class LocalizationManager : INotifyPropertyChanged
    {
        private static readonly Lazy<LocalizationManager> _instance = new(() => new LocalizationManager());
        private readonly ResourceManager _resourceManager;
        private CultureInfo _currentCulture;

        public event PropertyChangedEventHandler? PropertyChanged;

        private LocalizationManager()
        {
            _resourceManager = Strings.ResourceManager;
            _currentCulture = CultureInfo.CurrentUICulture;
        }

        /// <summary>
        /// Gets the singleton instance of the LocalizationManager.
        /// </summary>
        public static LocalizationManager Instance => _instance.Value;

        /// <summary>
        /// Gets or sets the current culture for localization.
        /// </summary>
        public CultureInfo CurrentCulture
        {
            get => _currentCulture;
            set
            {
                if (_currentCulture != value)
                {
                    _currentCulture = value;
                    Thread.CurrentThread.CurrentUICulture = value;
                    Thread.CurrentThread.CurrentCulture = value;
                    // Set default culture for new threads
                    CultureInfo.DefaultThreadCurrentUICulture = value;
                    CultureInfo.DefaultThreadCurrentCulture = value;
                    OnPropertyChanged(nameof(CurrentCulture));
                    OnPropertyChanged(string.Empty); // Notify all properties changed
                }
            }
        }

        /// <summary>
        /// Gets a localized string by key.
        /// </summary>
        /// <param name="key">The resource key.</param>
        /// <returns>The localized string, or the key if not found.</returns>
        public string this[string key]
        {
            get
            {
                try
                {
                    return _resourceManager.GetString(key, _currentCulture) ?? key;
                }
                catch
                {
                    return key;
                }
            }
        }

        internal static string TranslateReportLabel(string label)
        {
            if (!Instance.IsVietnamese)
                return label;

            string? key = label.ToUpperInvariant() switch
            {
                "SUCCESS" => "ReportLabel_Success",
                "FAIL" => "ReportLabel_Fail",
                "ERROR" => "ReportLabel_Error",
                "WARNING" => "ReportLabel_Warning",
                "MISSING" => "ReportLabel_Missing",
                "SKIPPED" => "ReportLabel_Skipped",
                "REVIEW" => "ReportLabel_Review",
                "TOOL" => "ReportLabel_Tool",
                "SYSTEM" => "ReportLabel_System",
                "INFO" => "ReportLabel_Info",
                _ => null
            };

            return key is null ? label : Translate(key);
        }

        internal static string Translate(string key, params object?[] args)
        {
            return args.Length == 0 ? Instance[key] : Instance.GetString(key, args);
        }

        /// <summary>
        /// Gets a localized string by key, or returns the key when no resource exists.
        /// </summary>
        public string GetString(string key)
        {
            return this[key];
        }

        /// <summary>
        /// Gets a formatted localized string.
        /// </summary>
        /// <param name="key">The resource key.</param>
        /// <param name="args">Format arguments.</param>
        /// <returns>The formatted localized string.</returns>
        public string GetString(string key, params object?[] args)
        {
            var format = this[key];
            return string.Format(_currentCulture, format, args);
        }

        /// <summary>
        /// Sets the current language to English.
        /// </summary>
        public void SetEnglish()
        {
            CurrentCulture = new CultureInfo("en-US");
        }

        /// <summary>
        /// Sets the current language to Vietnamese.
        /// </summary>
        public void SetVietnamese()
        {
            CurrentCulture = new CultureInfo("vi-VN");
        }

        /// <summary>
        /// Gets whether the current language is English.
        /// </summary>
        public bool IsEnglish => _currentCulture.TwoLetterISOLanguageName == "en";

        /// <summary>
        /// Gets whether the current language is Vietnamese.
        /// </summary>
        public bool IsVietnamese => _currentCulture.TwoLetterISOLanguageName == "vi";

        private void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
