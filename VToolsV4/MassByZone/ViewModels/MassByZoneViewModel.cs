// Project: vtools-core
// Component: Mass By Zone
// Purpose: Coordinates zone and link selection, division options, and result reporting in the tool window.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using VToolsV4.Core._Class;
using VToolsV4.Core.ViewModels;
using VToolsV4.Core.Views;
using VToolsV4.MassByZone.Models;
using VToolsV4.MassByZone.Ports;
using static VToolsV4.Core.LocalizationManager;

namespace VToolsV4.MassByZone.ViewModels
{
    public sealed class MassByZoneViewModel : ViewModelBase
    {
        private readonly IMassByZoneGateway _gateway;
        private readonly IMassByZoneSettingsStore _settingsStore;
        private CancellationTokenSource? _cts;

        public MassByZoneViewModel(IMassByZoneGateway gateway, IMassByZoneSettingsStore settingsStore)
        {
            _gateway = gateway ?? throw new ArgumentNullException(nameof(gateway));
            _settingsStore = settingsStore ?? throw new ArgumentNullException(nameof(settingsStore));

            var settings = _settingsStore.Load();
            _applyToAllElements = settings.ApplyToAllElementsInLinkedProject;
            _useAllCategories = settings.UseAllCategories;
            _makeGenericModel = settings.MakeGenericModel;

            // Commands
            RefreshLinksCommand = new RelayCommand(async _ => await RefreshLinksAsync(), _ => !_isBusy);
            PickZonesCommand = new RelayCommand(async parameter => await RevitSelectionWindow.RunAsync(parameter, PickZonesAsync), _ => !_isBusy && _gateway.HasActiveDocument());
            PickElementsCommand = new RelayCommand(async parameter => await RevitSelectionWindow.RunAsync(parameter, PickElementsAsync), _ => CanPickElements());
            RunDivisionCommand = new RelayCommand(async _ => await RunDivisionAsync(), _ => CanRunDivision());
            ClearZonesCommand = new RelayCommand(_ => ClearZones(), _ => !_isBusy && ZoneInfos.Count > 0);
            ClearElementsCommand = new RelayCommand(_ => ClearElements(), _ => !_isBusy && PickedElementsCount > 0);
            CloseCommand = new RelayCommand(_ => RequestClose?.Invoke(), _ => !_isBusy);
        }

        #region Properties

        private ObservableCollection<RevitLinkInfo> _revitLinkInfos = [];
        public ObservableCollection<RevitLinkInfo> RevitLinkInfos
        {
            get => _revitLinkInfos;
            set => SetProperty(ref _revitLinkInfos, value);
        }

        private ObservableCollection<CategoryInfo> _categoryInfos = [];
        public ObservableCollection<CategoryInfo> CategoryInfos
        {
            get => _categoryInfos;
            set => SetProperty(ref _categoryInfos, value);
        }

        private ObservableCollection<ZoneInfo> _zoneInfos = [];
        public ObservableCollection<ZoneInfo> ZoneInfos
        {
            get => _zoneInfos;
            set => SetProperty(ref _zoneInfos, value);
        }

        public IReadOnlyCollection<PickedLinkedElement> PickedSources => _pickedLinkedElements.Values;

        private RevitLinkInfo? _activeLink;
        public RevitLinkInfo? ActiveLink
        {
            get => _activeLink;
            set => SetProperty(ref _activeLink, value);
        }

        private int _pickedElementsCount;
        public int PickedElementsCount
        {
            get => _pickedElementsCount;
            set => SetProperty(ref _pickedElementsCount, value);
        }

        private ObservableCollection<MassByZoneParameterInfo> _zoneParameters = [];
        public ObservableCollection<MassByZoneParameterInfo> ZoneParameters
        {
            get => _zoneParameters;
            set => SetProperty(ref _zoneParameters, value);
        }

        private ObservableCollection<MassByZoneParameterInfo> _elementParameters = [];
        public ObservableCollection<MassByZoneParameterInfo> ElementParameters
        {
            get => _elementParameters;
            set => SetProperty(ref _elementParameters, value);
        }

        private ObservableCollection<ReportEntry> _reportEntries = [];
        public ObservableCollection<ReportEntry> ReportEntries
        {
            get => _reportEntries;
            set => SetProperty(ref _reportEntries, value);
        }

        private string _statusMessage = Translate("MassByZone_InitialStatus");
        public string StatusMessage
        {
            get => _statusMessage;
            set => SetProperty(ref _statusMessage, value);
        }

        private bool _isBusy;
        public bool IsBusy
        {
            get => _isBusy;
            set
            {
                if (SetProperty(ref _isBusy, value))
                    CommandManager.InvalidateRequerySuggested();
            }
        }

        private int _progressValue;
        public int ProgressValue
        {
            get => _progressValue;
            set => SetProperty(ref _progressValue, value);
        }

        private bool _applyToAllElements;
        public bool ApplyToAllElements
        {
            get => _applyToAllElements;
            set
            {
                if (!SetProperty(ref _applyToAllElements, value))
                    return;

                if (value && _pickedLinkedElements.Count > 0)
                {
                    ClearElements();
                }

                CommandManager.InvalidateRequerySuggested();
            }
        }

        private bool _useAllCategories;
        public bool UseAllCategories
        {
            get => _useAllCategories;
            set
            {
                if (SetProperty(ref _useAllCategories, value))
                {
                    OnPropertyChanged(nameof(UseSelectedCategories));
                    CommandManager.InvalidateRequerySuggested();
                }
            }
        }

        public bool UseSelectedCategories
        {
            get => !UseAllCategories;
            set => UseAllCategories = !value;
        }

        private bool _makeGenericModel;
        public bool MakeGenericModel
        {
            get => _makeGenericModel;
            set
            {
                if (SetProperty(ref _makeGenericModel, value))
                {
                    CommandManager.InvalidateRequerySuggested();
                }
            }
        }

        #endregion

        #region Pick state
        private readonly Dictionary<LinkedElementKey, PickedLinkedElement> _pickedLinkedElements = [];
        #endregion

        #region Commands
        public ICommand RefreshLinksCommand { get; }
        public ICommand PickZonesCommand { get; }
        public ICommand PickElementsCommand { get; }
        public ICommand RunDivisionCommand { get; }
        public ICommand ClearZonesCommand { get; }
        public ICommand ClearElementsCommand { get; }
        public ICommand CloseCommand { get; }

        public event Action? RequestClose;
        #endregion

        #region Methods

        public async Task InitializeAsync()
        {
            await RefreshLinksAsync();
            await RefreshCategoriesAsync();
        }

        public void SaveSettings()
        {
            _settingsStore.Save(CurrentSettings());
        }

        private async Task RefreshLinksAsync()
        {
            try
            {
                IsBusy = true;
                StatusMessage = Translate("Common_LoadingRevitLinks");

                var result = await _gateway.GetRevitLinkInfosAsync();
                if (result.IsSuccess)
                {
                    RevitLinkInfos = new ObservableCollection<RevitLinkInfo>(result.Result);
                    StatusMessage = RevitLinkInfos.Count > 0
                        ? Translate("MassByZone_FoundLinks", RevitLinkInfos.Count)
                        : Translate("MassByZone_NoLinks");
                }
                else
                {
                    StatusMessage = result.ErrorMessage ?? Translate("MassByZone_LoadLinksFailed");
                }
            }
            catch (Exception ex)
            {
                StatusMessage = Translate("Common_ErrorDetail", ex.Message);
            }
            finally
            {
                IsBusy = false;
            }
        }

        private async Task RefreshCategoriesAsync()
        {
            try
            {
                var result = await _gateway.GetCategoryInfosAsync();
                if (result.IsSuccess)
                {
                    CategoryInfos = new ObservableCollection<CategoryInfo>(result.Result);
                }
            }
            catch { }
        }

        private async Task PickZonesAsync()
        {
            try
            {
                IsBusy = true;
                StatusMessage = Translate("MassByZone_PickingMass");

                var result = await _gateway.PickMassZonesAsync();
                if (result.IsSuccess)
                {
                    foreach (var zone in result.Result)
                    {
                        if (ZoneInfos.All(existing => existing.ElementId != zone.ElementId))
                            ZoneInfos.Add(zone);
                    }

                    StatusMessage = Translate("MassByZone_ZonesPicked", result.Result.Count, ZoneInfos.Count);

                    // Load zone parameters from first mass
                    if (ZoneInfos.Count > 0 && ZoneParameters.Count == 0)
                    {
                        var paramResult = await _gateway.GetMassParametersAsync(ZoneInfos[0].ElementId);
                        if (paramResult.IsSuccess)
                            ZoneParameters = new ObservableCollection<MassByZoneParameterInfo>(paramResult.Result);
                    }
                }
            }
            catch (Exception ex)
            {
                StatusMessage = Translate("Common_ErrorDetail", ex.Message);
            }
            finally
            {
                IsBusy = false;
            }
        }

        private async Task PickElementsAsync()
        {
            try
            {
                IsBusy = true;
                StatusMessage = Translate("MassByZone_PickingLinked");

                var selectedLink = ActiveLink is { IsSelected: true }
                    ? ActiveLink
                    : RevitLinkInfos.FirstOrDefault(l => l.IsSelected);
                if (selectedLink == null)
                {
                    StatusMessage = Translate("MassByZone_SelectLink");
                    return;
                }

                var result = await _gateway.PickLinkedElementsAsync(selectedLink.LinkInstanceId);
                if (result.IsSuccess)
                {
                    foreach (PickedLinkedElement element in result.Result)
                        _pickedLinkedElements[element.Key] = element;
                    PickedElementsCount = _pickedLinkedElements.Count;
                    OnPropertyChanged(nameof(PickedSources));
                    StatusMessage = Translate("MassByZone_ElementsPicked", result.Result.Count, PickedElementsCount);
                    CommandManager.InvalidateRequerySuggested();

                    // Load element parameters
                    if (_pickedLinkedElements.Count > 0)
                    {
                        var linkIds = RevitLinkInfos
                            .Where(l => l.IsSelected)
                            .Select(l => l.LinkInstanceId)
                            .ToList();

                        var paramResult = await _gateway.GetElementParametersAsync(
                            linkIds, _pickedLinkedElements.Keys.ToList());
                        if (paramResult.IsSuccess)
                            ElementParameters = new ObservableCollection<MassByZoneParameterInfo>(paramResult.Result);
                    }
                }
                else
                {
                    StatusMessage = result.ErrorMessage ?? Translate("Common_OperationFailed");
                }
            }
            catch (Exception ex)
            {
                StatusMessage = Translate("Common_ErrorDetail", ex.Message);
            }
            finally
            {
                IsBusy = false;
            }
        }

        private async Task RunDivisionAsync()
        {
            _cts = new CancellationTokenSource();
            try
            {
                IsBusy = true;
                ProgressValue = 0;
                StatusMessage = Translate("MassByZone_Dividing");
                ReportEntries.Clear();

                var settings = CurrentSettings();
                SaveSettings();

                var progress = new Progress<int>(p => ProgressValue = p);
                var result = await _gateway.ExecuteDivisionAsync(
                    ZoneInfos.ToList(),
                    RevitLinkInfos.ToList(),
                    CategoryInfos.ToList(),
                    ZoneParameters.ToList(),
                    ElementParameters.ToList(),
                    _pickedLinkedElements.Keys.ToList(),
                    settings,
                    progress,
                    _cts.Token);

                if (result.IsSuccess)
                {
                    var r = result.Result;
                    ReportEntries = r.IsCancelled ? [] : new ObservableCollection<ReportEntry>(r.ReportEntries);
                    StatusMessage = r.IsCancelled
                        ? Translate("Common_OperationCanceled")
                        : Translate("MassByZone_SummaryZones", r.ProcessedZones, r.TotalZones) +
                          Translate("MassByZone_SummaryElements", r.ProcessedElements, r.TotalElements) +
                          Translate("MassByZone_SummaryCreated", r.CreatedDividedElements);
                }
                else
                {
                    StatusMessage = result.ErrorMessage ?? Translate("Common_OperationFailed");
                }
            }
            catch (Exception ex)
            {
                StatusMessage = Translate("Common_ErrorDetail", ex.Message);
            }
            finally
            {
                IsBusy = false;
                _cts?.Dispose();
                _cts = null;
            }
        }

        private void ClearZones()
        {
            ZoneInfos.Clear();
            ZoneParameters.Clear();
            StatusMessage = Translate("MassByZone_ZonesCleared");
            CommandManager.InvalidateRequerySuggested();
        }

        private void ClearElements()
        {
            _pickedLinkedElements.Clear();
            OnPropertyChanged(nameof(PickedSources));
            PickedElementsCount = 0;
            ElementParameters.Clear();
            StatusMessage = Translate("Common_ElementsCleared");
            CommandManager.InvalidateRequerySuggested();
        }

        private bool CanRunDivision()
        {
            // Must have at least one Revit link selected
            bool hasSelectedLink = RevitLinkInfos.Any(l => l.IsSelected);
            if (!hasSelectedLink)
                return false;

            // Must have at least one zone
            if (ZoneInfos.Count == 0)
                return false;

            // Must NOT be busy
            if (IsBusy)
                return false;

            // If "Apply to all elements" is checked, no need to pick elements
            if (ApplyToAllElements)
                return true;

            // Otherwise, must have picked elements
            if (_pickedLinkedElements.Count > 0)
            {
                // If NOT "All Categories", at least one category must be selected
                if (!UseAllCategories)
                {
                    bool hasSelectedCategory = CategoryInfos.Any(c => c.IsSelected);
                    return hasSelectedCategory;
                }
                return true;
            }

            return false;
        }

        private bool CanPickElements()
        {
            return !IsBusy
                   && !ApplyToAllElements
                   && RevitLinkInfos.Any(l => l.IsSelected);
        }

        private MassByZoneSettings CurrentSettings()
        {
            return new MassByZoneSettings
            {
                ApplyToAllElementsInLinkedProject = ApplyToAllElements,
                UseAllCategories = UseAllCategories,
                MakeGenericModel = MakeGenericModel,
                SelectedCategoryIds = CategoryInfos.Where(c => c.IsSelected).Select(c => c.CategoryId).ToList(),
                SelectedParameterNames = ElementParameters.Where(p => p.IsSelected).Select(p => p.Name).ToList()
            };
        }

        #endregion
    }
}
