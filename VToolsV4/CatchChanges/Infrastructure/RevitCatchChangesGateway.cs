// Project: vtools-core
// Component: Catch Changes
// Purpose: Captures model snapshots, compares Revit element data, and navigates to changes in the model.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using VToolsV4.CatchChanges.Models;
using VToolsV4.CatchChanges.Ports;
using VToolsV4.Core;
using VToolsV4.Core._Class;
using VToolsV4.Core.Extensions;
using static VToolsV4.Core.LocalizationManager;

namespace VToolsV4.CatchChanges.Infrastructure
{
    public sealed class RevitCatchChangesGateway : ICatchChangesGateway
    {
        private const string ChangeCodeParameterName = "LUV.Snapshot_Changed_Code";
        private const double SizeTolerance = 0.1;
        private static readonly HashSet<long> ExcludedCategoryIds =
        [
            (long)BuiltInCategory.OST_RvtLinks,
            (long)BuiltInCategory.OST_Views,
            (long)BuiltInCategory.OST_Sheets,
            (long)BuiltInCategory.OST_RoomSeparationLines
        ];

        private readonly IRevitContext _context;
        private Document? _comparisonDocument;

        public RevitCatchChangesGateway(IRevitContext context)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
        }

        public bool HasActiveDocument()
        {
            return _context.HasActiveDocument();
        }

        public string GetRevitVersion()
        {
            return _context.GetRevitVersion();
        }

        public string GetActiveDocumentTitle() => _context.GetActiveDocumentTitle();

        public string GetDefaultSnapshotName()
        {
            string documentTitle = GetActiveDocumentTitle();
            string prefix = string.IsNullOrWhiteSpace(documentTitle)
                ? "LUV_CatchChanges"
                : $"{documentTitle}_CatchChanges";
            return $"{prefix}_{DateTime.Now:yyyyMMdd-HHmmss}";
        }

        public Task<ExecutorResult<SnapshotCaptureResult>> CaptureSnapshotAsync(
            string snapshotName,
            IProgress<string>? progress = null
        )
        {
            return _context.Executor.RunAsync(app =>
            {
                Document? doc = app.ActiveUIDocument?.Document;
                if (doc is null)
                {
                    return ExecutorResult<SnapshotCaptureResult>.Failure(Translate("Common_NoActiveDocument"));
                }

                try
                {
                    progress?.Report(Translate("CatchChanges_Collecting"));
                    List<Element> elements = GetSnapshotCandidateElements(doc).ToList();
                    progress?.Report(Translate("CatchChanges_Found", elements.Count));

                    SnapshotFile snapshot = new()
                    {
                        Name = string.IsNullOrWhiteSpace(snapshotName) ? GetDefaultSnapshotName() : snapshotName.Trim(),
                        DocumentTitle = doc.Title,
                        CreatedTime = DateTime.UtcNow,
                        Version = app.Application?.SubVersionNumber ?? app.Application?.VersionNumber ?? _context.GetRevitVersion(),
                        FileSize = GetDocumentFileSize(doc)
                    };

                    foreach (Element element in elements)
                    {
                        SnapshotElement? snapshotElement = CreateSnapshotElement(element);
                        if (snapshotElement is not null)
                        {
                            snapshot.Elements.Add(snapshotElement);
                        }
                    }

                    progress?.Report(Translate("CatchChanges_Captured", snapshot.Elements.Count));
                    return ExecutorResult<SnapshotCaptureResult>.Success(new SnapshotCaptureResult
                    {
                        Snapshot = snapshot
                    });
                }
                catch (Exception ex)
                {
                    return ExecutorResult<SnapshotCaptureResult>.Failure(ex);
                }
            });
        }

        public Task<ExecutorResult<SnapshotComparisonResult>> CompareSnapshotAsync(
            SnapshotFile baseline,
            bool createColoredView,
            IProgress<string>? progress = null
        )
        {
            Guard.ThrowIfNull(baseline);

            return _context.Executor.RunAsync(app =>
            {
                UIDocument? uidoc = app.ActiveUIDocument;
                Document? doc = uidoc?.Document;
                if (uidoc is null || doc is null)
                {
                    return ExecutorResult<SnapshotComparisonResult>.Failure(Translate("Common_NoActiveDocument"));
                }

                try
                {
                    progress?.Report(Translate("CatchChanges_CollectingCurrent"));
                    Dictionary<string, Element> currentByUniqueId = GetCurrentElementDictionary(doc);
                    Dictionary<string, SnapshotElement> baselineByUniqueId = GetBaselineElementDictionary(baseline);

                    SnapshotComparisonResult result = new()
                    {
                        BaselineName = baseline.Name,
                        CurrentDocumentTitle = doc.Title,
                        BaselineCreatedTime = baseline.CreatedTime,
                        BaselineVersion = baseline.Version,
                        TotalOldElements = baselineByUniqueId.Count,
                        TotalCurrentElements = currentByUniqueId.Count
                    };

                    progress?.Report(Translate("CatchChanges_ComparisonCounts", currentByUniqueId.Count, baselineByUniqueId.Count));

                    IReadOnlyList<string> newIds = currentByUniqueId.Keys
                        .Except(baselineByUniqueId.Keys, StringComparer.Ordinal)
                        .ToList();
                    IReadOnlyList<string> deletedIds = baselineByUniqueId.Keys
                        .Except(currentByUniqueId.Keys, StringComparer.Ordinal)
                        .ToList();

                    foreach (string uniqueId in newIds)
                    {
                        ReportElementItem item = CreateNewReportElement(currentByUniqueId[uniqueId]);
                        result.NewElements.Add(item);
                        result.ReportElements.Add(item);
                    }

                    foreach (string uniqueId in deletedIds)
                    {
                        ReportElementItem item = CreateDeletedReportElement(baselineByUniqueId[uniqueId]);
                        result.DeletedElements.Add(item);
                        result.ReportElements.Add(item);
                    }

                    progress?.Report(Translate("CatchChanges_NewDeletedCounts", result.NewElements.Count, result.DeletedElements.Count));
                    progress?.Report(Translate("CatchChanges_Analyzing"));

                    foreach (SnapshotElement oldElement in baselineByUniqueId.Values)
                    {
                        if (!currentByUniqueId.TryGetValue(oldElement.UniqueId, out Element? currentElement))
                        {
                            continue;
                        }

                        ReportElementItem? changedItem = CreateChangedReportElement(oldElement, currentElement);
                        if (changedItem is not null)
                        {
                            result.ChangedElements.Add(changedItem);
                            result.ReportElements.Add(changedItem);
                        }
                    }

                    progress?.Report(
                        Translate("CatchChanges_ChangeCounts", result.ChangedElements.Count, result.SizeChangedCount, result.LocationChangedCount, result.ParameterChangedCount)
                    );

                    if (createColoredView && result.ReportElements.Count > 0)
                    {
                        result.CreatedViewName = CreateColored3DView(doc, uidoc, result);
                        if (!string.IsNullOrWhiteSpace(result.CreatedViewName))
                        {
                            progress?.Report(Translate("CatchChanges_ColoredViewCreated", result.CreatedViewName));
                        }
                    }

                    _comparisonDocument = doc;
                    return ExecutorResult<SnapshotComparisonResult>.Success(result);
                }
                catch (Exception ex)
                {
                    return ExecutorResult<SnapshotComparisonResult>.Failure(ex);
                }
            });
        }

        public Task LocateChangeAsync(ReportElementItem item)
        {
            return _context.Executor.RunAsync(app =>
            {
                UIDocument uidoc = app.ActiveUIDocument
                    ?? throw new InvalidOperationException(Translate("Common_NoActiveDocument"));
                if (_comparisonDocument?.Equals(uidoc.Document) != true)
                {
                    throw new InvalidOperationException(Translate("CatchChanges_ActivateComparedModel"));
                }

                if (item.IsDeleted && item.BoundingBoxMinPoint is { } min && item.BoundingBoxMaxPoint is { } max)
                {
                    UIView uiView = uidoc.GetOpenUIViews()
                        .FirstOrDefault(view => view.ViewId == uidoc.ActiveView.Id)
                        ?? throw new InvalidOperationException(Translate("CatchChanges_OpenModelView"));
                    uidoc.Selection.SetElementIds(Array.Empty<ElementId>());
                    uiView.ZoomAndCenterRectangle(ToXyz(min), ToXyz(max));
                    return;
                }

                Element element = uidoc.Document.GetElement(item.UniqueId)
                    ?? throw new InvalidOperationException(Translate("CatchChanges_ElementUnavailable", item.ElementId));
                uidoc.Selection.SetElementIds([element.Id]);
                uidoc.ShowElements([element.Id]);
            });
        }

        private static IEnumerable<Element> GetSnapshotCandidateElements(Document doc)
        {
            return new FilteredElementCollector(doc)
                .WhereElementIsNotElementType()
                .Where(IsSnapshotCandidate)
                .OrderBy(x => x.Category?.Id.ToLong() ?? 0)
                .ThenBy(x => x.Id.ToLong());
        }

        private static bool IsSnapshotCandidate(Element element)
        {
            if (element.Category is null
                || element.Category.CategoryType != CategoryType.Model
                || string.IsNullOrWhiteSpace(SafeName(element)))
            {
                return false;
            }

            if (ExcludedCategoryIds.Contains(element.Category.Id.ToLong()))
            {
                return false;
            }

            try
            {
                return element.CreatedPhaseId != ElementId.InvalidElementId || element is Autodesk.Revit.DB.Architecture.Room;
            }
            catch
            {
                return true;
            }
        }

        private static Dictionary<string, Element> GetCurrentElementDictionary(Document doc)
        {
            Dictionary<string, Element> result = new(StringComparer.Ordinal);
            foreach (Element element in GetSnapshotCandidateElements(doc))
            {
                if (!string.IsNullOrWhiteSpace(element.UniqueId))
                {
                    result.TryAdd(element.UniqueId, element);
                }
            }

            return result;
        }

        private static Dictionary<string, SnapshotElement> GetBaselineElementDictionary(SnapshotFile snapshot)
        {
            Dictionary<string, SnapshotElement> result = new(StringComparer.Ordinal);
            foreach (SnapshotElement element in snapshot.Elements.Where(x => !string.IsNullOrWhiteSpace(x.UniqueId)))
            {
                result.TryAdd(element.UniqueId, element);
            }

            return result;
        }

        private static SnapshotElement? CreateSnapshotElement(Element element)
        {
            try
            {
                BoundingBoxXYZ? boundingBox = element.get_BoundingBox(null);
                return new SnapshotElement
                {
                    UniqueId = element.UniqueId,
                    ElementId = element.Id.ToLong(),
                    Category = element.Category?.Name ?? string.Empty,
                    Name = SafeName(element),
                    BoundingBoxMinPoint = boundingBox is null ? null : ToPoint3d(boundingBox.Min),
                    BoundingBoxMaxPoint = boundingBox is null ? null : ToPoint3d(boundingBox.Max),
                    Location = CreateSnapshotLocation(element),
                    Parameters = GetSnapshotParameters(element)
                };
            }
            catch
            {
                return null;
            }
        }

        private static SnapshotLocation? CreateSnapshotLocation(Element element)
        {
            try
            {
                Location? location = element.Location;
                if (location is LocationCurve locationCurve && locationCurve.Curve.IsBound)
                {
                    return new SnapshotLocation
                    {
                        EndPoint0 = ToPoint3d(locationCurve.Curve.GetEndPoint(0)),
                        EndPoint1 = ToPoint3d(locationCurve.Curve.GetEndPoint(1))
                    };
                }

                if (location is LocationPoint locationPoint)
                {
                    return new SnapshotLocation
                    {
                        EndPoint0 = ToPoint3d(locationPoint.Point)
                    };
                }

                BoundingBoxXYZ? boundingBox = element.get_BoundingBox(null);
                if (boundingBox is not null)
                {
                    return new SnapshotLocation
                    {
                        EndPoint0 = ToPoint3d(boundingBox.Min),
                        EndPoint1 = ToPoint3d(boundingBox.Max)
                    };
                }

                Solid? solid = element.GetUnionSolid();
                if (solid is not null)
                {
                    return new SnapshotLocation
                    {
                        EndPoint0 = ToPoint3d(solid.ComputeCentroid())
                    };
                }
            }
            catch
            {
                return null;
            }

            return null;
        }

        private static List<SnapshotParameter> GetSnapshotParameters(Element element)
        {
            List<SnapshotParameter> result = [];
            HashSet<string> names = new(StringComparer.Ordinal);

            foreach (Parameter parameter in GetOrderedParameters(element))
            {
                try
                {
                    string name = parameter.Definition?.Name ?? string.Empty;
                    if (string.IsNullOrWhiteSpace(name)
                        || !names.Add(name)
                        || string.Equals(name, ChangeCodeParameterName, StringComparison.Ordinal)
                        || parameter.IsReadOnly
                        || parameter.Definition is InternalDefinition internalDefinition && !internalDefinition.Visible)
                    {
                        continue;
                    }

                    result.Add(new SnapshotParameter
                    {
                        Id = parameter.Id.ToLong(),
                        Name = name,
                        StorageType = parameter.StorageType.ToString(),
                        ValueString = GetReadableParameterValue(parameter)
                    });
                }
                catch
                {
                    // Skip invalid parameter values.
                }
            }

            return result.OrderBy(x => x.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
        }

        private static IReadOnlyList<Parameter> GetOrderedParameters(Element element)
        {
            try
            {
                return [.. element.GetOrderedParameters()];
            }
            catch
            {
                return element.Parameters
                    .Cast<Parameter>()
                    .OrderBy(x => x.Definition?.Name, StringComparer.CurrentCultureIgnoreCase)
                    .ToList();
            }
        }

        private static string GetReadableParameterValue(Parameter parameter)
        {
            try
            {
                if (!parameter.HasValue)
                {
                    return "N/A";
                }

                string? valueString = parameter.AsValueString();
                if (!string.IsNullOrWhiteSpace(valueString))
                {
                    return valueString.Replace("'", "@");
                }

                return parameter.StorageType switch
                {
                    StorageType.Double => parameter.AsDouble().ToString("G17", CultureInfo.InvariantCulture),
                    StorageType.Integer => parameter.AsInteger().ToString(CultureInfo.InvariantCulture),
                    StorageType.ElementId => parameter.AsElementId().ToLong().ToString(CultureInfo.InvariantCulture),
                    StorageType.String => parameter.AsString() ?? string.Empty,
                    _ => string.Empty
                };
            }
            catch
            {
                return "N/A";
            }
        }

        private static ReportElementItem CreateNewReportElement(Element element)
        {
            BoundingBoxXYZ? box = element.get_BoundingBox(null);
            return new ReportElementItem
            {
                ElementId = element.Id.ToLong(),
                UniqueId = element.UniqueId,
                Name = SafeName(element),
                Category = element.Category?.Name ?? string.Empty,
                IsNew = true,
                Message = Translate("CatchChanges_NewElement"),
                BoundingBoxMinPoint = box is null ? null : ToPoint3d(box.Min),
                BoundingBoxMaxPoint = box is null ? null : ToPoint3d(box.Max)
            };
        }

        private static ReportElementItem CreateDeletedReportElement(SnapshotElement snapshotElement)
        {
            return new ReportElementItem
            {
                ElementId = snapshotElement.ElementId,
                UniqueId = snapshotElement.UniqueId,
                Name = snapshotElement.Name,
                Category = snapshotElement.Category,
                IsDeleted = true,
                Message = Translate("CatchChanges_Deleted"),
                BoundingBoxMinPoint = snapshotElement.BoundingBoxMinPoint,
                BoundingBoxMaxPoint = snapshotElement.BoundingBoxMaxPoint
            };
        }

        private static ReportElementItem? CreateChangedReportElement(SnapshotElement oldElement, Element currentElement)
        {
            List<ChangeCode> codes = [];
            List<string> messages = [];

            if (HasSizeChanged(oldElement, currentElement))
            {
                codes.Add(ChangeCode.Size);
            }

            SnapshotLocation? currentLocation = CreateSnapshotLocation(currentElement);
            if ((oldElement.Location is null) != (currentLocation is null)
                || oldElement.Location is not null && !oldElement.Location.IsEqual(currentLocation))
            {
                codes.Add(ChangeCode.Location);
            }

            Dictionary<long, SnapshotParameter> currentParameters = GetSnapshotParameters(currentElement)
                .GroupBy(x => x.Id)
                .ToDictionary(x => x.Key, x => x.First());

            foreach (SnapshotParameter oldParameter in oldElement.Parameters)
            {
                if (!currentParameters.TryGetValue(oldParameter.Id, out SnapshotParameter? currentParameter))
                {
                    continue;
                }

                if (!string.Equals(oldParameter.ValueString, currentParameter.ValueString, StringComparison.Ordinal))
                {
                    codes.Add(ChangeCode.Parameter);
                    messages.Add($"{oldParameter.Name}: {oldParameter.ValueString} => {currentParameter.ValueString}");
                    break;
                }
            }

            if (codes.Count == 0)
            {
                return null;
            }

            BoundingBoxXYZ? box = currentElement.get_BoundingBox(null);
            return new ReportElementItem
            {
                ElementId = currentElement.Id.ToLong(),
                UniqueId = currentElement.UniqueId,
                Name = SafeName(currentElement),
                PreviousName = oldElement.Name,
                Category = currentElement.Category?.Name ?? oldElement.Category,
                IsChanged = true,
                ChangeCodes = codes.Distinct().ToList(),
                Message = messages.Count == 0 ? Translate("CatchChanges_Changed") : string.Join("; ", messages),
                BoundingBoxMinPoint = box is null ? oldElement.BoundingBoxMinPoint : ToPoint3d(box.Min),
                BoundingBoxMaxPoint = box is null ? oldElement.BoundingBoxMaxPoint : ToPoint3d(box.Max)
            };
        }

        private static bool HasSizeChanged(SnapshotElement oldElement, Element currentElement)
        {
            if (oldElement.BoundingBoxMinPoint is null || oldElement.BoundingBoxMaxPoint is null)
            {
                return false;
            }

            BoundingBoxXYZ? currentBox = currentElement.get_BoundingBox(null);
            if (currentBox is null)
            {
                return false;
            }

            double oldLength = oldElement.BoundingBoxMaxPoint.Subtract(oldElement.BoundingBoxMinPoint).GetLength();
            double currentLength = ToPoint3d(currentBox.Max).Subtract(ToPoint3d(currentBox.Min)).GetLength();
            return Math.Abs(currentLength - oldLength) > SizeTolerance;
        }

        private static string? CreateColored3DView(Document doc, UIDocument uidoc, SnapshotComparisonResult result)
        {
            try
            {
                ViewFamilyType? viewFamilyType = new FilteredElementCollector(doc)
                    .OfClass(typeof(ViewFamilyType))
                    .Cast<ViewFamilyType>()
                    .FirstOrDefault(x => x.ViewFamily == ViewFamily.ThreeDimensional);

                if (viewFamilyType is null)
                {
                    return null;
                }

                using Transaction transaction = new(doc, Translate("Undo_CatchChangesView"));
                transaction.Start();

                View3D view3D = View3D.CreateIsometric(doc, viewFamilyType.Id);
                string viewName = $"LUV_CatchChanges_{DateTime.Now:yyyyMMdd_HHmmss}";
                view3D.Name = viewName;
                view3D.ViewTemplateId = ElementId.InvalidElementId;

                try
                {
                    if (view3D.CanModifyViewDiscipline())
                    {
                        view3D.Discipline = ViewDiscipline.Coordination;
                    }
                }
                catch
                {
                    // Keep default discipline if Revit does not allow modification.
                }

                ElementId solidFillPatternId = GetSolidFillPatternId(doc);
                ApplyOverrides(doc, view3D, result.NewElements.Select(x => x.ElementId), solidFillPatternId, new Color(46, 204, 113));
                ApplyOverrides(doc, view3D, result.ChangedElements.Where(x => x.HasChangeCode(ChangeCode.Size)).Select(x => x.ElementId), solidFillPatternId, new Color(142, 68, 173));
                ApplyOverrides(doc, view3D, result.ChangedElements.Where(x => x.HasChangeCode(ChangeCode.Location)).Select(x => x.ElementId), solidFillPatternId, new Color(231, 76, 60));
                ApplyOverrides(doc, view3D, result.ChangedElements.Where(x => x.HasChangeCode(ChangeCode.Parameter)).Select(x => x.ElementId), solidFillPatternId, new Color(230, 126, 34));

                AddSummaryText(doc, view3D, result);

                transaction.Commit();
                uidoc.ActiveView = view3D;
                return viewName;
            }
            catch
            {
                return null;
            }
        }

        private static void ApplyOverrides(
            Document doc,
            View3D view3D,
            IEnumerable<long> elementIds,
            ElementId solidFillPatternId,
            Color color
        )
        {
            List<ElementId> ids = elementIds
                .Where(x => x > 0)
                .Select(x => RevitElementId.Create(x))
                .Where(id => doc.GetElement(id) is not null)
                .Distinct(new ElementIdComparer())
                .ToList();

            if (ids.Count == 0)
            {
                return;
            }

            OverrideGraphicSettings settings = new();
            settings.SetCutBackgroundPatternColor(color);
            settings.SetCutForegroundPatternColor(color);
            settings.SetSurfaceBackgroundPatternColor(color);
            settings.SetSurfaceForegroundPatternColor(color);

            if (solidFillPatternId != ElementId.InvalidElementId)
            {
                settings.SetCutBackgroundPatternId(solidFillPatternId);
                settings.SetCutForegroundPatternId(solidFillPatternId);
                settings.SetSurfaceBackgroundPatternId(solidFillPatternId);
                settings.SetSurfaceForegroundPatternId(solidFillPatternId);
            }

            foreach (ElementId id in ids)
            {
                view3D.SetElementOverrides(id, settings);
            }
        }

        private static ElementId GetSolidFillPatternId(Document doc)
        {
            FillPatternElement? fillPattern = new FilteredElementCollector(doc)
                .OfClass(typeof(FillPatternElement))
                .Cast<FillPatternElement>()
                .FirstOrDefault(x => x.GetFillPattern().IsSolidFill);

            return fillPattern?.Id ?? ElementId.InvalidElementId;
        }

        private static void AddSummaryText(Document doc, View3D view3D, SnapshotComparisonResult result)
        {
            try
            {
                if (view3D.CanBeLocked() && view3D.CanSaveOrientation())
                {
                    view3D.SaveOrientationAndLock();
                }

                TextNoteType? textNoteType = new FilteredElementCollector(doc)
                    .OfClass(typeof(TextNoteType))
                    .Cast<TextNoteType>()
                    .FirstOrDefault(x => x.Name == "LUV_Snapshot")
                    ?? new FilteredElementCollector(doc)
                        .OfClass(typeof(TextNoteType))
                        .Cast<TextNoteType>()
                        .FirstOrDefault();

                if (textNoteType is null)
                {
                    return;
                }

                string text = Translate("CatchChanges_NewElements", result.NewElements.Count)
                    + Translate("CatchChanges_SizeChanged", result.SizeChangedCount)
                    + Translate("CatchChanges_LocationChanged", result.LocationChangedCount)
                    + Translate("CatchChanges_PropertyChanged", result.ParameterChangedCount)
                    + Translate("CatchChanges_DeletedElements", result.DeletedElements.Count);

                TextNote.Create(doc, view3D.Id, view3D.Origin, text, textNoteType.Id);
            }
            catch
            {
                // Text notes are optional for this view.
            }
        }

        private static double GetDocumentFileSize(Document doc)
        {
            try
            {
                return string.IsNullOrWhiteSpace(doc.PathName) || !File.Exists(doc.PathName)
                    ? 0
                    : Math.Round(new FileInfo(doc.PathName).Length / 1024d / 1024d, 3);
            }
            catch
            {
                return 0;
            }
        }

        private static string SafeName(Element element)
        {
            try
            {
                return element.Name ?? string.Empty;
            }
            catch
            {
                return string.Empty;
            }
        }

        private static Point3d ToPoint3d(XYZ point)
        {
            return new Point3d
            {
                X = point.X,
                Y = point.Y,
                Z = point.Z
            };
        }

        private static XYZ ToXyz(Point3d point)
        {
            return new XYZ(point.X, point.Y, point.Z);
        }

        private sealed class ElementIdComparer : IEqualityComparer<ElementId>
        {
            public bool Equals(ElementId? x, ElementId? y)
            {
                return x?.ToLong() == y?.ToLong();
            }

            public int GetHashCode(ElementId obj)
            {
                return obj.ToLong().GetHashCode();
            }
        }
    }
}
