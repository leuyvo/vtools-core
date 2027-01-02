// Project: vtools-core
// Component: Export to Excel
// Purpose: Coordinates schedule and element selection, column configuration, and workbook export in the tool window.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using VToolsV4.Core;
using VToolsV4.Core.Logging;
using VToolsV4.Core.ViewModels;
using VToolsV4.Core.Views;
using VToolsV4.ExportToExcel.Infrastructure;
using VToolsV4.ExportToExcel.Models;
using VToolsV4.ExportToExcel.Ports;
using VToolsV4.ExportToExcel.Services;
using static VToolsV4.Core.LocalizationManager;

namespace VToolsV4.ExportToExcel.ViewModels
{
    public sealed class ExportToExcelViewModel : ViewModelBase
    {
        private readonly IExportToExcelGateway gateway;
        private readonly IExcelExportService excelExportService;
        private readonly IExportToExcelSettingsService settingsService;
        private readonly ExportToExcelSettings settings;

        private string scheduleNameFilter = string.Empty;
        private string parameterNameFilter = string.Empty;
        private string scheduleSaveFilePath = string.Empty;
        private string elementSaveFilePath = string.Empty;
        private string statusMessage = Translate("ExportToExcel_InitialStatus");
        private bool isBusy;
        private int selectedScheduleCount;
        private int selectedElementCount;
        private int selectedParameterCount;
        private ParameterExportItem? selectedParameter;

        public ExportToExcelViewModel(IRevitContext revitContext)
            : this(
                  new ExportToExcelRevitGateway(revitContext),
                  new ExcelExportService(),
                  new ExportToExcelSettingsService()
              )
        {
        }

        public ExportToExcelViewModel(
            IExportToExcelGateway gateway,
            IExcelExportService excelExportService,
            IExportToExcelSettingsService settingsService
        )
        {
            this.gateway = gateway;
            this.excelExportService = excelExportService;
            this.settingsService = settingsService;
            settings = settingsService.Load();

            ScheduleItems = [];
            FilteredScheduleItems = [];
            SelectedElements = [];
            AvailableParameters = [];
            FilteredParameters = [];
            SelectedParameters = [];
            Report = new ReportLogViewModel(
                LogManagerProvider.GetForVersion(gateway.Context.GetRevitVersion()),
                LogFeatures.ExportToExcel
            );
            Report.Info(Translate("ExportToExcel_Opened"));

            LoadSchedulesCommand = new RelayCommand(async _ => await LoadSchedulesAsync(), _ => CanUseRevit());
            BrowseScheduleFileCommand = new RelayCommand(_ => BrowseScheduleFile());
            ExportSchedulesCommand = new RelayCommand(async _ => await ExportSchedulesAsync(), _ => CanExportSchedules());
            SelectVisibleSchedulesCommand = new RelayCommand(_ => SetVisibleSchedulesSelected(true), _ => FilteredScheduleItems.Count > 0);
            ClearScheduleSelectionCommand = new RelayCommand(_ => SetAllSchedulesSelected(false), _ => SelectedScheduleCount > 0);

            PickElementsCommand = new RelayCommand(async parameter => await PickElementsAsync(parameter), _ => CanUseRevit());
            GetSelectedElementsCommand = new RelayCommand(async _ => await GetSelectedElementsAsync(), _ => CanUseRevit());
            ClearElementsCommand = new RelayCommand(_ => ClearElements(), _ => SelectedElements.Count > 0);
            BrowseElementFileCommand = new RelayCommand(_ => BrowseElementFile());
            ExportElementsCommand = new RelayCommand(async _ => await ExportElementsAsync(), _ => CanExportElements());

            MoveParameterUpCommand = new RelayCommand(_ => MoveSelectedParameter(-1), _ => CanMoveSelectedParameter(-1));
            MoveParameterDownCommand = new RelayCommand(_ => MoveSelectedParameter(1), _ => CanMoveSelectedParameter(1));
            ResetOptionsCommand = new RelayCommand(_ => ResetOptions());
            CloseCommand = new RelayCommand(OnClose);
        }

        public ObservableCollection<ScheduleExportItem> ScheduleItems { get; }

        private ObservableCollection<ScheduleExportItem> filteredScheduleItems = [];
        public ObservableCollection<ScheduleExportItem> FilteredScheduleItems
        {
            get => filteredScheduleItems;
            private set => SetProperty(ref filteredScheduleItems, value);
        }

        public ObservableCollection<ElementExportItem> SelectedElements { get; }
        public ObservableCollection<ParameterExportItem> AvailableParameters { get; }

        private ObservableCollection<ParameterExportItem> filteredParameters = [];
        public ObservableCollection<ParameterExportItem> FilteredParameters
        {
            get => filteredParameters;
            private set => SetProperty(ref filteredParameters, value);
        }

        private ObservableCollection<ParameterExportItem> selectedParameters = [];
        public ObservableCollection<ParameterExportItem> SelectedParameters
        {
            get => selectedParameters;
            private set => SetProperty(ref selectedParameters, value);
        }

        public ReportLogViewModel Report { get; }

        public string ScheduleNameFilter
        {
            get => scheduleNameFilter;
            set
            {
                if (SetProperty(ref scheduleNameFilter, value ?? string.Empty))
                {
                    RefreshScheduleFilter();
                }
            }
        }

        public string ParameterNameFilter
        {
            get => parameterNameFilter;
            set
            {
                if (SetProperty(ref parameterNameFilter, value ?? string.Empty))
                {
                    RefreshParameterFilter();
                }
            }
        }

        public string ScheduleSaveFilePath
        {
            get => scheduleSaveFilePath;
            set
            {
                if (SetProperty(ref scheduleSaveFilePath, value ?? string.Empty))
                {
                    CommandManager.InvalidateRequerySuggested();
                }
            }
        }

        public string ElementSaveFilePath
        {
            get => elementSaveFilePath;
            set
            {
                if (SetProperty(ref elementSaveFilePath, value ?? string.Empty))
                {
                    CommandManager.InvalidateRequerySuggested();
                }
            }
        }

        public string StatusMessage
        {
            get => statusMessage;
            set => SetProperty(ref statusMessage, value);
        }

        public bool IsBusy
        {
            get => isBusy;
            private set
            {
                if (SetProperty(ref isBusy, value))
                {
                    CommandManager.InvalidateRequerySuggested();
                }
            }
        }

        public int SelectedScheduleCount
        {
            get => selectedScheduleCount;
            private set => SetProperty(ref selectedScheduleCount, value);
        }

        public int SelectedElementCount
        {
            get => selectedElementCount;
            private set
            {
                SetProperty(ref selectedElementCount, value);
                OnPropertyChanged(nameof(ElementCategories));
            }
        }

        public string ElementCategories => string.Join(", ", SelectedElements.Select(element => element.CategoryName)
            .Where(category => !string.IsNullOrWhiteSpace(category)).Distinct().OrderBy(category => category));

        public int SelectedParameterCount
        {
            get => selectedParameterCount;
            private set => SetProperty(ref selectedParameterCount, value);
        }

        public ParameterExportItem? SelectedParameter
        {
            get => selectedParameter;
            set
            {
                if (SetProperty(ref selectedParameter, value))
                {
                    CommandManager.InvalidateRequerySuggested();
                }
            }
        }

        public bool CombineIntoOneFile
        {
            get => settings.CombineIntoOneFile;
            set
            {
                if (settings.CombineIntoOneFile == value)
                {
                    return;
                }

                settings.CombineIntoOneFile = value;
                OnPropertyChanged();
            }
        }

        public bool IncludeElementId
        {
            get => settings.IncludeElementId;
            set
            {
                if (settings.IncludeElementId == value)
                {
                    return;
                }

                settings.IncludeElementId = value;
                OnPropertyChanged();
                NormalizeSelectedParameterOrder();
                CommandManager.InvalidateRequerySuggested();
            }
        }

        public string TitleBgColor
        {
            get => settings.TitleBgColor;
            set => SetSettingColor(settings.TitleBgColor, value, x => settings.TitleBgColor = x, nameof(TitleBgColor));
        }

        public string TitleTextColor
        {
            get => settings.TitleTextColor;
            set => SetSettingColor(settings.TitleTextColor, value, x => settings.TitleTextColor = x, nameof(TitleTextColor));
        }

        public string HeaderBgColor
        {
            get => settings.HeaderBgColor;
            set => SetSettingColor(settings.HeaderBgColor, value, x => settings.HeaderBgColor = x, nameof(HeaderBgColor));
        }

        public string HeaderTextColor
        {
            get => settings.HeaderTextColor;
            set => SetSettingColor(settings.HeaderTextColor, value, x => settings.HeaderTextColor = x, nameof(HeaderTextColor));
        }

        public string ContentBgColor
        {
            get => settings.ContentBgColor;
            set => SetSettingColor(settings.ContentBgColor, value, x => settings.ContentBgColor = x, nameof(ContentBgColor));
        }

        public string ContentTextColor
        {
            get => settings.ContentTextColor;
            set => SetSettingColor(settings.ContentTextColor, value, x => settings.ContentTextColor = x, nameof(ContentTextColor));
        }

        public string BorderColor
        {
            get => settings.BorderColor;
            set => SetSettingColor(settings.BorderColor, value, x => settings.BorderColor = x, nameof(BorderColor));
        }

        public ICommand LoadSchedulesCommand { get; }
        public ICommand BrowseScheduleFileCommand { get; }
        public ICommand ExportSchedulesCommand { get; }
        public ICommand SelectVisibleSchedulesCommand { get; }
        public ICommand ClearScheduleSelectionCommand { get; }
        public ICommand PickElementsCommand { get; }
        public ICommand GetSelectedElementsCommand { get; }
        public ICommand ClearElementsCommand { get; }
        public ICommand BrowseElementFileCommand { get; }
        public ICommand ExportElementsCommand { get; }
        public ICommand MoveParameterUpCommand { get; }
        public ICommand MoveParameterDownCommand { get; }
        public ICommand ResetOptionsCommand { get; }
        public ICommand CloseCommand { get; }

        public void SaveSettings()
        {
            try
            {
                settingsService.Save(settings);
            }
            catch (Exception ex)
            {
                Report.Error(Translate("Common_SettingsCouldNotSave"), ex);
            }
        }

        private bool CanUseRevit()
        {
            return !IsBusy && gateway.Context.HasActiveDocument();
        }

        private bool CanExportSchedules()
        {
            return !IsBusy
                && SelectedScheduleCount > 0
                && !string.IsNullOrWhiteSpace(ScheduleSaveFilePath);
        }

        private bool CanExportElements()
        {
            return !IsBusy
                && SelectedElements.Count > 0
                && !string.IsNullOrWhiteSpace(ElementSaveFilePath)
                && (SelectedParameterCount > 0 || IncludeElementId);
        }

        private async Task LoadSchedulesAsync()
        {
            await RunBusyAsync(async () =>
            {
                StatusMessage = Translate("ExportToExcel_LoadingSchedules");
                var result = await gateway.GetSchedulesAsync();
                if (!result.IsSuccess)
                {
                    throw new InvalidOperationException(result.ErrorMessage ?? Translate("ExportToExcel_LoadSchedulesFailed"));
                }

                foreach (var item in ScheduleItems)
                {
                    item.PropertyChanged -= OnSchedulePropertyChanged;
                }

                ScheduleItems.Clear();
                foreach (ScheduleExportItem schedule in result.Result)
                {
                    schedule.PropertyChanged += OnSchedulePropertyChanged;
                    ScheduleItems.Add(schedule);
                }

                RefreshScheduleFilter();
                UpdateSelectedScheduleCount();
                StatusMessage = Translate("ExportToExcel_SchedulesLoaded", ScheduleItems.Count);
                Report.Info(StatusMessage);
            });
        }

        private async Task ExportSchedulesAsync()
        {
            string outputPath = ScheduleSaveFilePath;
            bool combineIntoOneFile = CombineIntoOneFile;
            bool hasExport = false;
            await RunBusyAsync(async () =>
            {
                IReadOnlyList<long> selectedScheduleIds = ScheduleItems
                    .Where(x => x.IsSelected)
                    .Select(x => x.ScheduleId)
                    .ToList();

                StatusMessage = Translate("ExportToExcel_PreparingSchedules");
                var result = await gateway.BuildSchedulesExportAsync(selectedScheduleIds);
                if (!result.IsSuccess)
                {
                    throw new InvalidOperationException(result.ErrorMessage ?? Translate("ExportToExcel_PrepareSchedulesFailed"));
                }

                if (result.Result.Count == 0)
                {
                    StatusMessage = Translate("ExportToExcel_NoSchedulesExported");
                    Report.Info(StatusMessage);
                    return;
                }

                int exportedCount = await ExportPreparedSchedulesAsync(result.Result, outputPath, combineIntoOneFile);
                int skipped = selectedScheduleIds.Count - exportedCount;
                StatusMessage = skipped > 0
                    ? Translate("ExportToExcel_SchedulesPartial", exportedCount, skipped)
                    : Translate("ExportToExcel_SchedulesExported", exportedCount);
                Report.Info(Translate("ExportToExcel_LogPath", StatusMessage, outputPath));
                hasExport = exportedCount > 0;
            });

            if (hasExport)
            {
                OfferOpenFile(outputPath, combineIntoOneFile);
            }
        }

        private async Task PickElementsAsync(object? parameter)
        {
            await RevitSelectionWindow.RunAsync(parameter, () => RunBusyAsync(async () =>
            {
                IReadOnlyList<long> currentIds = SelectedElements.Select(x => x.ElementId).ToList();
                var result = await gateway.PickElementsAsync(currentIds);
                if (!result.IsSuccess)
                {
                    throw new InvalidOperationException(result.ErrorMessage ?? Translate("Common_PickFailed"));
                }

                MergeElementSelection(result.Result);
            }));
        }

        private async Task GetSelectedElementsAsync()
        {
            await RunBusyAsync(async () =>
            {
                var result = await gateway.GetCurrentSelectedElementsAsync();
                if (!result.IsSuccess)
                {
                    throw new InvalidOperationException(result.ErrorMessage ?? Translate("Common_GetSelectionFailed"));
                }

                MergeElementSelection(result.Result);
            });
        }

        private async Task ExportElementsAsync()
        {
            string outputPath = ElementSaveFilePath;
            bool hasExport = false;
            await RunBusyAsync(async () =>
            {
                IReadOnlyList<string> uniqueIds = SelectedElements
                    .Select(x => x.UniqueId)
                    .ToList();
                IReadOnlyList<ParameterExportItem> selectedParameters = AvailableParameters
                    .Where(x => x.IsSelected)
                    .OrderBy(x => x.Order)
                    .ThenBy(x => x.Name, StringComparer.CurrentCultureIgnoreCase)
                    .ToList();

                StatusMessage = Translate("ExportToExcel_PreparingElements");
                var result = await gateway.BuildElementsExportAsync(uniqueIds, selectedParameters, IncludeElementId);
                if (!result.IsSuccess)
                {
                    throw new InvalidOperationException(result.ErrorMessage ?? Translate("ExportToExcel_PrepareElementsFailed"));
                }

                int rows = result.Result.Sum(sheet => sheet.Rows.Count);
                if (rows == 0 || await Task.Run(() => excelExportService.Export(result.Result, outputPath, settings)) == 0)
                {
                    StatusMessage = Translate("ExportToExcel_NoElementsExported");
                    Report.Info(StatusMessage);
                    return;
                }

                int skipped = uniqueIds.Count - rows;
                StatusMessage = skipped > 0
                    ? Translate("ExportToExcel_ElementsPartial", rows, skipped)
                    : Translate("ExportToExcel_ElementsExported", rows);
                Report.Info(Translate("ExportToExcel_LogPath", StatusMessage, outputPath));
                hasExport = true;
            });

            if (hasExport)
            {
                OfferOpenFile(outputPath, true);
            }
        }

        private async Task<int> ExportPreparedSchedulesAsync(
            IReadOnlyList<ExportSchedule> exportSchedules,
            string saveFilePath,
            bool combineIntoOneFile
        )
        {
            if (combineIntoOneFile)
            {
                return await Task.Run(() => excelExportService.Export(exportSchedules, saveFilePath, settings));
            }

            string directory = Path.GetDirectoryName(saveFilePath) ?? string.Empty;
            string fileName = Path.GetFileNameWithoutExtension(saveFilePath);
            int exportedCount = 0;
            for (int i = 0; i < exportSchedules.Count; i++)
            {
                ExportSchedule schedule = exportSchedules[i];
                string currentPath = Path.Combine(directory, $"{fileName}_{i + 1}.xlsx");
                try
                {
                    exportedCount += await Task.Run(() => excelExportService.Export([schedule], currentPath, settings));
                    Report.Info(Translate("ExportToExcel_SheetExported", schedule.Title, currentPath));
                }
                catch (Exception ex)
                {
                    Report.Error(Translate("ExportToExcel_SheetWriteFailed", schedule.Title, currentPath, ex.Message), ex);
                }
            }

            return exportedCount;
        }

        private void BrowseScheduleFile()
        {
            string? path = BrowseExcelFilePath();
            if (path is not null && !string.IsNullOrWhiteSpace(path))
            {
                ScheduleSaveFilePath = path;
            }
        }

        private void BrowseElementFile()
        {
            string? path = BrowseExcelFilePath();
            if (path is not null && !string.IsNullOrWhiteSpace(path))
            {
                ElementSaveFilePath = path;
            }
        }

        private static string? BrowseExcelFilePath()
        {
            var dialog = new SaveFileDialog
            {
                Filter = Translate("FileFilter_Excel"),
                Title = Translate("FileDialog_SaveAs"),
                RestoreDirectory = true,
                FileName = $"LUV_Export_{DateTime.Now:yyyyMMdd-HHmmss}.xlsx"
            };

            return dialog.ShowDialog() == true ? dialog.FileName : null;
        }

        private void MergeElementSelection(ElementSelectionResult result)
        {
            HashSet<string> existingUniqueIds = SelectedElements
                .Select(x => x.UniqueId)
                .ToHashSet(StringComparer.Ordinal);

            int addedElements = 0;
            foreach (ElementExportItem element in result.Elements)
            {
                if (!existingUniqueIds.Add(element.UniqueId))
                {
                    continue;
                }

                SelectedElements.Add(element);
                addedElements++;
            }

            HashSet<string> existingParameterKeys = AvailableParameters
                .Select(x => x.Key)
                .ToHashSet(StringComparer.Ordinal);

            foreach (ParameterExportItem parameter in result.Parameters)
            {
                if (!existingParameterKeys.Add(parameter.Key))
                {
                    continue;
                }

                parameter.PropertyChanged += OnParameterPropertyChanged;
                AvailableParameters.Add(parameter);
            }

            SelectedElementCount = SelectedElements.Count;
            RefreshParameterFilter();
            RefreshSelectedParameters();
            StatusMessage = addedElements > 0
                ? Translate("Common_ElementsAdded", addedElements)
                : Translate("ExportToExcel_NoNewElements");
            Report.Info(StatusMessage);
            CommandManager.InvalidateRequerySuggested();
        }

        private void ClearElements()
        {
            foreach (ParameterExportItem parameter in AvailableParameters)
            {
                parameter.PropertyChanged -= OnParameterPropertyChanged;
            }

            SelectedElements.Clear();
            AvailableParameters.Clear();
            FilteredParameters.Clear();
            SelectedParameters.Clear();
            SelectedParameter = null;
            SelectedElementCount = 0;
            SelectedParameterCount = 0;
            StatusMessage = Translate("ExportToExcel_ClearedSelection");
            Report.Info(StatusMessage);
            CommandManager.InvalidateRequerySuggested();
        }

        private void SetVisibleSchedulesSelected(bool isSelected)
        {
            foreach (ScheduleExportItem item in FilteredScheduleItems)
            {
                item.IsSelected = isSelected;
            }

            UpdateSelectedScheduleCount();
        }

        private void SetAllSchedulesSelected(bool isSelected)
        {
            foreach (ScheduleExportItem item in ScheduleItems)
            {
                item.IsSelected = isSelected;
            }

            UpdateSelectedScheduleCount();
        }

        private void RefreshScheduleFilter()
        {
            IEnumerable<ScheduleExportItem> query = ScheduleItems;
            if (!string.IsNullOrWhiteSpace(ScheduleNameFilter))
            {
                query = query.Where(x => x.Name.Contains(ScheduleNameFilter, StringComparison.CurrentCultureIgnoreCase));
            }

            FilteredScheduleItems = new ObservableCollection<ScheduleExportItem>(query);
            CommandManager.InvalidateRequerySuggested();
        }

        private void RefreshParameterFilter()
        {
            IEnumerable<ParameterExportItem> query = AvailableParameters;
            if (!string.IsNullOrWhiteSpace(ParameterNameFilter))
            {
                query = query.Where(x => x.Name.Contains(ParameterNameFilter, StringComparison.CurrentCultureIgnoreCase));
            }

            FilteredParameters = new ObservableCollection<ParameterExportItem>(
                query.OrderBy(x => x.Name, StringComparer.CurrentCultureIgnoreCase)
            );
        }

        private void RefreshSelectedParameters()
        {
            NormalizeSelectedParameterOrder();
            SelectedParameters = new ObservableCollection<ParameterExportItem>(
                AvailableParameters
                    .Where(x => x.IsSelected)
                    .OrderBy(x => x.Order)
                    .ThenBy(x => x.Name, StringComparer.CurrentCultureIgnoreCase)
            );
            SelectedParameterCount = SelectedParameters.Count;
            CommandManager.InvalidateRequerySuggested();
        }

        private void NormalizeSelectedParameterOrder()
        {
            List<ParameterExportItem> selected = AvailableParameters
                .Where(x => x.IsSelected)
                .OrderBy(x => x.Order < 0 ? int.MaxValue : x.Order)
                .ThenBy(x => x.Name, StringComparer.CurrentCultureIgnoreCase)
                .ToList();

            for (int i = 0; i < selected.Count; i++)
            {
                selected[i].Order = i;
                int column = ExcelExportService.ContentStartColumnIndex + i + (IncludeElementId ? 1 : 0);
                selected[i].ColumnLetter = GetColumnLetter(column);
            }
        }

        private static string GetColumnLetter(int column)
        {
            string label = string.Empty;
            while (column > 0)
            {
                column--;
                label = (char)('A' + column % 26) + label;
                column /= 26;
            }

            return label;
        }

        private void MoveSelectedParameter(int direction)
        {
            if (SelectedParameter is null)
            {
                return;
            }

            int currentIndex = SelectedParameters.IndexOf(SelectedParameter);
            int targetIndex = currentIndex + direction;
            if (currentIndex < 0 || targetIndex < 0 || targetIndex >= SelectedParameters.Count)
            {
                return;
            }

            (SelectedParameters[currentIndex].Order, SelectedParameters[targetIndex].Order) =
                (SelectedParameters[targetIndex].Order, SelectedParameters[currentIndex].Order);
            SelectedParameters.Move(currentIndex, targetIndex);
            NormalizeSelectedParameterOrder();
            CommandManager.InvalidateRequerySuggested();
        }

        private bool CanMoveSelectedParameter(int direction)
        {
            if (SelectedParameter is null)
            {
                return false;
            }

            int count = AvailableParameters.Count(x => x.IsSelected);
            return direction < 0
                ? SelectedParameter.Order > 0
                : SelectedParameter.Order >= 0 && SelectedParameter.Order < count - 1;
        }

        private void OnSchedulePropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(ScheduleExportItem.IsSelected))
            {
                UpdateSelectedScheduleCount();
            }
        }

        private void UpdateSelectedScheduleCount()
        {
            SelectedScheduleCount = ScheduleItems.Count(x => x.IsSelected);
            CommandManager.InvalidateRequerySuggested();
        }

        private void OnParameterPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (sender is not ParameterExportItem parameter)
            {
                return;
            }

            if (e.PropertyName == nameof(ParameterExportItem.IsSelected))
            {
                if (parameter.IsSelected && parameter.Order < 0)
                {
                    parameter.Order = AvailableParameters.Count(x => x.IsSelected) - 1;
                }
                else if (!parameter.IsSelected)
                {
                    parameter.Order = -1;
                }

                RefreshSelectedParameters();
            }
        }

        private async Task RunBusyAsync(Func<Task> action)
        {
            try
            {
                IsBusy = true;
                await action();
            }
            catch (Exception ex)
            {
                StatusMessage = Translate("Common_ErrorDetail", ex.Message);
                Report.Error(StatusMessage, ex);
            }
            finally
            {
                IsBusy = false;
            }
        }

        private void OfferOpenFile(string filePath, bool canOpenSingleFile)
        {
            if (!canOpenSingleFile || !File.Exists(filePath))
            {
                return;
            }

            MessageBoxResult result = MessageBox.Show(
                Translate("ExportToExcel_OpenFileQuestion"),
                Translate("ExportToExcel_DialogTitle"),
                MessageBoxButton.YesNo,
                MessageBoxImage.Question
            );

            if (result != MessageBoxResult.Yes)
            {
                return;
            }

            try
            {
                Process.Start(new ProcessStartInfo(filePath)
                {
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                Report.Error(Translate("ExportToExcel_OpenFileFailed"), ex);
                MessageBox.Show(Translate("ExportToExcel_OpenFileError", ex.Message), Translate("ExportToExcel_DialogTitle"));
            }
        }

        private void ResetOptions()
        {
            ExportToExcelSettings defaults = ExportToExcelSettings.CreateDefault();
            settings.TitleBgColor = defaults.TitleBgColor;
            settings.TitleTextColor = defaults.TitleTextColor;
            settings.HeaderBgColor = defaults.HeaderBgColor;
            settings.HeaderTextColor = defaults.HeaderTextColor;
            settings.ContentBgColor = defaults.ContentBgColor;
            settings.ContentTextColor = defaults.ContentTextColor;
            settings.BorderColor = defaults.BorderColor;
            settings.CombineIntoOneFile = defaults.CombineIntoOneFile;
            settings.IncludeElementId = defaults.IncludeElementId;

            OnPropertyChanged(nameof(TitleBgColor));
            OnPropertyChanged(nameof(TitleTextColor));
            OnPropertyChanged(nameof(HeaderBgColor));
            OnPropertyChanged(nameof(HeaderTextColor));
            OnPropertyChanged(nameof(ContentBgColor));
            OnPropertyChanged(nameof(ContentTextColor));
            OnPropertyChanged(nameof(BorderColor));
            OnPropertyChanged(nameof(CombineIntoOneFile));
            OnPropertyChanged(nameof(IncludeElementId));
            NormalizeSelectedParameterOrder();
            CommandManager.InvalidateRequerySuggested();
        }

        private void SetSettingColor(string oldValue, string? newValue, Action<string> setValue, string propertyName)
        {
            string normalized = newValue is null || string.IsNullOrWhiteSpace(newValue) ? oldValue : newValue.Trim();
            if (string.Equals(oldValue, normalized, StringComparison.Ordinal))
            {
                return;
            }

            setValue(normalized);
            OnPropertyChanged(propertyName);
        }

        private void OnClose(object? parameter)
        {
            SaveSettings();
            Report.Info(Translate("ExportToExcel_Closed"));
            if (parameter is Window window)
            {
                window.Close();
            }
        }
    }
}
