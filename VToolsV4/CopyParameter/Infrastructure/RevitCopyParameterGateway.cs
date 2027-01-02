// Project: vtools-core
// Component: Copy Parameter
// Purpose: Reads element parameter metadata and copies compatible values through the Revit API.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using Autodesk.Revit.DB;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using VToolsV4.Core;
using VToolsV4.Core._Class;
using VToolsV4.Core.Services;
using VToolsV4.Core.ViewModels;
using VToolsV4.Core.Views;
using VToolsV4.CopyParameter.Models;
using VToolsV4.CopyParameter.Ports;
using static VToolsV4.Core.LocalizationManager;

namespace VToolsV4.CopyParameter.Infrastructure
{
    public sealed class RevitCopyParameterGateway(IRevitContext context) : ICopyParameterGateway
    {
        private readonly IRevitContext context = context ?? throw new ArgumentNullException(nameof(context));

        public bool HasActiveDocument()
        {
            return context.HasActiveDocument();
        }

        public string GetRevitVersion()
        {
            return context.GetRevitVersion();
        }

        public Task<ExecutorResult<CopyParameterSelectionResult>> GetCurrentSelectedElementsAsync(
            IReadOnlyCollection<string> existingUniqueIds,
            IReadOnlyCollection<long> knownCategoryIds
        )
        {
            return context.Executor.RunAsync(app =>
            {
                var uidoc = app.ActiveUIDocument;
                if (uidoc is null)
                {
                    return ExecutorResult<CopyParameterSelectionResult>.Failure(Translate("Common_NoActiveDocument"));
                }

                IReadOnlyList<long> selectedIds = SelectionService.GetSelectedElementIds(uidoc);
                CopyParameterSelectionResult result = BuildSelectionResult(
                    uidoc.Document,
                    selectedIds,
                    existingUniqueIds,
                    knownCategoryIds
                );

                return ExecutorResult<CopyParameterSelectionResult>.Success(result);
            });
        }

        public Task<ExecutorResult<CopyParameterSelectionResult>> PickElementsAsync(
            IReadOnlyCollection<string> existingUniqueIds,
            IReadOnlyCollection<long> knownCategoryIds,
            IReadOnlyCollection<long> currentElementIds
        )
        {
            return context.Executor.RunAsync(app =>
            {
                var uidoc = app.ActiveUIDocument;
                if (uidoc is null)
                {
                    return ExecutorResult<CopyParameterSelectionResult>.Failure(Translate("Common_NoActiveDocument"));
                }

                IReadOnlyList<PickedElement> picked = SelectionService.PickElements(
                    uidoc,
                    prompt: Translate("CopyParameter_PickPrompt"),
                    currentSelectionIds: currentElementIds
                );

                CopyParameterSelectionResult result = BuildSelectionResult(
                    uidoc.Document,
                    picked.Select(x => x.ElementId).ToList(),
                    existingUniqueIds,
                    knownCategoryIds
                );

                return ExecutorResult<CopyParameterSelectionResult>.Success(result);
            });
        }

        public Task<ExecutorResult<IReadOnlyDictionary<CopyParameterPair, int>>> CheckWritableTargetsAsync(
            IReadOnlyList<string> elementUniqueIds,
            IReadOnlyList<CopyParameterPair> parameterPairs
        )
        {
            return context.Executor.RunAsync(app =>
            {
                Document? document = app.ActiveUIDocument?.Document;
                if (document is null)
                {
                    return ExecutorResult<IReadOnlyDictionary<CopyParameterPair, int>>.Failure(
                        Translate("Common_NoActiveDocument"));
                }

                Dictionary<CopyParameterPair, int> writableTargets = parameterPairs.ToDictionary(pair => pair, _ => 0);
                foreach (string uniqueId in elementUniqueIds)
                {
                    Element? element = document.GetElement(uniqueId);
                    if (element is null)
                    {
                        continue;
                    }

                    foreach (CopyParameterPair pair in parameterPairs)
                    {
                        Parameter? source = ResolveParameter(element, pair.SourceParameter);
                        Parameter? destination = ResolveParameter(element, pair.DestinationParameter);
                        if (source is not null && destination is not null && CanWriteDestination(source, destination))
                        {
                            writableTargets[pair]++;
                        }
                    }
                }

                return ExecutorResult<IReadOnlyDictionary<CopyParameterPair, int>>.Success(writableTargets);
            });
        }

        public Task<ExecutorResult<CopyParameterRunResult>> CopyParametersAsync(
            IReadOnlyList<string> elementUniqueIds,
            IReadOnlyList<CopyParameterPair> parameterPairs
        )
        {
            return context.Executor.RunAsync(app =>
            {
                var doc = app.ActiveUIDocument?.Document;
                if (doc is null)
                {
                    return ExecutorResult<CopyParameterRunResult>.Failure(Translate("Common_NoActiveDocument"));
                }

                List<string> uniqueIds = [.. elementUniqueIds
                    .Where(x => !string.IsNullOrWhiteSpace(x))
                    .Distinct(StringComparer.Ordinal)];
                List<CopyParameterPair> appliedPairs = [.. parameterPairs.Where(x => x.IsApplied)];

                if (uniqueIds.Count == 0)
                {
                    return ExecutorResult<CopyParameterRunResult>.Failure(Translate("Common_NoElementsSelected"));
                }

                if (appliedPairs.Count == 0)
                {
                    return ExecutorResult<CopyParameterRunResult>.Failure(Translate("CopyParameter_NoPairs"));
                }

                var progressViewModel = new ProgressViewModel
                {
                    Title = Translate("CopyParameter_Title"),
                    Message = Translate("CopyParameter_Copying"),
                    CanCancel = true,
                    IsIndeterminate = false
                };

                var progressView = new ProgressView(progressViewModel);
                progressView.Show();

                var runResult = new CopyParameterRunResult
                {
                    TotalElements = uniqueIds.Count,
                    TotalParameterPairs = appliedPairs.Count
                };

                Transaction? transaction = null;
                try
                {
                    transaction = new Transaction(doc, Translate("CopyParameter_Title"));
                    transaction.Start();

                    int totalOperations = Math.Max(1, uniqueIds.Count * appliedPairs.Count);
                    int processedOperations = 0;
                    int processedElements = 0;
                    int copiedParameters = 0;
                    int missingSource = 0;
                    int missingDestination = 0;
                    int readOnlyDestination = 0;
                    int failedCopies = 0;

                    foreach (string uniqueId in uniqueIds)
                    {
                        Element? element = doc.GetElement(uniqueId);
                        foreach (CopyParameterPair pair in appliedPairs)
                        {
                            if (progressViewModel.IsCancelled)
                            {
                                transaction.RollBack();
                                return ExecutorResult<CopyParameterRunResult>.Success(new CopyParameterRunResult
                                {
                                    TotalElements = uniqueIds.Count,
                                    TotalParameterPairs = appliedPairs.Count,
                                    ProcessedElements = processedElements,
                                    MissingSourceParameters = missingSource,
                                    MissingDestinationParameters = missingDestination,
                                    ReadOnlyDestinationParameters = readOnlyDestination,
                                    FailedCopies = failedCopies,
                                    WasCanceled = true
                                });
                            }

                            processedOperations++;
                            if (element is null)
                            {
                                missingSource++;
                                UpdateProgress(progressViewModel, processedOperations, totalOperations, processedElements, copiedParameters);
                                continue;
                            }

                            Parameter? sourceParameter = ResolveParameter(element, pair.SourceParameter);
                            if (sourceParameter is null)
                            {
                                missingSource++;
                                UpdateProgress(progressViewModel, processedOperations, totalOperations, processedElements, copiedParameters);
                                continue;
                            }

                            Parameter? destinationParameter = ResolveParameter(element, pair.DestinationParameter);
                            if (destinationParameter is null)
                            {
                                missingDestination++;
                                UpdateProgress(progressViewModel, processedOperations, totalOperations, processedElements, copiedParameters);
                                continue;
                            }

                            if (destinationParameter.IsReadOnly)
                            {
                                readOnlyDestination++;
                                UpdateProgress(progressViewModel, processedOperations, totalOperations, processedElements, copiedParameters);
                                continue;
                            }

                            if (CanWriteDestination(sourceParameter, destinationParameter)
                                && TryCopyParameterValue(destinationParameter, sourceParameter))
                            {
                                copiedParameters++;
                            }
                            else
                            {
                                failedCopies++;
                            }

                            UpdateProgress(progressViewModel, processedOperations, totalOperations, processedElements, copiedParameters);
                        }

                        processedElements++;
                    }

                    transaction.Commit();
                    runResult = new CopyParameterRunResult
                    {
                        TotalElements = uniqueIds.Count,
                        TotalParameterPairs = appliedPairs.Count,
                        ProcessedElements = processedElements,
                        CopiedParameters = copiedParameters,
                        MissingSourceParameters = missingSource,
                        MissingDestinationParameters = missingDestination,
                        ReadOnlyDestinationParameters = readOnlyDestination,
                        FailedCopies = failedCopies
                    };

                    return ExecutorResult<CopyParameterRunResult>.Success(runResult);
                }
                catch (Exception ex)
                {
                    if (transaction?.GetStatus() == TransactionStatus.Started)
                    {
                        transaction.RollBack();
                    }

                    return ExecutorResult<CopyParameterRunResult>.Failure(ex);
                }
                finally
                {
                    progressView.Close();
                }
            });
        }

        private static CopyParameterSelectionResult BuildSelectionResult(
            Document doc,
            IEnumerable<long> elementIds,
            IReadOnlyCollection<string> existingUniqueIds,
            IReadOnlyCollection<long> knownCategoryIds
        )
        {
            HashSet<string> existing = new(existingUniqueIds, StringComparer.Ordinal);
            HashSet<long> categoriesWithParameters = [.. knownCategoryIds];
            Dictionary<string, CopyParameterDescriptor> parametersByKey = new(StringComparer.Ordinal);
            List<CopyParameterElementItem> elements = [];
            List<long> newCategoryIds = [];

            foreach (long elementId in elementIds.Distinct())
            {
                Element? element = doc.GetElement(RevitElementId.Create(elementId));
                if (element?.Category is null || existing.Contains(element.UniqueId))
                {
                    continue;
                }

                long categoryId = element.Category.Id.ToLong();
                Level? level = doc.GetElement(element.LevelId) as Level;
                if (level is null && element.get_Parameter(BuiltInParameter.INSTANCE_REFERENCE_LEVEL_PARAM)
                    is { StorageType: StorageType.ElementId } referenceLevel)
                {
                    level = doc.GetElement(referenceLevel.AsElementId()) as Level;
                }

                elements.Add(new CopyParameterElementItem(
                    element.UniqueId,
                    element.Id.ToLong(),
                    element.Name ?? "Unnamed",
                    categoryId,
                    element.Category.Name ?? "Unknown",
                    level?.Name
                ));

                if (!categoriesWithParameters.Add(categoryId))
                {
                    continue;
                }

                newCategoryIds.Add(categoryId);
                foreach (Parameter parameter in GetVisibleOrderedParameters(element))
                {
                    CopyParameterDescriptor descriptor = ToDescriptor(parameter);
                    parametersByKey.TryAdd(descriptor.Key, descriptor);
                }
            }

            return new CopyParameterSelectionResult
            {
                Elements = elements.OrderBy(x => x.ElementId).ToList(),
                Parameters = parametersByKey.Values
                    .OrderBy(x => x.Name, StringComparer.CurrentCultureIgnoreCase)
                    .ThenBy(x => x.StorageType, StringComparer.CurrentCultureIgnoreCase)
                    .ToList(),
                CategoryIds = newCategoryIds
            };
        }

        private static IReadOnlyList<Parameter> GetVisibleOrderedParameters(Element element)
        {
            try
            {
                return [.. element.GetOrderedParameters().Where(IsUsableVisibleParameter)];
            }
            catch
            {
                return [.. element.Parameters
                    .Cast<Parameter>()
                    .Where(IsUsableVisibleParameter)
                    .OrderBy(x => x.Definition?.Name, StringComparer.CurrentCultureIgnoreCase)];
            }
        }

        private static bool IsUsableVisibleParameter(Parameter parameter)
        {
            if (parameter.Definition is null || parameter.StorageType == StorageType.None)
            {
                return false;
            }

            return parameter.Definition is not InternalDefinition internalDefinition || internalDefinition.Visible;
        }

        private static CopyParameterDescriptor ToDescriptor(Parameter parameter)
        {
            Guid guid = Guid.Empty;
            try
            {
                if (parameter.IsShared)
                {
                    guid = parameter.GUID;
                }
            }
            catch
            {
                guid = Guid.Empty;
            }

            string name = parameter.Definition?.Name ?? "Unnamed";
            long parameterId = parameter.Id.ToLong();
            string key = guid != Guid.Empty
                ? $"guid:{guid:D}"
                : $"id:{parameterId}:{name}";

            return new CopyParameterDescriptor(
                key,
                parameterId,
                guid,
                name,
                parameter.StorageType.ToString(),
                parameter.IsReadOnly
            );
        }

        private static Parameter? ResolveParameter(Element element, CopyParameterDescriptor descriptor)
        {
            if (descriptor.Guid != Guid.Empty)
            {
                Parameter? sharedParameter = element.get_Parameter(descriptor.Guid);
                if (sharedParameter is not null)
                {
                    return sharedParameter;
                }
            }

            if (descriptor.ParameterId < 0)
            {
                Parameter? builtInParameter = element.get_Parameter((BuiltInParameter)descriptor.ParameterId);
                if (builtInParameter is not null)
                {
                    return builtInParameter;
                }
            }

            foreach (Parameter parameter in GetVisibleOrderedParameters(element))
            {
                if (parameter.Id.ToLong() == descriptor.ParameterId
                    && string.Equals(parameter.Definition?.Name, descriptor.Name, StringComparison.Ordinal))
                {
                    return parameter;
                }
            }

            return element.LookupParameter(descriptor.Name);
        }

        private static bool CanWriteDestination(Parameter source, Parameter destination)
        {
            return !destination.IsReadOnly
                && destination.StorageType != StorageType.None
                && source.Id.ToLong() != destination.Id.ToLong();
        }

        private static bool TryCopyParameterValue(Parameter destination, Parameter source)
        {
            if (destination.StorageType == source.StorageType
                && destination.StorageType != StorageType.None
                && HasCompatibleDoubleUnit(destination, source))
            {
                return destination.StorageType switch
                {
                    StorageType.Double => destination.Set(source.AsDouble()),
                    StorageType.ElementId => destination.Set(source.AsElementId()),
                    StorageType.Integer => destination.Set(source.AsInteger()),
                    StorageType.String => destination.Set(source.AsString() ?? string.Empty),
                    _ => false
                };
            }

            string readableValue = ToReadableValue(source);
            if (destination.StorageType == StorageType.String)
            {
                return destination.Set(readableValue);
            }

            try
            {
                return destination.SetValueString(readableValue);
            }
            catch
            {
                return false;
            }
        }

        private static bool HasCompatibleDoubleUnit(Parameter destination, Parameter source)
        {
            if (destination.StorageType != StorageType.Double || source.StorageType != StorageType.Double)
            {
                return true;
            }

            try
            {
                return destination.GetUnitTypeId().TypeId == source.GetUnitTypeId().TypeId;
            }
            catch
            {
                return false;
            }
        }

        private static string ToReadableValue(Parameter parameter)
        {
            if (!parameter.HasValue)
            {
                return "N/A";
            }

            return parameter.StorageType switch
            {
                StorageType.Double => parameter.AsValueString() ?? string.Empty,
                StorageType.ElementId => parameter.AsValueString() ?? string.Empty,
                StorageType.Integer => parameter.AsValueString() ?? string.Empty,
                StorageType.String => parameter.AsString() ?? string.Empty,
                _ => string.Empty
            };
        }

        private static void UpdateProgress(
            ProgressViewModel progressViewModel,
            int processedOperations,
            int totalOperations,
            int processedElements,
            int copiedParameters
        )
        {
            int percent = processedOperations * 100 / totalOperations;
            progressViewModel.UpdateProgress(
                percent,
                Translate("CopyParameter_ProgressCounts", processedElements, copiedParameters)
            );

            PumpWpfDispatcher();
        }

        private static void PumpWpfDispatcher()
        {
            var dispatcher = System.Windows.Application.Current?.Dispatcher;
            dispatcher?.Invoke(
                System.Windows.Threading.DispatcherPriority.Background,
                new Action(() => { })
            );
        }
    }
}
