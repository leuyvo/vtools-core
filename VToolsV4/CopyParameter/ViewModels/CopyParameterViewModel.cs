// Project: vtools-core
// Component: Copy Parameter
// Purpose: Coordinates element selection, parameter mappings, and copy results in the tool window.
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
using VToolsV4.CopyParameter.Models;
using VToolsV4.CopyParameter.Ports;
using static VToolsV4.Core.LocalizationManager;

namespace VToolsV4.CopyParameter.ViewModels
{
    public sealed class CopyParameterViewModel : ViewModelBase
    {
        private readonly ICopyParameterGateway gateway;
        private readonly HashSet<string> elementUniqueIds = new(StringComparer.Ordinal);
        private readonly HashSet<long> knownCategoryIds = [];
        private readonly HashSet<string> parameterKeys = new(StringComparer.Ordinal);

        private bool isBusy;
        private bool isAllPairsApplied;
        private bool isRefreshingAllPairsApplied;
        private bool hasWritableTargets;
        private bool isPairEditorOpen;
        private string statusMessage = Translate("CopyParameter_InitialStatus");
        private string selectionScope = "—";
        private string selectionLevel = "—";
        private CopyParameterDescriptor? selectedSourceParameter;
        private CopyParameterDescriptor? selectedDestinationParameter;
        private CopyParameterPair? selectedParameterPair;
        private int copiedParameters;

        public CopyParameterViewModel(ICopyParameterGateway gateway)
        {
            this.gateway = gateway ?? throw new ArgumentNullException(nameof(gateway));

            Elements = [];
            AvailableParameters = [];
            DestinationParameters = [];
            ParameterPairs = [];

            PickElementsCommand = new RelayCommand(async parameter => await PickElementsAsync(parameter), _ => CanUseDocument());
            GetSelectedElementsCommand = new RelayCommand(async _ => await GetSelectedElementsAsync(), _ => CanUseDocument());
            ClearElementsCommand = new RelayCommand(_ => ClearElements(), _ => CanClearElements());
            OpenPairEditorCommand = new RelayCommand(
                _ => IsPairEditorOpen = !IsPairEditorOpen,
                _ => !IsBusy && AvailableParameters.Count > 0
            );
            AddParameterPairCommand = new RelayCommand(_ => AddParameterPair(), _ => CanAddParameterPair());
            RemoveParameterPairCommand = new RelayCommand(_ => RemoveSelectedParameterPair(), _ => SelectedParameterPair is not null && !IsBusy);
            CheckTargetsCommand = new RelayCommand(async _ => await CheckTargetsAsync(), _ => CanCheckTargets());
            RunCommand = new RelayCommand(async parameter => await RunAsync(parameter), _ => CanRun());
            CloseCommand = new RelayCommand(parameter =>
            {
                if (parameter is Window window)
                {
                    window.Close();
                }
            }, _ => !IsBusy);
        }

        public ObservableCollection<CopyParameterElementItem> Elements { get; }
        public ObservableCollection<CopyParameterDescriptor> AvailableParameters { get; }
        public ObservableCollection<CopyParameterDescriptor> DestinationParameters { get; }
        public ObservableCollection<CopyParameterPair> ParameterPairs { get; }

        public ICommand PickElementsCommand { get; }
        public ICommand GetSelectedElementsCommand { get; }
        public ICommand ClearElementsCommand { get; }
        public ICommand OpenPairEditorCommand { get; }
        public ICommand AddParameterPairCommand { get; }
        public ICommand RemoveParameterPairCommand { get; }
        public ICommand CheckTargetsCommand { get; }
        public ICommand RunCommand { get; }
        public ICommand CloseCommand { get; }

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

        public string StatusMessage
        {
            get => statusMessage;
            private set => SetProperty(ref statusMessage, value);
        }

        public bool IsPairEditorOpen
        {
            get => isPairEditorOpen;
            set => SetProperty(ref isPairEditorOpen, value);
        }

        public string SelectionScope
        {
            get => selectionScope;
            private set => SetProperty(ref selectionScope, value);
        }

        public string SelectionLevel
        {
            get => selectionLevel;
            private set => SetProperty(ref selectionLevel, value);
        }

        public bool NeedsTargetCheck => !hasWritableTargets && AppliedParameterPairsCount > 0;

        public CopyParameterDescriptor? SelectedSourceParameter
        {
            get => selectedSourceParameter;
            set
            {
                if (SetProperty(ref selectedSourceParameter, value))
                {
                    RefreshDestinationParameters();
                    CommandManager.InvalidateRequerySuggested();
                }
            }
        }

        public CopyParameterDescriptor? SelectedDestinationParameter
        {
            get => selectedDestinationParameter;
            set
            {
                if (SetProperty(ref selectedDestinationParameter, value))
                {
                    CommandManager.InvalidateRequerySuggested();
                }
            }
        }

        public CopyParameterPair? SelectedParameterPair
        {
            get => selectedParameterPair;
            set
            {
                if (SetProperty(ref selectedParameterPair, value))
                {
                    CommandManager.InvalidateRequerySuggested();
                }
            }
        }

        public bool IsAllPairsApplied
        {
            get => isAllPairsApplied;
            set
            {
                if (!SetProperty(ref isAllPairsApplied, value) || isRefreshingAllPairsApplied)
                {
                    return;
                }

                isRefreshingAllPairsApplied = true;
                foreach (CopyParameterPair pair in ParameterPairs)
                {
                    pair.IsApplied = value;
                }

                isRefreshingAllPairsApplied = false;
                InvalidateTargetCheck();
                StatusMessage = Translate("CopyParameter_TargetsNeedCheck");
                RefreshPairState();
            }
        }

        public int ElementCount => Elements.Count;
        public int AvailableParameterCount => AvailableParameters.Count;
        public int ParameterPairsCount => ParameterPairs.Count;
        public int AppliedParameterPairsCount => ParameterPairs.Count(x => x.IsApplied);

        public int CopiedParameters
        {
            get => copiedParameters;
            private set => SetProperty(ref copiedParameters, value);
        }

        private async Task PickElementsAsync(object? parameter)
        {
            await WithHiddenWindowAsync(parameter, async () =>
            {
                await RunBusyAsync(async () =>
                {
                    ExecutorResult<CopyParameterSelectionResult> result = await gateway.PickElementsAsync(
                        CurrentUniqueIds(),
                        [.. knownCategoryIds],
                        CurrentElementIds()
                    );
                    AddSelectionResult(result, Translate("CopyParameter_Picked"));
                });
            });
        }

        private async Task GetSelectedElementsAsync()
        {
            await RunBusyAsync(async () =>
            {
                ExecutorResult<CopyParameterSelectionResult> result = await gateway.GetCurrentSelectedElementsAsync(
                    CurrentUniqueIds(),
                    [.. knownCategoryIds]
                );
                AddSelectionResult(result, Translate("CopyParameter_Added"));
            });
        }

        private void ClearElements()
        {
            foreach (CopyParameterPair pair in ParameterPairs)
            {
                pair.PropertyChanged -= OnParameterPairPropertyChanged;
            }

            Elements.Clear();
            AvailableParameters.Clear();
            DestinationParameters.Clear();
            ParameterPairs.Clear();
            InvalidateTargetCheck();
            IsPairEditorOpen = false;
            elementUniqueIds.Clear();
            knownCategoryIds.Clear();
            parameterKeys.Clear();
            SelectedSourceParameter = null;
            SelectedDestinationParameter = null;
            SelectedParameterPair = null;
            CopiedParameters = 0;
            StatusMessage = Translate("CopyParameter_Cleared");
            RefreshSelectionSummary();
            RefreshCounts();
            RefreshPairState();
        }

        private void AddParameterPair()
        {
            if (SelectedSourceParameter is null || SelectedDestinationParameter is null)
            {
                return;
            }

            if (PairExists(SelectedSourceParameter, SelectedDestinationParameter))
            {
                StatusMessage = Translate("CopyParameter_PairExists");
                return;
            }

            var pair = new CopyParameterPair(SelectedSourceParameter, SelectedDestinationParameter);
            pair.PropertyChanged += OnParameterPairPropertyChanged;
            ParameterPairs.Add(pair);
            SelectedParameterPair = pair;
            SelectedDestinationParameter = null;
            RefreshDestinationParameters();
            RefreshPairState();
            InvalidateTargetCheck();
            IsPairEditorOpen = false;
            StatusMessage = Translate("CopyParameter_PairAdded", pair.SourceParameter.Name, pair.DestinationParameter.Name);
        }

        private void RemoveSelectedParameterPair()
        {
            if (SelectedParameterPair is null)
            {
                return;
            }

            CopyParameterPair pair = SelectedParameterPair;
            pair.PropertyChanged -= OnParameterPairPropertyChanged;
            ParameterPairs.Remove(pair);
            SelectedParameterPair = null;
            RefreshDestinationParameters();
            RefreshPairState();
            InvalidateTargetCheck();
            StatusMessage = Translate("Common_ParameterPairRemoved");
        }

        private async Task CheckTargetsAsync()
        {
            await RunBusyAsync(async () =>
            {
                InvalidateTargetCheck();
                StatusMessage = Translate("CopyParameter_CheckingTargets");
                IReadOnlyList<string> uniqueIds = CurrentUniqueIds();
                List<CopyParameterPair> pairs = [.. ParameterPairs.Where(pair => pair.IsApplied)];
                ExecutorResult<IReadOnlyDictionary<CopyParameterPair, int>> result =
                    await gateway.CheckWritableTargetsAsync(uniqueIds, pairs);

                if (!result.IsSuccess)
                {
                    StatusMessage = result.ErrorMessage ?? Translate("CopyParameter_CheckTargetsFailed");
                    return;
                }

                foreach (KeyValuePair<CopyParameterPair, int> target in result.Result)
                {
                    target.Key.TargetCheck = (target.Value, uniqueIds.Count);
                }

                hasWritableTargets = result.Result.Values.Any(count => count > 0);
                OnPropertyChanged(nameof(NeedsTargetCheck));
                StatusMessage = Translate(hasWritableTargets
                    ? "CopyParameter_TargetsChecked"
                    : "CopyParameter_NoWritableTargets");
            });
        }

        private void InvalidateTargetCheck()
        {
            hasWritableTargets = false;
            foreach (CopyParameterPair pair in ParameterPairs)
            {
                pair.TargetCheck = null;
            }
            OnPropertyChanged(nameof(NeedsTargetCheck));
        }

        private async Task RunAsync(object? parameter)
        {
            await WithHiddenWindowAsync(parameter, async () =>
            {
                await RunBusyAsync(async () =>
                {
                    List<CopyParameterPair> pairs = [.. ParameterPairs.Where(x => x.IsApplied)];
                    ExecutorResult<CopyParameterRunResult> result = await gateway.CopyParametersAsync(
                        CurrentUniqueIds(),
                        pairs
                    );

                    if (!result.IsSuccess)
                    {
                        StatusMessage = result.ErrorMessage ?? result.Exception?.Message ?? Translate("CopyParameter_CopyFailed");
                        return;
                    }

                    CopyParameterRunResult runResult = result.Result;
                    CopiedParameters = runResult.CopiedParameters;
                    StatusMessage = runResult.Summary;
                    ShowRunSummary(runResult);
                });
            });
        }

        private void AddSelectionResult(
            ExecutorResult<CopyParameterSelectionResult> result,
            string actionName
        )
        {
            if (!result.IsSuccess)
            {
                StatusMessage = result.ErrorMessage ?? result.Exception?.Message ?? Translate("Common_ReadSelectionFailed");
                return;
            }

            int addedElements = 0;
            int addedParameters = 0;

            foreach (CopyParameterElementItem element in result.Result.Elements)
            {
                if (!elementUniqueIds.Add(element.UniqueId))
                {
                    continue;
                }

                Elements.Add(element);
                addedElements++;
            }

            foreach (long categoryId in result.Result.CategoryIds)
            {
                knownCategoryIds.Add(categoryId);
            }

            foreach (CopyParameterDescriptor parameter in result.Result.Parameters)
            {
                if (!parameterKeys.Add(parameter.Key))
                {
                    continue;
                }

                AvailableParameters.Add(parameter);
                addedParameters++;
            }

            SortParameters();
            if (SelectedSourceParameter is null && AvailableParameters.Count > 0)
            {
                SelectedSourceParameter = AvailableParameters[0];
            }
            else
            {
                RefreshDestinationParameters();
            }

            StatusMessage = addedElements == 0
                ? Translate("Common_NoNewElements")
                : Translate("CopyParameter_SelectionSummary", actionName, addedElements, addedParameters);
            if (addedElements > 0)
            {
                InvalidateTargetCheck();
                RefreshSelectionSummary();
            }
            RefreshCounts();
        }

        private void RefreshSelectionSummary()
        {
            var categories = Elements.Select(element => element.CategoryName).Distinct().Take(2).ToList();
            SelectionScope = categories.Count switch
            {
                0 => "—",
                1 => $"{ElementCount} {categories[0]}",
                _ => Translate("CopyParameter_SelectedElementCount", ElementCount)
            };

            var levels = Elements.Select(element => element.LevelName).Distinct().Take(2).ToList();
            SelectionLevel = levels.Count switch
            {
                0 => "—",
                1 => levels[0] ?? "—",
                _ => Translate("CopyParameter_MultipleLevels")
            };
        }

        private void SortParameters()
        {
            List<CopyParameterDescriptor> sorted = [.. AvailableParameters
                .OrderBy(x => x.Name, StringComparer.CurrentCultureIgnoreCase)
                .ThenBy(x => x.StorageType, StringComparer.CurrentCultureIgnoreCase)];

            AvailableParameters.Clear();
            foreach (CopyParameterDescriptor parameter in sorted)
            {
                AvailableParameters.Add(parameter);
            }
        }

        private void RefreshDestinationParameters()
        {
            CopyParameterDescriptor? previous = SelectedDestinationParameter;
            DestinationParameters.Clear();

            if (SelectedSourceParameter is not null)
            {
                foreach (CopyParameterDescriptor parameter in AvailableParameters
                    .Where(x => x.CanWrite)
                    .Where(x => x.Key != SelectedSourceParameter.Key)
                    .Where(x => !PairExists(SelectedSourceParameter, x))
                    .OrderBy(x => x.Name, StringComparer.CurrentCultureIgnoreCase)
                    .ThenBy(x => x.StorageType, StringComparer.CurrentCultureIgnoreCase))
                {
                    DestinationParameters.Add(parameter);
                }
            }

            SelectedDestinationParameter = previous is null
                ? null
                : DestinationParameters.FirstOrDefault(x => x.Key == previous.Key);

            CommandManager.InvalidateRequerySuggested();
        }

        private bool PairExists(CopyParameterDescriptor source, CopyParameterDescriptor destination)
        {
            return ParameterPairs.Any(x =>
                x.SourceParameter.Key == source.Key
                && x.DestinationParameter.Key == destination.Key);
        }

        private IReadOnlyList<string> CurrentUniqueIds()
        {
            return [.. Elements.Select(x => x.UniqueId)];
        }

        private IReadOnlyList<long> CurrentElementIds()
        {
            return [.. Elements.Select(x => x.ElementId)];
        }

        private bool CanUseDocument()
        {
            return !IsBusy && gateway.HasActiveDocument();
        }

        private bool CanClearElements()
        {
            return !IsBusy && (Elements.Count > 0 || AvailableParameters.Count > 0 || ParameterPairs.Count > 0);
        }

        private bool CanAddParameterPair()
        {
            return !IsBusy
                && SelectedSourceParameter is not null
                && SelectedDestinationParameter is not null
                && SelectedDestinationParameter.CanWrite
                && !PairExists(SelectedSourceParameter, SelectedDestinationParameter);
        }

        private bool CanCheckTargets()
        {
            return CanUseDocument() && Elements.Count > 0 && AppliedParameterPairsCount > 0;
        }

        private bool CanRun()
        {
            return hasWritableTargets && CanCheckTargets();
        }

        private async Task RunBusyAsync(Func<Task> action)
        {
            if (IsBusy)
            {
                return;
            }

            try
            {
                IsBusy = true;
                await action();
            }
            catch (Exception ex)
            {
                StatusMessage = Translate("Common_ErrorDetail", ex.Message);
            }
            finally
            {
                IsBusy = false;
                RefreshCounts();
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

        private void OnParameterPairPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(CopyParameterPair.IsApplied) && !isRefreshingAllPairsApplied)
            {
                InvalidateTargetCheck();
                StatusMessage = Translate("CopyParameter_TargetsNeedCheck");
                RefreshPairState();
            }
        }

        private void RefreshPairState()
        {
            isRefreshingAllPairsApplied = true;
            IsAllPairsApplied = ParameterPairs.Count > 0 && ParameterPairs.All(x => x.IsApplied);
            isRefreshingAllPairsApplied = false;
            RefreshCounts();
            CommandManager.InvalidateRequerySuggested();
        }

        private void RefreshCounts()
        {
            OnPropertyChanged(nameof(ElementCount));
            OnPropertyChanged(nameof(AvailableParameterCount));
            OnPropertyChanged(nameof(ParameterPairsCount));
            OnPropertyChanged(nameof(AppliedParameterPairsCount));
        }

        private static void ShowRunSummary(CopyParameterRunResult result)
        {
            string message =
                $"{result.Summary}{Environment.NewLine}{Environment.NewLine}" +
                Translate("CopyParameter_ParameterPairs", result.TotalParameterPairs, Environment.NewLine) +
                Translate("CopyParameter_MissingSource", result.MissingSourceParameters, Environment.NewLine) +
                Translate("CopyParameter_MissingDestination", result.MissingDestinationParameters, Environment.NewLine) +
                Translate("CopyParameter_ReadOnlyDestination", result.ReadOnlyDestinationParameters, Environment.NewLine) +
                Translate("CopyParameter_FailedCopies", result.FailedCopies);

            MessageBox.Show(
                message,
                Translate("CopyParameter_Title"),
                MessageBoxButton.OK,
                result.WasCanceled ? MessageBoxImage.Warning : MessageBoxImage.Information
            );
        }
    }
}
