// Project: vtools-core
// Component: Excavation
// Purpose: Creates excavation and backfill solids from selected terrain and zone geometry in Revit.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Autodesk.Revit.UI.Selection;
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using VToolsV4.Core;
using VToolsV4.Core._Class;
using VToolsV4.Core.Constants;
using VToolsV4.Core.ViewModels;
using VToolsV4.Core.Views;
using VToolsV4.Excavation.Models;
using VToolsV4.Excavation.Ports;
using RevitApplication = Autodesk.Revit.ApplicationServices.Application;
using static VToolsV4.Core.LocalizationManager;

namespace VToolsV4.Excavation.Infrastructure
{
    public sealed class RevitExcavationGateway : IExcavationGateway
    {
        private readonly IRevitContext _context;

        public RevitExcavationGateway(IRevitContext context)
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

        public double ConvertCubicFeetToCubicMeters(double cubicFeetVolume)
        {
            return _context.ConvertCubicFeetToCubicMeters(cubicFeetVolume);
        }

        public Task<ExecutorResult<IReadOnlyList<ExcavationElementItem>>> PickToposAsync(IReadOnlyCollection<long> excludedIds)
        {
            return PickElementsAsync(new TopoSelectionFilter([.. excludedIds]), Translate("Excavation_PickTopo"));
        }

        public Task<ExecutorResult<IReadOnlyList<ExcavationElementItem>>> PickZonesAsync(IReadOnlyCollection<long> excludedIds)
        {
            return PickElementsAsync(new ZoneSelectionFilter([.. excludedIds]), Translate("Excavation_PickZone"));
        }

        public Task<ExecutorResult<IReadOnlyList<ExcavationElementItem>>> GetSelectedToposAsync(IReadOnlyCollection<long> excludedIds)
        {
            return GetSelectedElementsAsync(new TopoSelectionFilter([.. excludedIds]));
        }

        public Task<ExecutorResult<IReadOnlyList<ExcavationElementItem>>> GetSelectedZonesAsync(IReadOnlyCollection<long> excludedIds)
        {
            return GetSelectedElementsAsync(new ZoneSelectionFilter([.. excludedIds]));
        }

        public Task<ExecutorResult<ExcavationResult>> CreateVolumesAsync(
            IReadOnlyList<ExcavationElementItem> topos,
            IReadOnlyList<ExcavationElementItem> zones,
            ExcavationSettings settings)
        {
            Guard.ThrowIfNull(topos);
            Guard.ThrowIfNull(zones);
            Guard.ThrowIfNull(settings);

            return _context.Executor.RunAsync(app =>
            {
                UIDocument? uidoc = app.ActiveUIDocument;
                Document? doc = uidoc?.Document;
                if (doc is null)
                {
                    return ExecutorResult<ExcavationResult>.Failure(Translate("Common_NoActiveDocument"));
                }

                if (!settings.CreateExcavationVolume && !settings.CreateBackfillVolume)
                {
                    return ExecutorResult<ExcavationResult>.Failure(Translate("Excavation_NoMode"));
                }

                if (topos.Count == 0 || zones.Count == 0)
                {
                    return ExecutorResult<ExcavationResult>.Failure(Translate("Excavation_NoSelection"));
                }

                ProgressViewModel progressViewModel = new()
                {
                    Title = Translate("Excavation_Title"),
                    Message = Translate("Excavation_CreatingVolumes"),
                    CanCancel = true,
                    IsIndeterminate = false
                };
                ProgressView progressView = new(progressViewModel);
                progressView.Show();

                try
                {
                    return ExecuteCreateVolumes(app, doc, topos, zones, settings, progressViewModel);
                }
                catch (Exception ex)
                {
                    return ExecutorResult<ExcavationResult>.Failure(ex);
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
                Document? doc = uidoc?.Document;
                if (uidoc is null || doc is null)
                {
                    return;
                }

                List<ElementId> ids = elementIds
                    .Where(x => x > 0)
                    .Select(x => RevitElementId.Create(x))
                    .Where(x => doc.GetElement(x) is not null)
                    .Distinct(new ElementIdComparer())
                    .ToList();

                if (ids.Count == 0)
                {
                    return;
                }

                uidoc.Selection.SetElementIds(ids);
                uidoc.ShowElements(ids);
            });
        }

        private Task<ExecutorResult<IReadOnlyList<ExcavationElementItem>>> PickElementsAsync(
            ISelectionFilter filter,
            string prompt)
        {
            return _context.Executor.RunAsync(app =>
            {
                UIDocument? uidoc = app.ActiveUIDocument;
                Document? doc = uidoc?.Document;
                if (uidoc is null || doc is null)
                {
                    return ExecutorResult<IReadOnlyList<ExcavationElementItem>>.Failure(Translate("Common_NoActiveDocument"));
                }

                try
                {
                    IList<Reference> references = uidoc.Selection.PickObjects(ObjectType.Element, filter, prompt);
                    List<ExcavationElementItem> items = [];
                    foreach (Reference reference in references)
                    {
                        Element? element = doc.GetElement(reference);
                        if (element is not null && TryCreateItem(element, out ExcavationElementItem? item))
                        {
                            items.Add(item);
                        }
                    }

                    return ExecutorResult<IReadOnlyList<ExcavationElementItem>>.Success(items);
                }
                catch (Autodesk.Revit.Exceptions.OperationCanceledException)
                {
                    return ExecutorResult<IReadOnlyList<ExcavationElementItem>>.Success([]);
                }
                catch (Exception ex)
                {
                    return ExecutorResult<IReadOnlyList<ExcavationElementItem>>.Failure(ex);
                }
            });
        }

        private Task<ExecutorResult<IReadOnlyList<ExcavationElementItem>>> GetSelectedElementsAsync(ISelectionFilter filter)
        {
            return _context.Executor.RunAsync(app =>
            {
                UIDocument? uidoc = app.ActiveUIDocument;
                Document? doc = uidoc?.Document;
                if (uidoc is null || doc is null)
                {
                    return ExecutorResult<IReadOnlyList<ExcavationElementItem>>.Failure(Translate("Common_NoActiveDocument"));
                }

                try
                {
                    List<ExcavationElementItem> items = [];
                    foreach (ElementId id in uidoc.Selection.GetElementIds())
                    {
                        Element? element = doc.GetElement(id);
                        if (element is not null
                            && filter.AllowElement(element)
                            && TryCreateItem(element, out ExcavationElementItem? item))
                        {
                            items.Add(item);
                        }
                    }

                    return ExecutorResult<IReadOnlyList<ExcavationElementItem>>.Success(items);
                }
                catch (Exception ex)
                {
                    return ExecutorResult<IReadOnlyList<ExcavationElementItem>>.Failure(ex);
                }
            });
        }

        private ExecutorResult<ExcavationResult> ExecuteCreateVolumes(
            UIApplication app,
            Document doc,
            IReadOnlyList<ExcavationElementItem> topos,
            IReadOnlyList<ExcavationElementItem> zones,
            ExcavationSettings settings,
            ProgressViewModel progress)
        {
            ExcavationResult result = new();
            progress.UpdateProgress(0, Translate("Excavation_ProcessingTopos"));

            List<(long TerrainId, Mesh Mesh)> topoMeshes = [];
            for (int i = 0; i < topos.Count; i++)
            {
                if (progress.IsCancelled)
                {
                    return ExecutorResult<ExcavationResult>.Failure(Translate("Common_CanceledByUser"));
                }

                ExcavationElementItem topoItem = topos[i];
                Element? topo = doc.GetElement(RevitElementId.Create(topoItem.ElementId));
                if (topo is null)
                {
                    result.Reports.Add(Fail(11, topoItem.ElementId, topoItem.CategoryName, Translate("Excavation_TopoMissing")));
                    continue;
                }

                List<Mesh> elementMeshes = GetMeshes(topo);
                if (elementMeshes.Count == 0)
                {
                    result.Reports.Add(Fail(12, topo.Id.ToLong(), CategoryName(topo), Translate("Excavation_NoTopoGeometry")));
                }

                topoMeshes.AddRange(elementMeshes.Select(mesh => (topoItem.ElementId, mesh)));
                result.ProcessedTopos++;
                progress.UpdateProgress((i + 1) * 20 / Math.Max(1, topos.Count), Translate("Excavation_TopoProgress", i + 1, topos.Count));
            }

            if (topoMeshes.Count == 0)
            {
                return ExecutorResult<ExcavationResult>.Failure(Translate("Excavation_NoValidMesh"));
            }

            List<ZoneWorkItem> zoneWorkItems = [];
            double minZoneThickness = UnitUtils.ConvertToInternalUnits(
                ExcavationConstants.MinimumZoneThicknessMillimeters,
                UnitTypeId.Millimeters);

            for (int i = 0; i < zones.Count; i++)
            {
                if (progress.IsCancelled)
                {
                    return ExecutorResult<ExcavationResult>.Failure(Translate("Common_CanceledByUser"));
                }

                ExcavationElementItem zoneItem = zones[i];
                Element? zone = doc.GetElement(RevitElementId.Create(zoneItem.ElementId));
                if (zone is null)
                {
                    result.Reports.Add(Fail(13, zoneItem.ElementId, zoneItem.CategoryName, Translate("Excavation_ZoneMissing")));
                    continue;
                }

                progress.UpdateProgress(20 + (i + 1) * 45 / Math.Max(1, zones.Count), Translate("Excavation_ZoneProgress", i + 1, zones.Count));
                Solid? zoneSolid = GetSolid(zone);
                if (zoneSolid is null)
                {
                    result.Reports.Add(Fail(1, zone.Id.ToLong(), CategoryName(zone), Translate("Excavation_NoZoneGeometry")));
                    continue;
                }

                List<XYZ> zonePoints = GetSolidPoints(zoneSolid);
                if (zonePoints.Count == 0)
                {
                    result.Reports.Add(Fail(1, zone.Id.ToLong(), CategoryName(zone), Translate("Excavation_NoZoneGeometry")));
                    continue;
                }

                double minZ = zonePoints.Min(x => x.Z);
                double maxZ = zonePoints.Max(x => x.Z);
                if (maxZ - minZ < minZoneThickness)
                {
                    result.Reports.Add(Fail(2, zone.Id.ToLong(), CategoryName(zone), Translate("Excavation_ZoneTooThin")));
                    continue;
                }

                PlanarFace? bottomFace = GetBottomFace(zoneSolid);
                if (bottomFace is null)
                {
                    result.Reports.Add(Fail(14, zone.Id.ToLong(), CategoryName(zone), Translate("Excavation_NoBottomFace")));
                    continue;
                }

                ZoneWorkItem workItem = new(zone, zoneSolid);
                foreach (var (terrainId, mesh) in topoMeshes)
                {
                    for (int triIndex = 0; triIndex < mesh.NumTriangles; triIndex++)
                    {
                        MeshTriangle triangle = mesh.get_Triangle(triIndex);
                        XYZ point0 = triangle.get_Vertex(0);
                        XYZ point1 = triangle.get_Vertex(1);
                        XYZ point2 = triangle.get_Vertex(2);

                        if (!TriangleTouchesZoneBottom(point0, point1, point2, bottomFace, minZ))
                        {
                            continue;
                        }

                        (Solid? excavation, Solid? backfill) = CreateTriangleVolumes(
                            point0,
                            point1,
                            point2,
                            minZ,
                            maxZ,
                            settings);

                        int createdForTriangle = 0;
                        if (excavation is not null)
                        {
                            workItem.ExcavationSolids.Add((terrainId, excavation));
                            createdForTriangle++;
                        }

                        if (backfill is not null)
                        {
                            workItem.BackfillSolids.Add((terrainId, backfill));
                            createdForTriangle++;
                        }

                        if (createdForTriangle == 0)
                        {
                            result.Reports.Add(Fail(3, zone.Id.ToLong(), CategoryName(zone),
                                Translate("Excavation_ZoneIncomplete"), zone.Id.ToLong(), [terrainId]));
                            result.MissingParts++;
                        }
                        else
                        {
                            result.ProcessedParts += createdForTriangle;
                        }
                    }
                }

                zoneWorkItems.Add(workItem);
                result.ProcessedZones++;
            }

            if (!zoneWorkItems.Any(x => x.ExcavationSolids.Count > 0 || x.BackfillSolids.Count > 0))
            {
                return ExecutorResult<ExcavationResult>.Success(result, Translate("Excavation_NoSolids"));
            }

            progress.UpdateProgress(70, Translate("Excavation_CreatingDirectShapes"));
            using TransactionGroup transactionGroup = new(doc, Translate("Undo_Excavation"));
            transactionGroup.Start();

            try
            {
                Definition volumeDefinition = EnsureVolumeParameter(app.Application, doc);
                OverrideGraphicSettings excavationOverrides = CreateOverrides(doc, ParseColor(settings.ExcavationColor));
                OverrideGraphicSettings backfillOverrides = CreateOverrides(doc, ParseColor(settings.BackfillColor));

                using Transaction transaction = new(doc, Translate("Undo_ExcavationVolume"));
                transaction.Start();

                for (int i = 0; i < zoneWorkItems.Count; i++)
                {
                    if (progress.IsCancelled)
                    {
                        transaction.RollBack();
                        transactionGroup.RollBack();
                        return ExecutorResult<ExcavationResult>.Failure(Translate("Common_CanceledByUser"));
                    }

                    ZoneWorkItem zone = zoneWorkItems[i];
                    progress.UpdateProgress(70 + (i + 1) * 30 / Math.Max(1, zoneWorkItems.Count), Translate("Excavation_VolumeProgress", i + 1, zoneWorkItems.Count));

                    if (zone.ExcavationSolids.Count > 0)
                    {
                        CreateDirectShapeForSolids(
                            doc,
                            zone,
                            zone.ExcavationSolids,
                            "Excavation Volume",
                            volumeDefinition,
                            excavationOverrides,
                            isExcavation: true,
                            result);
                    }

                    if (zone.BackfillSolids.Count > 0)
                    {
                        CreateDirectShapeForSolids(
                            doc,
                            zone,
                            zone.BackfillSolids,
                            "Backfill Volume",
                            volumeDefinition,
                            backfillOverrides,
                            isExcavation: false,
                            result);
                    }
                }

                transaction.Commit();
                transactionGroup.Assimilate();
                progress.UpdateProgress(100, Translate("Common_Completed"));
                return ExecutorResult<ExcavationResult>.Success(result);
            }
            catch
            {
                transactionGroup.RollBack();
                throw;
            }
        }

        private Definition EnsureVolumeParameter(RevitApplication application, Document doc)
        {
            using Transaction transaction = new(doc, Translate("Undo_ExcavationParameters"));
            transaction.Start();
            CustomParameter parameter = new()
            {
                CategorySetIds = [(long)BuiltInCategory.OST_GenericModel],
                DataTypeForgeTypeIdText = SpecTypeId.Volume.TypeId,
                Description = ExcavationConstants.VolumeParameterDescription,
                GroupForgeTypeIdText = GroupTypeId.Construction.TypeId,
                Name = ExcavationConstants.VolumeParameterName,
                UserModifiable = true,
                Visible = true,
                Guid = ExcavationConstants.VolumeParameterGuid
            };

            Definition definition = _context.Api.InsertSharedInstanceParameters(
                application,
                doc,
                ParameterConstants.ParameterSharedFilePath(GetRevitVersion()),
                ExcavationConstants.SharedParameterGroupName,
                parameter);
            transaction.Commit();
            return definition;
        }

        private static void CreateDirectShapeForSolids(
            Document doc,
            ZoneWorkItem zone,
            IReadOnlyList<(long TerrainId, Solid Solid)> solids,
            string name,
            Definition volumeDefinition,
            OverrideGraphicSettings overrides,
            bool isExcavation,
            ExcavationResult result)
        {
            DirectShape directShape = DirectShape.CreateElement(doc, RevitElementId.Create(BuiltInCategory.OST_GenericModel));
            directShape.ApplicationId = ExcavationConstants.DirectShapeApplicationId;
            directShape.ApplicationDataId = $"{zone.Element.Id.ToLong()}:{name}:{Guid.NewGuid():N}";
            directShape.SetName(name);

            double volume = 0;
            long zoneId = zone.Element.Id.ToLong();
            HashSet<long> contributingTerrainIds = [];
            int missingCode = isExcavation ? 4 : 6;
            int parameterCode = isExcavation ? 5 : 7;
            string missingMessage = isExcavation
                ? Translate("Excavation_IncompleteCut")
                : Translate("Excavation_IncompleteFill");
            string parameterMessage = isExcavation
                ? Translate("Excavation_CutOverrideFailed")
                : Translate("Excavation_FillOverrideFailed");

            foreach (var (terrainId, solid) in solids)
            {
                Solid? clipped = IntersectSolids(zone.Solid, solid);
                if (clipped is not null && clipped.Volume > ExcavationConstants.MinimumVolume)
                {
                    try
                    {
                        directShape.AppendShape([clipped]);
                        volume += clipped.Volume;
                        contributingTerrainIds.Add(terrainId);
                    }
                    catch
                    {
                        result.MissingParts++;
                        result.Reports.Add(Fail(missingCode, zoneId, CategoryName(zone.Element), missingMessage, zoneId, [terrainId]));
                    }
                }
                else
                {
                    result.MissingParts++;
                    result.Reports.Add(Fail(missingCode, zoneId, CategoryName(zone.Element), missingMessage, zoneId, [terrainId]));
                }
            }

            if (volume <= 0)
            {
                doc.Delete(directShape.Id);
                string noVolumeMessage = isExcavation
                    ? Translate("Excavation_NoCut")
                    : Translate("Excavation_NoFill");
                int noVolumeCode = isExcavation ? 9 : 10;
                result.Reports.Add(Fail(noVolumeCode, zoneId, CategoryName(zone.Element), noVolumeMessage, zoneId,
                    solids.Select(part => part.TerrainId).Distinct().OrderBy(id => id).ToList()));
                return;
            }

            bool parameterSet = SetVolumeParameter(directShape, volumeDefinition, volume);
            bool graphicsSet = TrySetActiveViewOverrides(doc, directShape.Id, overrides);
            List<long> terrainIds = contributingTerrainIds.OrderBy(id => id).ToList();
            if (!parameterSet || !graphicsSet)
            {
                result.Reports.Add(Fail(parameterCode, directShape.Id.ToLong(), CategoryName(directShape), parameterMessage, zoneId, terrainIds));
            }

            result.CreatedVolumes++;
            if (isExcavation)
            {
                result.ExcavationVolumeInternal += volume;
            }
            else
            {
                result.BackfillVolumeInternal += volume;
            }

            string successMessage = isExcavation
                ? Translate("Excavation_CutCreated")
                : Translate("Excavation_FillCreated");
            double cubicMeters = UnitUtils.ConvertFromInternalUnits(volume, UnitTypeId.CubicMeters);
            result.Reports.Add(new ExcavationReportItem(8, directShape.Id.ToLong(), "Success", CategoryName(directShape), successMessage)
            {
                ZoneId = zoneId,
                TerrainIds = terrainIds,
                ExcavationCubicMeters = isExcavation ? cubicMeters : null,
                BackfillCubicMeters = isExcavation ? null : cubicMeters
            });
        }

        private static bool SetVolumeParameter(Element element, Definition definition, double volume)
        {
            Parameter? parameter = element.get_Parameter(definition);
            return parameter is not null && !parameter.IsReadOnly && parameter.Set(volume);
        }

        private static bool TrySetActiveViewOverrides(Document doc, ElementId id, OverrideGraphicSettings overrides)
        {
            try
            {
                if (doc.ActiveView.AreGraphicsOverridesAllowed())
                {
                    doc.ActiveView.SetElementOverrides(id, overrides);
                    return true;
                }
            }
            catch
            {
                return false;
            }

            return true;
        }

        private static OverrideGraphicSettings CreateOverrides(Document doc, Autodesk.Revit.DB.Color color)
        {
            OverrideGraphicSettings settings = new();
            settings.SetSurfaceForegroundPatternColor(color);
            settings.SetSurfaceForegroundPatternVisible(true);

            ElementId solidFillPatternId = GetSolidFillPatternId(doc);
            if (solidFillPatternId != ElementId.InvalidElementId)
            {
                settings.SetSurfaceForegroundPatternId(solidFillPatternId);
            }

            return settings;
        }

        private static ElementId GetSolidFillPatternId(Document doc)
        {
            FillPatternElement? fillPattern = new FilteredElementCollector(doc)
                .OfClass(typeof(FillPatternElement))
                .Cast<FillPatternElement>()
                .FirstOrDefault(x => x.GetFillPattern().IsSolidFill);

            return fillPattern?.Id ?? ElementId.InvalidElementId;
        }

        private static Autodesk.Revit.DB.Color ParseColor(string hex)
        {
            string value = (hex ?? string.Empty).Trim().TrimStart('#');
            if (value.Length == 8)
            {
                value = value.Substring(2);
            }

            if (value.Length != 6
                || !byte.TryParse(value.Substring(0, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out byte red)
                || !byte.TryParse(value.Substring(2, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out byte green)
                || !byte.TryParse(value.Substring(4, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out byte blue))
            {
                return new Autodesk.Revit.DB.Color(0, 0, 255);
            }

            return new Autodesk.Revit.DB.Color(red, green, blue);
        }

        private static (Solid? Excavation, Solid? Backfill) CreateTriangleVolumes(
            XYZ point1,
            XYZ point2,
            XYZ point3,
            double bottomZ,
            double topZ,
            ExcavationSettings settings)
        {
            try
            {
                Plane fillPlane = Plane.CreateByThreePoints(point1, point2, point3);
                Plane excavationPlane = Plane.CreateByNormalAndOrigin(-fillPlane.Normal, fillPlane.Origin);

                XYZ bottomPoint1 = new(point1.X, point1.Y, bottomZ);
                XYZ bottomPoint2 = new(point2.X, point2.Y, bottomZ);
                XYZ bottomPoint3 = new(point3.X, point3.Y, bottomZ);

                CurveLoop loop = new();
                loop.Append(Line.CreateBound(bottomPoint1, bottomPoint2));
                loop.Append(Line.CreateBound(bottomPoint2, bottomPoint3));
                loop.Append(Line.CreateBound(bottomPoint3, bottomPoint1));

                if (topZ <= bottomZ)
                {
                    topZ = Math.Max(point1.Z, Math.Max(point2.Z, point3.Z)) + 20;
                }

                Solid prism = GeometryCreationUtilities.CreateExtrusionGeometry([loop], XYZ.BasisZ, topZ - bottomZ);
                Solid? excavation = null;
                Solid? backfill = null;

                if (settings.CreateExcavationVolume)
                {
                    excavation = CutWithHalfSpace(prism, excavationPlane);
                }

                if (settings.CreateBackfillVolume)
                {
                    backfill = CutWithHalfSpace(prism, fillPlane);
                }

                return (excavation, backfill);
            }
            catch
            {
                return (null, null);
            }
        }

        private static Solid? CutWithHalfSpace(Solid solid, Plane plane)
        {
            try
            {
                Solid result = BooleanOperationsUtils.CutWithHalfSpace(solid, plane);
                return result.Volume > ExcavationConstants.SolidTolerance ? result : null;
            }
            catch
            {
                return null;
            }
        }

        private static Solid? IntersectSolids(Solid solid1, Solid solid2)
        {
            try
            {
                Solid result = BooleanOperationsUtils.ExecuteBooleanOperation(solid1, solid2, BooleanOperationsType.Intersect);
                return result.Volume > ExcavationConstants.SolidTolerance ? result : null;
            }
            catch
            {
                try
                {
                    Solid result = BooleanOperationsUtils.ExecuteBooleanOperation(solid2, solid1, BooleanOperationsType.Intersect);
                    return result.Volume > ExcavationConstants.SolidTolerance ? result : null;
                }
                catch
                {
                    return null;
                }
            }
        }

        private static bool TriangleTouchesZoneBottom(XYZ point0, XYZ point1, XYZ point2, Face bottomFace, double minZ)
        {
            return IsInXYZoneOfFace(point0, bottomFace, minZ)
                || IsInXYZoneOfFace(point1, bottomFace, minZ)
                || IsInXYZoneOfFace(point2, bottomFace, minZ)
                || IsInXYZoneOfFace((point0 + point2) / 2, bottomFace, minZ)
                || IsInXYZoneOfFace((point1 + point2) / 2, bottomFace, minZ)
                || IsInXYZoneOfFace((point0 + point1) / 2, bottomFace, minZ);
        }

        private static bool IsInXYZoneOfFace(XYZ point, Face face, double minZ)
        {
            try
            {
                XYZ projectedPoint = new(point.X, point.Y, minZ - 5);
                Line line = Line.CreateBound(point, projectedPoint);
                return face.Intersect(line) != SetComparisonResult.Disjoint;
            }
            catch
            {
                return false;
            }
        }

        private static Solid? GetSolid(Element element)
        {
            return SolidManager.GetSolidsFromElement(element)
                .Where(x => x.Volume > ExcavationConstants.SolidTolerance)
                .OrderByDescending(x => x.Volume)
                .FirstOrDefault();
        }

        private static List<Mesh> GetMeshes(Element element)
        {
            Options options = new()
            {
                DetailLevel = ViewDetailLevel.Fine,
                IncludeNonVisibleObjects = false
            };

            List<Mesh> meshes = [];
            GeometryElement? geometry = element.get_Geometry(options);
            if (geometry is not null)
            {
                meshes.AddRange(GetMeshes(geometry));
            }

            return meshes;
        }

        private static List<Mesh> GetMeshes(GeometryElement geometry)
        {
            List<Mesh> meshes = [];
            foreach (GeometryObject geometryObject in geometry)
            {
                switch (geometryObject)
                {
                    case Mesh mesh:
                        meshes.Add(mesh);
                        break;
                    case GeometryInstance instance:
                        GeometryElement instanceGeometry = instance.GetInstanceGeometry();
                        if (instanceGeometry is not null)
                        {
                            meshes.AddRange(GetMeshes(instanceGeometry));
                        }
                        break;
                    case Solid solid:
                        meshes.AddRange(GetTopFaceMeshes(solid));
                        break;
                }
            }

            return meshes;
        }

        private static IEnumerable<Mesh> GetTopFaceMeshes(Solid solid)
        {
            if (solid.Volume <= ExcavationConstants.SolidTolerance)
            {
                yield break;
            }

            foreach (Face face in solid.Faces)
            {
                XYZ normal = GetFaceNormal(face);
                if (normal.Z > 0.1)
                {
                    Mesh mesh = face.Triangulate();
                    if (mesh.NumTriangles > 0)
                    {
                        yield return mesh;
                    }
                }
            }
        }

        private static XYZ GetFaceNormal(Face face)
        {
            try
            {
                if (face is PlanarFace planarFace)
                {
                    return planarFace.FaceNormal;
                }

                BoundingBoxUV uv = face.GetBoundingBox();
                UV center = (uv.Min + uv.Max) / 2;
                return face.ComputeNormal(center);
            }
            catch
            {
                return XYZ.Zero;
            }
        }

        private static PlanarFace? GetBottomFace(Solid solid)
        {
            PlanarFace? result = null;
            foreach (Face face in solid.Faces)
            {
                if (face is not PlanarFace planarFace)
                {
                    continue;
                }

                if (planarFace.FaceNormal.DotProduct(XYZ.BasisZ) < -ExcavationConstants.SolidTolerance
                    && (result is null || result.Origin.Z > planarFace.Origin.Z))
                {
                    result = planarFace;
                }
            }

            return result;
        }

        private static List<XYZ> GetSolidPoints(Solid solid)
        {
            List<XYZ> points = [];
            foreach (Face face in solid.Faces)
            {
                foreach (EdgeArray edgeLoop in face.EdgeLoops)
                {
                    foreach (Edge edge in edgeLoop)
                    {
                        try
                        {
                            Curve curve = edge.AsCurve();
                            AddPoint(points, curve.GetEndPoint(0));
                            AddPoint(points, curve.GetEndPoint(1));
                        }
                        catch
                        {
                            // Ignore malformed geometry edges.
                        }
                    }
                }
            }

            return points;
        }

        private static void AddPoint(List<XYZ> points, XYZ point)
        {
            if (!points.Any(x => x.IsAlmostEqualTo(point)))
            {
                points.Add(point);
            }
        }

        private static bool TryCreateItem(Element element, [NotNullWhen(true)] out ExcavationElementItem? item)
        {
            item = null;
            if (element.Category is null)
            {
                return false;
            }

            item = new ExcavationElementItem(
                element.Id.ToLong(),
                element.UniqueId,
                element.Name ?? $"Element {element.Id.ToLong()}",
                CategoryName(element));
            return true;
        }

        private static string CategoryName(Element element)
        {
            return element.Category?.Name ?? "Unknown";
        }

        private static ExcavationReportItem Fail(
            int code,
            long elementId,
            string category,
            string message,
            long? zoneId = null,
            IReadOnlyList<long>? terrainIds = null)
        {
            return new ExcavationReportItem(code, elementId, "Fail", category, message)
            {
                ZoneId = zoneId,
                TerrainIds = terrainIds ?? []
            };
        }

        private sealed class ZoneWorkItem
        {
            public ZoneWorkItem(Element element, Solid solid)
            {
                Element = element;
                Solid = solid;
            }

            public Element Element { get; }
            public Solid Solid { get; }
            public List<(long TerrainId, Solid Solid)> ExcavationSolids { get; } = [];
            public List<(long TerrainId, Solid Solid)> BackfillSolids { get; } = [];
        }

        private sealed class TopoSelectionFilter : ISelectionFilter
        {
            private readonly HashSet<long> _excludedIds;

            public TopoSelectionFilter(HashSet<long> excludedIds)
            {
                _excludedIds = excludedIds;
            }

            public bool AllowElement(Element elem)
            {
                if (elem?.Category is null || _excludedIds.Contains(elem.Id.ToLong()))
                {
                    return false;
                }

                return elem.Category.Id.ToLong() == (long)BuiltInCategory.OST_Topography
                    || elem.Category.Name.Contains("topo", StringComparison.OrdinalIgnoreCase);
            }

            public bool AllowReference(Reference reference, XYZ position)
            {
                return false;
            }
        }

        private sealed class ZoneSelectionFilter : ISelectionFilter
        {
            private readonly HashSet<long> _excludedIds;

            public ZoneSelectionFilter(HashSet<long> excludedIds)
            {
                _excludedIds = excludedIds;
            }

            public bool AllowElement(Element elem)
            {
                if (elem?.Category is null || _excludedIds.Contains(elem.Id.ToLong()))
                {
                    return false;
                }

                return elem is Floor
                    || elem.Category.Id.ToLong() == (long)BuiltInCategory.OST_Mass;
            }

            public bool AllowReference(Reference reference, XYZ position)
            {
                return false;
            }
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
