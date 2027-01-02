// Project: vtools-core
// Component: Property Selection
// Purpose: Coordinates selection scope, parameter value groups, and matching element selection in the tool window.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using VToolsV4.Core.ViewModels;
using VToolsV4.PropertySelection.Models;
using VToolsV4.PropertySelection.Ports;
using static VToolsV4.Core.LocalizationManager;

namespace VToolsV4.PropertySelection.ViewModels
{
    public sealed class PropertySelectionViewModel : ViewModelBase
    {
        private readonly IPropertySelectionGateway gateway;
        private readonly SemaphoreSlim operationGate = new(1, 1);
        private bool isBusy;
        private bool isInitialized;
        private bool isAndOperator = true;
        private bool suppressSelectionUpdate;
        private IReadOnlyList<long> currentSelectedElementIds = [];
        private PropertySelectionValue? selectedCategory;
        private PropertySelectionParameter? selectedParameter;
        private HashSet<long>? categoryIds;
        private int sourceElementCount;
        private int filteredElementsCount;
        private int selectedValuesCount;
        private string scopeDescription = string.Empty;
        private string statusMessage = Translate("PropertySelection_Loading");

        public PropertySelectionViewModel(IPropertySelectionGateway gateway)
        {
            this.gateway = gateway ?? throw new ArgumentNullException(nameof(gateway));

            RefreshCommand = new RelayCommand(async _ => await RefreshAsync(), _ => CanRefresh());
            LoadValuesCommand = new RelayCommand(
                async parameter => await LoadValuesAsync((PropertySelectionParameter)parameter!),
                parameter => CanRefresh() && parameter is PropertySelectionParameter { IsValuesLoaded: false });
            ClearCommand = new RelayCommand(async _ => await ClearAsync(), _ => CanClear());
            ShowSelectedCommand = new RelayCommand(async _ => await ShowSelectedAsync(), _ => CanShowSelected());
            CloseCommand = new RelayCommand(_ => CloseRequested?.Invoke(this, EventArgs.Empty));
        }

        public event EventHandler? CloseRequested;

        public ObservableCollection<PropertySelectionParameter> Parameters { get; } = [];
        public ObservableCollection<PropertySelectionValue> Categories { get; } = [];
        public IReadOnlyList<PropertySelectionValue> VisibleValues => SelectedParameter?.Values
            .Where(value => value.ElementCount > 0)
            .ToList() ?? [];

        public PropertySelectionParameter? SelectedParameter
        {
            get => selectedParameter;
            set
            {
                if (SetProperty(ref selectedParameter, value))
                    OnPropertyChanged(nameof(VisibleValues));
            }
        }

        public PropertySelectionValue? SelectedCategory
        {
            get => selectedCategory;
            set
            {
                if (!SetProperty(ref selectedCategory, value))
                    return;

                categoryIds = value is { ElementIds.Count: > 0 } ? [.. value.ElementIds] : null;
                foreach (PropertySelectionValue item in GetLoadedValues())
                    item.SetCategoryScope(categoryIds);

                OnPropertyChanged(nameof(VisibleValues));
                if (!IsBusy && HasCheckedValues())
                    _ = ApplyCurrentFilterAsync();
            }
        }

        public ICommand RefreshCommand { get; }
        public ICommand LoadValuesCommand { get; }
        public ICommand ClearCommand { get; }
        public ICommand ShowSelectedCommand { get; }
        public ICommand CloseCommand { get; }

        public int SourceElementCount
        {
            get => sourceElementCount;
            private set => SetProperty(ref sourceElementCount, value);
        }

        public int FilteredElementsCount
        {
            get => filteredElementsCount;
            private set
            {
                if (SetProperty(ref filteredElementsCount, value))
                {
                    CommandManager.InvalidateRequerySuggested();
                }
            }
        }

        public int SelectedValuesCount
        {
            get => selectedValuesCount;
            private set
            {
                if (SetProperty(ref selectedValuesCount, value))
                {
                    CommandManager.InvalidateRequerySuggested();
                }
            }
        }

        public string ScopeDescription
        {
            get => scopeDescription;
            private set => SetProperty(ref scopeDescription, value);
        }

        public string StatusMessage
        {
            get => statusMessage;
            private set => SetProperty(ref statusMessage, value);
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

        public bool IsAndOperator
        {
            get => isAndOperator;
            set
            {
                if (SetProperty(ref isAndOperator, value))
                {
                    OnPropertyChanged(nameof(IsOrOperator));
                    _ = ApplyCurrentFilterAsync();
                }
            }
        }

        public bool IsOrOperator
        {
            get => !IsAndOperator;
            set
            {
                if (value)
                {
                    IsAndOperator = false;
                }
            }
        }

        public async Task InitializeAsync()
        {
            if (isInitialized)
            {
                return;
            }

            isInitialized = true;
            await RefreshAsync();
        }

        public async Task LoadValuesAsync(PropertySelectionParameter parameter)
        {
            if (parameter.IsValuesLoaded || parameter.IsLoadingValues)
            {
                return;
            }

            await operationGate.WaitAsync();
            try
            {
                if (parameter.IsValuesLoaded || !Parameters.Contains(parameter))
                {
                    return;
                }

                IsBusy = true;
                parameter.IsLoadingValues = true;
                StatusMessage = Translate("PropertySelection_LoadingValues", parameter.Name);

                var result = await gateway.LoadValuesAsync(parameter.Key);
                if (!result.IsSuccess)
                {
                    parameter.IsLoadingValues = false;
                    StatusMessage = result.ErrorMessage ?? result.Exception?.Message ?? Translate("PropertySelection_ValueLoadFailed");
                    return;
                }

                parameter.ReplaceValues(result.Result);
                foreach (PropertySelectionValue value in parameter.Values)
                {
                    value.SetCategoryScope(categoryIds);
                    value.PropertyChanged += OnValuePropertyChanged;
                }

                if (parameter == SelectedParameter)
                    OnPropertyChanged(nameof(VisibleValues));

                StatusMessage = Translate("PropertySelection_ValuesLoaded", parameter.Values.Count, parameter.Name);
            }
            finally
            {
                IsBusy = false;
                operationGate.Release();
            }
        }

        private bool CanRefresh()
        {
            return !IsBusy && gateway.HasActiveDocument();
        }

        private bool CanClear()
        {
            return !IsBusy && HasCheckedValues();
        }

        private bool HasCheckedValues() => GetLoadedValues().Any(value => value.IsSelected);

        private bool CanShowSelected()
        {
            return !IsBusy && currentSelectedElementIds.Count > 0 && gateway.HasActiveDocument();
        }

        private async Task RefreshAsync()
        {
            await operationGate.WaitAsync();
            try
            {
                IsBusy = true;
                StatusMessage = Translate("PropertySelection_Reading");
                UnsubscribeValueHandlers();
                Parameters.Clear();
                Categories.Clear();
                SelectedCategory = null;
                SourceElementCount = 0;
                ScopeDescription = string.Empty;
                SetCurrentSelectedElementIds([]);
                SelectedValuesCount = 0;

                var result = await gateway.LoadSnapshotAsync();
                if (!result.IsSuccess)
                {
                    StatusMessage = result.ErrorMessage ?? result.Exception?.Message ?? Translate("PropertySelection_ReadFailed");
                    return;
                }

                foreach (PropertySelectionParameter parameter in result.Result.Parameters)
                {
                    Parameters.Add(parameter);
                }

                Categories.Add(new PropertySelectionValue(Translate("Formwork_AllCategories"), []));
                foreach (PropertySelectionValue category in result.Result.Categories)
                    Categories.Add(category);
                SelectedCategory = Categories[0];

                SourceElementCount = result.Result.SourceElementCount;
                ScopeDescription = result.Result.ScopeDescription;
                StatusMessage = SourceElementCount == 0
                    ? Translate("PropertySelection_NoBindableElements")
                    : Translate("PropertySelection_Loaded", Parameters.Count, SourceElementCount);
            }
            finally
            {
                IsBusy = false;
                operationGate.Release();
            }
        }

        private async Task ClearAsync()
        {
            await operationGate.WaitAsync();
            try
            {
                IsBusy = true;
                suppressSelectionUpdate = true;
                foreach (PropertySelectionValue value in GetLoadedValues())
                {
                    value.IsSelected = false;
                }

                SelectedValuesCount = 0;
                SetCurrentSelectedElementIds([]);
                var result = await gateway.ApplySelectionAsync([]);
                StatusMessage = result.IsSuccess
                    ? Translate("PropertySelection_Cleared")
                    : result.ErrorMessage ?? result.Exception?.Message ?? Translate("Common_ClearSelectionFailed");
            }
            finally
            {
                suppressSelectionUpdate = false;
                IsBusy = false;
                operationGate.Release();
            }
        }

        private async Task ShowSelectedAsync()
        {
            await operationGate.WaitAsync();
            try
            {
                IsBusy = true;
                var result = await gateway.ShowElementsAsync(currentSelectedElementIds);
                StatusMessage = result.IsSuccess
                    ? Translate("PropertySelection_Showing", result.Result)
                    : result.ErrorMessage ?? result.Exception?.Message ?? Translate("Common_ShowSelectionFailed");
            }
            finally
            {
                IsBusy = false;
                operationGate.Release();
            }
        }

        private void OnValuePropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (suppressSelectionUpdate || e.PropertyName != nameof(PropertySelectionValue.IsSelected))
            {
                return;
            }

            _ = ApplyCurrentFilterAsync();
        }

        private async Task ApplyCurrentFilterAsync()
        {
            await operationGate.WaitAsync();
            try
            {
                List<PropertySelectionValue> selectedValues = GetLoadedValues()
                    .Where(x => x.IsEnabled && x.IsSelected && x.ElementCount > 0)
                    .ToList();

                List<long> filteredIds = BuildFilteredElementIds(selectedValues);
                SelectedValuesCount = selectedValues.Count;
                SetCurrentSelectedElementIds(filteredIds);

                var result = await gateway.ApplySelectionAsync(filteredIds);
                if (!result.IsSuccess)
                {
                    StatusMessage = result.ErrorMessage ?? result.Exception?.Message ?? Translate("PropertySelection_UpdateFailed");
                    return;
                }

                StatusMessage = selectedValues.Count == 0
                    ? Translate("PropertySelection_NoValuesSelected")
                    : Translate("PropertySelection_FilterResult", filteredIds.Count, selectedValues.Count);
            }
            finally
            {
                operationGate.Release();
            }
        }

        private List<long> BuildFilteredElementIds(List<PropertySelectionValue> selectedValues)
        {
            if (selectedValues.Count == 0)
            {
                return [];
            }

            HashSet<long> ids = [.. selectedValues[0].ElementIds];
            if (IsAndOperator)
            {
                foreach (PropertySelectionValue value in selectedValues.Skip(1))
                {
                    ids.IntersectWith(value.ElementIds);
                }
            }
            else
            {
                foreach (PropertySelectionValue value in selectedValues.Skip(1))
                {
                    ids.UnionWith(value.ElementIds);
                }
            }

            if (categoryIds is not null)
                ids.IntersectWith(categoryIds);
            return ids.OrderBy(x => x).ToList();
        }

        private void SetCurrentSelectedElementIds(IReadOnlyList<long> elementIds)
        {
            currentSelectedElementIds = elementIds;
            FilteredElementsCount = currentSelectedElementIds.Count;
            CommandManager.InvalidateRequerySuggested();
        }

        private IEnumerable<PropertySelectionValue> GetLoadedValues()
        {
            return Parameters
                .Where(x => x.IsValuesLoaded)
                .SelectMany(x => x.Values);
        }

        private void UnsubscribeValueHandlers()
        {
            foreach (PropertySelectionValue value in GetLoadedValues())
            {
                value.PropertyChanged -= OnValuePropertyChanged;
            }
        }
    }
}
