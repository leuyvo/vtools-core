// Project: vtools-core
// Component: Grid Get
// Purpose: Calculates grid-relative element locations and writes the results to Revit parameters.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Autodesk.Revit.UI.Selection;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using VToolsV4.Core;
using VToolsV4.Core._Class;
using VToolsV4.Core.Constants;
using VToolsV4.Core.ViewModels;
using VToolsV4.Core.Views;
using VToolsV4.GridGet.Models;
using VToolsV4.GridGet.Ports;
using RevitApplication = Autodesk.Revit.ApplicationServices.Application;
using static VToolsV4.Core.LocalizationManager;

namespace VToolsV4.GridGet.Infrastructure
{
    public sealed class RevitGridGetGateway(IRevitContext context) : IGridGetGateway
    {
        private readonly IRevitContext _context = context ?? throw new ArgumentNullException(nameof(context));

        public bool HasActiveDocument()
        {
            return _context.HasActiveDocument();
        }

        public Task<ExecutorResult<GridGetGridSummary>> GetGridSummaryAsync()
        {
            return _context.Executor.RunAsync(app =>
            {
                Document? doc = app.ActiveUIDocument?.Document;
                if (doc is null)
                {
                    return ExecutorResult<GridGetGridSummary>.Failure(Translate("Common_NoActiveDocument"));
                }

                IReadOnlyList<Grid> grids = GetStraightGrids(doc);
                GridAxes axes = SplitGridAxes(grids);
                return ExecutorResult<GridGetGridSummary>.Success(new GridGetGridSummary
                {
                    TotalGridCount = grids.Count,
                    FirstAxisGridCount = axes.FirstAxis.Count,
                    SecondAxisGridCount = axes.SecondAxis.Count,
                    FirstAxisGridNames = string.Join(" · ", axes.FirstAxis.Select(grid => grid.Name)),
                    SecondAxisGridNames = string.Join(" · ", axes.SecondAxis.Select(grid => grid.Name))
                });
            });
        }

        public Task<ExecutorResult<IReadOnlyList<GridGetElementItem>>> GetSelectedElementsAsync(IReadOnlyCollection<string> existingUniqueIds)
        {
            return _context.Executor.RunAsync(app =>
            {
                UIDocument? uidoc = app.ActiveUIDocument;
                if (uidoc is null)
                {
                    return ExecutorResult<IReadOnlyList<GridGetElementItem>>.Failure(Translate("Common_NoActiveDocument"));
                }

                IReadOnlyList<ElementId> ids = [.. uidoc.Selection.GetElementIds()];
                if (ids.Count == 0)
                {
                    return ExecutorResult<IReadOnlyList<GridGetElementItem>>.Failure(Translate("GridGet_SelectionEmpty"));
                }

                IReadOnlyList<GridGetElementItem> elements = BuildElementItems(uidoc.Document, ids, existingUniqueIds);
                return ExecutorResult<IReadOnlyList<GridGetElementItem>>.Success(elements);
            });
        }

        public Task<ExecutorResult<IReadOnlyList<GridGetElementItem>>> PickElementsAsync(
            IReadOnlyCollection<string> existingUniqueIds,
            IReadOnlyCollection<long> currentElementIds
        )
        {
            return _context.Executor.RunAsync(app =>
            {
                UIDocument? uidoc = app.ActiveUIDocument;
                if (uidoc is null)
                {
                    return ExecutorResult<IReadOnlyList<GridGetElementItem>>.Failure(Translate("Common_NoActiveDocument"));
                }

                Document doc = uidoc.Document;
                HashSet<string> existing = new(existingUniqueIds, StringComparer.Ordinal);
                List<Reference> preSelectedReferences = [];
                foreach (long elementId in currentElementIds.Distinct())
                {
                    Element? element = doc.GetElement(RevitElementId.Create(elementId));
                    if (element is not null)
                    {
                        preSelectedReferences.Add(new Reference(element));
                    }
                }

                try
                {
                    IList<Reference> pickedReferences = uidoc.Selection.PickObjects(
                        ObjectType.Element,
                        new GridGetSelectionFilter(existing),
                        Translate("GridGet_PickPrompt"),
                        preSelectedReferences
                    );

                    IReadOnlyList<GridGetElementItem> elements = BuildElementItems(
                        doc,
                        pickedReferences.Select(x => x.ElementId),
                        existingUniqueIds
                    );
                    return ExecutorResult<IReadOnlyList<GridGetElementItem>>.Success(elements);
                }
                catch (Autodesk.Revit.Exceptions.OperationCanceledException)
                {
                    return ExecutorResult<IReadOnlyList<GridGetElementItem>>.Success([]);
                }
            });
        }

        public Task<ExecutorResult<GridGetRunResult>> RunAsync(
            IReadOnlyList<GridGetElementItem> elements,
            GridGetSettings settings
        )
        {
            Guard.ThrowIfNull(elements);
            Guard.ThrowIfNull(settings);

            return _context.Executor.RunAsync(app =>
            {
                Document? doc = app.ActiveUIDocument?.Document;
                if (doc is null)
                {
                    return ExecutorResult<GridGetRunResult>.Failure(Translate("Common_NoActiveDocument"));
                }

                if (elements.Count == 0)
                {
                    return ExecutorResult<GridGetRunResult>.Failure(Translate("Common_NoElementsSelected"));
                }

                IReadOnlyList<Grid> grids = GetStraightGrids(doc);
                GridAxes axes = SplitGridAxes(grids);
                if (axes.FirstAxis.Count == 0 || axes.SecondAxis.Count == 0)
                {
                    return ExecutorResult<GridGetRunResult>.Failure(Translate("GridGet_NotEnoughDirections"));
                }

                var progressViewModel = new ProgressViewModel
                {
                    Title = GridGetConstants.DisplayName,
                    Message = Translate("GridGet_Calculating"),
                    CanCancel = true,
                    IsIndeterminate = false
                };

                var progressView = new ProgressView(progressViewModel);
                progressView.Show();

                TransactionGroup? transactionGroup = null;
                Transaction? setTransaction = null;
                List<GridGetReportItem> reports = [];
                List<GridGetElementItem> refreshedElements = [];
                int processed = 0;
                int updated = 0;
                int failed = 0;

                try
                {
                    List<Element> revitElements = ResolveElements(doc, elements);
                    if (revitElements.Count == 0)
                    {
                        return ExecutorResult<GridGetRunResult>.Failure(Translate("Common_NoValidElements"));
                    }

                    long[] categoryIds = [.. revitElements
                        .Select(x => x.Category?.Id.ToLong() ?? 0)
                        .Where(x => x != 0)
                        .Distinct()];

                    transactionGroup = new TransactionGroup(doc, Translate("Undo_GridGet"));
                    transactionGroup.Start();

                    Definition definition;
                    using (Transaction parameterTransaction = new(doc, Translate("Undo_GridLocationParameter")))
                    {
                        parameterTransaction.Start();
                        definition = EnsureGridLocationParameter(app.Application, doc, categoryIds);
                        parameterTransaction.Commit();
                    }

                Dictionary<string, (string Location, double? MaxDistanceFeet)> locationsByUniqueId = new(StringComparer.Ordinal);
                    for (int i = 0; i < revitElements.Count; i++)
                    {
                        if (progressViewModel.IsCancelled)
                        {
                            transactionGroup.RollBack();
                            return ExecutorResult<GridGetRunResult>.Success(BuildCanceledResult(
                                elements.Count,
                                processed,
                                updated,
                                failed,
                                refreshedElements,
                                reports
                            ));
                        }

                        Element element = revitElements[i];
                        locationsByUniqueId.Add(element.UniqueId, CalculateGridLocation(element, axes, settings.IgnoreDistanceMm));
                        processed++;
                        UpdateProgress(progressViewModel, processed, revitElements.Count, Translate("GridGet_Analyzing", element.Id.ToLong()));
                    }

                    setTransaction = new Transaction(doc, Translate("Undo_GridLocationValues"));
                    setTransaction.Start();
                    FailureHandlingOptions options = setTransaction.GetFailureHandlingOptions();
                    var warningCollector = new GridGetWarningCollector();
                    setTransaction.SetFailureHandlingOptions(options.SetFailuresPreprocessor(warningCollector));

                    int setIndex = 0;
                    foreach (Element element in revitElements)
                    {
                        if (progressViewModel.IsCancelled)
                        {
                            setTransaction.RollBack();
                            transactionGroup.RollBack();
                            return ExecutorResult<GridGetRunResult>.Success(BuildCanceledResult(
                                elements.Count,
                                processed,
                                updated,
                                failed,
                                refreshedElements,
                                reports
                            ));
                        }

                        var (location, maxDistanceFeet) = locationsByUniqueId[element.UniqueId];

                        if (_context.Api.SetParameter(element, definition, location))
                        {
                            updated++;
                            reports.Add(new GridGetReportItem(
                                element.Id.ToLong(),
                                "OK",
                                "Success",
                                GridGetConstants.DisplayName,
                                element.Category?.Name ?? string.Empty,
                                $"{GridGetConstants.GridLocationParameterName} = {location}"
                            ));
                        }
                        else
                        {
                            failed++;
                            reports.Add(new GridGetReportItem(
                                element.Id.ToLong(),
                                "PARAM",
                                "Fail",
                                GridGetConstants.DisplayName,
                                element.Category?.Name ?? string.Empty,
                                Translate("GridGet_ApplyFailed", GridGetConstants.GridLocationParameterName),
                                isIssue: true
                            ));
                        }

                        double? maxDistanceMm = maxDistanceFeet * 304.8;
                        bool isBeyondThreshold = maxDistanceFeet > Math.Max(0, settings.IgnoreDistanceMm) / 304.8;
                        refreshedElements.Add(BuildElementItem(element, location, maxDistanceMm, isBeyondThreshold));
                        setIndex++;
                        UpdateProgress(progressViewModel, setIndex, revitElements.Count, Translate("GridGet_Applying", element.Id.ToLong()));
                    }

                    setTransaction.Commit();
                    reports.AddRange(warningCollector.GetReports());

                    TransactionStatus groupStatus = transactionGroup.Assimilate();
                    if (groupStatus != TransactionStatus.Committed)
                    {
                        return ExecutorResult<GridGetRunResult>.Failure(Translate("GridGet_SaveFailed"));
                    }

                    progressViewModel.UpdateProgress(100, Translate("Common_Completed"));

                    return ExecutorResult<GridGetRunResult>.Success(new GridGetRunResult
                    {
                        TotalElements = elements.Count,
                        ProcessedElements = processed,
                        UpdatedElements = updated,
                        FailedElements = failed,
                        RefreshedElements = refreshedElements,
                        Reports = reports,
                        StatusMessage = Translate("GridGet_Summary", processed, updated, reports.Count(x => x.IsIssue))
                    });
                }
                catch (Exception ex)
                {
                    if (setTransaction?.GetStatus() == TransactionStatus.Started)
                    {
                        setTransaction.RollBack();
                    }

                    if (transactionGroup?.GetStatus() == TransactionStatus.Started)
                    {
                        transactionGroup.RollBack();
                    }

                    return ExecutorResult<GridGetRunResult>.Failure(ex);
                }
                finally
                {
                    progressView.Close();
                }
            });
        }

        public Task ShowElementsAsync(IReadOnlyCollection<long> elementIds)
        {
            return _context.Executor.RunAsync(app =>
            {
                UIDocument? uidoc = app.ActiveUIDocument;
                if (uidoc is null)
                {
                    return;
                }

                List<ElementId> ids = [.. elementIds
                    .Where(x => x > 0)
                    .Distinct()
                    .Select(x => RevitElementId.Create(x))];

                if (ids.Count == 0)
                {
                    return;
                }

                uidoc.Selection.SetElementIds(ids);
                uidoc.ShowElements(ids);
            });
        }

        private Definition EnsureGridLocationParameter(RevitApplication application, Document document, long[] categoryIds)
        {
            var parameter = new CustomParameter
            {
                Guid = Guid.Parse(GridGetConstants.GridLocationParameterGuid),
                Name = GridGetConstants.GridLocationParameterName,
                Description = GridGetConstants.GridLocationParameterDescription,
                DataTypeForgeTypeIdText = SpecTypeId.String.Text.TypeId,
                GroupForgeTypeIdText = GroupTypeId.Construction.TypeId,
                CategorySetIds = categoryIds,
                UserModifiable = true,
                Visible = true
            };

            return _context.Api.InsertSharedInstanceParameters(
                application,
                document,
                ParameterConstants.ParameterSharedFilePath(_context.GetRevitVersion()),
                GridGetConstants.SharedParameterGroupName,
                parameter
            );
        }

        private static IReadOnlyList<Grid> GetStraightGrids(Document doc)
        {
            return [.. new FilteredElementCollector(doc)
                .OfClass(typeof(Grid))
                .Cast<Grid>()
                .Where(g => !g.IsCurved && g.Curve is Line)];
        }

        private static GridAxes SplitGridAxes(IReadOnlyList<Grid> grids)
        {
            if (grids.Count == 0 || grids[0].Curve is not Line presentingLine)
            {
                return new GridAxes([], []);
            }

            List<Grid> firstAxis = [];
            List<Grid> secondAxis = [];

            bool presentingIsFirstAxis =
                presentingLine.Direction.IsAlmostEqualTo(XYZ.BasisX) ||
                presentingLine.Direction.IsAlmostEqualTo(-XYZ.BasisX) ||
                presentingLine.Direction.AngleTo(XYZ.BasisX) < Math.PI / 4;

            if (presentingIsFirstAxis)
            {
                firstAxis.Add(grids[0]);
            }
            else
            {
                secondAxis.Add(grids[0]);
            }

            foreach (Grid grid in grids.Skip(1))
            {
                if (grid.Curve is not Line line)
                {
                    continue;
                }

                bool parallelToPresenting =
                    presentingLine.Direction.IsAlmostEqualTo(line.Direction) ||
                    presentingLine.Direction.IsAlmostEqualTo(-line.Direction) ||
                    presentingLine.Direction.AngleTo(line.Direction) < Math.PI / 4 ||
                    presentingLine.Direction.AngleTo(line.Direction) > Math.PI * 3 / 4;

                if (!parallelToPresenting)
                {
                    continue;
                }

                if (firstAxis.Count > 0)
                {
                    firstAxis.Add(grid);
                }
                else
                {
                    secondAxis.Add(grid);
                }
            }

            if (firstAxis.Count == 0)
            {
                HashSet<ElementId> secondIds = [.. secondAxis.Select(x => x.Id)];
                firstAxis = [.. grids.Where(x => !secondIds.Contains(x.Id))];
            }
            else
            {
                HashSet<ElementId> firstIds = [.. firstAxis.Select(x => x.Id)];
                secondAxis = [.. grids.Where(x => !firstIds.Contains(x.Id))];
            }

            return new GridAxes(firstAxis, secondAxis);
        }

        private static IReadOnlyList<GridGetElementItem> BuildElementItems(
            Document doc,
            IEnumerable<ElementId> elementIds,
            IReadOnlyCollection<string> existingUniqueIds
        )
        {
            HashSet<string> existing = new(existingUniqueIds, StringComparer.Ordinal);
            List<GridGetElementItem> items = [];

            foreach (ElementId elementId in elementIds.Distinct())
            {
                Element? element = doc.GetElement(elementId);
                if (!IsSupportedElement(element) || existing.Contains(element!.UniqueId))
                {
                    continue;
                }

                items.Add(BuildElementItem(element));
                existing.Add(element.UniqueId);
            }

            return items;
        }

        private static GridGetElementItem BuildElementItem(
            Element element,
            string gridLocation = "",
            double? maxDistanceMm = null,
            bool isBeyondThreshold = false)
        {
            return new GridGetElementItem(
                element.UniqueId,
                element.Id.ToLong(),
                element.Name ?? string.Empty,
                element.Category?.Name ?? string.Empty,
                gridLocation,
                maxDistanceMm,
                isBeyondThreshold
            );
        }

        private static List<Element> ResolveElements(Document doc, IReadOnlyList<GridGetElementItem> items)
        {
            List<Element> elements = [];
            HashSet<string> seen = new(StringComparer.Ordinal);

            foreach (GridGetElementItem item in items)
            {
                if (string.IsNullOrWhiteSpace(item.UniqueId) || !seen.Add(item.UniqueId))
                {
                    continue;
                }

                Element? element = doc.GetElement(item.UniqueId);
                if (IsSupportedElement(element))
                {
                    elements.Add(element!);
                }
            }

            return elements;
        }

        private static bool IsSupportedElement(Element? element)
        {
            return element is not null
                && element is not ElementType
                && element.Category is not null
                && element.Category.CategoryType == CategoryType.Model
                && element.Category.AllowsBoundParameters;
        }

        private static (string Location, double? MaxDistanceFeet) CalculateGridLocation(
            Element element, GridAxes axes, double ignoreDistanceMm)
        {
            double ignoreDistanceFeet = Math.Max(0, ignoreDistanceMm) / 304.8;

            if (element.Location is LocationCurve locationCurve)
            {
                Curve curve = locationCurve.Curve;
                XYZ start = FlattenPoint(curve.GetEndPoint(0));
                XYZ end = FlattenPoint(curve.GetEndPoint(1));

                GridDistance startFirst = ClosestGrid(axes.FirstAxis, start);
                GridDistance startSecond = ClosestGrid(axes.SecondAxis, start);
                GridDistance endFirst = ClosestGrid(axes.FirstAxis, end);
                GridDistance endSecond = ClosestGrid(axes.SecondAxis, end);

                if (!startFirst.IsValid || !startSecond.IsValid || !endFirst.IsValid || !endSecond.IsValid)
                {
                    return ("N/A", null);
                }

                string startFirstText = FormatParenthesizedDistance(startFirst.DistanceFeet, ignoreDistanceFeet);
                string startSecondText = FormatParenthesizedDistance(startSecond.DistanceFeet, ignoreDistanceFeet);
                string endFirstText = FormatParenthesizedDistance(endFirst.DistanceFeet, ignoreDistanceFeet);
                string endSecondText = FormatParenthesizedDistance(endSecond.DistanceFeet, ignoreDistanceFeet);

                string location = $"{startFirst.GridName}{startFirstText}-{startSecond.GridName}{startSecondText}/{endFirst.GridName}{endFirstText}-{endSecond.GridName}{endSecondText}";
                double maxDistanceFeet = Math.Max(
                    Math.Max(startFirst.DistanceFeet, startSecond.DistanceFeet),
                    Math.Max(endFirst.DistanceFeet, endSecond.DistanceFeet));
                return (location, maxDistanceFeet);
            }

            if (element.Location is LocationPoint locationPoint)
            {
                XYZ point = FlattenPoint(locationPoint.Point);
                GridDistance first = ClosestGrid(axes.FirstAxis, point);
                GridDistance second = ClosestGrid(axes.SecondAxis, point);

                if (!first.IsValid || !second.IsValid)
                {
                    return ("N/A", null);
                }

                string firstText = first.GridName + FormatDashedDistance(first.DistanceFeet, ignoreDistanceFeet);
                string secondText = second.GridName + FormatDashedDistance(second.DistanceFeet, ignoreDistanceFeet);
                return ($"{firstText}/{secondText}", Math.Max(first.DistanceFeet, second.DistanceFeet));
            }

            return ("N/A", null);
        }

        private static XYZ FlattenPoint(XYZ point)
        {
            return new XYZ(point.X, point.Y, 0);
        }

        private static GridDistance ClosestGrid(IReadOnlyList<Grid> grids, XYZ point)
        {
            GridDistance best = GridDistance.Invalid;
            foreach (Grid grid in grids)
            {
                IntersectionResult? projection = grid.Curve.Project(point);
                if (projection is null)
                {
                    continue;
                }

                if (!best.IsValid || projection.Distance < best.DistanceFeet)
                {
                    best = new GridDistance(grid.Name, projection.Distance);
                }
            }

            return best;
        }

        private static string FormatParenthesizedDistance(double distanceFeet, double ignoreDistanceFeet)
        {
            return distanceFeet > ignoreDistanceFeet
                ? $"({Math.Round(distanceFeet * 304.8, 0)})"
                : string.Empty;
        }

        private static string FormatDashedDistance(double distanceFeet, double ignoreDistanceFeet)
        {
            return distanceFeet > ignoreDistanceFeet
                ? $"-{Math.Round(distanceFeet * 304.8, 0)}"
                : string.Empty;
        }

        private static void UpdateProgress(ProgressViewModel viewModel, int current, int total, string message)
        {
            int value = total <= 0 ? 0 : current * 100 / total;
            viewModel.UpdateProgress(value, message);
        }

        private static GridGetRunResult BuildCanceledResult(
            int total,
            int processed,
            int updated,
            int failed,
            IReadOnlyList<GridGetElementItem> refreshedElements,
            IReadOnlyList<GridGetReportItem> reports
        )
        {
            return new GridGetRunResult
            {
                TotalElements = total,
                ProcessedElements = processed,
                UpdatedElements = updated,
                FailedElements = failed,
                WasCanceled = true,
                RefreshedElements = refreshedElements,
                Reports = reports,
                StatusMessage = Translate("GridGet_Canceled")
            };
        }

        private sealed class GridGetSelectionFilter(HashSet<string> existingUniqueIds) : ISelectionFilter
        {
            public bool AllowElement(Element elem)
            {
                return IsSupportedElement(elem) && !existingUniqueIds.Contains(elem.UniqueId);
            }

            public bool AllowReference(Reference reference, XYZ position)
            {
                return true;
            }
        }

        private sealed class GridGetWarningCollector : IFailuresPreprocessor
        {
            private readonly List<GridGetReportItem> _reports = [];

            public IReadOnlyList<GridGetReportItem> GetReports()
            {
                return _reports;
            }

            public FailureProcessingResult PreprocessFailures(FailuresAccessor failuresAccessor)
            {
                foreach (FailureMessageAccessor failure in failuresAccessor.GetFailureMessages())
                {
                    IReadOnlyList<long> failingIds = [.. failure.GetFailingElementIds().Select(x => x.ToLong())];
                    long mainId = failingIds.FirstOrDefault();
                    _reports.Add(new GridGetReportItem(
                        mainId,
                        failure.GetSeverity() == FailureSeverity.Warning ? "WARN" : "FAIL",
                        failure.GetSeverity() == FailureSeverity.Warning ? "Warning" : "Fail",
                        "Revit",
                        string.Empty,
                        failure.GetDescriptionText(),
                        isIssue: failure.GetSeverity() != FailureSeverity.Warning,
                        relatedElementIds: failingIds.Skip(1).ToList()
                    ));
                }

                failuresAccessor.DeleteAllWarnings();
                return FailureProcessingResult.Continue;
            }
        }

        private sealed record GridAxes(IReadOnlyList<Grid> FirstAxis, IReadOnlyList<Grid> SecondAxis);
        private sealed record GridDistance(string GridName, double DistanceFeet)
        {
            public static GridDistance Invalid { get; } = new(string.Empty, 0);
            public bool IsValid => !string.IsNullOrWhiteSpace(GridName);
        }
    }
}
