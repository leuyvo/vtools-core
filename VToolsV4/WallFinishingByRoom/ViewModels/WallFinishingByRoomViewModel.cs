// Project: vtools-core
// Component: Wall Finishing By Room
// Purpose: Coordinates room selection, wall types, parameter mappings, and creation results in the tool window.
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
using VToolsV4.WallFinishingByRoom.Models;
using VToolsV4.WallFinishingByRoom.Ports;
using static VToolsV4.Core.LocalizationManager;

namespace VToolsV4.WallFinishingByRoom.ViewModels
{
    public sealed class WallFinishingByRoomViewModel : ViewModelBase
    {
        private readonly IWallFinishingByRoomGateway _gateway;
        private readonly IWallFinishingSettingsStore _settingsStore;
        private readonly WallFinishingSettings _initialSettings;
        private bool _isInitialized;
        private bool _isBusy;
        private string _statusMessage = Translate("WallFinishing_InitialStatus");
        private WallFinishingWallTypeItem? _selectedArchitecturalWallType;
        private WallFinishingWallTypeItem? _selectedStructuralWallType;
        private WallFinishingParameterItem? _selectedRoomParameter;
        private WallFinishingParameterItem? _selectedWallParameter;
        private WallFinishingParameterPair? _selectedParameterPair;
        private WallFinishingRoomItem? _selectedRoom;
        private WallFinishingReportItem? _selectedReport;
        private WallFinishingHeightMode _heightMode;
        private double _customHeightMillimeters;
        private bool _disjoin;
        private bool _joinToHost;
        private bool _roomBounding;
        private int _processedRoomCount;
        private int _createdWallCount;

        public WallFinishingByRoomViewModel(
            IWallFinishingByRoomGateway gateway,
            IWallFinishingSettingsStore settingsStore)
        {
            _gateway = gateway ?? throw new ArgumentNullException(nameof(gateway));
            _settingsStore = settingsStore ?? throw new ArgumentNullException(nameof(settingsStore));
            _initialSettings = _settingsStore.Load();

            _heightMode = _initialSettings.HeightMode;
            _customHeightMillimeters = _initialSettings.CustomHeightMillimeters <= 0
                ? 2600
                : _initialSettings.CustomHeightMillimeters;
            _disjoin = _initialSettings.Disjoin;
            _joinToHost = _initialSettings.JoinToHost;
            _roomBounding = _initialSettings.RoomBounding;

            Rooms = [];
            WallTypes = [];
            RoomParameters = [];
            WallParameters = [];
            CompatibleWallParameters = [];
            ParameterPairs = [];
            Reports = [];

            InitializeCommand = new RelayCommand(async _ => await InitializeAsync(), _ => !_isBusy);
            PickRoomsCommand = new RelayCommand(async parameter => await PickRoomsAsync(parameter), _ => CanUseDocument());
            GetSelectedRoomsCommand = new RelayCommand(async _ => await GetSelectedRoomsAsync(), _ => CanUseDocument());
            ClearRoomsCommand = new RelayCommand(_ => ClearRooms(), _ => !_isBusy && Rooms.Count > 0);
            AddParameterPairCommand = new RelayCommand(_ => AddParameterPair(), _ => CanAddParameterPair());
            RemoveParameterPairCommand = new RelayCommand(_ => RemoveParameterPair(), _ => SelectedParameterPair is not null && !_isBusy);
            RunCommand = new RelayCommand(async _ => await RunAsync(), _ => CanRun());
            ShowSelectedRoomCommand = new RelayCommand(async _ => await ShowSelectedRoomAsync(), _ => SelectedRoom is not null && !_isBusy);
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

        public ObservableCollection<WallFinishingRoomItem> Rooms { get; }
        public ObservableCollection<WallFinishingWallTypeItem> WallTypes { get; }
        public ObservableCollection<WallFinishingParameterItem> RoomParameters { get; }
        public ObservableCollection<WallFinishingParameterItem> WallParameters { get; }
        public ObservableCollection<WallFinishingParameterItem> CompatibleWallParameters { get; }
        public ObservableCollection<WallFinishingParameterPair> ParameterPairs { get; }
        public ObservableCollection<WallFinishingReportItem> Reports { get; }

        public ICommand InitializeCommand { get; }
        public ICommand PickRoomsCommand { get; }
        public ICommand GetSelectedRoomsCommand { get; }
        public ICommand ClearRoomsCommand { get; }
        public ICommand AddParameterPairCommand { get; }
        public ICommand RemoveParameterPairCommand { get; }
        public ICommand RunCommand { get; }
        public ICommand ShowSelectedRoomCommand { get; }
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

        public string StatusMessage
        {
            get => _statusMessage;
            private set => SetProperty(ref _statusMessage, value);
        }

        public WallFinishingWallTypeItem? SelectedArchitecturalWallType
        {
            get => _selectedArchitecturalWallType;
            set
            {
                if (SetProperty(ref _selectedArchitecturalWallType, value))
                {
                    CommandManager.InvalidateRequerySuggested();
                }
            }
        }

        public WallFinishingWallTypeItem? SelectedStructuralWallType
        {
            get => _selectedStructuralWallType;
            set
            {
                if (SetProperty(ref _selectedStructuralWallType, value))
                {
                    CommandManager.InvalidateRequerySuggested();
                }
            }
        }

        public WallFinishingParameterItem? SelectedRoomParameter
        {
            get => _selectedRoomParameter;
            set
            {
                if (SetProperty(ref _selectedRoomParameter, value))
                {
                    RefreshCompatibleWallParameters();
                }
            }
        }

        public WallFinishingParameterItem? SelectedWallParameter
        {
            get => _selectedWallParameter;
            set
            {
                if (SetProperty(ref _selectedWallParameter, value))
                {
                    CommandManager.InvalidateRequerySuggested();
                }
            }
        }

        public WallFinishingParameterPair? SelectedParameterPair
        {
            get => _selectedParameterPair;
            set
            {
                if (SetProperty(ref _selectedParameterPair, value))
                {
                    CommandManager.InvalidateRequerySuggested();
                }
            }
        }

        public WallFinishingRoomItem? SelectedRoom
        {
            get => _selectedRoom;
            set
            {
                if (SetProperty(ref _selectedRoom, value))
                {
                    CommandManager.InvalidateRequerySuggested();
                }
            }
        }

        public WallFinishingReportItem? SelectedReport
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

        public bool HeightModeHost
        {
            get => _heightMode == WallFinishingHeightMode.Host;
            set
            {
                if (value)
                {
                    SetHeightMode(WallFinishingHeightMode.Host);
                }
            }
        }

        public bool HeightModeRoom
        {
            get => _heightMode == WallFinishingHeightMode.Room;
            set
            {
                if (value)
                {
                    SetHeightMode(WallFinishingHeightMode.Room);
                }
            }
        }

        public bool HeightModeCustom
        {
            get => _heightMode == WallFinishingHeightMode.Custom;
            set
            {
                if (value)
                {
                    SetHeightMode(WallFinishingHeightMode.Custom);
                }
            }
        }

        public bool IsCustomHeightEnabled => _heightMode == WallFinishingHeightMode.Custom;

        public double CustomHeightMillimeters
        {
            get => _customHeightMillimeters;
            set => SetProperty(ref _customHeightMillimeters, Math.Max(10, value));
        }

        public bool Disjoin
        {
            get => _disjoin;
            set => SetProperty(ref _disjoin, value);
        }

        public bool JoinToHost
        {
            get => _joinToHost;
            set => SetProperty(ref _joinToHost, value);
        }

        public bool RoomBounding
        {
            get => _roomBounding;
            set => SetProperty(ref _roomBounding, value);
        }

        public int RoomCount => Rooms.Count;
        public int ReadyRoomCount => Rooms.Count(x => x.ValidWallCount > 0);
        public int ReportCount => Reports.Count;
        public int IssueCount => Reports.Count(x => x.IsIssue) + Rooms.Count(x => x.HasIssue);
        public int ParameterPairCount => ParameterPairs.Count;

        public int ProcessedRoomCount
        {
            get => _processedRoomCount;
            private set => SetProperty(ref _processedRoomCount, value);
        }

        public int CreatedWallCount
        {
            get => _createdWallCount;
            private set => SetProperty(ref _createdWallCount, value);
        }

        private async Task InitializeAsync()
        {
            if (_isInitialized)
            {
                return;
            }

            _isInitialized = true;
            await RunBusyAsync(async () =>
            {
                ExecutorResult<WallFinishingStartupData> result = await _gateway.LoadStartupDataAsync();
                if (!result.IsSuccess)
                {
                    StatusMessage = result.ErrorMessage ?? result.Exception?.Message ?? Translate("WallFinishing_LoadFailed");
                    return;
                }

                ReplaceCollection(WallTypes, result.Result.WallTypes);
                ReplaceCollection(RoomParameters, result.Result.RoomParameters);
                ReplaceCollection(WallParameters, result.Result.WallParameters);

                SelectedArchitecturalWallType = FindWallType(
                    _initialSettings.ArchitecturalWallTypeId,
                    _initialSettings.ArchitecturalWallTypeName
                ) ?? WallTypes.FirstOrDefault();
                SelectedStructuralWallType = FindWallType(
                    _initialSettings.StructuralWallTypeId,
                    _initialSettings.StructuralWallTypeName
                ) ?? WallTypes.FirstOrDefault();

                LoadParameterPairs(_initialSettings.ParameterPairs);
                SelectedRoomParameter = RoomParameters.FirstOrDefault();
                StatusMessage = Translate("WallFinishing_TypesLoaded", WallTypes.Count);
                UpdateCounts();
            });
        }

        private async Task PickRoomsAsync(object? parameter)
        {
            await WithHiddenWindowAsync(parameter, async () =>
            {
                await RunBusyAsync(async () =>
                {
                    ExecutorResult<IReadOnlyList<WallFinishingRoomItem>> result = await _gateway.PickRoomsAsync(CurrentRoomIds());
                    AddRoomItems(result);
                });
            });
        }

        private async Task GetSelectedRoomsAsync()
        {
            await RunBusyAsync(async () =>
            {
                ExecutorResult<IReadOnlyList<WallFinishingRoomItem>> result = await _gateway.GetSelectedRoomsAsync(CurrentRoomIds());
                AddRoomItems(result);
            });
        }

        private async Task RunAsync()
        {
            await RunBusyAsync(async () =>
            {
                SaveSettings();
                Reports.Clear();
                ProcessedRoomCount = 0;
                CreatedWallCount = 0;

                ExecutorResult<WallFinishingRunResult> result = await _gateway.RunAsync([.. Rooms], CurrentSettings());
                if (!result.IsSuccess)
                {
                    StatusMessage = result.ErrorMessage ?? result.Exception?.Message ?? Translate("WallFinishing_RunFailed");
                    return;
                }

                ReplaceRooms(result.Result.RefreshedRooms);
                foreach (WallFinishingReportItem report in result.Result.Reports)
                {
                    Reports.Add(report);
                }

                ProcessedRoomCount = result.Result.ProcessedRooms;
                CreatedWallCount = result.Result.CreatedWalls;
                StatusMessage = result.Result.StatusMessage;
                UpdateCounts();
            });
        }

        private void AddRoomItems(ExecutorResult<IReadOnlyList<WallFinishingRoomItem>> result)
        {
            if (!result.IsSuccess)
            {
                StatusMessage = result.ErrorMessage ?? result.Exception?.Message ?? Translate("WallFinishing_GetRoomsFailed");
                return;
            }

            HashSet<long> existingIds = [.. Rooms.Select(x => x.ElementId)];
            int added = 0;
            foreach (WallFinishingRoomItem item in result.Result)
            {
                if (existingIds.Add(item.ElementId))
                {
                    Rooms.Add(item);
                    added++;
                }
            }

            StatusMessage = added == 0 ? Translate("WallFinishing_NoNewRooms") : Translate("WallFinishing_AddedRooms", added);
            UpdateCounts();
            CommandManager.InvalidateRequerySuggested();
        }

        private void ClearRooms()
        {
            Rooms.Clear();
            Reports.Clear();
            SelectedRoom = null;
            SelectedReport = null;
            ProcessedRoomCount = 0;
            CreatedWallCount = 0;
            StatusMessage = Translate("WallFinishing_ClearedRooms");
            UpdateCounts();
            CommandManager.InvalidateRequerySuggested();
        }

        private void ReplaceRooms(IReadOnlyList<WallFinishingRoomItem> refreshedRooms)
        {
            long? selectedRoomId = SelectedRoom?.ElementId;
            Rooms.Clear();
            foreach (WallFinishingRoomItem room in refreshedRooms)
            {
                Rooms.Add(room);
            }

            SelectedRoom = selectedRoomId.HasValue
                ? Rooms.FirstOrDefault(x => x.ElementId == selectedRoomId.Value)
                : null;
            UpdateCounts();
        }

        private void AddParameterPair()
        {
            if (SelectedRoomParameter is null || SelectedWallParameter is null)
            {
                return;
            }

            if (ParameterPairs.Any(x => x.WallParameter.Name == SelectedWallParameter.Name))
            {
                StatusMessage = Translate("WallFinishing_ParameterPaired");
                return;
            }

            if (!SelectedWallParameter.IsCompatibleWith(SelectedRoomParameter))
            {
                StatusMessage = Translate("Common_ParametersIncompatible");
                return;
            }

            ParameterPairs.Add(new WallFinishingParameterPair(SelectedRoomParameter, SelectedWallParameter));
            StatusMessage = Translate("WallFinishing_AddedPair", SelectedRoomParameter.Name, SelectedWallParameter.Name);
            UpdateCounts();
            CommandManager.InvalidateRequerySuggested();
        }

        private void RemoveParameterPair()
        {
            if (SelectedParameterPair is null)
            {
                return;
            }

            ParameterPairs.Remove(SelectedParameterPair);
            SelectedParameterPair = null;
            StatusMessage = Translate("Common_ParameterPairRemoved");
            UpdateCounts();
            CommandManager.InvalidateRequerySuggested();
        }

        private void RefreshCompatibleWallParameters()
        {
            CompatibleWallParameters.Clear();

            if (SelectedRoomParameter is not null)
            {
                foreach (WallFinishingParameterItem parameter in WallParameters.Where(x => x.IsCompatibleWith(SelectedRoomParameter)))
                {
                    CompatibleWallParameters.Add(parameter);
                }
            }

            SelectedWallParameter = CompatibleWallParameters.FirstOrDefault();
            CommandManager.InvalidateRequerySuggested();
        }

        private void LoadParameterPairs(IEnumerable<WallFinishingParameterPairSetting> settings)
        {
            ParameterPairs.Clear();
            foreach (WallFinishingParameterPairSetting pairSetting in settings)
            {
                WallFinishingParameterItem? roomParameter = RoomParameters.FirstOrDefault(
                    x => x.Name == pairSetting.RoomParameterName
                );
                WallFinishingParameterItem? wallParameter = WallParameters.FirstOrDefault(
                    x => x.Name == pairSetting.WallParameterName
                );

                if (roomParameter is not null
                    && wallParameter is not null
                    && wallParameter.IsCompatibleWith(roomParameter)
                    && ParameterPairs.All(x => x.WallParameter.Name != wallParameter.Name))
                {
                    ParameterPairs.Add(new WallFinishingParameterPair(roomParameter, wallParameter));
                }
            }
        }

        private async Task ShowSelectedRoomAsync()
        {
            if (SelectedRoom is not null)
            {
                await _gateway.ShowElementsAsync([SelectedRoom.ElementId]);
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

        private void SaveSettings()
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

        private WallFinishingSettings CurrentSettings()
        {
            return new WallFinishingSettings
            {
                HeightMode = _heightMode,
                CustomHeightMillimeters = CustomHeightMillimeters,
                Disjoin = Disjoin,
                JoinToHost = JoinToHost,
                RoomBounding = RoomBounding,
                ArchitecturalWallTypeId = SelectedArchitecturalWallType?.Id ?? 0,
                ArchitecturalWallTypeName = SelectedArchitecturalWallType?.Name ?? string.Empty,
                StructuralWallTypeId = SelectedStructuralWallType?.Id ?? 0,
                StructuralWallTypeName = SelectedStructuralWallType?.Name ?? string.Empty,
                ParameterPairs = [.. ParameterPairs.Select(x => new WallFinishingParameterPairSetting
                {
                    RoomParameterName = x.RoomParameter.Name,
                    WallParameterName = x.WallParameter.Name
                })]
            };
        }

        private WallFinishingWallTypeItem? FindWallType(long id, string name)
        {
            if (id != 0)
            {
                WallFinishingWallTypeItem? byId = WallTypes.FirstOrDefault(x => x.Id == id);
                if (byId is not null)
                {
                    return byId;
                }
            }

            return string.IsNullOrWhiteSpace(name)
                ? null
                : WallTypes.FirstOrDefault(x => string.Equals(x.Name, name, StringComparison.Ordinal));
        }

        private IReadOnlyCollection<long> CurrentRoomIds()
        {
            return [.. Rooms.Select(x => x.ElementId)];
        }

        private void SetHeightMode(WallFinishingHeightMode mode)
        {
            if (_heightMode == mode)
            {
                return;
            }

            _heightMode = mode;
            OnPropertyChanged(nameof(HeightModeHost));
            OnPropertyChanged(nameof(HeightModeRoom));
            OnPropertyChanged(nameof(HeightModeCustom));
            OnPropertyChanged(nameof(IsCustomHeightEnabled));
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

        private static void ReplaceCollection<T>(ObservableCollection<T> collection, IEnumerable<T> values)
        {
            collection.Clear();
            foreach (T value in values)
            {
                collection.Add(value);
            }
        }

        private bool CanUseDocument()
        {
            return !_isBusy && _gateway.HasActiveDocument();
        }

        private bool CanAddParameterPair()
        {
            return !_isBusy
                && SelectedRoomParameter is not null
                && SelectedWallParameter is not null
                && SelectedWallParameter.IsCompatibleWith(SelectedRoomParameter);
        }

        private bool CanRun()
        {
            return !_isBusy
                && _gateway.HasActiveDocument()
                && Rooms.Count > 0
                && SelectedArchitecturalWallType is not null
                && SelectedStructuralWallType is not null;
        }

        private void UpdateCounts()
        {
            OnPropertyChanged(nameof(RoomCount));
            OnPropertyChanged(nameof(ReadyRoomCount));
            OnPropertyChanged(nameof(ReportCount));
            OnPropertyChanged(nameof(IssueCount));
            OnPropertyChanged(nameof(ParameterPairCount));
        }
    }
}
