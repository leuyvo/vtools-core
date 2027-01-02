// Project: vtools-core
// Component: Formwork Manager
// Purpose: Coordinates element filtering, formwork analysis, and parameter updates in the tool window.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using VToolsV4.Core;
using VToolsV4.Core._Class;
using VToolsV4.Core.Logging;
using VToolsV4.Core.ViewModels;
using VToolsV4.FormworkManager.Application.Ports;
using VToolsV4.FormworkManager.Application.UseCases;
using VToolsV4.FormworkManager.Domain;
using VToolsV4.FormworkManager.Models;
using static VToolsV4.Core.LocalizationManager;

namespace VToolsV4.FormworkManager.ViewModels
{
    /// <summary>
    /// ViewModel for the Formwork Manager tool.
    /// </summary>
    public sealed class FormworkManagerViewModel : ViewModelBase
    {
        private readonly IFormworkGateway gateway;
        private readonly HighlightFormworkElementUseCase highlightElementUseCase;

        //private HashSet<long> _currentSelection = [];

        private double _totalArea;
        private double _totalVolume;
        private int _elementCount;
        private string _statusMessage;
        private bool _isBusy;
        private bool _hasCurrentAnalysis;
        private FormworkCategoryKind _selectedCategory;

        private ObservableCollection<string> _selectedItemErrors;
        private int _totalErrorCount;
        private bool _isErrorDialogOpen;

        private ObservableCollection<ParameterInfo> _availableParameters;
        private ParameterInfo? _selectedNameDefinition;
        private int _nameUpdateRequestId;
        private ObservableCollection<MaterialInfo> _availableMaterials;
        private MaterialInfo? _selectedFormworkMaterial;

        public FormworkManagerViewModel(
            IFormworkGateway gateway,
            HighlightFormworkElementUseCase highlightElementUseCase
        )
        {
            this.gateway = gateway ?? throw new ArgumentNullException(nameof(gateway));
            this.highlightElementUseCase = highlightElementUseCase
                ?? throw new ArgumentNullException(nameof(highlightElementUseCase));

            Items = [];
            FloorItems = [];
            BeamItems = [];
            ColumnItems = [];
            WallItems = [];
            FoundationItems = [];
            _selectedItemErrors = [];
            _availableParameters = [];
            _availableMaterials = [];
            Report = new ReportLogViewModel(
                LogManagerProvider.GetForVersion(gateway.GetRevitVersion()),
                LogFeatures.FormworkManager
            );
            Report.Info(Translate("Formwork_WindowOpened"));

            _statusMessage = LocalizationManager.Instance.GetString("Formwork_SelectAndAnalyze");

            RetrieveSelectionCommand = new RelayCommand(async _ => await RetrieveSelectionAsync(), _ => CanRetrieveSelection());
            AnalyzeCommand = new RelayCommand(async _ => await AnalyzeAsync(), _ => CanAnalyze());
            ApplyCommand = new RelayCommand(async _ => await ApplyAsync(), _ => CanApply());
            ClearCommand = new RelayCommand(OnClear, CanClear);
            ShowErrorsCommand = new RelayCommand(_ => OnShowErrors(), _ => CanShowErrors());
            CloseCommand = new RelayCommand(OnClose);
            RowSelectedCommand = new RelayCommand(async _ => await OnRowSelectedAsync(), _ => !_isBusy);
        }

        // Existing (kept for backward-compat / preview logic)
        public ObservableCollection<FormworkItem> Items { get; }

        // Added to match `FormworkManagerView.xaml` TabControl bindings
        public ObservableCollection<FormworkItem> FloorItems { get; }
        public ObservableCollection<FormworkItem> BeamItems { get; }
        public ObservableCollection<FormworkItem> ColumnItems { get; }
        public ObservableCollection<FormworkItem> WallItems { get; }
        public ObservableCollection<FormworkItem> FoundationItems { get; }
        public ReportLogViewModel Report { get; }

        public FormworkCategoryKind SelectedCategory
        {
            get => _selectedCategory;
            set
            {
                if (SetProperty(ref _selectedCategory, value))
                {
                    InvalidateAnalysisForOptions();
                    OnPropertyChanged(nameof(VisibleItems));
                    CommandManager.InvalidateRequerySuggested();
                }
            }
        }

        public ObservableCollection<FormworkItem> VisibleItems => SelectedCategory switch
        {
            FormworkCategoryKind.Floor => FloorItems,
            FormworkCategoryKind.Beam => BeamItems,
            FormworkCategoryKind.Column => ColumnItems,
            FormworkCategoryKind.Wall => WallItems,
            FormworkCategoryKind.Foundation => FoundationItems,
            _ => Items
        };

        public ObservableCollection<ParameterInfo> AvailableParameters
        {
            get => _availableParameters;
            set => SetProperty(ref _availableParameters, value);
        }

        public ParameterInfo? SelectedNameDefinition
        {
            get => _selectedNameDefinition;
            set
            {
                if (SetProperty(ref _selectedNameDefinition, value))
                {
                    InvalidateAnalysisForOptions();
                    _ = UpdateItemNamesFromSelectedParameterAsync(value);
                }
            }
        }

        public ObservableCollection<MaterialInfo> AvailableMaterials
        {
            get => _availableMaterials;
            set => SetProperty(ref _availableMaterials, value);
        }

        public MaterialInfo? SelectedFormworkMaterial
        {
            get => _selectedFormworkMaterial;
            set
            {
                if (SetProperty(ref _selectedFormworkMaterial, value))
                {
                    InvalidateAnalysisForOptions();
                }
            }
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

        public double TotalArea
        {
            get => _totalArea;
            set => SetProperty(ref _totalArea, value);
        }

        public double TotalVolume
        {
            get => _totalVolume;
            set => SetProperty(ref _totalVolume, value);
        }

        public int ElementCount
        {
            get => _elementCount;
            set => SetProperty(ref _elementCount, value);
        }

        public string StatusMessage
        {
            get => _statusMessage;
            set => SetProperty(ref _statusMessage, value);
        }

        public ObservableCollection<string> SelectedItemErrors
        {
            get => _selectedItemErrors;
            set => SetProperty(ref _selectedItemErrors, value);
        }

        public int TotalErrorCount
        {
            get => _totalErrorCount;
            set => SetProperty(ref _totalErrorCount, value);
        }

        public bool IsErrorDialogOpen
        {
            get => _isErrorDialogOpen;
            set => SetProperty(ref _isErrorDialogOpen, value);
        }

        public ICommand RetrieveSelectionCommand { get; }
        public ICommand AnalyzeCommand { get; }
        public ICommand ApplyCommand { get; }
        public ICommand ClearCommand { get; }
        public ICommand ShowErrorsCommand { get; }
        public ICommand CloseCommand { get; }
        public ICommand RowSelectedCommand { get; }

        // Add this property to track selected item
        private FormworkItem? _selectedItem;
        public FormworkItem? SelectedItem
        {
            get => _selectedItem;
            set => SetProperty(ref _selectedItem, value);
        }

        private bool CanRetrieveSelection()
        {
            return !_isBusy && gateway.HasActiveDocument();
        }

        private bool CanApply()
        {
            return !IsBusy && _hasCurrentAnalysis && gateway.HasActiveDocument() && TotalVolume > 0;
        }

        private bool CanClear(object? parameter)
        {
            return !_isBusy && (Items.Count > 0 || TotalArea != 0 || TotalVolume != 0 || ElementCount != 0);
        }

        private bool CanShowErrors()
        {
            return TotalErrorCount > 0;
        }

        private async Task RetrieveSelectionAsync()
        {
            try
            {
                IsBusy = true;
                Report.Info(Translate("Formwork_GettingSelection"));

                var ids = await gateway.GetSelectedElementIdsAsync();

                if (ids.Count == 0)
                {
                    StatusMessage = Translate("Common_NoElementsSelected");
                    Report.Info(StatusMessage);
                    return;
                }

                // Snapshot what's currently in the UI collections (fast) on UI thread
                var existingElementIds = Items.Select(x => x.ElementId).ToHashSet();
                var filtered = new List<long>(ids.Count);
                foreach (var id in ids)
                {
                    if (!existingElementIds.Contains(id))
                        filtered.Add(id);
                }

                ids = filtered;
                if (ids.Count == 0)
                {
                    StatusMessage = LocalizationManager.Instance.GetString("Formwork_NoNewElementsSelected");
                    Report.Info(StatusMessage);
                    return;
                }
                ExecutorResult<IReadOnlyList<FormworkItem>> result =
                    await gateway.AnalyzeItemMetadata(ids);

                if (!result.IsSuccess || result.Result.Count == 0)
                    throw new Exception(result.ErrorMessage ?? LocalizationManager.Instance.GetString("Formwork_AnalysisFailed"));

                // Heavy-ish work: dedupe + partition (background)
                var prepared = await Task.Run(() =>
                {
                    var existing = new HashSet<long>(existingElementIds);

                    var addAll = new List<FormworkItem>(result.Result.Count);
                    var addFloors = new List<FormworkItem>();
                    var addBeams = new List<FormworkItem>();
                    var addColumns = new List<FormworkItem>();
                    var addWalls = new List<FormworkItem>();
                    var addFoundations = new List<FormworkItem>();

                    foreach (var item in result.Result)
                    {
                        // Deduplicate by element ID across the category lists.
                        if (!existing.Add(item.ElementId))
                            continue;

                        addAll.Add(item);

                        switch (FormworkCategory.FromRevitCategoryId(item.CategoryId).Kind)
                        {
                            case FormworkCategoryKind.Floor:
                                addFloors.Add(item);
                                break;
                            case FormworkCategoryKind.Beam:
                                addBeams.Add(item);
                                break;
                            case FormworkCategoryKind.Column:
                                addColumns.Add(item);
                                break;
                            case FormworkCategoryKind.Wall:
                                addWalls.Add(item);
                                break;
                            case FormworkCategoryKind.Foundation:
                                addFoundations.Add(item);
                                break;
                        }
                    }

                    return (addAll, addFloors, addBeams, addColumns, addWalls, addFoundations);
                });

                if (prepared.addAll.Count == 0)
                {
                    StatusMessage = Translate("Formwork_NoNewElementsSelected");
                    Report.Info(StatusMessage);
                    return;
                }

                ExecutorResult<IReadOnlyList<ParameterInfo>> parameters = await gateway.GetAvailableParametersAsync(prepared.addAll[0].UniqueId);
                ExecutorResult<IReadOnlyList<MaterialInfo>> materials = await gateway.GetAvailableMaterialsAsync();
                if (!parameters.IsSuccess || !materials.IsSuccess)
                {
                    throw new InvalidOperationException(parameters.ErrorMessage ?? materials.ErrorMessage
                        ?? Translate("Formwork_AnalysisFailed"));
                }

                // Marshal once: apply to ObservableCollections on UI thread
                await System.Windows.Application.Current.Dispatcher.InvokeAsync(
                    () =>
                    {
                        ResetAnalysis();
                        ParameterInfo? nameDefinition = SelectedNameDefinition;
                        long? materialId = SelectedFormworkMaterial?.MaterialId;
                        foreach (var item in prepared.addAll) Items.Add(item);
                        foreach (var item in prepared.addFloors) FloorItems.Add(item);
                        foreach (var item in prepared.addBeams) BeamItems.Add(item);
                        foreach (var item in prepared.addColumns) ColumnItems.Add(item);
                        foreach (var item in prepared.addWalls) WallItems.Add(item);
                        foreach (var item in prepared.addFoundations) FoundationItems.Add(item);

                        ElementCount += prepared.addAll.Count;
                        // Populate parameters and materials from selected elements
                        AvailableParameters = new(parameters.Result.OrderBy(x => x.Name));
                        AvailableMaterials = new(materials.Result.OrderBy(x => x.Name)
                            .Prepend(new MaterialInfo(0, Translate("Formwork_DefaultMaterial"))));
                        ParameterInfo? retainedDefinition = AvailableParameters.FirstOrDefault(
                            candidate => IsSameParameter(candidate, nameDefinition));
                        SelectedNameDefinition = retainedDefinition;
                        SelectedFormworkMaterial = AvailableMaterials.FirstOrDefault(
                            candidate => candidate.MaterialId == materialId) ?? AvailableMaterials[0];
                    }
                );

                StatusMessage = ElementCount > 0
                    ? Translate("Formwork_ElementsSelected", ElementCount)
                    : LocalizationManager.Instance.GetString("Formwork_SelectAndAnalyze");
                Report.Info(StatusMessage);
            }
            catch (Exception ex)
            {
                StatusMessage = $"{LocalizationManager.Instance.GetString("Error")}: {ex.Message}";
                Report.Error(StatusMessage, ex);
            }
            finally
            {
                IsBusy = false;
            }
        }


        private bool CanAnalyze()
        {
            return !IsBusy && gateway.HasActiveDocument() && VisibleItems.Count > 0;
        }

        private List<FormworkItem> ItemsForAnalysis(FormworkCategoryKind kind, ObservableCollection<FormworkItem> items)
        {
            return SelectedCategory == FormworkCategoryKind.Unknown || SelectedCategory == kind ? [.. items] : [];
        }

        private async Task UpdateItemNamesFromSelectedParameterAsync(ParameterInfo? selectedParameter)
        {
            int requestId = ++_nameUpdateRequestId;
            List<FormworkItem> items = [.. Items];

            if (items.Count == 0)
            {
                return;
            }

            if (selectedParameter is null)
            {
                await System.Windows.Application.Current.Dispatcher.InvokeAsync(() =>
                {
                    if (requestId != _nameUpdateRequestId)
                    {
                        return;
                    }

                    foreach (FormworkItem item in items)
                    {
                        item.ResetName();
                    }
                });
                return;
            }

            try
            {
                ExecutorResult<IReadOnlyDictionary<string, string>> result =
                    await gateway.GetElementNamesFromParameterAsync(
                        uniqueIds: items.Select(x => x.UniqueId).ToList(),
                        parameterId: selectedParameter.Id,
                        sharedParameterGuid: selectedParameter.Guid.ToString(),
                        parameterName: selectedParameter.Name
                    );

                if (requestId != _nameUpdateRequestId || !IsSameParameter(selectedParameter, SelectedNameDefinition))
                {
                    return;
                }

                if (!result.IsSuccess)
                {
                    StatusMessage = $"{LocalizationManager.Instance.GetString("Error")}: {result.ErrorMessage}";
                    Report.Error(StatusMessage);
                    return;
                }

                IReadOnlyDictionary<string, string> namesByUniqueId = result.Result;

                await System.Windows.Application.Current.Dispatcher.InvokeAsync(() =>
                {
                    if (requestId != _nameUpdateRequestId || !IsSameParameter(selectedParameter, SelectedNameDefinition))
                    {
                        return;
                    }

                    foreach (FormworkItem item in items)
                    {
                        namesByUniqueId.TryGetValue(item.UniqueId, out string? parameterValue);
                        item.SetNameFromParameterValue(parameterValue);
                    }
                });
            }
            catch (Exception ex)
            {
                if (requestId == _nameUpdateRequestId && IsSameParameter(selectedParameter, SelectedNameDefinition))
                {
                    StatusMessage = $"{LocalizationManager.Instance.GetString("Error")}: {ex.Message}";
                    Report.Error(StatusMessage, ex);
                }
            }
        }

        private static bool IsSameParameter(ParameterInfo? left, ParameterInfo? right)
        {
            return left?.Id == right?.Id
                && left?.Guid == right?.Guid
                && string.Equals(left?.Name, right?.Name, StringComparison.Ordinal);
        }

        private async Task AnalyzeAsync()
        {
            try
            {
                IsBusy = true;
                ResetAnalysis();

                StatusMessage = LocalizationManager.Instance.GetString("Formwork_Analyzing");
                Report.Info(StatusMessage);

                List<FormworkItem> floorItems = ItemsForAnalysis(FormworkCategoryKind.Floor, FloorItems);
                List<FormworkItem> beamItems = ItemsForAnalysis(FormworkCategoryKind.Beam, BeamItems);
                List<FormworkItem> columnItems = ItemsForAnalysis(FormworkCategoryKind.Column, ColumnItems);
                List<FormworkItem> wallItems = ItemsForAnalysis(FormworkCategoryKind.Wall, WallItems);
                List<FormworkItem> foundationItems = ItemsForAnalysis(FormworkCategoryKind.Foundation, FoundationItems);

                // Get material ID if selected (clean abstraction - no Revit types)
                long materialId = SelectedFormworkMaterial?.MaterialId ?? 0;

                // Revit work (heavy / API-bound) -> run via gateway (it already uses Context.Executor)
                // Gateway handles conversion from clean abstraction to Revit objects
                ExecutorResult<FormworkAnalysisBatchResult> result = await gateway.AnalyzeSelection(
                    floors: floorItems,
                    beams: beamItems,
                    columns: columnItems,
                    walls: wallItems,
                    foundations: foundationItems,
                    materialId: materialId,
                    nameBuiltinParameterId: SelectedNameDefinition?.Id ?? 0,
                    nameSharedParameterGuid: SelectedNameDefinition?.Guid.ToString() ?? ""
                );

                if (!result.IsSuccess || result.Result is null)
                    throw new Exception(result.ErrorMessage ?? LocalizationManager.Instance.GetString("Formwork_AnalysisFailed"));

                FormworkAnalysisBatchResult batch = result.Result;

                await System.Windows.Application.Current.Dispatcher.InvokeAsync(() =>
                {
                    // Index all current items by UniqueId for fast update
                    var byId = Items.ToDictionary(x => x.UniqueId, StringComparer.Ordinal);

                    foreach (KeyValuePair<string, FormworkItemUpdate> kvp in batch.ItemUpdatesByUniqueId)
                    {
                        if (!byId.TryGetValue(kvp.Key, out var item))
                            continue;

                        FormworkItemUpdate u = kvp.Value;
                        item.FormworkItemUpdate = u;
                        // These setters will refresh DataGrid because FormworkItem implements INotifyPropertyChanged
                        item.IntersectionAreaSquareMeters = gateway.ConvertSquareFeetToSquareMeters(
                            u.TotalIntersectionFormworkArea
                        );
                        item.OriginalFormworkAreaSquareMeters = gateway.ConvertSquareFeetToSquareMeters(
                            u.OriginalFormworkArea
                        );
                        item.FormworkAreaSquareMeters = gateway.ConvertSquareFeetToSquareMeters(
                            u.FormworkArea
                        );
                        item.VolumeCubicMeters = gateway.ConvertCubicFeetToCubicMeters(
                            u.Volume
                        );
                        item.ErrorMessages.Clear();
                        for (int i = 0; i < u.ErrorMessages.Count; i++)
                            item.ErrorMessages.Add(u.ErrorMessages[i]);
                    }

                    TotalArea = gateway.ConvertSquareFeetToSquareMeters(batch.SummaryByCategoryId.Values.Sum(x => x.TotalFormworkArea));
                    TotalVolume = gateway.ConvertCubicFeetToCubicMeters(batch.SummaryByCategoryId.Values.Sum(x => x.TotalVolume));

                    UpdateTotalErrorCount();
                    _hasCurrentAnalysis = batch.ItemUpdatesByUniqueId.Count > 0;
                    SelectedItem ??= VisibleItems.FirstOrDefault(item => item.FormworkItemUpdate is not null);

                    StatusMessage = ElementCount > 0
                        ? LocalizationManager.Instance.GetString("Formwork_AnalysisCompleted")
                        : LocalizationManager.Instance.GetString("Formwork_SelectAndAnalyze");
                    Report.Info(Translate("Formwork_AnalysisLog", StatusMessage, ElementCount, TotalArea, TotalVolume, TotalErrorCount));
                });
            }
            catch (Exception ex)
            {
                StatusMessage = $"{LocalizationManager.Instance.GetString("Error")}: {ex.Message}";
                Report.Error(StatusMessage, ex);
            }
            finally
            {
                IsBusy = false;
            }
        }

        private async Task ApplyAsync()
        {
            try
            {
                IsBusy = true;

                StatusMessage = LocalizationManager.Instance.GetString("Formwork_ApplyingParameters");
                Report.Info(StatusMessage);

                List<FormworkItem> items = [.. Items.Where(x => x.FormworkItemUpdate is not null)];

                if (items.Count == 0)
                    throw new Exception(LocalizationManager.Instance.GetString("Formwork_NoItemsToApply"));

                // Apply parameters to elements via gateway
                ExecutorResult<int> result = await gateway.ApplyParametersAsync(items);

                if (!result.IsSuccess)
                    throw new Exception(result.ErrorMessage ?? LocalizationManager.Instance.GetString("Formwork_ApplyParametersFailed"));

                StatusMessage = Translate("Formwork_ParametersApplied", result.Result);
                Report.Info(StatusMessage);
            }
            catch (Exception ex)
            {
                StatusMessage = $"{LocalizationManager.Instance.GetString("Error")}: {ex.Message}";
                Report.Error(StatusMessage, ex);
            }
            finally
            {
                IsBusy = false;
            }
        }

        private void InvalidateAnalysisForOptions()
        {
            if (!_hasCurrentAnalysis)
            {
                return;
            }

            ResetAnalysis();
            StatusMessage = Translate("Formwork_AnalysisRequired");
            CommandManager.InvalidateRequerySuggested();
        }

        private void ResetAnalysis()
        {
            _hasCurrentAnalysis = false;
            foreach (FormworkItem item in Items)
            {
                item.FormworkItemUpdate = null;
                item.OriginalFormworkAreaSquareMeters = 0;
                item.IntersectionAreaSquareMeters = 0;
                item.FormworkAreaSquareMeters = 0;
                item.VolumeCubicMeters = 0;
                item.ErrorMessages.Clear();
            }

            TotalArea = 0;
            TotalVolume = 0;
            TotalErrorCount = 0;
            SelectedItemErrors.Clear();
            IsErrorDialogOpen = false;
        }

        private void OnClear(object? parameter)
        {
            Items.Clear();
            FloorItems.Clear();
            BeamItems.Clear();
            ColumnItems.Clear();
            WallItems.Clear();
            FoundationItems.Clear();

            //_currentSelection.Clear();

            ResetAnalysis();
            ElementCount = 0;
            AvailableParameters.Clear();
            AvailableMaterials.Clear();
            SelectedNameDefinition = null;
            SelectedFormworkMaterial = null;
            SelectedCategory = FormworkCategoryKind.Unknown;
            StatusMessage = LocalizationManager.Instance.GetString("Formwork_ClearedResults");
            Report.Info(StatusMessage);

            CommandManager.InvalidateRequerySuggested();
        }

        private void OnClose(object? parameter)
        {
            Report.Info(Translate("Formwork_WindowClosed"));
            if (parameter is Window window)
            {
                window.Close();
            }
        }

        private void OnShowErrors()
        {
            if (IsErrorDialogOpen)
            {
                IsErrorDialogOpen = false;
                return;
            }

            SelectedItemErrors.Clear();
            foreach (var item in Items.Where(x => x.HasErrors))
            {
                foreach (var error in item.ErrorMessages)
                {
                    SelectedItemErrors.Add($"[{item.ElementId} · {item.Name}] {error}");
                }
            }
            IsErrorDialogOpen = true;
        }

        // Add this method to handle row selection
        private async Task OnRowSelectedAsync()
        {
            if (SelectedItem != null)
            {
                long elementId = SelectedItem.ElementId;
                StatusMessage = $"{LocalizationManager.Instance.GetString("_SelectedElementId")}: {elementId}";
                
                await highlightElementUseCase.ExecuteAsync(elementId);
            }
        }

        private void UpdateTotalErrorCount()
        {
            TotalErrorCount = Items.Sum(x => x.ErrorCount);
        }
    }
}
