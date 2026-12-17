// Project: vtools-core
// Component: Catch Changes
// Purpose: Coordinates model snapshot capture, comparison, and change reporting in the tool window.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using Microsoft.Win32;
using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using VToolsV4.CatchChanges.Models;
using VToolsV4.CatchChanges.Ports;
using VToolsV4.Core.ViewModels;
using static VToolsV4.Core.LocalizationManager;

namespace VToolsV4.CatchChanges.ViewModels
{
    public sealed class CatchChangesViewModel : ViewModelBase
    {
        private readonly ICatchChangesGateway _gateway;
        private readonly ICatchChangesSnapshotStore _snapshotStore;
        private readonly ICatchChangesReportExporter _reportExporter;

        private string _snapshotName;
        private string _snapshotSaveFilePath;
        private string _baselineFilePath = string.Empty;
        private string _statusMessage = Translate("CatchChanges_InitialStatus");
        private bool _createColoredView = true;
        private bool _isBusy;
        private int _capturedElementCount;
        private int _oldElementCount;
        private int _currentElementCount;
        private int _newElementCount;
        private int _deletedElementCount;
        private int _sizeChangedCount;
        private int _locationChangedCount;
        private int _parameterChangedCount;
        private ReportElementItem? _selectedReportElement;

        public CatchChangesViewModel(
            ICatchChangesGateway gateway,
            ICatchChangesSnapshotStore snapshotStore,
            ICatchChangesReportExporter reportExporter
        )
        {
            _gateway = gateway ?? throw new ArgumentNullException(nameof(gateway));
            _snapshotStore = snapshotStore ?? throw new ArgumentNullException(nameof(snapshotStore));
            _reportExporter = reportExporter ?? throw new ArgumentNullException(nameof(reportExporter));

            _snapshotName = _gateway.GetDefaultSnapshotName();
            _snapshotSaveFilePath = _snapshotStore.BuildDefaultSnapshotPath(_gateway.GetRevitVersion(), _snapshotName);

            ReportElements = [];
            LogLines = [];

            BrowseSnapshotPathCommand = new RelayCommand(_ => BrowseSnapshotSavePath(), _ => !_isBusy);
            CaptureSnapshotCommand = new RelayCommand(async _ => await CaptureSnapshotAsync(), _ => CanUseDocument());
            BrowseBaselineCommand = new RelayCommand(_ => BrowseBaselinePath(), _ => !_isBusy);
            CompareCommand = new RelayCommand(async _ => await CompareAsync(), _ => CanCompare());
            ExportReportCommand = new RelayCommand(async _ => await ExportReportAsync(), _ => CanExportReport());
            ShowSelectedElementCommand = new RelayCommand(async _ => await ShowSelectedElementAsync(), _ => CanShowSelectedElement());
            ZoomToDeletedElementCommand = new RelayCommand(async _ => await ZoomToDeletedElementAsync(), _ => CanZoomToDeletedElement());
            ClearReportCommand = new RelayCommand(_ => ClearReport(), _ => ReportElements.Count > 0 && !_isBusy);
            CloseCommand = new RelayCommand(parameter =>
            {
                if (parameter is Window window)
                {
                    window.Close();
                }
            });
        }

        public ObservableCollection<ReportElementItem> ReportElements { get; }
        public ObservableCollection<string> LogLines { get; }

        public string SnapshotName
        {
            get => _snapshotName;
            set => SetProperty(ref _snapshotName, value ?? string.Empty);
        }

        public string SnapshotSaveFilePath
        {
            get => _snapshotSaveFilePath;
            set
            {
                if (SetProperty(ref _snapshotSaveFilePath, value ?? string.Empty))
                {
                    CommandManager.InvalidateRequerySuggested();
                }
            }
        }

        public string BaselineFilePath
        {
            get => _baselineFilePath;
            set
            {
                if (SetProperty(ref _baselineFilePath, value ?? string.Empty))
                {
                    CommandManager.InvalidateRequerySuggested();
                }
            }
        }

        public bool CreateColoredView
        {
            get => _createColoredView;
            set => SetProperty(ref _createColoredView, value);
        }

        public bool IsBusy
        {
            get => _isBusy;
            private set
            {
                if (SetProperty(ref _isBusy, value))
                {
                    CommandManager.InvalidateRequerySuggested();
                }
            }
        }

        public string StatusMessage
        {
            get => _statusMessage;
            private set => SetProperty(ref _statusMessage, value);
        }

        public int CapturedElementCount
        {
            get => _capturedElementCount;
            private set => SetProperty(ref _capturedElementCount, value);
        }

        public int OldElementCount
        {
            get => _oldElementCount;
            private set => SetProperty(ref _oldElementCount, value);
        }

        public int CurrentElementCount
        {
            get => _currentElementCount;
            private set => SetProperty(ref _currentElementCount, value);
        }

        public int NewElementCount
        {
            get => _newElementCount;
            private set => SetProperty(ref _newElementCount, value);
        }

        public int DeletedElementCount
        {
            get => _deletedElementCount;
            private set => SetProperty(ref _deletedElementCount, value);
        }

        public int SizeChangedCount
        {
            get => _sizeChangedCount;
            private set => SetProperty(ref _sizeChangedCount, value);
        }

        public int LocationChangedCount
        {
            get => _locationChangedCount;
            private set => SetProperty(ref _locationChangedCount, value);
        }

        public int ParameterChangedCount
        {
            get => _parameterChangedCount;
            private set => SetProperty(ref _parameterChangedCount, value);
        }

        public int ReportCount => ReportElements.Count;

        public ReportElementItem? SelectedReportElement
        {
            get => _selectedReportElement;
            set
            {
                if (SetProperty(ref _selectedReportElement, value))
                {
                    CommandManager.InvalidateRequerySuggested();
                }
            }
        }

        public ICommand BrowseSnapshotPathCommand { get; }
        public ICommand CaptureSnapshotCommand { get; }
        public ICommand BrowseBaselineCommand { get; }
        public ICommand CompareCommand { get; }
        public ICommand ExportReportCommand { get; }
        public ICommand ShowSelectedElementCommand { get; }
        public ICommand ZoomToDeletedElementCommand { get; }
        public ICommand ClearReportCommand { get; }
        public ICommand CloseCommand { get; }

        private async Task CaptureSnapshotAsync()
        {
            await RunBusyAsync(async () =>
            {
                if (string.IsNullOrWhiteSpace(SnapshotSaveFilePath))
                {
                    SnapshotSaveFilePath = _snapshotStore.BuildDefaultSnapshotPath(_gateway.GetRevitVersion(), SnapshotName);
                }

                AppendLog(Translate("CatchChanges_CaptureStarting"));
                var progress = new Progress<string>(AppendLog);
                var result = await _gateway.CaptureSnapshotAsync(SnapshotName, progress);
                if (!result.IsSuccess)
                {
                    throw new InvalidOperationException(result.ErrorMessage ?? result.Exception?.Message ?? Translate("CatchChanges_CaptureFailed"));
                }

                await _snapshotStore.SaveAsync(result.Result.Snapshot, SnapshotSaveFilePath);
                CapturedElementCount = result.Result.CapturedElementCount;
                StatusMessage = Translate("CatchChanges_SnapshotSaved", CapturedElementCount);
                AppendLog(Translate("CatchChanges_SnapshotPath", StatusMessage, SnapshotSaveFilePath));
            });
        }

        private async Task CompareAsync()
        {
            await RunBusyAsync(async () =>
            {
                AppendLog(Translate("CatchChanges_LoadingBaseline"));
                SnapshotFile baseline = await _snapshotStore.LoadAsync(BaselineFilePath);

                AppendLog(Translate("CatchChanges_CompareStarting"));
                var progress = new Progress<string>(AppendLog);
                var result = await _gateway.CompareSnapshotAsync(baseline, CreateColoredView, progress);
                if (!result.IsSuccess)
                {
                    throw new InvalidOperationException(result.ErrorMessage ?? result.Exception?.Message ?? Translate("CatchChanges_CompareFailed"));
                }

                ApplyComparisonResult(result.Result);
                string viewSuffix = string.IsNullOrWhiteSpace(result.Result.CreatedViewName)
                    ? string.Empty
                    : Translate("CatchChanges_ViewCreated", result.Result.CreatedViewName);
                StatusMessage = Translate("CatchChanges_Compared", ReportElements.Count, viewSuffix);
                AppendLog(StatusMessage);
            });
        }

        private async Task ExportReportAsync()
        {
            string? filePath = BrowseReportSavePath();
            if (filePath is null || string.IsNullOrWhiteSpace(filePath))
            {
                return;
            }

            await RunBusyAsync(async () =>
            {
                await _reportExporter.ExportAsync(ReportElements.ToList(), filePath);
                StatusMessage = Translate("Common_ReportExported", filePath);
                AppendLog(StatusMessage);
                OfferOpenFile(filePath);
            });
        }

        private async Task ShowSelectedElementAsync()
        {
            if (SelectedReportElement is null)
            {
                return;
            }

            await _gateway.ShowElementsAsync([SelectedReportElement.ElementId]);
        }

        private async Task ZoomToDeletedElementAsync()
        {
            if (SelectedReportElement?.BoundingBoxMinPoint is null
                || SelectedReportElement.BoundingBoxMaxPoint is null)
            {
                return;
            }

            await _gateway.ZoomToBoxAsync(
                SelectedReportElement.BoundingBoxMinPoint,
                SelectedReportElement.BoundingBoxMaxPoint
            );
        }

        private void ApplyComparisonResult(SnapshotComparisonResult result)
        {
            ReportElements.Clear();
            foreach (ReportElementItem item in result.ReportElements)
            {
                ReportElements.Add(item);
            }

            OldElementCount = result.TotalOldElements;
            CurrentElementCount = result.TotalCurrentElements;
            NewElementCount = result.NewElements.Count;
            DeletedElementCount = result.DeletedElements.Count;
            SizeChangedCount = result.SizeChangedCount;
            LocationChangedCount = result.LocationChangedCount;
            ParameterChangedCount = result.ParameterChangedCount;
            SelectedReportElement = ReportElements.FirstOrDefault();
            OnPropertyChanged(nameof(ReportCount));
            CommandManager.InvalidateRequerySuggested();
        }

        private void ClearReport()
        {
            ReportElements.Clear();
            SelectedReportElement = null;
            OldElementCount = 0;
            CurrentElementCount = 0;
            NewElementCount = 0;
            DeletedElementCount = 0;
            SizeChangedCount = 0;
            LocationChangedCount = 0;
            ParameterChangedCount = 0;
            StatusMessage = Translate("CatchChanges_ReportCleared");
            AppendLog(StatusMessage);
            OnPropertyChanged(nameof(ReportCount));
            CommandManager.InvalidateRequerySuggested();
        }

        private void BrowseSnapshotSavePath()
        {
            SaveFileDialog dialog = new()
            {
                Filter = Translate("CatchChanges_SaveSnapshotFilter"),
                Title = Translate("CatchChanges_SaveSnapshot"),
                RestoreDirectory = true,
                FileName = $"{SanitizeFileName(SnapshotName)}.luvcc.gz"
            };

            if (dialog.ShowDialog() == true)
            {
                SnapshotSaveFilePath = dialog.FileName;
            }
        }

        private void BrowseBaselinePath()
        {
            OpenFileDialog dialog = new()
            {
                Filter = Translate("CatchChanges_OpenSnapshotFilter"),
                Title = Translate("CatchChanges_OpenSnapshot"),
                RestoreDirectory = true,
                Multiselect = false,
                CheckFileExists = true
            };

            if (dialog.ShowDialog() == true)
            {
                BaselineFilePath = dialog.FileName;
                AppendLog(Translate("CatchChanges_BaselineSelected", BaselineFilePath));
            }
        }

        private static string? BrowseReportSavePath()
        {
            SaveFileDialog dialog = new()
            {
                Filter = Translate("FileFilter_Excel"),
                Title = Translate("CatchChanges_SaveReport"),
                RestoreDirectory = true,
                FileName = $"LUV_CatchChanges_Report_{DateTime.Now:yyyyMMdd-HHmmss}.xlsx"
            };

            return dialog.ShowDialog() == true ? dialog.FileName : null;
        }

        private async Task RunBusyAsync(Func<Task> action)
        {
            if (_isBusy)
            {
                return;
            }

            try
            {
                IsBusy = true;
                await action();
            }
            catch (Exception ex)
            {
                StatusMessage = Translate("Common_ErrorDetail", ex.Message);
                AppendLog(StatusMessage);
            }
            finally
            {
                IsBusy = false;
                OnPropertyChanged(nameof(ReportCount));
                CommandManager.InvalidateRequerySuggested();
            }
        }

        private bool CanUseDocument()
        {
            return !_isBusy && _gateway.HasActiveDocument();
        }

        private bool CanCompare()
        {
            return !_isBusy && _gateway.HasActiveDocument() && File.Exists(BaselineFilePath);
        }

        private bool CanExportReport()
        {
            return !_isBusy && ReportElements.Count > 0;
        }

        private bool CanShowSelectedElement()
        {
            return !_isBusy
                && SelectedReportElement is not null
                && !SelectedReportElement.IsDeleted
                && SelectedReportElement.ElementId > 0;
        }

        private bool CanZoomToDeletedElement()
        {
            return !_isBusy
                && SelectedReportElement?.IsDeleted == true
                && SelectedReportElement.BoundingBoxMinPoint is not null
                && SelectedReportElement.BoundingBoxMaxPoint is not null;
        }

        private void AppendLog(string message)
        {
            if (string.IsNullOrWhiteSpace(message))
            {
                return;
            }

            LogLines.Add($"{DateTime.Now:dd/MM/yyyy HH:mm:ss}: {message}");
        }

        private static void OfferOpenFile(string filePath)
        {
            if (!File.Exists(filePath))
            {
                return;
            }

            MessageBoxResult result = MessageBox.Show(
                Translate("Common_OpenExportedReport"),
                Translate("CatchChanges_DialogTitle"),
                MessageBoxButton.YesNo,
                MessageBoxImage.Question
            );

            if (result != MessageBoxResult.Yes)
            {
                return;
            }

            Process.Start(new ProcessStartInfo(filePath)
            {
                UseShellExecute = true
            });
        }

        private static string SanitizeFileName(string value)
        {
            char[] invalid = Path.GetInvalidFileNameChars();
            string safe = new((value ?? string.Empty).Select(c => invalid.Contains(c) ? '_' : c).ToArray());
            return string.IsNullOrWhiteSpace(safe)
                ? $"LUV_CatchChanges_{DateTime.Now:yyyyMMdd-HHmmss}"
                : safe;
        }
    }
}
