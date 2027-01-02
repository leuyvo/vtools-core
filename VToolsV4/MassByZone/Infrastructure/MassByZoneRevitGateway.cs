// Project: vtools-core
// Component: Mass By Zone
// Purpose: Intersects linked element geometry with mass zones and creates the resulting Revit solids.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Autodesk.Revit.UI.Selection;
using VToolsV4.Core;
using VToolsV4.Core._Class;
using VToolsV4.Core.Extensions;
using VToolsV4.Core.ViewModels;
using VToolsV4.Core.Views;
using VToolsV4.MassByZone.Models;
using VToolsV4.MassByZone.Ports;
using static VToolsV4.Core.LocalizationManager;

namespace VToolsV4.MassByZone.Infrastructure
{
    public sealed class MassByZoneRevitGateway : IMassByZoneGateway
    {
        private const string ParamVolumeName = "LUV_Divide_Element_Volume";
        private const string ParamAreaName = "LUV_Divide_Element_Area";
        private const string SharedParamGroupName = "VTools_MassByZone";
        private const string DirectShapeApplicationId = "VToolsV4.MassByZone";
        private const double MinSolidVolume = 1e-6;

        private readonly IRevitContext _context;

        public MassByZoneRevitGateway(IRevitContext context)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
        }

        public bool HasActiveDocument() => _context.HasActiveDocument();

        public string GetRevitVersion() => _context.GetRevitVersion();

        public Task<Core._Class.ExecutorResult<IReadOnlyList<RevitLinkInfo>>> GetRevitLinkInfosAsync()
        {
            return _context.Executor.RunAsync(app =>
            {
                var doc = app.ActiveUIDocument?.Document;
                if (doc == null)
                    return Core._Class.ExecutorResult<IReadOnlyList<RevitLinkInfo>>.Failure(Translate("Common_NoActiveDocument"));

                var links = new FilteredElementCollector(doc)
                    .WhereElementIsNotElementType()
                    .OfClass(typeof(RevitLinkInstance))
                    .Cast<RevitLinkInstance>()
                    .Where(x => x.GetLinkDocument() != null)
                    .Select(x => new RevitLinkInfo(x.Id.ToLong(), x.Name ?? Translate("MassByZone_UnnamedLink")))
                    .ToList();

                return Core._Class.ExecutorResult<IReadOnlyList<RevitLinkInfo>>.Success(links);
            });
        }

        public Task<Core._Class.ExecutorResult<IReadOnlyList<CategoryInfo>>> GetCategoryInfosAsync()
        {
            return _context.Executor.RunAsync(app =>
            {
                var doc = app.ActiveUIDocument?.Document;
                if (doc == null)
                    return Core._Class.ExecutorResult<IReadOnlyList<CategoryInfo>>.Failure(Translate("Common_NoActiveDocument"));

                var categories = doc.Settings.Categories
                    .Cast<Category>()
                    .Where(x => x.CategoryType == CategoryType.Model)
                    .OrderBy(x => x.Name)
                    .Select(x => new CategoryInfo(x.Id.ToLong(), x.Name))
                    .ToList();

                return Core._Class.ExecutorResult<IReadOnlyList<CategoryInfo>>.Success(categories);
            });
        }

        public Task<Core._Class.ExecutorResult<IReadOnlyList<ZoneInfo>>> PickMassZonesAsync()
        {
            return _context.Executor.RunAsync(app =>
            {
                var uidoc = app.ActiveUIDocument;
                if (uidoc == null)
                    return Core._Class.ExecutorResult<IReadOnlyList<ZoneInfo>>.Failure(Translate("Common_NoActiveDocument"));

                try
                {
                    var refs = uidoc.Selection.PickObjects(
                        ObjectType.Element,
                        new MassSelectionFilter(),
                        Translate("MassByZone_PickMassPrompt"));

                    var zones = refs
                        .Select(r => uidoc.Document.GetElement(r.ElementId))
                        .OfType<FamilyInstance>()
                        .Where(fi => fi.Category?.Id?.ToLong() == (int)BuiltInCategory.OST_Mass)
                        .Select(fi => new ZoneInfo(fi.Id.ToLong(), fi.Name ?? $"Mass {fi.Id.ToLong()}"))
                        .ToList();

                    return Core._Class.ExecutorResult<IReadOnlyList<ZoneInfo>>.Success(zones);
                }
                catch (Autodesk.Revit.Exceptions.OperationCanceledException)
                {
                    return Core._Class.ExecutorResult<IReadOnlyList<ZoneInfo>>.Success([]);
                }
            });
        }

        public Task<Core._Class.ExecutorResult<IReadOnlyList<PickedLinkedElement>>> PickLinkedElementsAsync(long linkInstanceId)
        {
            return _context.Executor.RunAsync(app =>
            {
                var uidoc = app.ActiveUIDocument;
                if (uidoc == null)
                    return Core._Class.ExecutorResult<IReadOnlyList<PickedLinkedElement>>.Failure(Translate("Common_NoActiveDocument"));

                var link = uidoc.Document.GetElement(RevitElementId.Create(linkInstanceId)) as RevitLinkInstance;
                var linkDocument = link?.GetLinkDocument();
                if (linkDocument is null)
                    return Core._Class.ExecutorResult<IReadOnlyList<PickedLinkedElement>>.Failure(Translate("Common_NoLoadedLinks"));

                try
                {
                    var refs = uidoc.Selection.PickObjects(
                        ObjectType.LinkedElement,
                        new LinkedElementSelectionFilter(linkInstanceId),
                        Translate("MassByZone_PickLinkedPrompt"));

                    var result = refs
                        .Select(r => new PickedLinkedElement(
                            new LinkedElementKey(r.ElementId.ToLong(), r.LinkedElementId.ToLong()),
                            linkDocument.Title,
                            linkDocument.GetElement(r.LinkedElementId)?.Name ?? string.Empty))
                        .ToList();

                    return Core._Class.ExecutorResult<IReadOnlyList<PickedLinkedElement>>.Success(result);
                }
                catch (Autodesk.Revit.Exceptions.OperationCanceledException)
                {
                    return Core._Class.ExecutorResult<IReadOnlyList<PickedLinkedElement>>.Success([]);
                }
            });
        }

        public Task<Core._Class.ExecutorResult<IReadOnlyList<MassByZoneParameterInfo>>> GetMassParametersAsync(
            long massElementId)
        {
            return _context.Executor.RunAsync(app =>
            {
                var doc = app.ActiveUIDocument?.Document;
                if (doc == null)
                    return Core._Class.ExecutorResult<IReadOnlyList<MassByZoneParameterInfo>>.Failure(
                        Translate("Common_NoActiveDocument"));

                var elem = doc.GetElement(RevitElementId.Create(massElementId));
                if (elem == null)
                    return Core._Class.ExecutorResult<IReadOnlyList<MassByZoneParameterInfo>>.Success([]);

                var parameters = GetOrderedParameters(elem)
                    .Where(p =>
                    {
                        var def = p.Definition as InternalDefinition;
                        return def != null && def.Visible;
                    })
                    .Select(p => new MassByZoneParameterInfo(
                        p.Id.ToLong(),
                        GetParameterGuid(p),
                        p.Definition.Name))
                    .OrderBy(p => p.Name)
                    .ToList();

                return Core._Class.ExecutorResult<IReadOnlyList<MassByZoneParameterInfo>>.Success(parameters);
            });
        }

        public Task<Core._Class.ExecutorResult<IReadOnlyList<MassByZoneParameterInfo>>> GetElementParametersAsync(
            IReadOnlyList<long> linkInstanceIds,
            IReadOnlyList<LinkedElementKey> pickedLinkedElements)
        {
            return _context.Executor.RunAsync(app =>
            {
                var doc = app.ActiveUIDocument?.Document;
                if (doc == null)
                    return Core._Class.ExecutorResult<IReadOnlyList<MassByZoneParameterInfo>>.Failure(
                        Translate("Common_NoActiveDocument"));

                var paramMap = new Dictionary<string, MassByZoneParameterInfo>();

                foreach (var linkId in linkInstanceIds)
                {
                    var linkInstance = doc.GetElement(RevitElementId.Create(linkId)) as RevitLinkInstance;
                    if (linkInstance == null) continue;

                    var linkDoc = linkInstance.GetLinkDocument();
                    if (linkDoc == null) continue;

                    foreach (var (storedLinkId, linkedElemId) in pickedLinkedElements)
                    {
                        if (storedLinkId != linkId) continue;

                        var elem = linkDoc.GetElement(RevitElementId.Create(linkedElemId));
                        if (elem?.Category == null) continue;

                        foreach (Parameter param in GetOrderedParameters(elem))
                        {
                            if (param.Definition is not InternalDefinition idef || !idef.Visible)
                                continue;
                            if (paramMap.ContainsKey(param.Definition.Name)) continue;

                            paramMap[param.Definition.Name] = new MassByZoneParameterInfo(
                                param.Id.ToLong(), GetParameterGuid(param), param.Definition.Name);
                        }
                    }
                }

                return Core._Class.ExecutorResult<IReadOnlyList<MassByZoneParameterInfo>>.Success(
                    paramMap.Values.OrderBy(x => x.Name).ToList());
            });
        }

        public Task<Core._Class.ExecutorResult<DivisionResult>> ExecuteDivisionAsync(
            IReadOnlyList<ZoneInfo> zones,
            IReadOnlyList<RevitLinkInfo> selectedLinks,
            IReadOnlyList<CategoryInfo> selectedCategories,
            IReadOnlyList<MassByZoneParameterInfo> zoneParametersToCopy,
            IReadOnlyList<MassByZoneParameterInfo> elementParametersToCopy,
            IReadOnlyList<LinkedElementKey> pickedLinkedElements,
            MassByZoneSettings settings,
            IProgress<int>? progress = null,
            CancellationToken cancellationToken = default)
        {
            return _context.Executor.RunAsync(app =>
            {
                var result = new DivisionResult();
                var uidoc = app.ActiveUIDocument;
                var doc = uidoc?.Document;

                if (doc == null)
                    return Core._Class.ExecutorResult<DivisionResult>.Failure(Translate("Common_NoActiveDocument"));

                if (!HasValidSharedParameterFile(app))
                {
                    return Core._Class.ExecutorResult<DivisionResult>.Failure(
                        Translate("MassByZone_MissingSharedParameters"));
                }

                // Progress dialog
                var progressVm = new ProgressViewModel
                {
                    Title = Translate("MassByZone_Title"),
                    Message = Translate("MassByZone_Processing"),
                    CanCancel = true,
                    IsIndeterminate = false
                };
                var progressView = new ProgressView(progressVm);
                progressView.Show();

                try
                {
                    if (progressVm.IsCancelled)
                    {
                        result.IsCancelled = true;
                        return Core._Class.ExecutorResult<DivisionResult>.Success(result);
                    }

                    // Build category filter
                    ElementMulticategoryFilter? multiCategoryFilter = null;
                    var selCats = selectedCategories.Where(c => c.IsSelected).ToList();
                    if (!settings.UseAllCategories && selCats.Count > 0)
                    {
                        var catIds = selCats.Select(c => RevitElementId.Create(c.CategoryId)).ToList();
                        multiCategoryFilter = new ElementMulticategoryFilter(catIds);
                    }

                    // Collect zone solids
                    var zoneData = new List<(ZoneInfo Zone, Solid Solid)>();
                    foreach (var z in zones)
                    {
                        var massElem = doc.GetElement(RevitElementId.Create(z.ElementId)) as FamilyInstance;
                        if (massElem == null) continue;
                        var solids = SolidManager.GetSolidsFromElement(massElem);
                        var unionSolid = solids.Count > 0
                            ? SolidManager.UnionSolids(solids)
                            : null;
                        if (unionSolid != null && unionSolid.Volume > MinSolidVolume)
                            zoneData.Add((z, unionSolid));
                    }

                    result.TotalZones = zoneData.Count;
                    if (result.TotalZones == 0)
                    {
                        result.ReportEntries.Add(new ReportEntry(
                            0, "Mass", Translate("MassByZone_NoValidZones"), ReportEntryType.Fail));
                        return Core._Class.ExecutorResult<DivisionResult>.Success(result);
                    }

                    // Ensure shared parameters exist after validating the zone set.
                    EnsureParameters(doc, app, selectedCategories, settings,
                        zoneParametersToCopy, elementParametersToCopy);

                    var selectedLinkInfos = selectedLinks.Where(l => l.IsSelected).ToList();
                    var pickedElementIdsByLink = BuildPickedElementMap(pickedLinkedElements);

                    // First pass: count total
                    int totalElementsCount = 0;
                    foreach (var (_, massSolid) in zoneData)
                    {
                        foreach (var linkInfo in selectedLinkInfos)
                        {
                            var li = doc.GetElement(RevitElementId.Create(linkInfo.LinkInstanceId)) as RevitLinkInstance;
                            if (li == null) continue;
                            var linkDoc = li.GetLinkDocument();
                            if (linkDoc == null) continue;
                            var linkTf = li.GetTotalTransform();
                            var candidateIds = GetCandidateElementIds(
                                linkInfo.LinkInstanceId,
                                settings,
                                pickedElementIdsByLink);
                            if (!settings.ApplyToAllElementsInLinkedProject && candidateIds.Count == 0)
                                continue;

                            var solidInLink = linkTf.IsIdentity
                                ? massSolid
                                : SolidUtils.CreateTransformed(massSolid, linkTf.Inverse);
                            if (solidInLink == null || solidInLink.Volume < MinSolidVolume) continue;

                            totalElementsCount += CountIntersectingElements(
                                linkDoc, solidInLink, multiCategoryFilter, settings.UseAllCategories, candidateIds);
                        }
                    }

                    // Second pass: process
                    using var tg = new TransactionGroup(doc, Translate("Undo_MassByZone"));
                    tg.Start();
                    using var t = new Transaction(doc, Translate("Undo_CreateDividedElements"));
                    t.Start();

                    int processedElementsCount = 0;

                    foreach (var (zone, massSolid) in zoneData)
                    {
                        if (cancellationToken.IsCancellationRequested || progressVm.IsCancelled)
                        {
                            t.RollBack();
                            tg.RollBack();
                            result.IsCancelled = true;
                            return Core._Class.ExecutorResult<DivisionResult>.Success(result);
                        }

                        progressVm.UpdateProgress(
                            result.ProcessedZones * 100 / Math.Max(1, result.TotalZones),
                            Translate("MassByZone_ZoneProgress", zone.ZoneName));

                        foreach (var linkInfo in selectedLinkInfos)
                        {
                            if (cancellationToken.IsCancellationRequested || progressVm.IsCancelled) break;

                            var li = doc.GetElement(RevitElementId.Create(linkInfo.LinkInstanceId)) as RevitLinkInstance;
                            if (li == null) continue;
                            var linkDoc = li.GetLinkDocument();
                            if (linkDoc == null) continue;
                            var linkTf = li.GetTotalTransform();
                            var candidateIds = GetCandidateElementIds(
                                linkInfo.LinkInstanceId,
                                settings,
                                pickedElementIdsByLink);
                            if (!settings.ApplyToAllElementsInLinkedProject && candidateIds.Count == 0)
                                continue;

                            var solidInLink = linkTf.IsIdentity
                                ? massSolid
                                : SolidUtils.CreateTransformed(massSolid, linkTf.Inverse);
                            if (solidInLink == null || solidInLink.Volume < MinSolidVolume) continue;

                            var intersectElements = GetIntersectingElements(
                                linkDoc, solidInLink, multiCategoryFilter, settings.UseAllCategories, candidateIds);

                            foreach (var element in intersectElements)
                            {
                                if (cancellationToken.IsCancellationRequested || progressVm.IsCancelled) break;
                                processedElementsCount++;

                                try
                                {
                                    ProcessSingleElement(
                                        doc, element, massSolid, zone, linkTf, linkInfo.LinkInstanceId,
                                        settings, zoneParametersToCopy,
                                        elementParametersToCopy, result);
                                }
                                catch (Exception ex)
                                {
                                    result.ReportEntries.Add(new ReportEntry(
                                        element.Id.ToLong(),
                                        element.Category?.Name ?? "Unknown",
                                        Translate("Common_ErrorDetail", ex.Message),
                                        ReportEntryType.Error)
                                    {
                                        SourceDocument = linkDoc.Title,
                                        SourceElementName = element.Name ?? string.Empty,
                                        ZoneName = zone.ZoneName,
                                        SourceElement = new LinkedElementKey(linkInfo.LinkInstanceId, element.Id.ToLong())
                                    });
                                }

                                if (totalElementsCount > 0 && processedElementsCount % 10 == 0)
                                {
                                    progressVm.UpdateProgress(
                                        processedElementsCount * 100 / totalElementsCount,
                                        Translate("MassByZone_ElementProgress", processedElementsCount, totalElementsCount));
                                }
                                progress?.Report(
                                    totalElementsCount > 0
                                        ? processedElementsCount * 100 / totalElementsCount : 0);
                            }
                        }
                        result.ProcessedZones++;
                    }

                    result.TotalElements = totalElementsCount;
                    result.ProcessedElements = processedElementsCount;

                    if (cancellationToken.IsCancellationRequested || progressVm.IsCancelled)
                    {
                        t.RollBack();
                        tg.RollBack();
                        return Core._Class.ExecutorResult<DivisionResult>.Success(new DivisionResult { IsCancelled = true });
                    }

                    t.Commit();
                    tg.Assimilate();
                }
                catch (Exception ex)
                {
                    result.ReportEntries.Add(new ReportEntry(
                        0, "System", Translate("MassByZone_FatalError", ex.Message), ReportEntryType.Error));
                    return Core._Class.ExecutorResult<DivisionResult>.Success(result);
                }
                finally
                {
                    progressView.Close();
                }

                return Core._Class.ExecutorResult<DivisionResult>.Success(result);
            });
        }

        #region Private helpers

        private static int CountIntersectingElements(
            Document doc, Solid solid,
            ElementMulticategoryFilter? catFilter,
            bool allCategories,
            IReadOnlyCollection<ElementId>? candidateIds)
        {
            var collector = BuildCollector(doc, solid, catFilter, allCategories, candidateIds);
            return collector.GetElementCount();
        }

        private static List<Element> GetIntersectingElements(
            Document doc, Solid solid,
            ElementMulticategoryFilter? catFilter,
            bool allCategories,
            IReadOnlyCollection<ElementId>? candidateIds)
        {
            var collector = BuildCollector(doc, solid, catFilter, allCategories, candidateIds);
            return collector.ToList();
        }

        private static FilteredElementCollector BuildCollector(
            Document doc, Solid solid,
            ElementMulticategoryFilter? catFilter,
            bool allCategories,
            IReadOnlyCollection<ElementId>? candidateIds)
        {
            var outline = CreateOutline(solid);
            var bbFilter = new BoundingBoxIntersectsFilter(outline);

            var filters = new List<ElementFilter> { bbFilter };
            if (!allCategories && catFilter != null)
                filters.Add(catFilter);

            var intersectFilter = new ElementIntersectsSolidFilter(solid);

            var collector = candidateIds is { Count: > 0 }
                ? new FilteredElementCollector(doc, candidateIds.ToList())
                : new FilteredElementCollector(doc);

            return collector
                .WhereElementIsNotElementType()
                .WherePasses(new LogicalAndFilter(filters))
                .WherePasses(intersectFilter);
        }

        private static Outline CreateOutline(Solid solid)
        {
            var bb = solid.GetBoundingBox();
            Transform transform = bb.Transform ?? Transform.Identity;
            List<XYZ> points =
            [
                transform.OfPoint(new XYZ(bb.Min.X, bb.Min.Y, bb.Min.Z)),
                transform.OfPoint(new XYZ(bb.Min.X, bb.Min.Y, bb.Max.Z)),
                transform.OfPoint(new XYZ(bb.Min.X, bb.Max.Y, bb.Min.Z)),
                transform.OfPoint(new XYZ(bb.Min.X, bb.Max.Y, bb.Max.Z)),
                transform.OfPoint(new XYZ(bb.Max.X, bb.Min.Y, bb.Min.Z)),
                transform.OfPoint(new XYZ(bb.Max.X, bb.Min.Y, bb.Max.Z)),
                transform.OfPoint(new XYZ(bb.Max.X, bb.Max.Y, bb.Min.Z)),
                transform.OfPoint(new XYZ(bb.Max.X, bb.Max.Y, bb.Max.Z))
            ];

            var min = new XYZ(points.Min(p => p.X), points.Min(p => p.Y), points.Min(p => p.Z));
            var max = new XYZ(points.Max(p => p.X), points.Max(p => p.Y), points.Max(p => p.Z));
            return new Outline(min, max);
        }

        private static Dictionary<long, List<ElementId>> BuildPickedElementMap(
            IReadOnlyList<LinkedElementKey> pickedLinkedElements)
        {
            var map = new Dictionary<long, List<ElementId>>();
            foreach (var (linkInstanceId, linkedElementId) in pickedLinkedElements)
            {
                if (!map.TryGetValue(linkInstanceId, out var ids))
                {
                    ids = [];
                    map[linkInstanceId] = ids;
                }

                var elementId = RevitElementId.Create(linkedElementId);
                if (!ids.Any(id => id.ToLong() == linkedElementId))
                {
                    ids.Add(elementId);
                }
            }

            return map;
        }

        private static IReadOnlyCollection<ElementId> GetCandidateElementIds(
            long linkInstanceId,
            MassByZoneSettings settings,
            IReadOnlyDictionary<long, List<ElementId>> pickedElementIdsByLink)
        {
            if (settings.ApplyToAllElementsInLinkedProject)
            {
                return [];
            }

            return pickedElementIdsByLink.TryGetValue(linkInstanceId, out var ids)
                ? ids
                : [];
        }

        private static void ProcessSingleElement(
            Document hostDoc,
            Element element,
            Solid massSolid,
            ZoneInfo zone,
            Transform linkTf,
            long linkInstanceId,
            MassByZoneSettings settings,
            IReadOnlyList<MassByZoneParameterInfo> zoneParams,
            IReadOnlyList<MassByZoneParameterInfo> elementParams,
            DivisionResult result)
        {
            var elemSolids = SolidManager.GetSolidsFromElement(element);
            var elemSolid = SolidManager.UnionSolids(elemSolids);
            if (elemSolid == null || elemSolid.Volume < MinSolidVolume)
                return;

            var transformedSolid = SolidManager.TransformSolid(elemSolid, linkTf);
            if (transformedSolid == null || transformedSolid.Volume < MinSolidVolume)
                return;

            if (SpansBeyondZoneHeight(transformedSolid, massSolid))
            {
                return;
            }

            Solid? intersectSolid;
            bool isVertical = element.Category?.Id?.ToLong()
                == (int)BuiltInCategory.OST_StructuralColumns
                || (element.Category?.Id?.ToLong()
                    == (int)BuiltInCategory.OST_StructuralFoundation
                    && element is not Floor);

            if (isVertical)
            {
                var columnIntersect = SolidManager.IntersectSolids(transformedSolid, massSolid);
                if (columnIntersect != null
                    && columnIntersect.Volume >= transformedSolid.Volume / 2)
                    intersectSolid = transformedSolid;
                else
                    intersectSolid = null;
            }
            else
            {
                intersectSolid = SolidManager.IntersectSolids(transformedSolid, massSolid);
            }

            if (intersectSolid == null || intersectSolid.Volume < MinSolidVolume)
                return;

            var targetCatId = settings.MakeGenericModel
                ? RevitElementId.Create(BuiltInCategory.OST_GenericModel)
                : (element.Category?.Id ?? RevitElementId.Create(BuiltInCategory.OST_GenericModel));

            var ds = DirectShape.CreateElement(hostDoc, targetCatId);
            ds.ApplicationId = DirectShapeApplicationId;
            ds.ApplicationDataId = JsonSerializer.Serialize(new MassByZoneDirectShapeData(
                zone.ElementId,
                zone.ZoneName,
                linkInstanceId,
                element.Id.ToLong(),
                element.Category?.Id.ToLong() ?? 0,
                intersectSolid.Volume));
            ds.SetShape([intersectSolid]);
            ds.Name = $"{element.Name ?? "Element"} [Z:{zone.ZoneName}]";
            result.CreatedDividedElements++;

            // Set volume parameter
            try
            {
                var volParam = ds.LookupParameter(ParamVolumeName);
                volParam?.Set(intersectSolid.Volume);
            }
            catch { }

            // Set area parameter
            try
            {
                var areaParam = ds.LookupParameter(ParamAreaName);
                areaParam?.Set(GetTopFacesArea(intersectSolid));
            }
            catch { }

            // Copy element parameters
            foreach (var pi in elementParams.Where(p => p.IsSelected))
            {
                try
                {
                    var src = GetParameter(element, pi.Name);
                    var dst = ds.LookupParameter("LUV.Divide.E." + pi.Name);
                    if (src != null && dst != null && dst.StorageType == StorageType.String)
                        dst.Set(ToReadableValue(src));
                }
                catch { }
            }

            // Copy zone parameters from the host document
            var zoneMass = hostDoc.GetElement(RevitElementId.Create(zone.ElementId)) as FamilyInstance;
            foreach (var pi in zoneParams.Where(p => p.IsSelected))
            {
                try
                {
                    var src = zoneMass == null ? null : GetParameter(zoneMass, pi.Name);
                    var dst = ds.LookupParameter("LUV.Divide.Z." + pi.Name);
                    if (src != null && dst != null && dst.StorageType == StorageType.String)
                        dst.Set(ToReadableValue(src));
                }
                catch { }
            }

            result.ReportEntries.Add(new ReportEntry(
                ds.Id.ToLong(),
                element.Category?.Name ?? "Unknown",
                Translate("MassByZone_ElementCreated"),
                ReportEntryType.Success)
            {
                SourceDocument = element.Document.Title,
                SourceElementName = element.Name ?? string.Empty,
                ZoneName = zone.ZoneName,
                SourceElement = new LinkedElementKey(linkInstanceId, element.Id.ToLong())
            });
        }

        private static bool SpansBeyondZoneHeight(Solid elementSolid, Solid zoneSolid)
        {
            var elementBox = elementSolid.GetBoundingBox();
            var zoneBox = zoneSolid.GetBoundingBox();
            return elementBox.Max.Z > zoneBox.Max.Z && elementBox.Min.Z < zoneBox.Min.Z;
        }

        private static double GetTopFacesArea(Solid solid)
        {
            double area = 0;
            foreach (Face face in solid.Faces)
            {
                if (face is PlanarFace planarFace && planarFace.FaceNormal.Z > 0.9)
                {
                    area += face.Area;
                }
            }

            return area;
        }

        private static Parameter? GetParameter(Element element, string parameterName)
        {
            Parameter? parameter = element.LookupParameter(parameterName);
            if (parameter is not null)
            {
                return parameter;
            }

            Element? type = element.Document.GetElement(element.GetTypeId());
            return type?.LookupParameter(parameterName);
        }

        private static string ToReadableValue(Parameter parameter)
        {
            return parameter.StorageType switch
            {
                StorageType.Double => parameter.AsValueString()
                    ?? parameter.AsDouble().ToString("0.###", CultureInfo.InvariantCulture),
                StorageType.ElementId => parameter.AsValueString()
                    ?? parameter.AsElementId().ToLong().ToString(CultureInfo.InvariantCulture),
                StorageType.Integer => parameter.AsValueString()
                    ?? parameter.AsInteger().ToString(CultureInfo.InvariantCulture),
                _ => parameter.AsString() ?? string.Empty
            };
        }

        private void EnsureParameters(
            Document doc,
            UIApplication app,
            IReadOnlyList<CategoryInfo> selectedCategories,
            MassByZoneSettings settings,
            IReadOnlyList<MassByZoneParameterInfo> zoneParams,
            IReadOnlyList<MassByZoneParameterInfo> elementParams)
        {
            var targetCatIds = GetTargetCategoryIds(doc, selectedCategories, settings);
            if (targetCatIds.Count == 0) return;

            using var t = new Transaction(doc, Translate("Undo_MassParameters"));
            t.Start();

            InsertSharedParam(doc, app, targetCatIds, ParamVolumeName,
                "Divided Element Volume.", SpecTypeId.Volume.TypeId,
                GroupTypeId.Construction.TypeId, Guid.NewGuid());

            InsertSharedParam(doc, app, targetCatIds, ParamAreaName,
                "Divided Element Area.", SpecTypeId.Area.TypeId,
                GroupTypeId.Construction.TypeId, Guid.NewGuid());

            foreach (var pi in elementParams.Where(p => p.IsSelected))
            {
                InsertSharedParam(doc, app, targetCatIds,
                    "LUV.Divide.E." + pi.Name,
                    "Copied from original element.",
                    SpecTypeId.String.Text.TypeId,
                    GroupTypeId.Text.TypeId, Guid.NewGuid());
            }

            foreach (var pi in zoneParams.Where(p => p.IsSelected))
            {
                InsertSharedParam(doc, app, targetCatIds,
                    "LUV.Divide.Z." + pi.Name,
                    "Copied from zone mass.",
                    SpecTypeId.String.Text.TypeId,
                    GroupTypeId.Text.TypeId, Guid.NewGuid());
            }

            t.Commit();
        }

        private sealed record MassByZoneDirectShapeData(
            long ZoneId,
            string ZoneName,
            long RevitLinkInstanceId,
            long ElementHostId,
            long CategoryId,
            double DividedElementVolume);

        private static void InsertSharedParam(
            Document doc,
            UIApplication app,
            List<long> catIds,
            string paramName,
            string description,
            string forgeTypeId,
            string groupForgeTypeId,
            Guid guid)
        {
            try
            {
                var spFile = app.Application.OpenSharedParameterFile();
                if (spFile == null) return;

                // Check if already bound
                bool alreadyBound = false;
                DefinitionBindingMapIterator it = doc.ParameterBindings.ForwardIterator();
                while (it.MoveNext())
                {
                    if (it.Key.Name == paramName)
                    {
                        alreadyBound = true;
                        break;
                    }
                }
                if (alreadyBound) return;

                var group = spFile.Groups.get_Item(SharedParamGroupName)
                             ?? spFile.Groups.Create(SharedParamGroupName);

                Definition? definition = group.Definitions.get_Item(paramName);
                if (definition == null)
                {
                    var options = new ExternalDefinitionCreationOptions(
                        paramName, new ForgeTypeId(forgeTypeId))
                    {
                        Visible = true,
                        Description = description,
                        UserModifiable = true,
                        GUID = guid
                    };
                    definition = group.Definitions.Create(options);
                }

                var catSet = app.Application.Create.NewCategorySet();
                foreach (var catId in catIds)
                {
                    var cat = Category.GetCategory(doc, RevitElementId.Create(catId));
                    if (cat?.AllowsBoundParameters == true) catSet.Insert(cat);
                }
                if (catSet.IsEmpty) return;

                var binding = app.Application.Create.NewInstanceBinding(catSet);
                doc.ParameterBindings.Insert(definition, binding,
                    new ForgeTypeId(groupForgeTypeId));
            }
            catch
            {
                // Silently ignore - parameters may already exist
            }
        }

        private List<long> GetTargetCategoryIds(
            Document doc,
            IReadOnlyList<CategoryInfo> selectedCategories,
            MassByZoneSettings settings)
        {
            if (settings.MakeGenericModel)
                return [(long)BuiltInCategory.OST_GenericModel];

            if (settings.UseAllCategories)
            {
                return doc.Settings.Categories
                    .Cast<Category>()
                    .Where(x => x.CategoryType == CategoryType.Model && x.AllowsBoundParameters)
                    .Select(x => x.Id.ToLong())
                    .ToList();
            }

            return selectedCategories
                .Where(c => c.IsSelected)
                .Select(c => c.CategoryId)
                .ToList();
        }

        private static bool HasValidSharedParameterFile(UIApplication app)
        {
            try
            {
                string fileName = app.Application.SharedParametersFilename;
                return !string.IsNullOrWhiteSpace(fileName)
                       && File.Exists(fileName)
                       && app.Application.OpenSharedParameterFile() != null;
            }
            catch
            {
                return false;
            }
        }

        private static Guid GetParameterGuid(Parameter parameter)
        {
            try
            {
                return parameter.IsShared ? parameter.GUID : Guid.Empty;
            }
            catch
            {
                return Guid.Empty;
            }
        }

        private static IReadOnlyList<Parameter> GetOrderedParameters(Element element)
        {
            var parameters = new List<Parameter>();
            foreach (Parameter param in element.Parameters)
            {
                parameters.Add(param);
            }
            return parameters;
        }

        private sealed class MassSelectionFilter : ISelectionFilter
        {
            public bool AllowElement(Element elem)
                => elem is FamilyInstance fi
                   && fi.Category?.Id?.ToLong() == (int)BuiltInCategory.OST_Mass;

            public bool AllowReference(Reference reference, XYZ position) => false;
        }

        private sealed class LinkedElementSelectionFilter(long linkInstanceId) : ISelectionFilter
        {
            public bool AllowElement(Element elem)
                => elem is RevitLinkInstance && elem.Id.ToLong() == linkInstanceId;

            public bool AllowReference(Reference reference, XYZ position)
                => reference.ElementId.ToLong() == linkInstanceId
                   && reference.LinkedElementId != ElementId.InvalidElementId;
        }

        #endregion
    }
}
