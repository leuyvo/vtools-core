// Project: vtools-core
// Component: Shaded On Plane
// Purpose: Coordinates projection level, source elements, and shade generation results in the tool window.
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
using VToolsV4.ShadedOnPlane.Models;
using VToolsV4.ShadedOnPlane.Ports;
using static VToolsV4.Core.LocalizationManager;

namespace VToolsV4.ShadedOnPlane.ViewModels
{
    public sealed class ShadedOnPlaneViewModel : ViewModelBase
    {
        private readonly IShadedOnPlaneGateway _gateway;
        private bool _isInitialized;
        private bool _isBusy;
        private NamedElementOption? _selectedLevel;
        private ShadedOnPlaneElementItem? _selectedModelElement;
        private ShadedOnPlaneElementItem? _selectedLinkedElement;
        private ShadedOnPlaneReportItem? _selectedReport;
        private int _processedCount;
        private int _createdCount;
        private int _geometryWarningCount;
        private double _shadingAreaSquareMeters;
        private string _statusMessage = Translate("ShadedOnPlane_InitialStatus");

        public ShadedOnPlaneViewModel(IShadedOnPlaneGateway gateway)
        {
            _gateway = gateway ?? throw new ArgumentNullException(nameof(gateway));

            Levels = [];
            ModelElements = [];
            LinkedElements = [];
            Reports = [];

            PickElementsCommand = new RelayCommand(async parameter => await PickElementsAsync(parameter), _ => CanUseDocument());
            PickLinkedElementsCommand = new RelayCommand(async parameter => await PickLinkedElementsAsync(parameter), _ => CanUseDocument());
            AddSelectedElementsCommand = new RelayCommand(async _ => await AddSelectedElementsAsync(), _ => CanUseDocument());
            RunCommand = new RelayCommand(async _ => await RunAsync(), _ => CanRun());
            ClearModelElementsCommand = new RelayCommand(_ => ClearModelElements(), _ => ModelElements.Count > 0 && !_isBusy);
            ClearLinkedElementsCommand = new RelayCommand(_ => ClearLinkedElements(), _ => LinkedElements.Count > 0 && !_isBusy);
            ClearReportsCommand = new RelayCommand(_ => ClearReports(), _ => Reports.Count > 0 && !_isBusy);
            ShowSelectedReportCommand = new RelayCommand(async _ => await ShowSelectedReportAsync(), _ => SelectedReport is not null && !_isBusy);
            CloseCommand = new RelayCommand(parameter =>
            {
                if (parameter is Window window)
                {
                    window.Close();
                }
            });
        }

        public ObservableCollection<NamedElementOption> Levels { get; }
        public ObservableCollection<ShadedOnPlaneElementItem> ModelElements { get; }
        public ObservableCollection<ShadedOnPlaneElementItem> LinkedElements { get; }
        public ObservableCollection<ShadedOnPlaneReportItem> Reports { get; }

        public ICommand PickElementsCommand { get; }
        public ICommand PickLinkedElementsCommand { get; }
        public ICommand AddSelectedElementsCommand { get; }
        public ICommand RunCommand { get; }
        public ICommand ClearModelElementsCommand { get; }
        public ICommand ClearLinkedElementsCommand { get; }
        public ICommand ClearReportsCommand { get; }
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

        public NamedElementOption? SelectedLevel
        {
            get => _selectedLevel;
            set
            {
                if (SetProperty(ref _selectedLevel, value))
                {
                    CommandManager.InvalidateRequerySuggested();
                }
            }
        }

        public ShadedOnPlaneElementItem? SelectedModelElement
        {
            get => _selectedModelElement;
            set => SetProperty(ref _selectedModelElement, value);
        }

        public ShadedOnPlaneElementItem? SelectedLinkedElement
        {
            get => _selectedLinkedElement;
            set => SetProperty(ref _selectedLinkedElement, value);
        }

        public ShadedOnPlaneReportItem? SelectedReport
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

        public int ModelElementCount => ModelElements.Count;
        public int LinkedElementCount => LinkedElements.Count;
        public int TotalElementCount => ModelElements.Count + LinkedElements.Count;
        public int ReportCount => Reports.Count;
        public int IssueCount => Reports.Count(x => x.IsIssue);

        public int ProcessedCount
        {
            get => _processedCount;
            private set => SetProperty(ref _processedCount, value);
        }

        public int CreatedCount
        {
            get => _createdCount;
            private set => SetProperty(ref _createdCount, value);
        }

        public int GeometryWarningCount
        {
            get => _geometryWarningCount;
            private set => SetProperty(ref _geometryWarningCount, value);
        }

        public double ShadingAreaSquareMeters
        {
            get => _shadingAreaSquareMeters;
            private set => SetProperty(ref _shadingAreaSquareMeters, value);
        }

        public async Task InitializeAsync()
        {
            if (_isInitialized)
            {
                return;
            }

            _isInitialized = true;
            await RunBusyAsync(async () =>
            {
                ExecutorResult<ShadedOnPlaneStartupData> result = await _gateway.LoadStartupDataAsync();
                if (!result.IsSuccess)
                {
                    StatusMessage = result.ErrorMessage ?? result.Exception?.Message ?? Translate("ShadedOnPlane_LoadLevelsFailed");
                    return;
                }

                Levels.Clear();
                foreach (NamedElementOption level in result.Result.Levels)
                {
                    Levels.Add(level);
                }

                SelectedLevel = Levels.FirstOrDefault(x => x.ElementId == result.Result.DefaultLevelId)
                    ?? Levels.FirstOrDefault();
                StatusMessage = Levels.Count == 0
                    ? Translate("ShadedOnPlane_NoLevels")
                    : Translate("ShadedOnPlane_Ready");
                UpdateCounts();
            });
        }

        private bool CanUseDocument()
        {
            return !_isBusy && _gateway.HasActiveDocument();
        }

        private bool CanRun()
        {
            return CanUseDocument() && SelectedLevel is not null && TotalElementCount > 0;
        }

        private async Task PickElementsAsync(object? parameter)
        {
            await WithHiddenWindowAsync(parameter, async () =>
            {
                await RunBusyAsync(async () => AddItems(ModelElements, await _gateway.PickElementsAsync(), Translate("ShadedOnPlane_StatusModelElements")));
            });
        }

        private async Task PickLinkedElementsAsync(object? parameter)
        {
            await WithHiddenWindowAsync(parameter, async () =>
            {
                await RunBusyAsync(async () => AddItems(LinkedElements, await _gateway.PickLinkedElementsAsync(), Translate("ShadedOnPlane_StatusLinkedElements")));
            });
        }

        private async Task AddSelectedElementsAsync()
        {
            await RunBusyAsync(async () => AddItems(ModelElements, await _gateway.GetSelectedElementsAsync(), Translate("ShadedOnPlane_StatusModelElements")));
        }

        private async Task RunAsync()
        {
            if (SelectedLevel is null)
            {
                StatusMessage = Translate("ShadedOnPlane_SelectLevel");
                return;
            }

            await RunBusyAsync(async () =>
            {
                Reports.Clear();
                ProcessedCount = 0;
                CreatedCount = 0;
                GeometryWarningCount = 0;
                ShadingAreaSquareMeters = 0;
                UpdateCounts();

                ExecutorResult<ShadedOnPlaneRunResult> result = await _gateway.GenerateAsync(
                    [.. ModelElements],
                    [.. LinkedElements],
                    SelectedLevel.ElementId);

                if (!result.IsSuccess)
                {
                    StatusMessage = result.ErrorMessage ?? result.Exception?.Message ?? Translate("ShadedOnPlane_RunFailed");
                    return;
                }

                foreach (ShadedOnPlaneReportItem report in result.Result.Reports)
                {
                    Reports.Add(report);
                }

                ProcessedCount = result.Result.ProcessedElements;
                CreatedCount = result.Result.CreatedElements;
                GeometryWarningCount = result.Result.GeometryWarnings;
                ShadingAreaSquareMeters = result.Result.ShadingAreaSquareMeters;
                StatusMessage = result.Result.StatusMessage;
                UpdateCounts();
            });
        }

        private void AddItems(
            ObservableCollection<ShadedOnPlaneElementItem> target,
            ExecutorResult<IReadOnlyList<ShadedOnPlaneElementItem>> result,
            string label)
        {
            if (!result.IsSuccess)
            {
                StatusMessage = result.ErrorMessage ?? result.Exception?.Message ?? Translate("ShadedOnPlane_StatusGetItemsFailed", label);
                return;
            }

            HashSet<string> existingKeys = [.. target.Select(x => x.Key)];
            int added = 0;
            foreach (ShadedOnPlaneElementItem item in result.Result)
            {
                if (existingKeys.Add(item.Key))
                {
                    target.Add(item);
                    added++;
                }
            }

            StatusMessage = added == 0
                ? Translate("ShadedOnPlane_StatusNoNewItems", label)
                : Translate("ShadedOnPlane_StatusItemsAdded", added, label);
            UpdateCounts();
            CommandManager.InvalidateRequerySuggested();
        }

        private void ClearModelElements()
        {
            ModelElements.Clear();
            SelectedModelElement = null;
            StatusMessage = Translate("ShadedOnPlane_ClearedModel");
            UpdateCounts();
            CommandManager.InvalidateRequerySuggested();
        }

        private void ClearLinkedElements()
        {
            LinkedElements.Clear();
            SelectedLinkedElement = null;
            StatusMessage = Translate("ShadedOnPlane_ClearedLinks");
            UpdateCounts();
            CommandManager.InvalidateRequerySuggested();
        }

        private void ClearReports()
        {
            Reports.Clear();
            SelectedReport = null;
            StatusMessage = Translate("Common_ClearedReport");
            UpdateCounts();
            CommandManager.InvalidateRequerySuggested();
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

        private void UpdateCounts()
        {
            OnPropertyChanged(nameof(ModelElementCount));
            OnPropertyChanged(nameof(LinkedElementCount));
            OnPropertyChanged(nameof(TotalElementCount));
            OnPropertyChanged(nameof(ReportCount));
            OnPropertyChanged(nameof(IssueCount));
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
    }
}
