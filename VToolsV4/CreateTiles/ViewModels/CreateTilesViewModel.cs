// Project: vtools-core
// Component: Create Tiles
// Purpose: Coordinates tile family selection, positioning tile placement, and tile generation in the tool window.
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
using VToolsV4.CreateTiles.Models;
using VToolsV4.CreateTiles.Ports;
using static VToolsV4.Core.LocalizationManager;

namespace VToolsV4.CreateTiles.ViewModels
{
    public sealed class CreateTilesViewModel : ViewModelBase
    {
        private readonly ICreateTilesGateway _gateway;
        private readonly ICreateTilesSettingsStore _settingsStore;
        private readonly List<TileTypeInfo> _allTileTypes = [];

        private bool _isBusy;
        private string _statusMessage = Translate("CreateTiles_InitialStatus");
        private TileFamilyInfo? _selectedFamily;
        private TileTypeInfo? _selectedTileType;
        private TileElementItem? _selectedTile;
        private RoomFloorItem? _selectedRoomFloorItem;
        private TileReportItem? _selectedReport;
        private int _selectedTileCount;
        private int _appliedTileCount;
        private int _reportCount;
        private int _issueCount;
        private int _placedTileCount;
        private int _createdTileCount;
        private int _staggeredValue;
        private double _fromHeight;
        private double _toHeight;

        public CreateTilesViewModel(ICreateTilesGateway gateway, ICreateTilesSettingsStore settingsStore)
        {
            _gateway = gateway ?? throw new ArgumentNullException(nameof(gateway));
            _settingsStore = settingsStore ?? throw new ArgumentNullException(nameof(settingsStore));

            TileSettings settings = _settingsStore.Load();
            _staggeredValue = settings.StaggeredValue;
            _fromHeight = settings.FromHeight;
            _toHeight = settings.ToHeight;

            PositioningTiles = [];
            Families = [];
            AvailableTileTypes = [];
            RoomFloorItems = [];
            Reports = [];

            InitializeCommand = new RelayCommand(async _ => await InitializeAsync(), _ => !_isBusy);
            RefreshFamiliesCommand = new RelayCommand(async _ => await InitializeAsync(), _ => !_isBusy);
            PickPositioningTilesCommand = new RelayCommand(async parameter => await PickPositioningTilesAsync(parameter), _ => CanUseDocument());
            GetSelectedTilesCommand = new RelayCommand(async _ => await GetSelectedTilesAsync(), _ => CanUseDocument());
            AddTilesByTypeCommand = new RelayCommand(async _ => await AddTilesByTypeAsync(), _ => CanAddTilesByType());
            PickRoomFloorCommand = new RelayCommand(async parameter => await PickRoomFloorAsync(parameter), _ => CanPickRoomFloor());
            PlaceOriginTilesCommand = new RelayCommand(async _ => await PlaceOriginTilesAsync(), _ => CanPlaceOriginTiles());
            RunCommand = new RelayCommand(async _ => await RunAsync(), _ => CanRun());
            CheckAllCommand = new RelayCommand(_ => SetAllApplied(true), _ => PositioningTiles.Count > 0 && !_isBusy);
            UncheckAllCommand = new RelayCommand(_ => SetAllApplied(false), _ => PositioningTiles.Count > 0 && !_isBusy);
            ClearCommand = new RelayCommand(_ => Clear(), _ => CanClear());
            ShowSelectedTileCommand = new RelayCommand(async _ => await ShowSelectedTileAsync(), _ => SelectedTile is not null && !_isBusy);
            ShowSelectedRoomFloorCommand = new RelayCommand(async _ => await ShowSelectedRoomFloorAsync(), _ => SelectedRoomFloorItem is not null && !_isBusy);
            ShowReportElementsCommand = new RelayCommand(async _ => await ShowReportElementsAsync(), _ => SelectedReport is not null && !_isBusy);
            LoadSampleTileCommand = new RelayCommand(async _ => await LoadSampleTileAsync(), _ => CanUseDocument());
            CloseCommand = new RelayCommand(parameter =>
            {
                if (parameter is Window window)
                {
                    window.Close();
                }
            });
        }

        public ObservableCollection<TileElementItem> PositioningTiles { get; }
        public ObservableCollection<TileFamilyInfo> Families { get; }
        public ObservableCollection<TileTypeInfo> AvailableTileTypes { get; }
        public ObservableCollection<RoomFloorItem> RoomFloorItems { get; }
        public ObservableCollection<TileReportItem> Reports { get; }

        public TileFamilyInfo? SelectedFamily
        {
            get => _selectedFamily;
            set
            {
                if (SetProperty(ref _selectedFamily, value))
                {
                    UpdateAvailableTileTypes();
                }
            }
        }

        public TileTypeInfo? SelectedTileType
        {
            get => _selectedTileType;
            set => SetProperty(ref _selectedTileType, value);
        }

        public TileElementItem? SelectedTile
        {
            get => _selectedTile;
            set => SetProperty(ref _selectedTile, value);
        }

        public RoomFloorItem? SelectedRoomFloorItem
        {
            get => _selectedRoomFloorItem;
            set => SetProperty(ref _selectedRoomFloorItem, value);
        }

        public TileReportItem? SelectedReport
        {
            get => _selectedReport;
            set => SetProperty(ref _selectedReport, value);
        }

        public bool IsBusy
        {
            get => _isBusy;
            private set => SetProperty(ref _isBusy, value);
        }

        public string StatusMessage
        {
            get => _statusMessage;
            private set => SetProperty(ref _statusMessage, value);
        }

        public int SelectedTileCount
        {
            get => _selectedTileCount;
            private set => SetProperty(ref _selectedTileCount, value);
        }

        public int AppliedTileCount
        {
            get => _appliedTileCount;
            private set => SetProperty(ref _appliedTileCount, value);
        }

        public int ReportCount
        {
            get => _reportCount;
            private set
            {
                if (SetProperty(ref _reportCount, value))
                {
                    OnPropertyChanged(nameof(HasReports));
                }
            }
        }

        public int IssueCount
        {
            get => _issueCount;
            private set => SetProperty(ref _issueCount, value);
        }

        public int PlacedTileCount
        {
            get => _placedTileCount;
            private set => SetProperty(ref _placedTileCount, value);
        }

        public int CreatedTileCount
        {
            get => _createdTileCount;
            private set => SetProperty(ref _createdTileCount, value);
        }

        public bool HasReports => ReportCount > 0;

        public int StaggeredValue
        {
            get => _staggeredValue;
            set => SetProperty(ref _staggeredValue, MathCompat.Clamp(value, 0, 100));
        }

        public double FromHeight
        {
            get => _fromHeight;
            set => SetProperty(ref _fromHeight, value);
        }

        public double ToHeight
        {
            get => _toHeight;
            set => SetProperty(ref _toHeight, value);
        }

        public ICommand InitializeCommand { get; }
        public ICommand RefreshFamiliesCommand { get; }
        public ICommand PickPositioningTilesCommand { get; }
        public ICommand GetSelectedTilesCommand { get; }
        public ICommand AddTilesByTypeCommand { get; }
        public ICommand PickRoomFloorCommand { get; }
        public ICommand PlaceOriginTilesCommand { get; }
        public ICommand RunCommand { get; }
        public ICommand CheckAllCommand { get; }
        public ICommand UncheckAllCommand { get; }
        public ICommand ClearCommand { get; }
        public ICommand ShowSelectedTileCommand { get; }
        public ICommand ShowSelectedRoomFloorCommand { get; }
        public ICommand ShowReportElementsCommand { get; }
        public ICommand LoadSampleTileCommand { get; }
        public ICommand CloseCommand { get; }

        private async Task InitializeAsync()
        {
            await RunBusyAsync(async () =>
            {
                if (await LoadFamilyCatalogCoreAsync())
                {
                    StatusMessage = Translate("CreateTiles_FamiliesLoaded", Families.Count);
                }
            });
        }

        private async Task PickPositioningTilesAsync(object? parameter)
        {
            await WithHiddenWindowAsync(parameter, async () =>
            {
                await RunBusyAsync(async () =>
                {
                    var result = await _gateway.PickPositioningTilesAsync(GetCurrentTileIds());
                    AddTileItems(result);
                });
            });
        }

        private async Task GetSelectedTilesAsync()
        {
            await RunBusyAsync(async () =>
            {
                var result = await _gateway.GetSelectedPositioningTilesAsync(GetCurrentTileIds());
                AddTileItems(result);
            });
        }

        private async Task AddTilesByTypeAsync()
        {
            if (SelectedTileType is null)
            {
                return;
            }

            await RunBusyAsync(async () =>
            {
                var result = await _gateway.GetPositioningTilesByTypeAsync([SelectedTileType.Id], GetCurrentTileIds());
                AddTileItems(result);
            });
        }

        private async Task PickRoomFloorAsync(object? parameter)
        {
            if (SelectedTileType is null)
            {
                StatusMessage = Translate("CreateTiles_SelectType");
                return;
            }

            await WithHiddenWindowAsync(parameter, async () =>
            {
                await RunBusyAsync(async () =>
                {
                    var result = await _gateway.PickRoomFloorElementsAsync(SelectedTileType.Id, GetCurrentRoomFloorIds());
                    if (!result.IsSuccess)
                    {
                        StatusMessage = result.ErrorMessage ?? result.Exception?.Message ?? Translate("CreateTiles_PickRoomsFailed");
                        return;
                    }

                    foreach (RoomFloorItem item in result.Result)
                    {
                        RoomFloorItems.Add(item);
                    }

                    StatusMessage = Translate("CreateTiles_RoomsAdded", result.Result.Count);
                    UpdateCounts();
                });
            });
        }

        private async Task PlaceOriginTilesAsync()
        {
            await RunBusyAsync(async () =>
            {
                var result = await _gateway.PlaceOriginTilesAsync([.. RoomFloorItems]);
                if (!result.IsSuccess)
                {
                    StatusMessage = result.ErrorMessage ?? result.Exception?.Message ?? Translate("CreateTiles_PlacementFailed");
                    return;
                }

                RoomFloorItems.Clear();
                foreach (RoomFloorItem item in result.Result.UpdatedItems)
                {
                    RoomFloorItems.Add(item);
                }

                PlacedTileCount = result.Result.CreatedTileItems.Count;
                int added = AddDistinctTiles(result.Result.CreatedTileItems);
                StatusMessage = Translate("CreateTiles_PlacementSummary", result.Result.Message, added);
                UpdateCounts();
                CommandManager.InvalidateRequerySuggested();
            });
        }

        private async Task RunAsync()
        {
            await RunBusyAsync(async () =>
            {
                SaveSettings();
                Reports.Clear();
                CreatedTileCount = 0;
                UpdateCounts();

                var result = await _gateway.CreateTilesAsync([.. PositioningTiles], CurrentSettings());
                if (!result.IsSuccess)
                {
                    StatusMessage = result.ErrorMessage ?? result.Exception?.Message ?? Translate("CreateTiles_RunFailed");
                    return;
                }

                foreach (TileReportItem report in result.Result.Reports)
                {
                    Reports.Add(report);
                }

                CreatedTileCount = result.Result.CreatedTiles;
                ReportCount = Reports.Count;
                StatusMessage = Translate("CreateTiles_RunSummary", result.Result.CreatedTiles, result.Result.ValidElements, result.Result.TotalElements);
                UpdateCounts();
            });
        }

        private void SetAllApplied(bool isApplied)
        {
            foreach (TileElementItem item in PositioningTiles)
            {
                item.IsApplied = isApplied;
            }

            UpdateCounts();
        }

        private void Clear()
        {
            PositioningTiles.Clear();
            RoomFloorItems.Clear();
            Reports.Clear();
            SelectedTile = null;
            SelectedRoomFloorItem = null;
            SelectedReport = null;
            PlacedTileCount = 0;
            CreatedTileCount = 0;
            ReportCount = 0;
            IssueCount = 0;
            StatusMessage = Translate("CreateTiles_Cleared");
            UpdateCounts();
            CommandManager.InvalidateRequerySuggested();
        }

        private async Task ShowSelectedTileAsync()
        {
            if (SelectedTile is not null)
            {
                await _gateway.ShowElementsAsync([SelectedTile.ElementId]);
            }
        }

        private async Task ShowSelectedRoomFloorAsync()
        {
            if (SelectedRoomFloorItem is not null)
            {
                List<long> ids = [SelectedRoomFloorItem.ElementId];
                if (SelectedRoomFloorItem.CreatedTileId > 0)
                {
                    ids.Add(SelectedRoomFloorItem.CreatedTileId);
                }

                await _gateway.ShowElementsAsync(ids);
            }
        }

        private async Task ShowReportElementsAsync()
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

        private async Task LoadSampleTileAsync()
        {
            await RunBusyAsync(async () =>
            {
                var result = await _gateway.LoadSampleTileAsync();
                StatusMessage = result.IsSuccess
                    ? result.Result
                    : result.ErrorMessage ?? result.Exception?.Message ?? Translate("CreateTiles_SampleLoadFailed");

                if (result.IsSuccess)
                {
                    await LoadFamilyCatalogCoreAsync();
                }
            });
        }

        private void AddTileItems(ExecutorResult<IReadOnlyList<TileElementItem>> result)
        {
            if (!result.IsSuccess)
            {
                StatusMessage = result.ErrorMessage ?? result.Exception?.Message ?? Translate("CreateTiles_PositioningLoadFailed");
                return;
            }

            int added = AddDistinctTiles(result.Result);
            StatusMessage = Translate("CreateTiles_PositioningAdded", added);
            UpdateCounts();
            CommandManager.InvalidateRequerySuggested();
        }

        private int AddDistinctTiles(IEnumerable<TileElementItem> items)
        {
            HashSet<long> existingIds = [.. PositioningTiles.Select(x => x.ElementId)];
            int added = 0;
            foreach (TileElementItem item in items)
            {
                if (!existingIds.Add(item.ElementId))
                {
                    continue;
                }

                item.PropertyChanged += (_, args) =>
                {
                    if (args.PropertyName == nameof(TileElementItem.IsApplied))
                    {
                        UpdateCounts();
                        CommandManager.InvalidateRequerySuggested();
                    }
                };
                PositioningTiles.Add(item);
                added++;
            }

            return added;
        }

        private void UpdateAvailableTileTypes()
        {
            AvailableTileTypes.Clear();
            if (SelectedFamily is null)
            {
                SelectedTileType = null;
                return;
            }

            foreach (TileTypeInfo type in _allTileTypes.Where(x => x.FamilyId == SelectedFamily.Id))
            {
                AvailableTileTypes.Add(type);
            }

            SelectedTileType = AvailableTileTypes.FirstOrDefault();
            CommandManager.InvalidateRequerySuggested();
        }

        private async Task<bool> LoadFamilyCatalogCoreAsync()
        {
            var result = await _gateway.GetTileFamilyCatalogAsync();
            if (!result.IsSuccess)
            {
                StatusMessage = result.ErrorMessage ?? result.Exception?.Message ?? Translate("CreateTiles_FamilyLoadFailed");
                return false;
            }

            Families.Clear();
            _allTileTypes.Clear();

            foreach (TileFamilyInfo family in result.Result.Families)
            {
                Families.Add(family);
            }

            _allTileTypes.AddRange(result.Result.Types);
            SelectedFamily = Families.FirstOrDefault();
            UpdateAvailableTileTypes();
            return true;
        }

        private void UpdateCounts()
        {
            SelectedTileCount = PositioningTiles.Count;
            AppliedTileCount = PositioningTiles.Count(x => x.IsApplied);
            ReportCount = Reports.Count;
            IssueCount = Reports.Count(x => !string.Equals(x.ReportTypeCode, "Success", StringComparison.OrdinalIgnoreCase));
        }

        private IReadOnlyCollection<long> GetCurrentTileIds()
        {
            return PositioningTiles.Select(x => x.ElementId).ToList();
        }

        private IReadOnlyCollection<long> GetCurrentRoomFloorIds()
        {
            return RoomFloorItems.Select(x => x.ElementId).ToList();
        }

        private TileSettings CurrentSettings()
        {
            return new TileSettings
            {
                StaggeredValue = StaggeredValue,
                FromHeight = FromHeight,
                ToHeight = ToHeight
            };
        }

        private void SaveSettings()
        {
            _settingsStore.Save(CurrentSettings());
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

        private bool CanUseDocument()
        {
            return !_isBusy && _gateway.HasActiveDocument();
        }

        private bool CanAddTilesByType()
        {
            return !_isBusy && _gateway.HasActiveDocument() && SelectedTileType is not null;
        }

        private bool CanPickRoomFloor()
        {
            return !_isBusy && _gateway.HasActiveDocument() && SelectedTileType is not null;
        }

        private bool CanPlaceOriginTiles()
        {
            return !_isBusy && _gateway.HasActiveDocument() && RoomFloorItems.Any(x => x.PlaceTile && !x.Placed);
        }

        private bool CanRun()
        {
            return !_isBusy && _gateway.HasActiveDocument() && PositioningTiles.Any(x => x.IsApplied);
        }

        private bool CanClear()
        {
            return !_isBusy && (PositioningTiles.Count > 0 || RoomFloorItems.Count > 0 || Reports.Count > 0);
        }
    }
}
