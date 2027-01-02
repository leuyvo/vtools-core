// Project: vtools-core
// Component: Create Tiles
// Purpose: Places positioning tiles and creates full and cut tile geometry in Revit.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Architecture;
using Autodesk.Revit.DB.ExtensibleStorage;
using Autodesk.Revit.DB.Structure;
using Autodesk.Revit.UI;
using Autodesk.Revit.UI.Selection;
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using VToolsV4.Core;
using VToolsV4.Core._Class;
using VToolsV4.Core.Constants;
using VToolsV4.CreateTiles.Models;
using VToolsV4.CreateTiles.Ports;
using RevitApplication = Autodesk.Revit.ApplicationServices.Application;
using static VToolsV4.Core.LocalizationManager;

namespace VToolsV4.CreateTiles.Infrastructure
{
    public sealed class RevitCreateTilesGateway : ICreateTilesGateway
    {
        private readonly IRevitContext _context;

        public RevitCreateTilesGateway(IRevitContext context)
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

        public Task<ExecutorResult<IReadOnlyList<TileElementItem>>> PickPositioningTilesAsync(IReadOnlyCollection<long> excludedIds)
        {
            return _context.Executor.RunAsync(app =>
            {
                UIDocument? uidoc = app.ActiveUIDocument;
                Document? doc = uidoc?.Document;
                if (uidoc is null || doc is null)
                {
                    return ExecutorResult<IReadOnlyList<TileElementItem>>.Failure(Translate("Common_NoActiveDocument"));
                }

                try
                {
                    HashSet<long> excluded = [.. excludedIds];
                    IList<Reference> references = uidoc.Selection.PickObjects(
                        ObjectType.Element,
                        new PositioningTileSelectionFilter(excluded),
                        Translate("CreateTiles_PickPositioning")
                    );

                    List<TileElementItem> items = [];
                    foreach (Reference reference in references)
                    {
                        Element? element = doc.GetElement(reference);
                        if (element is FamilyInstance familyInstance && TryCreateTileElementItem(familyInstance, out TileElementItem? item))
                        {
                            items.Add(item);
                        }
                    }

                    return ExecutorResult<IReadOnlyList<TileElementItem>>.Success(items);
                }
                catch (Autodesk.Revit.Exceptions.OperationCanceledException)
                {
                    return ExecutorResult<IReadOnlyList<TileElementItem>>.Success([]);
                }
                catch (Exception ex)
                {
                    return ExecutorResult<IReadOnlyList<TileElementItem>>.Failure(ex);
                }
            });
        }

        public Task<ExecutorResult<IReadOnlyList<TileElementItem>>> GetSelectedPositioningTilesAsync(IReadOnlyCollection<long> excludedIds)
        {
            return _context.Executor.RunAsync(app =>
            {
                UIDocument? uidoc = app.ActiveUIDocument;
                Document? doc = uidoc?.Document;
                if (uidoc is null || doc is null)
                {
                    return ExecutorResult<IReadOnlyList<TileElementItem>>.Failure(Translate("Common_NoActiveDocument"));
                }

                try
                {
                    HashSet<long> excluded = [.. excludedIds];
                    List<TileElementItem> items = [];

                    foreach (ElementId id in uidoc.Selection.GetElementIds())
                    {
                        if (excluded.Contains(id.ToLong()))
                        {
                            continue;
                        }

                        Element? element = doc.GetElement(id);
                        if (element is FamilyInstance familyInstance && TryCreateTileElementItem(familyInstance, out TileElementItem? item))
                        {
                            items.Add(item);
                        }
                    }

                    return ExecutorResult<IReadOnlyList<TileElementItem>>.Success(items);
                }
                catch (Exception ex)
                {
                    return ExecutorResult<IReadOnlyList<TileElementItem>>.Failure(ex);
                }
            });
        }

        public Task<ExecutorResult<IReadOnlyList<TileElementItem>>> GetPositioningTilesByTypeAsync(
            IReadOnlyCollection<long> typeIds,
            IReadOnlyCollection<long> excludedIds)
        {
            return _context.Executor.RunAsync(app =>
            {
                Document? doc = app.ActiveUIDocument?.Document;
                if (doc is null)
                {
                    return ExecutorResult<IReadOnlyList<TileElementItem>>.Failure(Translate("Common_NoActiveDocument"));
                }

                try
                {
                    HashSet<long> selectedTypeIds = [.. typeIds];
                    HashSet<long> excluded = [.. excludedIds];
                    List<TileElementItem> items = [];

                    IEnumerable<FamilyInstance> instances = new FilteredElementCollector(doc)
                        .WhereElementIsNotElementType()
                        .OfClass(typeof(FamilyInstance))
                        .OfCategory(BuiltInCategory.OST_GenericModel)
                        .Cast<FamilyInstance>()
                        .Where(x => !excluded.Contains(x.Id.ToLong())
                                    && selectedTypeIds.Contains(x.GetTypeId().ToLong()));

                    foreach (FamilyInstance instance in instances)
                    {
                        if (TryCreateTileElementItem(instance, out TileElementItem? item))
                        {
                            items.Add(item);
                        }
                    }

                    return ExecutorResult<IReadOnlyList<TileElementItem>>.Success(items);
                }
                catch (Exception ex)
                {
                    return ExecutorResult<IReadOnlyList<TileElementItem>>.Failure(ex);
                }
            });
        }

        public Task<ExecutorResult<TileFamilyCatalog>> GetTileFamilyCatalogAsync()
        {
            return _context.Executor.RunAsync(app =>
            {
                Document? doc = app.ActiveUIDocument?.Document;
                if (doc is null)
                {
                    return ExecutorResult<TileFamilyCatalog>.Failure(Translate("Common_NoActiveDocument"));
                }

                try
                {
                    List<TileFamilyInfo> families = [];
                    List<TileTypeInfo> types = [];

                    IEnumerable<FamilySymbol> symbols = new FilteredElementCollector(doc)
                        .OfClass(typeof(FamilySymbol))
                        .OfCategory(BuiltInCategory.OST_GenericModel)
                        .Cast<FamilySymbol>()
                        .Where(IsValidTileSymbol)
                        .OrderBy(x => x.Family.Name)
                        .ThenBy(x => x.Name);

                    foreach (FamilySymbol symbol in symbols)
                    {
                        if (families.All(x => x.Id != symbol.Family.Id.ToLong()))
                        {
                            families.Add(new TileFamilyInfo(symbol.Family.Id.ToLong(), symbol.Family.Name));
                        }

                        types.Add(new TileTypeInfo(
                            symbol.Id.ToLong(),
                            symbol.Family.Id.ToLong(),
                            symbol.Name,
                            BuildDimensionText(symbol)
                        )
                        {
                            Thickness = FormatParameter(symbol.LookupParameter(CreateTilesConstants.TypeThickness)),
                            JointWidth = FormatParameter(symbol.LookupParameter(CreateTilesConstants.TypeJointWidth))
                        });
                    }

                    TileFamilyCatalog catalog = new(families, types);
                    return ExecutorResult<TileFamilyCatalog>.Success(catalog);
                }
                catch (Exception ex)
                {
                    return ExecutorResult<TileFamilyCatalog>.Failure(ex);
                }
            });
        }

        public Task<ExecutorResult<IReadOnlyList<RoomFloorItem>>> PickRoomFloorElementsAsync(long tileTypeId, IReadOnlyCollection<long> excludedIds)
        {
            return _context.Executor.RunAsync(app =>
            {
                UIDocument? uidoc = app.ActiveUIDocument;
                Document? doc = uidoc?.Document;
                if (uidoc is null || doc is null)
                {
                    return ExecutorResult<IReadOnlyList<RoomFloorItem>>.Failure(Translate("Common_NoActiveDocument"));
                }

                FamilySymbol? tileType = doc.GetElement(RevitElementId.Create(tileTypeId)) as FamilySymbol;
                if (tileType is null || !IsValidTileSymbol(tileType))
                {
                    return ExecutorResult<IReadOnlyList<RoomFloorItem>>.Failure(Translate("CreateTiles_InvalidType"));
                }

                try
                {
                    HashSet<long> excluded = [.. excludedIds];
                    IList<Reference> references = uidoc.Selection.PickObjects(
                        ObjectType.Element,
                        new RoomFloorSelectionFilter(excluded),
                        Translate("CreateTiles_PickRoomsAndFloors")
                    );

                    List<RoomFloorItem> items = [];
                    if (references.Count == 0)
                    {
                        return ExecutorResult<IReadOnlyList<RoomFloorItem>>.Success(items);
                    }

                    Dictionary<long, long> roomStarterTiles = [];
                    Dictionary<long, long> floorStarterTiles = [];
                    foreach (FamilyInstance tile in new FilteredElementCollector(doc)
                        .OfClass(typeof(FamilyInstance)).OfCategory(BuiltInCategory.OST_GenericModel)
                        .Cast<FamilyInstance>().Where(IsValidPositioningTile).OrderBy(tile => tile.Id.ToLong()))
                    {
                        if (GetRoom(tile) is Room room)
                        {
                            long id = room.Id.ToLong();
                            if (!roomStarterTiles.ContainsKey(id))
                                roomStarterTiles.Add(id, tile.Id.ToLong());
                        }

                        if (tile.Host is Floor floor)
                        {
                            long id = floor.Id.ToLong();
                            if (!floorStarterTiles.ContainsKey(id))
                                floorStarterTiles.Add(id, tile.Id.ToLong());
                        }
                    }

                    foreach (Reference reference in references)
                    {
                        Element? element = doc.GetElement(reference);
                        if (element is null)
                        {
                            continue;
                        }

                        long elementId = element.Id.ToLong();
                        Dictionary<long, long> starterTiles = element is Room ? roomStarterTiles : floorStarterTiles;
                        bool hasStarterTile = starterTiles.TryGetValue(elementId, out long starterTileId);
                        items.Add(new RoomFloorItem
                        {
                            ElementId = elementId,
                            UniqueId = element.UniqueId,
                            Name = element.Name ?? "Unnamed",
                            Category = element.Category?.Name ?? string.Empty,
                            TileTypeId = tileType.Id.ToLong(),
                            TileTypeName = tileType.Name,
                            ExistingStarterTileId = hasStarterTile ? starterTileId : null,
                            PlaceTile = !hasStarterTile,
                            Message = Translate(hasStarterTile ? "CreateTiles_StarterExists" : "CreateTiles_PositioningMissing")
                        });
                    }

                    return ExecutorResult<IReadOnlyList<RoomFloorItem>>.Success(items);
                }
                catch (Autodesk.Revit.Exceptions.OperationCanceledException)
                {
                    return ExecutorResult<IReadOnlyList<RoomFloorItem>>.Success([]);
                }
                catch (Exception ex)
                {
                    return ExecutorResult<IReadOnlyList<RoomFloorItem>>.Failure(ex);
                }
            });
        }

        public Task<ExecutorResult<PlaceOriginTilesResult>> PlaceOriginTilesAsync(IReadOnlyList<RoomFloorItem> items)
        {
            return _context.Executor.RunAsync(app =>
            {
                Document? doc = app.ActiveUIDocument?.Document;
                if (doc is null)
                {
                    return ExecutorResult<PlaceOriginTilesResult>.Failure(Translate("Common_NoActiveDocument"));
                }

                List<RoomFloorItem> updatedItems = [];
                List<TileElementItem> createdTileItems = [];
                int placedCount = 0;

                try
                {
                    using Transaction transaction = new(doc, Translate("Undo_CreateTilesPlacement"));
                    transaction.Start();

                    foreach (RoomFloorItem item in items)
                    {
                        if (!item.PlaceTile || item.Placed)
                        {
                            updatedItems.Add(item);
                            continue;
                        }

                        RoomFloorItem updated = CloneRoomFloorItem(item);
                        Element? host = doc.GetElement(RevitElementId.Create(item.ElementId));
                        FamilySymbol? symbol = doc.GetElement(RevitElementId.Create(item.TileTypeId)) as FamilySymbol;

                        if (host is null || symbol is null)
                        {
                            updated.Message = Translate("CreateTiles_TypeOrElementMissing");
                            updatedItems.Add(updated);
                            continue;
                        }

                        try
                        {
                            if (!symbol.IsActive)
                            {
                                symbol.Activate();
                                doc.Regenerate();
                            }

                            FamilyInstance? instance = CreateOriginTile(doc, host, symbol);
                            if (instance is null)
                            {
                                updated.Message = Translate("CreateTiles_CouldNotPlace");
                            }
                            else
                            {
                                updated.CreatedTileId = instance.Id.ToLong();
                                updated.Placed = true;
                                updated.AddToProcess = true;
                                updated.Message = Translate("CreateTiles_Placed");
                                placedCount++;

                                if (TryCreateTileElementItem(instance, out TileElementItem? createdTileItem))
                                {
                                    createdTileItems.Add(createdTileItem);
                                }
                            }
                        }
                        catch (Exception ex)
                        {
                            updated.Message = ex.Message;
                        }

                        updatedItems.Add(updated);
                    }

                    transaction.Commit();

                    return ExecutorResult<PlaceOriginTilesResult>.Success(new PlaceOriginTilesResult
                    {
                        PlacedCount = placedCount,
                        UpdatedItems = updatedItems,
                        CreatedTileItems = createdTileItems,
                        Message = Translate("CreateTiles_PlacementCount", placedCount)
                    });
                }
                catch (Exception ex)
                {
                    return ExecutorResult<PlaceOriginTilesResult>.Failure(ex);
                }
            });
        }

        public Task<ExecutorResult<CreateTilesResult>> CreateTilesAsync(IReadOnlyList<TileElementItem> items, TileSettings settings)
        {
            return _context.Executor.RunAsync(app =>
            {
                Document? doc = app.ActiveUIDocument?.Document;
                if (doc is null)
                {
                    return ExecutorResult<CreateTilesResult>.Failure(Translate("Common_NoActiveDocument"));
                }

                List<TileReportItem> reports = [];
                List<TileElementItem> appliedItems = [.. items.Where(x => x.IsApplied)];
                CreateTilesResult result = new()
                {
                    TotalElements = appliedItems.Count
                };

                if (appliedItems.Count == 0)
                {
                    reports.Add(CreateReport("E000", 0, "Fail", "Tool", Translate("CreateTiles_NoElements"), []));
                    result.Reports = reports;
                    return ExecutorResult<CreateTilesResult>.Success(result, Translate("CreateTiles_NoAppliedTiles"));
                }

                try
                {
                    using TransactionGroup group = new(doc, Translate("Undo_CreateTilesRun"));
                    group.Start();

                    Dictionary<string, Definition> definitions;
                    using (Transaction transaction = new(doc, Translate("Undo_CreateTileParameters")))
                    {
                        transaction.Start();
                        definitions = EnsureSharedParameters(app.Application, doc);
                        transaction.Commit();
                    }

                    CreateTilesStorage storage = new();
                    Dictionary<long, ElementId> directShapeTypeIds = [];

                    using (Transaction transaction = new(doc, Translate("Undo_CreateTileTypes")))
                    {
                        transaction.Start();
                        foreach (long typeId in appliedItems.Select(x => x.TypeId).Distinct())
                        {
                            FamilySymbol? symbol = doc.GetElement(RevitElementId.Create(typeId)) as FamilySymbol;
                            if (symbol is null)
                            {
                                continue;
                            }

                            ElementId directShapeTypeId = EnsureDirectShapeType(doc, symbol.Name, out bool created);
                            if (directShapeTypeId != ElementId.InvalidElementId)
                            {
                                directShapeTypeIds[typeId] = directShapeTypeId;
                                if (created)
                                {
                                    result.CreatedTileTypes++;
                                }
                            }
                        }
                        transaction.Commit();
                    }

                    using (Transaction transaction = new(doc, Translate("Undo_CreateTilesRun")))
                    {
                        transaction.Start();

                        foreach (TileElementItem item in appliedItems)
                        {
                            result.AnalyzedElements++;
                            Element? element = doc.GetElement(RevitElementId.Create(item.ElementId));
                            if (element is not FamilyInstance familyInstance)
                            {
                                reports.Add(CreateReport("E001", item.ElementId, "Fail", "Tool", Translate("CreateTiles_PositioningMissing"), []));
                                continue;
                            }

                            if (!directShapeTypeIds.TryGetValue(familyInstance.GetTypeId().ToLong(), out ElementId? directShapeTypeId))
                            {
                                reports.Add(CreateReport("E002", item.ElementId, "Fail", "Tool", Translate("CreateTiles_ShapeTypeMissing"), []));
                                continue;
                            }

                            TileInstanceData? tileData = TryCreateTileInstanceData(familyInstance, settings);
                            if (tileData is null)
                            {
                                reports.Add(CreateReport("E003", item.ElementId, "Fail", "Tool", Translate("CreateTiles_AnalysisFailed"), []));
                                continue;
                            }

                            result.ValidElements++;

                            IReadOnlyList<GeneratedTileData> generatedTiles = GenerateTiles(tileData, settings);
                            result.AnalyzedTiles += generatedTiles.Count;

                            if (generatedTiles.Count == 0)
                            {
                                reports.Add(CreateReport("E004", item.ElementId, "Fail", "Tool", Translate("CreateTiles_EmptyGeometry"), []));
                                continue;
                            }

                            int createdForItem = 0;
                            int fullForItem = 0;
                            List<long> createdIds = [];

                            foreach (GeneratedTileData tile in generatedTiles)
                            {
                                DirectShape? directShape = CreateTileDirectShape(doc, tileData, tile, directShapeTypeId);
                                if (directShape is null)
                                {
                                    continue;
                                }

                                SetTileParameters(directShape, definitions, tileData, tile);
                                storage.SetEntity(directShape, tileData, tile);

                                createdIds.Add(directShape.Id.ToLong());
                                createdForItem++;
                                result.CreatedTiles++;

                                if (tile.IsFull)
                                {
                                    fullForItem++;
                                }
                            }

                            item.CreatedTileIds = createdIds;

                            reports.Add(CreateReport(
                                "E101",
                                item.ElementId,
                                createdForItem == generatedTiles.Count ? "Success" : "Missing",
                                "Tool",
                                Translate("CreateTiles_RecipeCount", createdForItem, fullForItem, createdForItem - fullForItem),
                                createdIds
                            ));
                        }

                        transaction.Commit();
                    }

                    group.Assimilate();

                    result.Reports = reports;
                    return ExecutorResult<CreateTilesResult>.Success(result);
                }
                catch (Exception ex)
                {
                    return ExecutorResult<CreateTilesResult>.Failure(ex);
                }
            });
        }

        public Task<ExecutorResult<string>> LoadSampleTileAsync()
        {
            return _context.Executor.RunAsync(app =>
            {
                Document? doc = app.ActiveUIDocument?.Document;
                if (doc is null)
                {
                    return ExecutorResult<string>.Failure(Translate("Common_NoActiveDocument"));
                }

                string? samplePath = FindSampleTilePath(GetRevitVersion());
                if (string.IsNullOrWhiteSpace(samplePath))
                {
                    return ExecutorResult<string>.Failure(Translate("CreateTiles_SampleFileMissing"));
                }

                try
                {
                    using Transaction transaction = new(doc, Translate("Undo_LoadSampleTile"));
                    transaction.Start();
                    bool loaded = doc.LoadFamily(samplePath, new TileFamilyLoadOptions(), out Family family);
                    transaction.Commit();

                    return loaded || family is not null
                        ? ExecutorResult<string>.Success(Translate("CreateTiles_SampleLoaded"))
                        : ExecutorResult<string>.Failure(Translate("CreateTiles_SampleFamilyFailed"));
                }
                catch (Exception ex)
                {
                    return ExecutorResult<string>.Failure(ex);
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

                ICollection<ElementId> ids = elementIds
                    .Where(x => x > 0)
                    .Select(x => RevitElementId.Create(x))
                    .ToList();

                if (ids.Count == 0)
                {
                    return;
                }

                uidoc.Selection.SetElementIds(ids);
                uidoc.ShowElements(ids);
            });
        }

        private static bool TryCreateTileElementItem(FamilyInstance familyInstance, [NotNullWhen(true)] out TileElementItem? item)
        {
            item = null;
            if (!IsValidPositioningTile(familyInstance))
            {
                return false;
            }

            Room? room = GetRoom(familyInstance);
            item = new TileElementItem
            {
                ElementId = familyInstance.Id.ToLong(),
                TypeId = familyInstance.GetTypeId().ToLong(),
                UniqueId = familyInstance.UniqueId,
                Name = familyInstance.Name ?? "Unnamed",
                Category = familyInstance.Category?.Name ?? string.Empty,
                Host = familyInstance.Host?.Name ?? string.Empty,
                Room = room?.Name ?? string.Empty,
                IsApplied = true
            };
            return true;
        }

        private static bool IsValidPositioningTile(FamilyInstance familyInstance)
        {
            return familyInstance.Category?.Id.ToLong() == (long)BuiltInCategory.OST_GenericModel
                && IsValidTileSymbol(familyInstance.Symbol);
        }

        private static bool IsValidTileSymbol(FamilySymbol? symbol)
        {
            return symbol is not null
                && symbol.LookupParameter(CreateTilesConstants.TypeWidth) is not null
                && symbol.LookupParameter(CreateTilesConstants.TypeHeight) is not null
                && symbol.LookupParameter(CreateTilesConstants.TypeThickness) is not null
                && symbol.LookupParameter(CreateTilesConstants.TypeJointWidth) is not null;
        }

        private static string BuildDimensionText(FamilySymbol symbol)
        {
            return string.Join(" x ", new[]
            {
                FormatParameter(symbol.LookupParameter(CreateTilesConstants.TypeWidth)),
                FormatParameter(symbol.LookupParameter(CreateTilesConstants.TypeHeight)),
                FormatParameter(symbol.LookupParameter(CreateTilesConstants.TypeThickness)),
                FormatParameter(symbol.LookupParameter(CreateTilesConstants.TypeJointWidth))
            });
        }

        private static string FormatParameter(Parameter? parameter)
        {
            if (parameter is null)
            {
                return "-";
            }

            string? value = parameter.AsValueString();
            if (!string.IsNullOrWhiteSpace(value))
            {
                return value;
            }

            return parameter.StorageType == StorageType.Double
                ? $"{parameter.AsDouble() * CreateTilesConstants.FeetToMillimeters:F0} mm"
                : parameter.AsString() ?? "-";
        }

        private static RoomFloorItem CloneRoomFloorItem(RoomFloorItem item)
        {
            return new RoomFloorItem
            {
                ElementId = item.ElementId,
                UniqueId = item.UniqueId,
                Name = item.Name,
                Category = item.Category,
                TileTypeId = item.TileTypeId,
                TileTypeName = item.TileTypeName,
                ExistingStarterTileId = item.ExistingStarterTileId,
                PlaceTile = item.PlaceTile,
                AddToProcess = item.AddToProcess,
                Placed = item.Placed,
                CreatedTileId = item.CreatedTileId,
                Message = item.Message
            };
        }

        private static FamilyInstance? CreateOriginTile(Document doc, Element host, FamilySymbol symbol)
        {
            if (host is Floor floor)
            {
                PlanarFace? face = GetBestHorizontalFace(floor, XYZ.BasisZ);
                if (face is null || face.Reference is null)
                {
                    return null;
                }

                return CreateOriginTileOnBoundary(doc, face.Reference, face, symbol, null);
            }

            if (host is Room room)
            {
                Level? level = GetLevel(room);
                Solid? roomSolid = GetRoomSolid(room);
                PlanarFace? face = roomSolid is null ? null : GetBestHorizontalFace(roomSolid, -XYZ.BasisZ);
                if (level is null || face is null)
                {
                    return null;
                }

                FamilyInstance? instance = CreateOriginTileOnBoundary(
                    doc,
                    level.GetPlaneReference(),
                    face,
                    symbol,
                    level.ProjectElevation
                );

                if (instance is not null)
                {
                    ResetElevationFromLevel(instance);
                }

                return instance;
            }

            return null;
        }

        private static FamilyInstance? CreateOriginTileOnBoundary(
            Document doc,
            Reference hostReference,
            PlanarFace boundaryFace,
            FamilySymbol symbol,
            double? placementZ)
        {
            CurveLoop? boundaryLoop = GetPrimaryBoundaryLoop(boundaryFace);
            StarterTilePlacement? placement = boundaryLoop is null
                ? null
                : TryGetStarterTilePlacement(boundaryLoop, placementZ);

            XYZ fallbackPoint = GetFaceCentroid(boundaryFace);
            if (placementZ.HasValue)
            {
                fallbackPoint = new XYZ(fallbackPoint.X, fallbackPoint.Y, placementZ.Value);
            }

            XYZ point = placement?.Point ?? fallbackPoint;
            XYZ referenceDirection = placement?.Direction ?? GetReferenceDirection(boundaryFace, XYZ.BasisX);

            FamilyInstance instance = doc.Create.NewFamilyInstance(hostReference, point, referenceDirection, symbol);
            if (boundaryLoop is not null)
            {
                doc.Regenerate();
                MoveStarterTileInsideBoundary(doc, instance, boundaryLoop);
            }

            return instance;
        }

        private static CurveLoop? GetPrimaryBoundaryLoop(PlanarFace face)
        {
            return face.GetEdgesAsCurveLoops()
                .OrderByDescending(loop => loop.Sum(curve => curve.Length))
                .FirstOrDefault();
        }

        private static StarterTilePlacement? TryGetStarterTilePlacement(CurveLoop boundaryLoop, double? placementZ)
        {
            List<Curve> curves = [.. boundaryLoop];
            if (curves.Count < 2)
            {
                return null;
            }

            Curve? first = curves.OrderByDescending(x => x.Length).FirstOrDefault();
            if (first is null)
            {
                return null;
            }

            XYZ firstDirection = NormalizeOrBasis(first.GetEndPoint(1) - first.GetEndPoint(0), XYZ.BasisX);
            Curve? second = curves
                .Where(x => !ReferenceEquals(x, first))
                .Where(x => Math.Abs(NormalizeOrBasis(x.GetEndPoint(1) - x.GetEndPoint(0), XYZ.BasisY).DotProduct(firstDirection)) < 0.98)
                .OrderByDescending(x => x.Length)
                .FirstOrDefault();

            if (second is null || !TryGetLineIntersection2D(first, second, out XYZ intersection))
            {
                return null;
            }

            double z = placementZ ?? intersection.Z;
            XYZ point = new(intersection.X, intersection.Y, z);
            return new StarterTilePlacement(point, firstDirection);
        }

        private static bool TryGetLineIntersection2D(Curve first, Curve second, out XYZ intersection)
        {
            XYZ p = first.GetEndPoint(0);
            XYZ r = first.GetEndPoint(1) - p;
            XYZ q = second.GetEndPoint(0);
            XYZ s = second.GetEndPoint(1) - q;

            double denominator = (r.X * s.Y) - (r.Y * s.X);
            if (Math.Abs(denominator) <= CreateTilesConstants.SolidTolerance)
            {
                intersection = XYZ.Zero;
                return false;
            }

            double t = (((q.X - p.X) * s.Y) - ((q.Y - p.Y) * s.X)) / denominator;
            intersection = new XYZ(p.X + (t * r.X), p.Y + (t * r.Y), p.Z + (t * r.Z));
            return true;
        }

        private static void MoveStarterTileInsideBoundary(Document doc, FamilyInstance instance, CurveLoop boundaryLoop)
        {
            double width = instance.Symbol.LookupParameter(CreateTilesConstants.TypeWidth)?.AsDouble() ?? 0;
            double height = instance.Symbol.LookupParameter(CreateTilesConstants.TypeHeight)?.AsDouble() ?? 0;
            double jointWidth = instance.Symbol.LookupParameter(CreateTilesConstants.TypeJointWidth)?.AsDouble() ?? 0;
            if (width <= CreateTilesConstants.SolidTolerance || height <= CreateTilesConstants.SolidTolerance)
            {
                return;
            }

            Transform transform = instance.GetTotalTransform();
            XYZ origin = transform.Origin;
            XYZ x = NormalizeOrBasis(transform.BasisX, XYZ.BasisX);
            XYZ y = NormalizeOrBasis(transform.BasisY, XYZ.BasisY);
            double xOffset = (width / 2.0) + jointWidth;
            double yOffset = (height / 2.0) + jointWidth;

            XYZ[] candidates =
            [
                (x * xOffset) + (y * yOffset),
                (-x * xOffset) + (y * yOffset),
                (x * xOffset) + (-y * yOffset),
                (-x * xOffset) + (-y * yOffset)
            ];

            XYZ moveVector = candidates.FirstOrDefault(candidate => IsPointInsideCurveLoop(boundaryLoop, origin + candidate, 1e-6))
                ?? candidates[candidates.Length - 1];

            if (moveVector.GetLength() > CreateTilesConstants.SolidTolerance)
            {
                ElementTransformUtils.MoveElement(doc, instance.Id, moveVector);
            }
        }

        private static bool IsPointInsideCurveLoop(CurveLoop curveLoop, XYZ point, double tolerance)
        {
            List<(XYZ Start, XYZ End)> segments = [];
            double minX = double.MaxValue;
            double maxX = double.MinValue;
            double minY = double.MaxValue;
            double maxY = double.MinValue;

            foreach (Curve curve in curveLoop)
            {
                XYZ start = curve.GetEndPoint(0);
                XYZ end = curve.GetEndPoint(1);
                segments.Add((start, end));
                minX = Math.Min(minX, Math.Min(start.X, end.X));
                maxX = Math.Max(maxX, Math.Max(start.X, end.X));
                minY = Math.Min(minY, Math.Min(start.Y, end.Y));
                maxY = Math.Max(maxY, Math.Max(start.Y, end.Y));
            }

            if (segments.Count == 0
                || point.X + tolerance < minX
                || point.X - tolerance > maxX
                || point.Y + tolerance < minY
                || point.Y - tolerance > maxY)
            {
                return false;
            }

            bool inside = false;
            foreach ((XYZ start, XYZ end) in segments)
            {
                if (IsPointOnSegment2D(point, start, end, tolerance))
                {
                    return true;
                }

                bool crosses = (start.Y > point.Y) != (end.Y > point.Y);
                if (!crosses)
                {
                    continue;
                }

                double xIntersection = ((end.X - start.X) * (point.Y - start.Y) / (end.Y - start.Y)) + start.X;
                if (point.X < xIntersection)
                {
                    inside = !inside;
                }
            }

            return inside;
        }

        private static bool IsPointOnSegment2D(XYZ point, XYZ start, XYZ end, double tolerance)
        {
            double cross = ((point.X - start.X) * (end.Y - start.Y)) - ((point.Y - start.Y) * (end.X - start.X));
            if (Math.Abs(cross) > tolerance)
            {
                return false;
            }

            double dot = ((point.X - start.X) * (end.X - start.X)) + ((point.Y - start.Y) * (end.Y - start.Y));
            if (dot < -tolerance)
            {
                return false;
            }

            double lengthSquared = Math.Pow(end.X - start.X, 2) + Math.Pow(end.Y - start.Y, 2);
            return dot <= lengthSquared + tolerance;
        }

        private static void ResetElevationFromLevel(FamilyInstance instance)
        {
            try
            {
                Parameter? elevation = instance.get_Parameter(BuiltInParameter.INSTANCE_ELEVATION_PARAM);
                if (elevation is { StorageType: StorageType.Double, IsReadOnly: false })
                {
                    elevation.Set(0);
                    return;
                }

                Parameter? offset = instance.get_Parameter(BuiltInParameter.INSTANCE_FREE_HOST_OFFSET_PARAM);
                if (offset is { StorageType: StorageType.Double, IsReadOnly: false })
                {
                    offset.Set(0);
                }
            }
            catch
            {
            }
        }

        private sealed record StarterTilePlacement(XYZ Point, XYZ Direction);

        private Dictionary<string, Definition> EnsureSharedParameters(RevitApplication application, Document document)
        {
            Dictionary<string, Definition> definitions = [];
            foreach (CustomParameter parameter in CreateTileParameters())
            {
                Definition definition = _context.Api.InsertSharedInstanceParameters(
                    application,
                    document,
                    ParameterConstants.ParameterSharedFilePath(GetRevitVersion()),
                    CreateTilesConstants.SharedParameterGroupName,
                    parameter
                );
                definitions[parameter.Name] = definition;
            }

            return definitions;
        }

        private static IEnumerable<CustomParameter> CreateTileParameters()
        {
            long[] categoryIds = [(long)BuiltInCategory.OST_GenericModel];

            yield return new CustomParameter
            {
                Guid = Guid.Parse("12ee890e-4b06-4a7a-8410-9575d4d6e101"),
                Name = CreateTilesConstants.ParameterTileArea,
                Description = "Tile area.",
                DataTypeForgeTypeIdText = SpecTypeId.Area.TypeId,
                GroupForgeTypeIdText = GroupTypeId.IdentityData.TypeId,
                CategorySetIds = categoryIds,
                UserModifiable = false,
                Visible = true
            };

            yield return new CustomParameter
            {
                Guid = Guid.Parse("f2ad0b21-0cd9-4847-a769-a0ef3daec838"),
                Name = CreateTilesConstants.ParameterTileDimension,
                Description = "Tile dimension.",
                DataTypeForgeTypeIdText = SpecTypeId.String.Text.TypeId,
                GroupForgeTypeIdText = GroupTypeId.IdentityData.TypeId,
                CategorySetIds = categoryIds,
                UserModifiable = false,
                Visible = true
            };

            yield return new CustomParameter
            {
                Guid = Guid.Parse("4d2dd05d-b594-4c64-a5db-b29c081f072d"),
                Name = CreateTilesConstants.ParameterTileHost,
                Description = "Tile host name.",
                DataTypeForgeTypeIdText = SpecTypeId.String.Text.TypeId,
                GroupForgeTypeIdText = GroupTypeId.IdentityData.TypeId,
                CategorySetIds = categoryIds,
                UserModifiable = false,
                Visible = true
            };

            yield return new CustomParameter
            {
                Guid = Guid.Parse("f7b032a7-a7d6-40c8-b9d3-3c9d2f0bbf4f"),
                Name = CreateTilesConstants.ParameterTileIsFull,
                Description = "Whether this tile is full.",
                DataTypeForgeTypeIdText = SpecTypeId.Boolean.YesNo.TypeId,
                GroupForgeTypeIdText = GroupTypeId.IdentityData.TypeId,
                CategorySetIds = categoryIds,
                UserModifiable = false,
                Visible = true
            };

            yield return new CustomParameter
            {
                Guid = Guid.Parse("f83e0999-0051-4230-89e0-31cae2bc701f"),
                Name = CreateTilesConstants.ParameterTileRoom,
                Description = "Tile room name.",
                DataTypeForgeTypeIdText = SpecTypeId.String.Text.TypeId,
                GroupForgeTypeIdText = GroupTypeId.IdentityData.TypeId,
                CategorySetIds = categoryIds,
                UserModifiable = false,
                Visible = true
            };
        }

        private static ElementId EnsureDirectShapeType(Document doc, string tileTypeName, out bool created)
        {
            created = false;
            string directShapeTypeName = CreateTilesConstants.DirectShapeTypePrefix + tileTypeName;

            DirectShapeType? existing = new FilteredElementCollector(doc)
                .OfClass(typeof(DirectShapeType))
                .Cast<DirectShapeType>()
                .FirstOrDefault(x => string.Equals(x.Name, directShapeTypeName, StringComparison.Ordinal));

            if (existing is not null)
            {
                return existing.Id;
            }

            DirectShapeType directShapeType = DirectShapeType.Create(
                doc,
                directShapeTypeName,
                RevitElementId.Create(BuiltInCategory.OST_GenericModel)
            );
            created = true;
            return directShapeType.Id;
        }

        private static TileInstanceData? TryCreateTileInstanceData(FamilyInstance familyInstance, TileSettings settings)
        {
            try
            {
                if (!IsValidPositioningTile(familyInstance))
                {
                    return null;
                }

                Transform transform = familyInstance.GetTotalTransform();
                XYZ origin = familyInstance.Location is LocationPoint locationPoint
                    ? locationPoint.Point
                    : transform.Origin;

                double width = familyInstance.Symbol.LookupParameter(CreateTilesConstants.TypeWidth)?.AsDouble() ?? 0;
                double height = familyInstance.Symbol.LookupParameter(CreateTilesConstants.TypeHeight)?.AsDouble() ?? 0;
                double thickness = familyInstance.Symbol.LookupParameter(CreateTilesConstants.TypeThickness)?.AsDouble() ?? 0;
                double jointWidth = familyInstance.Symbol.LookupParameter(CreateTilesConstants.TypeJointWidth)?.AsDouble() ?? 0;
                if (width <= CreateTilesConstants.SolidTolerance
                    || height <= CreateTilesConstants.SolidTolerance
                    || thickness <= CreateTilesConstants.SolidTolerance)
                {
                    return null;
                }

                Solid? tileSolid = GetElementSolid(familyInstance) ?? CreateTileBoxSolid(origin, transform.BasisX, transform.BasisY, transform.BasisZ, width, height, thickness, GetMaterialId(familyInstance));
                if (!IsValidSolid(tileSolid))
                {
                    return null;
                }

                Element? host = familyInstance.Host;
                Room? room = GetRoom(familyInstance);
                Solid? hostSolid = GetHostSolid(familyInstance, host, room, settings, transform.BasisZ);
                if (!IsValidSolid(hostSolid))
                {
                    return null;
                }

                return new TileInstanceData
                {
                    ElementId = familyInstance.Id,
                    TypeId = familyInstance.GetTypeId(),
                    Name = familyInstance.Name ?? "Unnamed",
                    HostId = host?.Id ?? ElementId.InvalidElementId,
                    HostName = host?.Name ?? string.Empty,
                    RoomId = room?.Id ?? ElementId.InvalidElementId,
                    RoomName = room?.Name ?? string.Empty,
                    MaterialId = GetMaterialId(familyInstance),
                    Origin = origin,
                    VectorX = NormalizeOrBasis(transform.BasisX, XYZ.BasisX),
                    VectorY = NormalizeOrBasis(transform.BasisY, XYZ.BasisY),
                    VectorZ = NormalizeOrBasis(transform.BasisZ, XYZ.BasisZ),
                    Width = width,
                    Height = height,
                    Thickness = thickness,
                    JointWidth = jointWidth,
                    Solid = tileSolid!,
                    HostSolid = hostSolid!
                };
            }
            catch
            {
                return null;
            }
        }

        private static Solid? GetHostSolid(FamilyInstance tile, Element? host, Room? room, TileSettings settings, XYZ tileNormal)
        {
            Solid? hostSolid = null;

            if (host is Floor or Wall)
            {
                hostSolid = GetElementSolid(host);
            }
            else if (host is Level or ReferencePlane)
            {
                hostSolid = GetRoomSolid(room);
            }

            if (host is Wall && hostSolid is not null && room is not null)
            {
                hostSolid = ClipWallHostSolid(hostSolid, room, settings);
            }

            if (!IsValidSolid(hostSolid) && room is not null)
            {
                hostSolid = GetRoomSolid(room);
            }

            return hostSolid;
        }

        private static Solid? ClipWallHostSolid(Solid hostSolid, Room room, TileSettings settings)
        {
            try
            {
                Level? level = GetLevel(room);
                if (level is null)
                {
                    return hostSolid;
                }

                Solid clipped = hostSolid;
                double fromHeight = settings.FromHeight * CreateTilesConstants.MillimetersToFeet;
                double toHeight = settings.ToHeight * CreateTilesConstants.MillimetersToFeet;

                if (fromHeight > CreateTilesConstants.SolidTolerance)
                {
                    Plane bottomPlane = Plane.CreateByNormalAndOrigin(
                        XYZ.BasisZ,
                        new XYZ(0, 0, level.ProjectElevation + fromHeight)
                    );
                    clipped = BooleanOperationsUtils.CutWithHalfSpace(clipped, bottomPlane);
                }

                if (toHeight > CreateTilesConstants.SolidTolerance && toHeight > fromHeight)
                {
                    Plane topPlane = Plane.CreateByNormalAndOrigin(
                        -XYZ.BasisZ,
                        new XYZ(0, 0, level.ProjectElevation + toHeight)
                    );
                    clipped = BooleanOperationsUtils.CutWithHalfSpace(clipped, topPlane);
                }

                return IsValidSolid(clipped) ? clipped : hostSolid;
            }
            catch
            {
                return hostSolid;
            }
        }

        private static IReadOnlyList<GeneratedTileData> GenerateTiles(TileInstanceData tileData, TileSettings settings)
        {
            List<GeneratedTileData> generatedTiles = [];
            ProjectionBounds bounds = GetProjectionBounds(tileData.HostSolid, tileData.Origin, tileData.VectorX, tileData.VectorY);
            double actualWidth = tileData.Width + tileData.JointWidth;
            double actualHeight = tileData.Height + tileData.JointWidth;
            if (actualWidth <= CreateTilesConstants.SolidTolerance || actualHeight <= CreateTilesConstants.SolidTolerance)
            {
                return generatedTiles;
            }

            int minRow = (int)Math.Floor(bounds.MinY / actualHeight) - 2;
            int maxRow = (int)Math.Ceiling(bounds.MaxY / actualHeight) + 2;
            double staggerRatio = MathCompat.Clamp(settings.StaggeredValue, 0, 100) / 100.0;

            for (int row = minRow; row <= maxRow; row++)
            {
                double yOffset = row * actualHeight;
                double rowXOffset = row * staggerRatio * actualWidth;
                int minColumn = (int)Math.Floor((bounds.MinX - rowXOffset) / actualWidth) - 2;
                int maxColumn = (int)Math.Ceiling((bounds.MaxX - rowXOffset) / actualWidth) + 2;

                for (int column = minColumn; column <= maxColumn; column++)
                {
                    if (generatedTiles.Count >= CreateTilesConstants.MaxGeneratedTilesPerPositioningTile)
                    {
                        return generatedTiles;
                    }

                    XYZ translation = tileData.VectorX * (rowXOffset + column * actualWidth)
                        + tileData.VectorY * yOffset;

                    GeneratedTileData? tile = TryCreateGeneratedTile(tileData, translation);
                    if (tile is not null)
                    {
                        generatedTiles.Add(tile);
                    }
                }
            }

            return generatedTiles;
        }

        private static GeneratedTileData? TryCreateGeneratedTile(TileInstanceData tileData, XYZ translation)
        {
            try
            {
                Solid candidate = SolidUtils.CreateTransformed(tileData.Solid, Transform.CreateTranslation(translation));
                Solid shiftedCandidate = SolidUtils.CreateTransformed(candidate, Transform.CreateTranslation(-tileData.VectorZ * tileData.Thickness / 2.0));
                Solid? intersection = TryIntersect(shiftedCandidate, tileData.HostSolid) ?? TryIntersect(candidate, tileData.HostSolid);
                if (!IsValidSolid(intersection))
                {
                    return null;
                }

                PlanarFace? face = GetPlanarFaceWithNormal(intersection!, tileData.VectorZ)
                    ?? GetLargestPlanarFace(intersection!);
                if (face is null || face.Area <= CreateTilesConstants.SolidTolerance)
                {
                    return null;
                }

                bool isFull = Math.Abs(face.Area - tileData.Area) <= Math.Max(tileData.Area * 0.01, CreateTilesConstants.SolidTolerance);
                Solid outputSolid = isFull
                    ? candidate
                    : CreateExtrudedTileSolid(face, tileData);

                if (!IsValidSolid(outputSolid))
                {
                    return null;
                }

                return new GeneratedTileData
                {
                    Solid = outputSolid,
                    Area = face.Area,
                    Dimension = GetTileDimensionText(face),
                    IsFull = isFull
                };
            }
            catch
            {
                return null;
            }
        }

        private static Solid CreateExtrudedTileSolid(PlanarFace face, TileInstanceData tileData)
        {
            IList<CurveLoop> loops = face.GetEdgesAsCurveLoops();
            SolidOptions options = new(tileData.MaterialId, ElementId.InvalidElementId);
            return GeometryCreationUtilities.CreateExtrusionGeometry(
                loops,
                tileData.VectorZ,
                tileData.Thickness,
                options
            );
        }

        private static DirectShape? CreateTileDirectShape(Document doc, TileInstanceData tileData, GeneratedTileData tile, ElementId directShapeTypeId)
        {
            try
            {
                DirectShape directShape = DirectShape.CreateElement(doc, RevitElementId.Create(BuiltInCategory.OST_GenericModel));
                directShape.ApplicationId = CreateTilesConstants.DirectShapeApplicationId;
                directShape.ApplicationDataId = $"{tileData.ElementId.ToLong()}:{tileData.HostId.ToLong()}:{tileData.RoomId.ToLong()}:{Guid.NewGuid():N}";
                directShape.SetShape(new GeometryObject[] { tile.Solid });
                directShape.SetName(CreateTilesConstants.DirectShapeTypePrefix + tileData.Name);

                if (directShapeTypeId != ElementId.InvalidElementId)
                {
                    directShape.SetTypeId(directShapeTypeId);
                }

                return directShape;
            }
            catch
            {
                return null;
            }
        }

        private static void SetTileParameters(
            DirectShape directShape,
            IReadOnlyDictionary<string, Definition> definitions,
            TileInstanceData tileData,
            GeneratedTileData tile)
        {
            SetDoubleParameter(directShape, CreateTilesConstants.ParameterTileArea, tile.Area);
            SetStringParameter(directShape, CreateTilesConstants.ParameterTileDimension, tile.Dimension);
            SetStringParameter(directShape, CreateTilesConstants.ParameterTileHost, tileData.HostName);
            SetStringParameter(directShape, CreateTilesConstants.ParameterTileRoom, tileData.RoomName);
            SetIntegerParameter(directShape, CreateTilesConstants.ParameterTileIsFull, tile.IsFull ? 1 : 0);

            static void SetDoubleParameter(Element element, string name, double value)
            {
                Parameter? parameter = element.LookupParameter(name);
                if (parameter is not null && !parameter.IsReadOnly)
                {
                    parameter.Set(value);
                }
            }

            static void SetStringParameter(Element element, string name, string value)
            {
                Parameter? parameter = element.LookupParameter(name);
                if (parameter is not null && !parameter.IsReadOnly)
                {
                    parameter.Set(value ?? string.Empty);
                }
            }

            static void SetIntegerParameter(Element element, string name, int value)
            {
                Parameter? parameter = element.LookupParameter(name);
                if (parameter is not null && !parameter.IsReadOnly)
                {
                    parameter.Set(value);
                }
            }
        }

        private static TileReportItem CreateReport(
            string code,
            long mainElementId,
            string reportType,
            string reportBy,
            string message,
            IReadOnlyList<long> relatedIds)
        {
            return new TileReportItem
            {
                Code = code,
                MainElementId = mainElementId,
                ReportType = reportType,
                ReportBy = reportBy,
                Category = string.Empty,
                Message = message,
                RelatedElementIds = relatedIds
            };
        }

        private static Solid? GetElementSolid(Element? element)
        {
            if (element is null)
            {
                return null;
            }

            try
            {
                Options options = new()
                {
                    ComputeReferences = true,
                    DetailLevel = ViewDetailLevel.Fine,
                    IncludeNonVisibleObjects = false
                };

                GeometryElement? geometry = element.get_Geometry(options);
                if (geometry is null)
                {
                    return null;
                }

                List<Solid> solids = [];
                CollectSolids(geometry, solids);
                return JoinSolids(solids);
            }
            catch
            {
                return null;
            }
        }

        private static Solid? GetRoomSolid(Room? room)
        {
            if (room is null)
            {
                return null;
            }

            try
            {
                Solid? solid = room.ClosedShell?.OfType<Solid>().FirstOrDefault(x => IsValidSolid(x));
                if (solid is not null)
                {
                    return solid;
                }

                GeometryElement? geometry = room.ClosedShell;
                if (geometry is null)
                {
                    return null;
                }

                List<Solid> solids = [];
                CollectSolids(geometry, solids);
                return JoinSolids(solids);
            }
            catch
            {
                return null;
            }
        }

        private static void CollectSolids(GeometryElement geometry, List<Solid> solids)
        {
            foreach (GeometryObject geometryObject in geometry)
            {
                switch (geometryObject)
                {
                    case Solid solid when IsValidSolid(solid):
                        solids.Add(solid);
                        break;
                    case GeometryInstance instance:
                        GeometryElement instanceGeometry = instance.GetInstanceGeometry();
                        if (instanceGeometry is not null)
                        {
                            CollectSolids(instanceGeometry, solids);
                        }
                        break;
                    case GeometryElement nested:
                        CollectSolids(nested, solids);
                        break;
                }
            }
        }

        private static Solid? JoinSolids(IReadOnlyList<Solid> solids)
        {
            if (solids.Count == 0)
            {
                return null;
            }

            Solid result = solids[0];
            for (int i = 1; i < solids.Count; i++)
            {
                try
                {
                    result = BooleanOperationsUtils.ExecuteBooleanOperation(result, solids[i], BooleanOperationsType.Union);
                }
                catch
                {
                    if (solids[i].Volume > result.Volume)
                    {
                        result = solids[i];
                    }
                }
            }

            return result;
        }

        private static Solid? TryIntersect(Solid left, Solid right)
        {
            try
            {
                Solid intersection = BooleanOperationsUtils.ExecuteBooleanOperation(left, right, BooleanOperationsType.Intersect);
                return IsValidSolid(intersection) ? intersection : null;
            }
            catch
            {
                return null;
            }
        }

        private static bool IsValidSolid(Solid? solid)
        {
            return solid is not null
                && solid.Volume > CreateTilesConstants.SolidTolerance
                && solid.Faces.Size > 0;
        }

        private static Solid? CreateTileBoxSolid(
            XYZ origin,
            XYZ vectorX,
            XYZ vectorY,
            XYZ vectorZ,
            double width,
            double height,
            double thickness,
            ElementId materialId)
        {
            try
            {
                XYZ halfX = NormalizeOrBasis(vectorX, XYZ.BasisX) * width / 2.0;
                XYZ halfY = NormalizeOrBasis(vectorY, XYZ.BasisY) * height / 2.0;
                XYZ normal = NormalizeOrBasis(vectorZ, XYZ.BasisZ);
                XYZ baseOrigin = origin - normal * thickness / 2.0;

                CurveLoop loop = new();
                XYZ p0 = baseOrigin - halfX - halfY;
                XYZ p1 = baseOrigin + halfX - halfY;
                XYZ p2 = baseOrigin + halfX + halfY;
                XYZ p3 = baseOrigin - halfX + halfY;
                loop.Append(Line.CreateBound(p0, p1));
                loop.Append(Line.CreateBound(p1, p2));
                loop.Append(Line.CreateBound(p2, p3));
                loop.Append(Line.CreateBound(p3, p0));

                SolidOptions options = new(materialId, ElementId.InvalidElementId);
                return GeometryCreationUtilities.CreateExtrusionGeometry([loop], normal, thickness, options);
            }
            catch
            {
                return null;
            }
        }

        private static ProjectionBounds GetProjectionBounds(Solid solid, XYZ origin, XYZ vectorX, XYZ vectorY)
        {
            List<XYZ> points = GetSolidVertices(solid);
            if (points.Count == 0)
            {
                BoundingBoxXYZ box = solid.GetBoundingBox();
                points.Add(box.Min);
                points.Add(box.Max);
            }

            double minX = double.MaxValue;
            double maxX = double.MinValue;
            double minY = double.MaxValue;
            double maxY = double.MinValue;

            foreach (XYZ point in points)
            {
                XYZ delta = point - origin;
                double x = delta.DotProduct(vectorX);
                double y = delta.DotProduct(vectorY);
                minX = Math.Min(minX, x);
                maxX = Math.Max(maxX, x);
                minY = Math.Min(minY, y);
                maxY = Math.Max(maxY, y);
            }

            return new ProjectionBounds(minX, maxX, minY, maxY);
        }

        private static List<XYZ> GetSolidVertices(Solid solid)
        {
            List<XYZ> points = [];
            foreach (Face face in solid.Faces)
            {
                Mesh mesh = face.Triangulate();
                for (int i = 0; i < mesh.NumTriangles; i++)
                {
                    MeshTriangle triangle = mesh.get_Triangle(i);
                    points.Add(triangle.get_Vertex(0));
                    points.Add(triangle.get_Vertex(1));
                    points.Add(triangle.get_Vertex(2));
                }
            }

            return points;
        }

        private static PlanarFace? GetBestHorizontalFace(Element element, XYZ preferredNormal)
        {
            Solid? solid = GetElementSolid(element);
            if (solid is null)
            {
                return null;
            }

            return GetBestHorizontalFace(solid, preferredNormal);
        }

        private static PlanarFace? GetBestHorizontalFace(Solid solid, XYZ preferredNormal)
        {
            return solid.Faces
                .OfType<PlanarFace>()
                .Where(x => x.FaceNormal.DotProduct(preferredNormal) > 0.8)
                .OrderByDescending(x => x.Area)
                .FirstOrDefault();
        }

        private static PlanarFace? GetPlanarFaceWithNormal(Solid solid, XYZ normal)
        {
            return solid.Faces
                .OfType<PlanarFace>()
                .Where(x => x.FaceNormal.Normalize().DotProduct(normal.Normalize()) > 0.98)
                .OrderByDescending(x => x.Area)
                .FirstOrDefault();
        }

        private static PlanarFace? GetLargestPlanarFace(Solid solid)
        {
            return solid.Faces
                .OfType<PlanarFace>()
                .OrderByDescending(x => x.Area)
                .FirstOrDefault();
        }

        private static XYZ GetFaceCentroid(PlanarFace face)
        {
            List<XYZ> points = [];
            foreach (CurveLoop loop in face.GetEdgesAsCurveLoops())
            {
                foreach (Curve curve in loop)
                {
                    points.Add(curve.GetEndPoint(0));
                }

                break;
            }

            if (points.Count == 0)
            {
                return face.Origin;
            }

            double x = points.Average(p => p.X);
            double y = points.Average(p => p.Y);
            double z = points.Average(p => p.Z);
            return new XYZ(x, y, z);
        }

        private static XYZ GetReferenceDirection(PlanarFace face, XYZ fallback)
        {
            Curve? curve = face.GetEdgesAsCurveLoops()
                .SelectMany(x => x)
                .OrderByDescending(x => x.Length)
                .FirstOrDefault();

            return curve is null
                ? fallback
                : NormalizeOrBasis(curve.GetEndPoint(1) - curve.GetEndPoint(0), fallback);
        }

        private static string GetTileDimensionText(PlanarFace face)
        {
            try
            {
                CurveLoop loop = face.GetEdgesAsCurveLoops().First();
                return string.Join("x", loop.Select(x => Math.Round(x.Length * CreateTilesConstants.FeetToMillimeters, 0).ToString("F0")));
            }
            catch
            {
                return string.Empty;
            }
        }

        private static ElementId GetMaterialId(FamilyInstance familyInstance)
        {
            try
            {
                Parameter? parameter = familyInstance.Symbol.LookupParameter(CreateTilesConstants.TypeMaterial);
                return parameter?.AsElementId() ?? ElementId.InvalidElementId;
            }
            catch
            {
                return ElementId.InvalidElementId;
            }
        }

        private static Room? GetRoom(FamilyInstance familyInstance)
        {
            try
            {
                Phase? phase = familyInstance.CreatedPhaseId != ElementId.InvalidElementId
                    ? familyInstance.Document.GetElement(familyInstance.CreatedPhaseId) as Phase
                    : new FilteredElementCollector(familyInstance.Document)
                        .OfClass(typeof(Phase))
                        .Cast<Phase>()
                        .LastOrDefault();

                return phase is null ? null : familyInstance.get_Room(phase);
            }
            catch
            {
                return null;
            }
        }

        private static Level? GetLevel(Element element)
        {
            if (element.LevelId != ElementId.InvalidElementId)
            {
                return element.Document.GetElement(element.LevelId) as Level;
            }

            BuiltInParameter[] parameters =
            [
                BuiltInParameter.ROOM_LEVEL_ID,
                BuiltInParameter.SCHEDULE_LEVEL_PARAM,
                BuiltInParameter.INSTANCE_REFERENCE_LEVEL_PARAM
            ];

            foreach (BuiltInParameter builtInParameter in parameters)
            {
                Parameter? parameter = element.get_Parameter(builtInParameter);
                if (parameter is null || parameter.StorageType != StorageType.ElementId)
                {
                    continue;
                }

                Level? level = element.Document.GetElement(parameter.AsElementId()) as Level;
                if (level is not null)
                {
                    return level;
                }
            }

            return null;
        }

        private static XYZ NormalizeOrBasis(XYZ value, XYZ fallback)
        {
            try
            {
                return value.GetLength() <= CreateTilesConstants.SolidTolerance
                    ? fallback
                    : value.Normalize();
            }
            catch
            {
                return fallback;
            }
        }

        private static string? FindSampleTilePath(string revitVersion)
        {
            string[] candidatePaths =
            [
                Path.Combine(FolderConstants.UserAddinVersionContentFolderPath(revitVersion), CreateTilesConstants.ToolName, "Tile_Sample.rfa"),
                Path.Combine(FolderConstants.UserAddinVersionContentFolderPath(revitVersion), "Tile_Sample.rfa"),
                Path.Combine(FolderConstants.AddinVersionFolderPath(revitVersion), FolderConstants.AddinFolderName, "Content", CreateTilesConstants.ToolName, "Tile_Sample.rfa"),
                Path.Combine(FolderConstants.AddinVersionFolderPath(revitVersion), FolderConstants.AddinFolderName, "Content", "Tile_Sample.rfa")
            ];

            return candidatePaths.FirstOrDefault(File.Exists);
        }

        private sealed class PositioningTileSelectionFilter : ISelectionFilter
        {
            private readonly HashSet<long> _excludedIds;

            public PositioningTileSelectionFilter(HashSet<long> excludedIds)
            {
                _excludedIds = excludedIds;
            }

            public bool AllowElement(Element elem)
            {
                return elem is FamilyInstance familyInstance
                    && !_excludedIds.Contains(elem.Id.ToLong())
                    && IsValidPositioningTile(familyInstance);
            }

            public bool AllowReference(Reference reference, XYZ position)
            {
                return false;
            }
        }

        private sealed class RoomFloorSelectionFilter : ISelectionFilter
        {
            private readonly HashSet<long> _excludedIds;

            public RoomFloorSelectionFilter(HashSet<long> excludedIds)
            {
                _excludedIds = excludedIds;
            }

            public bool AllowElement(Element elem)
            {
                return !_excludedIds.Contains(elem.Id.ToLong()) && elem is Floor or Room;
            }

            public bool AllowReference(Reference reference, XYZ position)
            {
                return false;
            }
        }

        private sealed class TileFamilyLoadOptions : IFamilyLoadOptions
        {
            public bool OnFamilyFound(bool familyInUse, out bool overwriteParameterValues)
            {
                overwriteParameterValues = true;
                return true;
            }

            public bool OnSharedFamilyFound(Family sharedFamily, bool familyInUse, out FamilySource source, out bool overwriteParameterValues)
            {
                overwriteParameterValues = true;
                source = FamilySource.Family;
                return true;
            }
        }

        private sealed class CreateTilesStorage
        {
            private readonly Schema _schema;

            public CreateTilesStorage()
            {
                _schema = Schema.Lookup(CreateTilesConstants.SchemaGuid) ?? CreateSchema();
            }

            public void SetEntity(DirectShape directShape, TileInstanceData tileData, GeneratedTileData tile)
            {
                Entity entity = new(_schema);
                entity.Set(_schema.GetField("LUV_Tile_Area"), tile.Area, UnitTypeId.SquareFeet);
                entity.Set(_schema.GetField("LUV_Tile_Dimension"), tile.Dimension);
                entity.Set(_schema.GetField("LUV_Tile_HostId"), tileData.HostId);
                entity.Set(_schema.GetField("LUV_Tile_HostTypeId"), tileData.TypeId);
                entity.Set(_schema.GetField("LUV_Tile_HostName"), tileData.HostName);
                entity.Set(_schema.GetField("LUV_Tile_IsFull"), tile.IsFull);
                entity.Set(_schema.GetField("LUV_Tile_RoomId"), tileData.RoomId);
                entity.Set(_schema.GetField("LUV_Tile_RoomName"), tileData.RoomName);
                directShape.SetEntity(entity);
            }

            private static Schema CreateSchema()
            {
                SchemaBuilder schemaBuilder = new(CreateTilesConstants.SchemaGuid);
                schemaBuilder.SetReadAccessLevel(AccessLevel.Public);
                schemaBuilder.SetWriteAccessLevel(AccessLevel.Public);
                schemaBuilder.SetVendorId(CreateTilesConstants.VendorId);
                schemaBuilder.SetSchemaName(CreateTilesConstants.SchemaName);

                FieldBuilder area = schemaBuilder.AddSimpleField("LUV_Tile_Area", typeof(double));
                area.SetSpec(SpecTypeId.Area);
                area.SetDocumentation("Store tile area.");

                FieldBuilder dimension = schemaBuilder.AddSimpleField("LUV_Tile_Dimension", typeof(string));
                dimension.SetDocumentation("Store tile dimension.");

                FieldBuilder hostId = schemaBuilder.AddSimpleField("LUV_Tile_HostId", typeof(ElementId));
                hostId.SetDocumentation("Store tile host id.");

                FieldBuilder hostTypeId = schemaBuilder.AddSimpleField("LUV_Tile_HostTypeId", typeof(ElementId));
                hostTypeId.SetDocumentation("Store positioning tile type id.");

                FieldBuilder hostName = schemaBuilder.AddSimpleField("LUV_Tile_HostName", typeof(string));
                hostName.SetDocumentation("Store tile host name.");

                FieldBuilder isFull = schemaBuilder.AddSimpleField("LUV_Tile_IsFull", typeof(bool));
                isFull.SetDocumentation("Indicate this tile is full.");

                FieldBuilder roomId = schemaBuilder.AddSimpleField("LUV_Tile_RoomId", typeof(ElementId));
                roomId.SetDocumentation("Store room id.");

                FieldBuilder roomName = schemaBuilder.AddSimpleField("LUV_Tile_RoomName", typeof(string));
                roomName.SetDocumentation("Store room name.");

                return schemaBuilder.Finish();
            }
        }

        private sealed record ProjectionBounds(double MinX, double MaxX, double MinY, double MaxY);

        private sealed class TileInstanceData
        {
            public ElementId ElementId { get; init; } = ElementId.InvalidElementId;
            public ElementId TypeId { get; init; } = ElementId.InvalidElementId;
            public string Name { get; init; } = string.Empty;
            public ElementId HostId { get; init; } = ElementId.InvalidElementId;
            public string HostName { get; init; } = string.Empty;
            public ElementId RoomId { get; init; } = ElementId.InvalidElementId;
            public string RoomName { get; init; } = string.Empty;
            public ElementId MaterialId { get; init; } = ElementId.InvalidElementId;
            public XYZ Origin { get; init; } = XYZ.Zero;
            public XYZ VectorX { get; init; } = XYZ.BasisX;
            public XYZ VectorY { get; init; } = XYZ.BasisY;
            public XYZ VectorZ { get; init; } = XYZ.BasisZ;
            public double Width { get; init; }
            public double Height { get; init; }
            public double Thickness { get; init; }
            public double JointWidth { get; init; }
            public double Area => Width * Height;
            public Solid Solid { get; init; } = null!;
            public Solid HostSolid { get; init; } = null!;
        }

        private sealed class GeneratedTileData
        {
            public Solid Solid { get; init; } = null!;
            public double Area { get; init; }
            public string Dimension { get; init; } = string.Empty;
            public bool IsFull { get; init; }
        }
    }
}
