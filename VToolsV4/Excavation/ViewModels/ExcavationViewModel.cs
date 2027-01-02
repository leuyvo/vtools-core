// Project: vtools-core
// Component: Excavation
// Purpose: Coordinates terrain and zone selection, volume generation, and results in the tool window.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using VToolsV4.Core._Class;
using VToolsV4.Core.ViewModels;
using VToolsV4.Core.Views;
using VToolsV4.Excavation.Models;
using VToolsV4.Excavation.Ports;
using static VToolsV4.Core.LocalizationManager;

namespace VToolsV4.Excavation.ViewModels
{
    public sealed class ExcavationViewModel : ViewModelBase
    {
        private readonly IExcavationGateway _gateway;
        private readonly IExcavationSettingsStore _settingsStore;

        private bool _isBusy;
        private bool _createExcavationVolume;
        private bool _createBackfillVolume;
        private ColorOption _selectedExcavationColor;
        private ColorOption _selectedBackfillColor;
        private ExcavationElementItem? _selectedTopo;
        private ExcavationElementItem? _selectedZone;
        private ExcavationReportItem? _selectedReport;
        private string _statusMessage = Translate("Excavation_InitialStatus");
        private int _createdVolumeCount;
        private int _issueCount;
        private double _excavationVolume;
        private double _backfillVolume;

        public ExcavationViewModel(IExcavationGateway gateway, IExcavationSettingsStore settingsStore)
        {
            _gateway = gateway ?? throw new ArgumentNullException(nameof(gateway));
            _settingsStore = settingsStore ?? throw new ArgumentNullException(nameof(settingsStore));

            ColorOptions =
            [
                new ColorOption(Translate("Color_Blue"), "#FF0000FF"),
                new ColorOption(Translate("Color_Red"), "#FFFF0000"),
                new ColorOption(Translate("Color_Amber"), "#FFFFC107"),
                new ColorOption(Translate("Color_Green"), "#FF2E7D32"),
                new ColorOption(Translate("Color_Cyan"), "#FF00838F"),
                new ColorOption(Translate("Color_Purple"), "#FF6A1B9A")
            ];

            ExcavationSettings settings = _settingsStore.Load();
            _createExcavationVolume = settings.CreateExcavationVolume;
            _createBackfillVolume = settings.CreateBackfillVolume;
            _selectedExcavationColor = FindColor(settings.ExcavationColor) ?? ColorOptions[0];
            _selectedBackfillColor = FindColor(settings.BackfillColor) ?? ColorOptions[1];

            Topos = [];
            Zones = [];
            Reports = [];

            PickToposCommand = new RelayCommand(async parameter => await PickToposAsync(parameter), _ => CanUseDocument());
            PickZonesCommand = new RelayCommand(async parameter => await PickZonesAsync(parameter), _ => CanUseDocument());
            AddSelectedToposCommand = new RelayCommand(async _ => await AddSelectedToposAsync(), _ => CanUseDocument());
            AddSelectedZonesCommand = new RelayCommand(async _ => await AddSelectedZonesAsync(), _ => CanUseDocument());
            RunCommand = new RelayCommand(async _ => await RunAsync(), _ => CanRun());
            ClearCommand = new RelayCommand(_ => Clear(), _ => CanClear());
            ShowSelectedTopoCommand = new RelayCommand(async _ => await ShowSelectedTopoAsync(), _ => SelectedTopo is not null && !_isBusy);
            ShowSelectedZoneCommand = new RelayCommand(async _ => await ShowSelectedZoneAsync(), _ => SelectedZone is not null && !_isBusy);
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

        public ObservableCollection<ExcavationElementItem> Topos { get; }
        public ObservableCollection<ExcavationElementItem> Zones { get; }
        public ObservableCollection<ExcavationReportItem> Reports { get; }
        public ObservableCollection<ColorOption> ColorOptions { get; }
        private readonly HashSet<long> _evaluatedZones = [];

        public IReadOnlyList<ExcavationZoneSummary> ZoneSummaries
        {
            get
            {
                var reportsByZone = Reports.ToLookup(report => report.ZoneId ?? report.MainElementId);
                return Zones.Select(zone =>
                {
                    var reports = reportsByZone[zone.ElementId];
                    var cut = reports.Where(report => report.ExcavationCubicMeters.HasValue).Select(report => report.ExcavationCubicMeters).ToList();
                    var fill = reports.Where(report => report.BackfillCubicMeters.HasValue).Select(report => report.BackfillCubicMeters).ToList();
                    bool hasVolume = cut.Count > 0 || fill.Count > 0;
                    string status = reports.Any(report => report.IsIssue)
                        ? Translate(hasVolume ? "Excavation_ZonePartial" : "Excavation_ZoneIssues")
                        : hasVolume ? Translate("Common_Created")
                        : Translate(_evaluatedZones.Contains(zone.ElementId) ? "Excavation_ZoneNoOutput" : "Excavation_ZonePending");
                    return new ExcavationZoneSummary(zone, cut.Count > 0 ? cut.Sum() : null, fill.Count > 0 ? fill.Sum() : null, status);
                }).ToList();
            }
        }

        public bool IsBusy
        {
            get => _isBusy;
            private set => SetProperty(ref _isBusy, value);
        }

        public bool CreateExcavationVolume
        {
            get => _createExcavationVolume;
            set
            {
                if (SetProperty(ref _createExcavationVolume, value))
                {
                    CommandManager.InvalidateRequerySuggested();
                }
            }
        }

        public bool CreateBackfillVolume
        {
            get => _createBackfillVolume;
            set
            {
                if (SetProperty(ref _createBackfillVolume, value))
                {
                    CommandManager.InvalidateRequerySuggested();
                }
            }
        }

        public ColorOption SelectedExcavationColor
        {
            get => _selectedExcavationColor;
            set
            {
                if (SetProperty(ref _selectedExcavationColor, value))
                {
                    OnPropertyChanged(nameof(ExcavationColorBrush));
                }
            }
        }

        public ColorOption SelectedBackfillColor
        {
            get => _selectedBackfillColor;
            set
            {
                if (SetProperty(ref _selectedBackfillColor, value))
                {
                    OnPropertyChanged(nameof(BackfillColorBrush));
                }
            }
        }

        public Brush ExcavationColorBrush => SelectedExcavationColor.Brush;
        public Brush BackfillColorBrush => SelectedBackfillColor.Brush;

        public ExcavationElementItem? SelectedTopo
        {
            get => _selectedTopo;
            set => SetProperty(ref _selectedTopo, value);
        }

        public ExcavationElementItem? SelectedZone
        {
            get => _selectedZone;
            set => SetProperty(ref _selectedZone, value);
        }

        public ExcavationReportItem? SelectedReport
        {
            get => _selectedReport;
            set => SetProperty(ref _selectedReport, value);
        }

        public string StatusMessage
        {
            get => _statusMessage;
            private set => SetProperty(ref _statusMessage, value);
        }

        public int TopoCount => Topos.Count;
        public int ZoneCount => Zones.Count;

        public int CreatedVolumeCount
        {
            get => _createdVolumeCount;
            private set => SetProperty(ref _createdVolumeCount, value);
        }

        public int IssueCount
        {
            get => _issueCount;
            private set => SetProperty(ref _issueCount, value);
        }

        public double ExcavationVolume
        {
            get => _excavationVolume;
            private set => SetProperty(ref _excavationVolume, value);
        }

        public double BackfillVolume
        {
            get => _backfillVolume;
            private set => SetProperty(ref _backfillVolume, value);
        }

        public ICommand PickToposCommand { get; }
        public ICommand PickZonesCommand { get; }
        public ICommand AddSelectedToposCommand { get; }
        public ICommand AddSelectedZonesCommand { get; }
        public ICommand RunCommand { get; }
        public ICommand ClearCommand { get; }
        public ICommand ShowSelectedTopoCommand { get; }
        public ICommand ShowSelectedZoneCommand { get; }
        public ICommand ShowSelectedReportCommand { get; }
        public ICommand CloseCommand { get; }

        public void SaveSettings()
        {
            _settingsStore.Save(CurrentSettings());
        }

        private async Task PickToposAsync(object? parameter)
        {
            await RevitSelectionWindow.RunAsync(parameter, async () =>
            {
                await RunBusyAsync(async () =>
                {
                    AddTopoItems(await _gateway.PickToposAsync(CurrentTopoIds()));
                });
            });
        }

        private async Task PickZonesAsync(object? parameter)
        {
            await RevitSelectionWindow.RunAsync(parameter, async () =>
            {
                await RunBusyAsync(async () =>
                {
                    AddZoneItems(await _gateway.PickZonesAsync(CurrentZoneIds()));
                });
            });
        }

        private async Task AddSelectedToposAsync()
        {
            await RunBusyAsync(async () => AddTopoItems(await _gateway.GetSelectedToposAsync(CurrentTopoIds())));
        }

        private async Task AddSelectedZonesAsync()
        {
            await RunBusyAsync(async () => AddZoneItems(await _gateway.GetSelectedZonesAsync(CurrentZoneIds())));
        }

        private async Task RunAsync()
        {
            await RunBusyAsync(async () =>
            {
                SaveSettings();
                Reports.Clear();
                _evaluatedZones.Clear();
                IssueCount = 0;
                CreatedVolumeCount = 0;
                ExcavationVolume = 0;
                BackfillVolume = 0;

                List<ExcavationElementItem> zones = [.. Zones];
                ExecutorResult<ExcavationResult> result = await _gateway.CreateVolumesAsync([.. Topos], zones, CurrentSettings());
                if (!result.IsSuccess)
                {
                    StatusMessage = result.ErrorMessage ?? result.Exception?.Message ?? Translate("Excavation_RunFailed");
                    if (result.Result is not null)
                    {
                        AddReports(result.Result.Reports);
                    }
                    return;
                }

                _evaluatedZones.UnionWith(zones.Select(zone => zone.ElementId));
                AddReports(result.Result.Reports);
                CreatedVolumeCount = result.Result.CreatedVolumes;
                IssueCount = Reports.Count(x => x.IsIssue);
                ExcavationVolume = _gateway.ConvertCubicFeetToCubicMeters(result.Result.ExcavationVolumeInternal);
                BackfillVolume = _gateway.ConvertCubicFeetToCubicMeters(result.Result.BackfillVolumeInternal);
                StatusMessage = Translate("Excavation_RunSummary", result.Result.ProcessedZones, Zones.Count, CreatedVolumeCount);
            });
        }

        private void Clear()
        {
            Topos.Clear();
            Zones.Clear();
            Reports.Clear();
            _evaluatedZones.Clear();
            SelectedTopo = null;
            SelectedZone = null;
            SelectedReport = null;
            CreatedVolumeCount = 0;
            IssueCount = 0;
            ExcavationVolume = 0;
            BackfillVolume = 0;
            StatusMessage = Translate("Excavation_Cleared");
            UpdateCounts();
            CommandManager.InvalidateRequerySuggested();
        }

        private async Task ShowSelectedTopoAsync()
        {
            if (SelectedTopo is not null)
            {
                await _gateway.ShowElementsAsync([SelectedTopo.ElementId]);
            }
        }

        private async Task ShowSelectedZoneAsync()
        {
            if (SelectedZone is not null)
            {
                await _gateway.ShowElementsAsync([SelectedZone.ElementId]);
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

            if (SelectedReport.ZoneId is long zoneId)
            {
                ids.Add(zoneId);
            }

            ids.AddRange(SelectedReport.TerrainIds);
            await _gateway.ShowElementsAsync(ids.Distinct().ToList());
        }

        private void AddTopoItems(ExecutorResult<IReadOnlyList<ExcavationElementItem>> result)
        {
            AddItems(result, Topos, Translate("Excavation_LabelTopo"));
        }

        private void AddZoneItems(ExecutorResult<IReadOnlyList<ExcavationElementItem>> result)
        {
            AddItems(result, Zones, Translate("Excavation_LabelZone"));
        }

        private void AddItems(
            ExecutorResult<IReadOnlyList<ExcavationElementItem>> result,
            ObservableCollection<ExcavationElementItem> target,
            string label)
        {
            if (!result.IsSuccess)
            {
                StatusMessage = result.ErrorMessage ?? result.Exception?.Message ?? Translate("Excavation_GetItemsFailed", label);
                return;
            }

            HashSet<long> existingIds = [.. target.Select(x => x.ElementId)];
            int added = 0;
            foreach (ExcavationElementItem item in result.Result)
            {
                if (existingIds.Add(item.ElementId))
                {
                    target.Add(item);
                    added++;
                }
            }

            StatusMessage = Translate("Excavation_ItemsAdded", added, label);
            UpdateCounts();
            CommandManager.InvalidateRequerySuggested();
        }

        private void AddReports(IEnumerable<ExcavationReportItem> reports)
        {
            foreach (ExcavationReportItem report in reports)
            {
                Reports.Add(report);
            }

            IssueCount = Reports.Count(x => x.IsIssue);
        }

        private IReadOnlyCollection<long> CurrentTopoIds()
        {
            return [.. Topos.Select(x => x.ElementId)];
        }

        private IReadOnlyCollection<long> CurrentZoneIds()
        {
            return [.. Zones.Select(x => x.ElementId)];
        }

        private ExcavationSettings CurrentSettings()
        {
            return new ExcavationSettings
            {
                CreateExcavationVolume = CreateExcavationVolume,
                CreateBackfillVolume = CreateBackfillVolume,
                ExcavationColor = SelectedExcavationColor.Hex,
                BackfillColor = SelectedBackfillColor.Hex
            };
        }

        private ColorOption? FindColor(string hex)
        {
            return ColorOptions.FirstOrDefault(x => string.Equals(x.Hex, hex, StringComparison.OrdinalIgnoreCase));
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
            OnPropertyChanged(nameof(ZoneSummaries));
            OnPropertyChanged(nameof(TopoCount));
            OnPropertyChanged(nameof(ZoneCount));
        }

        private bool CanUseDocument()
        {
            return !_isBusy && _gateway.HasActiveDocument();
        }

        private bool CanRun()
        {
            return !_isBusy
                && _gateway.HasActiveDocument()
                && Topos.Count > 0
                && Zones.Count > 0
                && (CreateExcavationVolume || CreateBackfillVolume);
        }

        private bool CanClear()
        {
            return !_isBusy && (Topos.Count > 0 || Zones.Count > 0 || Reports.Count > 0);
        }
    }
}
