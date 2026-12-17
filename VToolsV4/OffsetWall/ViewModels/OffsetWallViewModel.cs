// Project: vtools-core
// Component: Offset Wall
// Purpose: Coordinates wall and link selection, calculation options, and update results in the tool window.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using VToolsV4.Core._Class;
using VToolsV4.Core.ViewModels;
using VToolsV4.OffsetWall.Models;
using VToolsV4.OffsetWall.Ports;
using static VToolsV4.Core.LocalizationManager;

namespace VToolsV4.OffsetWall.ViewModels
{
    public sealed class OffsetWallViewModel : ViewModelBase
    {
        private readonly IOffsetWallGateway _gateway;
        private readonly IOffsetWallSettingsStore _settingsStore;
        private bool _isInitialized;
        private bool _isBusy;
        private bool _intersectionDeepChecking;
        private bool _editWallProfile;
        private bool _autoDisjoinWallJoins;
        private bool _skipModifiedTopOffsetWalls;
        private bool _structureInThisModel;
        private bool _structureInLinkedModels;
        private OffsetWallCalculationMode _calculationMode;
        private OffsetWallApplyMode _applyMode;
        private double _baseOffsetMillimeters;
        private double _topOffsetAdditionMillimeters;
        private int _processedCount;
        private int _updatedCount;
        private OffsetWallElementItem? _selectedWall;
        private OffsetWallReportItem? _selectedReport;
        private string _statusMessage = Translate("OffsetWall_InitialStatus");

        public OffsetWallViewModel(IOffsetWallGateway gateway, IOffsetWallSettingsStore settingsStore)
        {
            _gateway = gateway ?? throw new ArgumentNullException(nameof(gateway));
            _settingsStore = settingsStore ?? throw new ArgumentNullException(nameof(settingsStore));

            OffsetWallSettings settings = _settingsStore.Load();
            _intersectionDeepChecking = settings.IntersectionDeepChecking;
            _editWallProfile = settings.EditWallProfile;
            _autoDisjoinWallJoins = settings.AutoDisjoinWallJoins;
            _skipModifiedTopOffsetWalls = settings.SkipModifiedTopOffsetWalls;
            _structureInThisModel = settings.StructureInThisModel;
            _structureInLinkedModels = settings.StructureInLinkedModels;
            _calculationMode = settings.CalculationMode;
            _applyMode = settings.ApplyMode;
            _baseOffsetMillimeters = settings.BaseOffsetMillimeters;
            _topOffsetAdditionMillimeters = settings.TopOffsetAdditionMillimeters;

            Walls = [];
            Links = [];
            Reports = [];
            CalculationModeOptions =
            [
                new OffsetWallCalculationModeOption(OffsetWallCalculationMode.Legacy, Translate("OffsetWall_LegacyMode")),
                new OffsetWallCalculationModeOption(OffsetWallCalculationMode.Smart, Translate("OffsetWall_SmartMode"))
            ];
            ApplyModeOptions =
            [
                new OffsetWallApplyModeOption(OffsetWallApplyMode.AddToExisting, Translate("OffsetWall_AddMode")),
                new OffsetWallApplyModeOption(OffsetWallApplyMode.SetExact, Translate("OffsetWall_SetMode"))
            ];

            PickWallsCommand = new RelayCommand(async parameter => await PickWallsAsync(parameter), _ => CanUseDocument());
            AddSelectedWallsCommand = new RelayCommand(async _ => await AddSelectedWallsAsync(), _ => CanUseDocument());
            RefreshLinksCommand = new RelayCommand(async _ => await RefreshLinksAsync(), _ => CanUseDocument());
            RunCommand = new RelayCommand(async _ => await RunAsync(), _ => CanRun());
            ClearCommand = new RelayCommand(_ => Clear(), _ => CanClear());
            ShowSelectedWallCommand = new RelayCommand(async _ => await ShowSelectedWallAsync(), _ => SelectedWall is not null && !_isBusy);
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

        public ObservableCollection<OffsetWallElementItem> Walls { get; }
        public ObservableCollection<OffsetWallLinkItem> Links { get; }
        public ObservableCollection<OffsetWallReportItem> Reports { get; }
        public IReadOnlyList<OffsetWallCalculationModeOption> CalculationModeOptions { get; }
        public IReadOnlyList<OffsetWallApplyModeOption> ApplyModeOptions { get; }

        public ICommand PickWallsCommand { get; }
        public ICommand AddSelectedWallsCommand { get; }
        public ICommand RefreshLinksCommand { get; }
        public ICommand RunCommand { get; }
        public ICommand ClearCommand { get; }
        public ICommand ShowSelectedWallCommand { get; }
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

        public bool IntersectionDeepChecking
        {
            get => _intersectionDeepChecking;
            set
            {
                if (SetProperty(ref _intersectionDeepChecking, value))
                {
                    CommandManager.InvalidateRequerySuggested();
                }
            }
        }

        public bool EditWallProfile
        {
            get => _editWallProfile;
            set
            {
                if (SetProperty(ref _editWallProfile, value))
                {
                    CommandManager.InvalidateRequerySuggested();
                }
            }
        }

        public bool AutoDisjoinWallJoins
        {
            get => _autoDisjoinWallJoins;
            set
            {
                if (SetProperty(ref _autoDisjoinWallJoins, value))
                {
                    CommandManager.InvalidateRequerySuggested();
                }
            }
        }

        public bool SkipModifiedTopOffsetWalls
        {
            get => _skipModifiedTopOffsetWalls;
            set
            {
                if (SetProperty(ref _skipModifiedTopOffsetWalls, value))
                {
                    CommandManager.InvalidateRequerySuggested();
                }
            }
        }

        public bool StructureInThisModel
        {
            get => _structureInThisModel;
            set
            {
                if (SetProperty(ref _structureInThisModel, value))
                {
                    CommandManager.InvalidateRequerySuggested();
                }
            }
        }

        public bool StructureInLinkedModels
        {
            get => _structureInLinkedModels;
            set
            {
                if (SetProperty(ref _structureInLinkedModels, value))
                {
                    OnPropertyChanged(nameof(SelectedLinkCount));
                    CommandManager.InvalidateRequerySuggested();
                }
            }
        }

        public OffsetWallCalculationMode CalculationMode
        {
            get => _calculationMode;
            set
            {
                if (SetProperty(ref _calculationMode, value))
                {
                    CommandManager.InvalidateRequerySuggested();
                }
            }
        }

        public OffsetWallApplyMode ApplyMode
        {
            get => _applyMode;
            set
            {
                if (SetProperty(ref _applyMode, value))
                {
                    CommandManager.InvalidateRequerySuggested();
                }
            }
        }

        public double BaseOffsetMillimeters
        {
            get => _baseOffsetMillimeters;
            set
            {
                if (SetProperty(ref _baseOffsetMillimeters, value))
                {
                    CommandManager.InvalidateRequerySuggested();
                }
            }
        }

        public double TopOffsetAdditionMillimeters
        {
            get => _topOffsetAdditionMillimeters;
            set
            {
                if (SetProperty(ref _topOffsetAdditionMillimeters, value))
                {
                    CommandManager.InvalidateRequerySuggested();
                }
            }
        }

        public OffsetWallElementItem? SelectedWall
        {
            get => _selectedWall;
            set
            {
                if (SetProperty(ref _selectedWall, value))
                {
                    CommandManager.InvalidateRequerySuggested();
                }
            }
        }

        public OffsetWallReportItem? SelectedReport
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

        public int WallCount => Walls.Count;
        public int LinkCount => Links.Count;
        public int SelectedLinkCount => Links.Count(x => x.IsSelected);
        public int ReportCount => Reports.Count;

        public int IssueCount => Reports.Count(x => x.IsIssue);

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

        public async Task InitializeAsync()
        {
            if (_isInitialized)
            {
                return;
            }

            _isInitialized = true;
            await RefreshLinksAsync();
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

        private async Task PickWallsAsync(object? parameter)
        {
            await WithHiddenWindowAsync(parameter, async () =>
            {
                await RunBusyAsync(async () => AddWallItems(await _gateway.PickWallsAsync(CurrentWallIds())));
            });
        }

        private async Task AddSelectedWallsAsync()
        {
            await RunBusyAsync(async () => AddWallItems(await _gateway.GetSelectedWallsAsync(CurrentWallIds())));
        }

        private async Task RefreshLinksAsync()
        {
            await RunBusyAsync(async () =>
            {
                HashSet<long> selectedIds = [.. Links.Where(x => x.IsSelected).Select(x => x.LinkInstanceId)];
                UnsubscribeLinkHandlers();
                Links.Clear();

                ExecutorResult<IReadOnlyList<OffsetWallLinkItem>> result = await _gateway.LoadLinkedModelsAsync();
                if (!result.IsSuccess)
                {
                    StatusMessage = result.ErrorMessage ?? result.Exception?.Message ?? Translate("OffsetWall_LoadLinksFailed");
                    return;
                }

                foreach (OffsetWallLinkItem link in result.Result)
                {
                    link.IsSelected = selectedIds.Contains(link.LinkInstanceId);
                    link.PropertyChanged += OnLinkPropertyChanged;
                    Links.Add(link);
                }

                StatusMessage = Links.Count == 0
                    ? Translate("Common_NoLoadedLinks")
                    : Translate("Common_LinkedModelsLoaded", Links.Count);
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

                ExecutorResult<OffsetWallRunResult> result = await _gateway.RunOffsetAsync(
                    [.. Walls],
                    CurrentSettings(),
                    SelectedLinkIds()
                );

                if (!result.IsSuccess)
                {
                    StatusMessage = result.ErrorMessage ?? result.Exception?.Message ?? Translate("OffsetWall_RunFailed");
                    return;
                }

                ReplaceWalls(result.Result.RefreshedWalls);
                foreach (OffsetWallReportItem report in result.Result.Reports)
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
            Walls.Clear();
            Reports.Clear();
            SelectedWall = null;
            SelectedReport = null;
            ProcessedCount = 0;
            UpdatedCount = 0;
            StatusMessage = Translate("OffsetWall_Cleared");
            UpdateCounts();
            CommandManager.InvalidateRequerySuggested();
        }

        private async Task ShowSelectedWallAsync()
        {
            if (SelectedWall is not null)
            {
                await _gateway.ShowElementsAsync([SelectedWall.ElementId]);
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

        private void AddWallItems(ExecutorResult<IReadOnlyList<OffsetWallElementItem>> result)
        {
            if (!result.IsSuccess)
            {
                StatusMessage = result.ErrorMessage ?? result.Exception?.Message ?? Translate("OffsetWall_GetWallsFailed");
                return;
            }

            HashSet<long> existingIds = [.. Walls.Select(x => x.ElementId)];
            int added = 0;
            foreach (OffsetWallElementItem item in result.Result)
            {
                if (existingIds.Add(item.ElementId))
                {
                    Walls.Add(item);
                    added++;
                }
            }

            StatusMessage = added == 0
                ? Translate("OffsetWall_NoNewWalls")
                : Translate("OffsetWall_WallsAdded", added);
            UpdateCounts();
            CommandManager.InvalidateRequerySuggested();
        }

        private void ReplaceWalls(IReadOnlyList<OffsetWallElementItem> refreshedWalls)
        {
            long? selectedId = SelectedWall?.ElementId;
            Walls.Clear();
            foreach (OffsetWallElementItem wall in refreshedWalls)
            {
                Walls.Add(wall);
            }

            SelectedWall = selectedId.HasValue
                ? Walls.FirstOrDefault(x => x.ElementId == selectedId.Value)
                : null;
            UpdateCounts();
        }

        private void OnLinkPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(OffsetWallLinkItem.IsSelected))
            {
                OnPropertyChanged(nameof(SelectedLinkCount));
                CommandManager.InvalidateRequerySuggested();
            }
        }

        private void UnsubscribeLinkHandlers()
        {
            foreach (OffsetWallLinkItem link in Links)
            {
                link.PropertyChanged -= OnLinkPropertyChanged;
            }
        }

        private IReadOnlyCollection<long> CurrentWallIds()
        {
            return [.. Walls.Select(x => x.ElementId)];
        }

        private IReadOnlyCollection<long> SelectedLinkIds()
        {
            return StructureInLinkedModels
                ? [.. Links.Where(x => x.IsSelected).Select(x => x.LinkInstanceId)]
                : [];
        }

        private OffsetWallSettings CurrentSettings()
        {
            return new OffsetWallSettings
            {
                IntersectionDeepChecking = IntersectionDeepChecking,
                EditWallProfile = EditWallProfile,
                AutoDisjoinWallJoins = AutoDisjoinWallJoins,
                SkipModifiedTopOffsetWalls = SkipModifiedTopOffsetWalls,
                StructureInThisModel = StructureInThisModel,
                StructureInLinkedModels = StructureInLinkedModels,
                CalculationMode = CalculationMode,
                ApplyMode = ApplyMode,
                BaseOffsetMillimeters = BaseOffsetMillimeters,
                TopOffsetAdditionMillimeters = TopOffsetAdditionMillimeters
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
            OnPropertyChanged(nameof(WallCount));
            OnPropertyChanged(nameof(LinkCount));
            OnPropertyChanged(nameof(SelectedLinkCount));
            OnPropertyChanged(nameof(ReportCount));
            OnPropertyChanged(nameof(IssueCount));
        }

        private bool CanUseDocument()
        {
            return !_isBusy && _gateway.HasActiveDocument();
        }

        private bool CanRun()
        {
            return !_isBusy
                && _gateway.HasActiveDocument()
                && Walls.Count > 0
                && HasStructureSource();
        }

        private bool CanClear()
        {
            return !_isBusy && (Walls.Count > 0 || Reports.Count > 0);
        }

        private bool HasStructureSource()
        {
            return StructureInThisModel
                || (StructureInLinkedModels && Links.Any(x => x.IsSelected));
        }
    }

    public sealed class OffsetWallCalculationModeOption
    {
        public OffsetWallCalculationModeOption(OffsetWallCalculationMode value, string label)
        {
            Value = value;
            Label = label;
        }

        public OffsetWallCalculationMode Value { get; }
        public string Label { get; }
    }

    public sealed class OffsetWallApplyModeOption
    {
        public OffsetWallApplyModeOption(OffsetWallApplyMode value, string label)
        {
            Value = value;
            Label = label;
        }

        public OffsetWallApplyMode Value { get; }
        public string Label { get; }
    }
}
