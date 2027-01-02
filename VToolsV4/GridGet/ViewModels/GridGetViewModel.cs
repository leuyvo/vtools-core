// Project: vtools-core
// Component: Grid Get
// Purpose: Coordinates grid summaries, target element selection, and grid location updates in the tool window.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using VToolsV4.Core._Class;
using VToolsV4.Core.ViewModels;
using VToolsV4.GridGet.Models;
using VToolsV4.GridGet.Ports;
using static VToolsV4.Core.LocalizationManager;

namespace VToolsV4.GridGet.ViewModels
{
    public sealed class GridGetViewModel : ViewModelBase
    {
        private readonly IGridGetGateway _gateway;
        private readonly IGridGetSettingsStore _settingsStore;
        private bool _isInitialized;
        private bool _isBusy;
        private double _ignoreDistanceMm;
        private int _gridCount;
        private int _firstAxisGridCount;
        private int _secondAxisGridCount;
        private string _firstAxisGridNames = string.Empty;
        private string _secondAxisGridNames = string.Empty;
        private int _processedCount;
        private int _updatedCount;
        private GridGetElementItem? _selectedElement;
        private GridGetReportItem? _selectedReport;
        private string _statusMessage = Translate("GridGet_InitialStatus");

        public GridGetViewModel(IGridGetGateway gateway, IGridGetSettingsStore settingsStore)
        {
            _gateway = gateway ?? throw new ArgumentNullException(nameof(gateway));
            _settingsStore = settingsStore ?? throw new ArgumentNullException(nameof(settingsStore));

            GridGetSettings settings = _settingsStore.Load();
            _ignoreDistanceMm = settings.IgnoreDistanceMm;

            Elements = [];
            Reports = [];

            PickElementsCommand = new RelayCommand(async parameter => await PickElementsAsync(parameter), _ => CanUseDocument());
            AddSelectedElementsCommand = new RelayCommand(async _ => await AddSelectedElementsAsync(), _ => CanUseDocument());
            RefreshGridsCommand = new RelayCommand(async _ => await RefreshGridSummaryAsync(), _ => CanUseDocument());
            RunCommand = new RelayCommand(async _ => await RunAsync(), _ => CanRun());
            ClearCommand = new RelayCommand(_ => Clear(), _ => CanClear());
            ShowSelectedElementCommand = new RelayCommand(async _ => await ShowSelectedElementAsync(), _ => SelectedElement is not null && !_isBusy);
            ShowSelectedReportCommand = new RelayCommand(async _ => await ShowSelectedReportAsync(), _ => SelectedReport is not null && !_isBusy);
            CloseCommand = new RelayCommand(parameter =>
            {
                SaveSettings();
                if (parameter is Window window)
                {
                    window.Close();
                }
            });
        }

        public ObservableCollection<GridGetElementItem> Elements { get; }
        public ObservableCollection<GridGetReportItem> Reports { get; }

        public ICommand PickElementsCommand { get; }
        public ICommand AddSelectedElementsCommand { get; }
        public ICommand RefreshGridsCommand { get; }
        public ICommand RunCommand { get; }
        public ICommand ClearCommand { get; }
        public ICommand ShowSelectedElementCommand { get; }
        public ICommand ShowSelectedReportCommand { get; }
        public ICommand CloseCommand { get; }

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

        public double IgnoreDistanceMm
        {
            get => _ignoreDistanceMm;
            set
            {
                if (SetProperty(ref _ignoreDistanceMm, Math.Max(0, value)))
                {
                    CommandManager.InvalidateRequerySuggested();
                }
            }
        }

        public int GridCount
        {
            get => _gridCount;
            private set => SetProperty(ref _gridCount, value);
        }

        public int FirstAxisGridCount
        {
            get => _firstAxisGridCount;
            private set => SetProperty(ref _firstAxisGridCount, value);
        }

        public int SecondAxisGridCount
        {
            get => _secondAxisGridCount;
            private set => SetProperty(ref _secondAxisGridCount, value);
        }

        public string FirstAxisGridNames
        {
            get => _firstAxisGridNames;
            private set => SetProperty(ref _firstAxisGridNames, value);
        }

        public string SecondAxisGridNames
        {
            get => _secondAxisGridNames;
            private set => SetProperty(ref _secondAxisGridNames, value);
        }

        public int ProcessedCount
        {
            get => _processedCount;
            private set => SetProperty(ref _processedCount, value);
        }

        public int UpdatedCount
        {
            get => _updatedCount;
            private set => SetProperty(ref _updatedCount, value);
        }

        public GridGetElementItem? SelectedElement
        {
            get => _selectedElement;
            set
            {
                if (SetProperty(ref _selectedElement, value))
                {
                    CommandManager.InvalidateRequerySuggested();
                }
            }
        }

        public GridGetReportItem? SelectedReport
        {
            get => _selectedReport;
            set
            {
                if (SetProperty(ref _selectedReport, value))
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

        public int ElementCount => Elements.Count;
        public int ReportCount => Reports.Count;
        public int IssueCount => Reports.Count(x => x.IsIssue);
        public bool CanCalculate => GridCount > 0 && FirstAxisGridCount > 0 && SecondAxisGridCount > 0;

        public async Task InitializeAsync()
        {
            if (_isInitialized)
            {
                return;
            }

            _isInitialized = true;
            await RefreshGridSummaryAsync();
        }

        public void SaveSettings()
        {
            try
            {
                _settingsStore.Save(CurrentSettings());
            }
            catch (Exception ex)
            {
                StatusMessage = Translate("Common_SettingsSaveFailed", ex.Message);
            }
        }

        private async Task PickElementsAsync(object? parameter)
        {
            await WithHiddenWindowAsync(parameter, async () =>
            {
                await RunBusyAsync(async () => AddElements(await _gateway.PickElementsAsync(ExistingUniqueIds(), CurrentElementIds())));
            });
        }

        private async Task AddSelectedElementsAsync()
        {
            await RunBusyAsync(async () => AddElements(await _gateway.GetSelectedElementsAsync(ExistingUniqueIds())));
        }

        private async Task RefreshGridSummaryAsync()
        {
            await RunBusyAsync(async () =>
            {
                ExecutorResult<GridGetGridSummary> result = await _gateway.GetGridSummaryAsync();
                if (!result.IsSuccess)
                {
                    GridCount = 0;
                    FirstAxisGridCount = 0;
                    SecondAxisGridCount = 0;
                    FirstAxisGridNames = string.Empty;
                    SecondAxisGridNames = string.Empty;
                    StatusMessage = result.ErrorMessage ?? result.Exception?.Message ?? Translate("GridGet_LoadFailed");
                    UpdateCounts();
                    return;
                }

                GridCount = result.Result.TotalGridCount;
                FirstAxisGridCount = result.Result.FirstAxisGridCount;
                SecondAxisGridCount = result.Result.SecondAxisGridCount;
                FirstAxisGridNames = result.Result.FirstAxisGridNames;
                SecondAxisGridNames = result.Result.SecondAxisGridNames;
                StatusMessage = result.Result.StatusMessage;
                UpdateCounts();
            });
        }

        private async Task RunAsync()
        {
            await RunBusyAsync(async () =>
            {
                SaveSettings();
                Reports.Clear();
                ProcessedCount = 0;
                UpdatedCount = 0;
                UpdateCounts();

                ExecutorResult<GridGetRunResult> result = await _gateway.RunAsync([.. Elements], CurrentSettings());
                if (!result.IsSuccess)
                {
                    StatusMessage = result.ErrorMessage ?? result.Exception?.Message ?? Translate("GridGet_RunFailed");
                    return;
                }

                ReplaceElements(result.Result.RefreshedElements);
                foreach (GridGetReportItem report in result.Result.Reports)
                {
                    Reports.Add(report);
                }

                ProcessedCount = result.Result.ProcessedElements;
                UpdatedCount = result.Result.UpdatedElements;
                StatusMessage = result.Result.StatusMessage;
                UpdateCounts();
            });
        }

        private void Clear()
        {
            Elements.Clear();
            Reports.Clear();
            SelectedElement = null;
            SelectedReport = null;
            ProcessedCount = 0;
            UpdatedCount = 0;
            StatusMessage = Translate("GridGet_Cleared");
            UpdateCounts();
            CommandManager.InvalidateRequerySuggested();
        }

        private async Task ShowSelectedElementAsync()
        {
            if (SelectedElement is not null)
            {
                await _gateway.ShowElementsAsync([SelectedElement.ElementId]);
            }
        }

        private async Task ShowSelectedReportAsync()
        {
            if (SelectedReport is null)
            {
                return;
            }

            List<long> ids = [];
            if (SelectedReport.MainElementId > 0)
            {
                ids.Add(SelectedReport.MainElementId);
            }

            ids.AddRange(SelectedReport.RelatedElementIds.Where(x => x > 0));
            await _gateway.ShowElementsAsync(ids);
        }

        private void AddElements(ExecutorResult<IReadOnlyList<GridGetElementItem>> result)
        {
            if (!result.IsSuccess)
            {
                StatusMessage = result.ErrorMessage ?? result.Exception?.Message ?? Translate("Common_GetElementsFailed");
                return;
            }

            HashSet<string> existing = ExistingUniqueIds();
            int added = 0;
            foreach (GridGetElementItem item in result.Result)
            {
                if (existing.Add(item.UniqueId))
                {
                    Elements.Add(item);
                    added++;
                }
            }

            StatusMessage = added == 0
                ? Translate("Common_NoNewElements")
                : Translate("Common_ElementsAdded", added);
            UpdateCounts();
            CommandManager.InvalidateRequerySuggested();
        }

        private void ReplaceElements(IReadOnlyList<GridGetElementItem> refreshedElements)
        {
            long? selectedId = SelectedElement?.ElementId;
            Elements.Clear();
            foreach (GridGetElementItem item in refreshedElements)
            {
                Elements.Add(item);
            }

            SelectedElement = selectedId.HasValue
                ? Elements.FirstOrDefault(x => x.ElementId == selectedId.Value)
                : null;
            UpdateCounts();
        }

        private HashSet<string> ExistingUniqueIds()
        {
            return new HashSet<string>(Elements.Select(x => x.UniqueId), StringComparer.Ordinal);
        }

        private IReadOnlyCollection<long> CurrentElementIds()
        {
            return [.. Elements.Select(x => x.ElementId)];
        }

        private GridGetSettings CurrentSettings()
        {
            return new GridGetSettings
            {
                IgnoreDistanceMm = Math.Max(0, IgnoreDistanceMm)
            };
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
                CommandManager.InvalidateRequerySuggested();
                await action();
            }
            catch (Exception ex)
            {
                StatusMessage = Translate("Common_ErrorDetail", ex.Message);
            }
            finally
            {
                IsBusy = false;
                UpdateCounts();
                CommandManager.InvalidateRequerySuggested();
            }
        }

        private static async Task WithHiddenWindowAsync(object? parameter, Func<Task> action)
        {
            if (parameter is not Window window)
            {
                await action();
                return;
            }

            window.Hide();
            try
            {
                await action();
            }
            finally
            {
                window.Show();
                window.Activate();
            }
        }

        private void UpdateCounts()
        {
            OnPropertyChanged(nameof(ElementCount));
            OnPropertyChanged(nameof(ReportCount));
            OnPropertyChanged(nameof(IssueCount));
            OnPropertyChanged(nameof(CanCalculate));
        }

        private bool CanUseDocument()
        {
            return !_isBusy && _gateway.HasActiveDocument();
        }

        private bool CanRun()
        {
            return !_isBusy
                && _gateway.HasActiveDocument()
                && Elements.Count > 0
                && CanCalculate;
        }

        private bool CanClear()
        {
            return !_isBusy && (Elements.Count > 0 || Reports.Count > 0);
        }
    }
}
