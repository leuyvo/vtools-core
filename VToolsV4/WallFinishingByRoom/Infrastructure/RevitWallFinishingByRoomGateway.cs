// Project: vtools-core
// Component: Wall Finishing By Room
// Purpose: Creates finish walls from Revit room boundaries and transfers configured parameter values.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Architecture;
using Autodesk.Revit.UI.Selection;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Threading;
using VToolsV4.Core;
using VToolsV4.Core._Class;
using VToolsV4.Core.ViewModels;
using VToolsV4.Core.Views;
using VToolsV4.WallFinishingByRoom.Models;
using VToolsV4.WallFinishingByRoom.Ports;
using Document = Autodesk.Revit.DB.Document;
using Parameter = Autodesk.Revit.DB.Parameter;
using WpfApplication = System.Windows.Application;
using static VToolsV4.Core.LocalizationManager;

namespace VToolsV4.WallFinishingByRoom.Infrastructure
{
    public sealed class RevitWallFinishingByRoomGateway : IWallFinishingByRoomGateway
    {
        private readonly IRevitContext _context;

        public RevitWallFinishingByRoomGateway(IRevitContext context)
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

        public Task<ExecutorResult<WallFinishingStartupData>> LoadStartupDataAsync()
        {
            return _context.Executor.RunAsync(app =>
            {
                try
                {
                    Document? doc = app.ActiveUIDocument?.Document;
                    if (doc is null)
                    {
                        return ExecutorResult<WallFinishingStartupData>.Failure(Translate("Common_NoActiveDocument"));
                    }

                    IReadOnlyList<WallFinishingWallTypeItem> wallTypes = new FilteredElementCollector(doc)
                        .WhereElementIsElementType()
                        .OfClass(typeof(WallType))
                        .Cast<WallType>()
                        .Where(x => x.Kind == WallKind.Basic)
                        .OrderBy(x => x.Name)
                        .Select(x => new WallFinishingWallTypeItem(x.Id.ToLong(), x.Name, x.Width))
                        .ToList();

                    Room? sampleRoom = new FilteredElementCollector(doc)
                        .WhereElementIsNotElementType()
                        .OfClass(typeof(SpatialElement))
                        .OfType<Room>()
                        .FirstOrDefault(x => x.Location is not null && x.Area > WallFinishingConstants.GeometryTolerance);

                    Wall? sampleWall = new FilteredElementCollector(doc)
                        .WhereElementIsNotElementType()
                        .OfClass(typeof(Wall))
                        .OfType<Wall>()
                        .FirstOrDefault();

                    WallFinishingStartupData data = new(
                        wallTypes,
                        sampleRoom is null ? [] : GetParameterItems(sampleRoom, writableOnly: true),
                        sampleWall is null ? [] : GetParameterItems(sampleWall, writableOnly: true)
                    );

                    return ExecutorResult<WallFinishingStartupData>.Success(data);
                }
                catch (Exception ex)
                {
                    return ExecutorResult<WallFinishingStartupData>.Failure(ex);
                }
            });
        }

        public Task<ExecutorResult<IReadOnlyList<WallFinishingRoomItem>>> PickRoomsAsync(IReadOnlyCollection<long> existingRoomIds)
        {
            return _context.Executor.RunAsync(app =>
            {
                try
                {
                    Document? doc = app.ActiveUIDocument?.Document;
                    if (doc is null || app.ActiveUIDocument is null)
                    {
                        return ExecutorResult<IReadOnlyList<WallFinishingRoomItem>>.Failure(Translate("Common_NoActiveDocument"));
                    }

                    RoomSelectionFilter filter = new(existingRoomIds);
                    IList<Reference> pickedReferences = app.ActiveUIDocument.Selection.PickObjects(
                        ObjectType.Element,
                        filter,
                        Translate("WallFinishing_PickPrompt")
                    );

                    IReadOnlyList<long> roomIds = pickedReferences
                        .Select(x => x.ElementId.ToLong())
                        .Distinct()
                        .ToList();

                    return ExecutorResult<IReadOnlyList<WallFinishingRoomItem>>.Success(BuildRoomItems(doc, roomIds, existingRoomIds));
                }
                catch (Autodesk.Revit.Exceptions.OperationCanceledException)
                {
                    return ExecutorResult<IReadOnlyList<WallFinishingRoomItem>>.Success([]);
                }
                catch (Exception ex)
                {
                    return ExecutorResult<IReadOnlyList<WallFinishingRoomItem>>.Failure(ex);
                }
            });
        }

        public Task<ExecutorResult<IReadOnlyList<WallFinishingRoomItem>>> GetSelectedRoomsAsync(IReadOnlyCollection<long> existingRoomIds)
        {
            return _context.Executor.RunAsync(app =>
            {
                try
                {
                    Document? doc = app.ActiveUIDocument?.Document;
                    if (doc is null || app.ActiveUIDocument is null)
                    {
                        return ExecutorResult<IReadOnlyList<WallFinishingRoomItem>>.Failure(Translate("Common_NoActiveDocument"));
                    }

                    IReadOnlyList<long> roomIds = app.ActiveUIDocument.Selection.GetElementIds()
                        .Select(x => x.ToLong())
                        .ToList();

                    return ExecutorResult<IReadOnlyList<WallFinishingRoomItem>>.Success(BuildRoomItems(doc, roomIds, existingRoomIds));
                }
                catch (Exception ex)
                {
                    return ExecutorResult<IReadOnlyList<WallFinishingRoomItem>>.Failure(ex);
                }
            });
        }

        public Task<ExecutorResult<WallFinishingRunResult>> RunAsync(
            IReadOnlyList<WallFinishingRoomItem> rooms,
            WallFinishingSettings settings)
        {
            Guard.ThrowIfNull(settings);

            return _context.Executor.RunAsync(app =>
            {
                ProgressViewModel? progressViewModel = null;
                ProgressView? progressView = null;

                try
                {
                    Document? doc = app.ActiveUIDocument?.Document;
                    if (doc is null)
                    {
                        return ExecutorResult<WallFinishingRunResult>.Failure(Translate("Common_NoActiveDocument"));
                    }

                    if (rooms.Count == 0)
                    {
                        return ExecutorResult<WallFinishingRunResult>.Failure(Translate("WallFinishing_NoInputRooms"));
                    }

                    WallType? architecturalWallType = doc.GetElement(RevitElementId.Create(settings.ArchitecturalWallTypeId)) as WallType;
                    WallType? structuralWallType = doc.GetElement(RevitElementId.Create(settings.StructuralWallTypeId)) as WallType;
                    if (architecturalWallType is null || structuralWallType is null)
                    {
                        return ExecutorResult<WallFinishingRunResult>.Failure(Translate("WallFinishing_SelectTypes"));
                    }

                    progressViewModel = new ProgressViewModel
                    {
                        Title = Translate("WallFinishing_RunningTitle"),
                        Message = Translate("WallFinishing_Creating"),
                        CanCancel = true,
                        IsIndeterminate = false
                    };
                    progressView = new ProgressView(progressViewModel);
                    progressView.Show();

                    WallFinishingRunResult result = new();
                    List<WallFinishingReportItem> reports = [];
                    List<WallFinishingRoomItem> refreshedRooms = [];
                    WallFinishingFailurePreprocessor warningPreprocessor = new();

                    using TransactionGroup transactionGroup = new(doc, Translate("WallFinishing_RunningTitle"));
                    transactionGroup.Start();

                    for (int roomIndex = 0; roomIndex < rooms.Count; roomIndex++)
                    {
                        if (progressViewModel.IsCancelled)
                        {
                            transactionGroup.RollBack();
                            result.ProcessedRooms = 0;
                            result.CreatedWalls = 0;
                            result.RefreshedRooms = BuildRoomItems(doc, rooms.Select(x => x.ElementId), []);
                            result.Reports = reports;
                            result.StatusMessage = Translate("WallFinishing_Canceled");
                            return ExecutorResult<WallFinishingRunResult>.Success(result);
                        }

                        WallFinishingRoomItem roomItem = rooms[roomIndex];
                        UpdateProgress(progressViewModel, rooms.Count, roomIndex, result.CreatedWalls, Translate("WallFinishing_Processing", roomItem.ElementId));

                        Room? room = doc.GetElement(roomItem.UniqueId) as Room
                            ?? doc.GetElement(RevitElementId.Create(roomItem.ElementId)) as Room;
                        if (room is null)
                        {
                            reports.Add(Fail(1, roomItem.ElementId, "Rooms", Translate("WallFinishing_RoomMissing")));
                            continue;
                        }

                        RoomWorkItem workItem = BuildRoomWorkItem(doc, room);
                        if (workItem.ValidWallCount == 0)
                        {
                            reports.Add(Fail(2, room.Id.ToLong(), CategoryName(room), workItem.Message));
                            refreshedRooms.Add(CreateRoomItem(room, workItem, createdWallCount: 0, isProcessed: true));
                            result.ProcessedRooms++;
                            continue;
                        }

                        int createdForRoom = 0;
                        using (Transaction transaction = new(doc, Translate("Undo_WallFinishingCreate")))
                        {
                            transaction.Start();
                            FailureHandlingOptions options = transaction.GetFailureHandlingOptions();
                            transaction.SetFailureHandlingOptions(options.SetFailuresPreprocessor(warningPreprocessor));

                            foreach (List<CreatingWallWorkItem> creatingWalls in workItem.CreatingWalls)
                            {
                                createdForRoom += CreateWallsForBoundaryLoop(
                                    doc,
                                    room,
                                    creatingWalls,
                                    settings,
                                    architecturalWallType,
                                    structuralWallType,
                                    reports
                                );
                                UpdateProgress(progressViewModel, rooms.Count, roomIndex + 1, result.CreatedWalls + createdForRoom, Translate("WallFinishing_CreatedForRoom", createdForRoom, room.Id.ToLong()));
                            }

                            transaction.Commit();
                        }

                        if (settings.JoinToHost && createdForRoom > 0)
                        {
                            using Transaction joinTransaction = new(doc, Translate("Undo_WallFinishingJoin"));
                            joinTransaction.Start();
                            FailureHandlingOptions options = joinTransaction.GetFailureHandlingOptions();
                            joinTransaction.SetFailureHandlingOptions(options.SetFailuresPreprocessor(warningPreprocessor));

                            foreach (List<CreatingWallWorkItem> creatingWalls in workItem.CreatingWalls)
                            {
                                foreach (CreatingWallWorkItem creatingWall in creatingWalls)
                                {
                                    JoinCreatedWallToHosts(doc, creatingWall, reports);
                                }
                            }

                            joinTransaction.Commit();
                        }

                        result.CreatedWalls += createdForRoom;
                        result.ProcessedRooms++;
                        refreshedRooms.Add(CreateRoomItem(room, workItem, createdForRoom, isProcessed: true));
                    }

                    transactionGroup.Assimilate();

                    reports.AddRange(warningPreprocessor.Reports);
                    result.RefreshedRooms = refreshedRooms.Count == 0
                        ? BuildRoomItems(doc, rooms.Select(x => x.ElementId), [])
                        : refreshedRooms;
                    result.Reports = reports;
                    result.StatusMessage = Translate("WallFinishing_Summary", result.ProcessedRooms, result.CreatedWalls, reports.Count);
                    UpdateProgress(progressViewModel, rooms.Count, rooms.Count, result.CreatedWalls, Translate("Common_Completed"));

                    return ExecutorResult<WallFinishingRunResult>.Success(result);
                }
                catch (Exception ex)
                {
                    return ExecutorResult<WallFinishingRunResult>.Failure(ex);
                }
                finally
                {
                    progressView?.Close();
                }
            });
        }

        public Task ShowElementsAsync(IReadOnlyCollection<long> elementIds)
        {
            return _context.Executor.RunAsync(app =>
            {
                if (app.ActiveUIDocument is null || elementIds.Count == 0)
                {
                    return;
                }

                List<ElementId> ids = elementIds
                    .Where(x => x > 0)
                    .Distinct()
                    .Select(x => RevitElementId.Create(x))
                    .ToList();

                if (ids.Count == 0)
                {
                    return;
                }

                app.ActiveUIDocument.Selection.SetElementIds(ids);
                app.ActiveUIDocument.ShowElements(ids);
            });
        }

        private static IReadOnlyList<WallFinishingRoomItem> BuildRoomItems(
            Document doc,
            IEnumerable<long> roomIds,
            IReadOnlyCollection<long> existingRoomIds)
        {
            HashSet<long> existing = [.. existingRoomIds];
            List<WallFinishingRoomItem> items = [];

            foreach (long roomId in roomIds)
            {
                if (!existing.Add(roomId))
                {
                    continue;
                }

                if (doc.GetElement(RevitElementId.Create(roomId)) is Room { Location: not null } room)
                {
                    RoomWorkItem workItem = BuildRoomWorkItem(doc, room);
                    items.Add(CreateRoomItem(room, workItem, createdWallCount: 0, isProcessed: false));
                }
            }

            return items;
        }

        private static WallFinishingRoomItem CreateRoomItem(
            Room room,
            RoomWorkItem workItem,
            int createdWallCount,
            bool isProcessed)
        {
            string levelName = room.Level?.Name ?? string.Empty;
            string status = workItem.ValidWallCount == 0
                ? workItem.Message
                : workItem.IssueCount > 0
                    ? Translate("WallFinishing_ValidSegments", workItem.ValidWallCount, workItem.IssueCount)
                    : Translate("Common_Ready");

            if (isProcessed)
            {
                status = Translate("WallFinishing_WallsCreated", createdWallCount);
                if (createdWallCount < workItem.ValidWallCount)
                {
                    status += Translate("WallFinishing_ExpectedWalls", workItem.ValidWallCount);
                }
            }

            return new WallFinishingRoomItem(
                room.Id.ToLong(),
                room.UniqueId,
                room.Name ?? string.Empty,
                room.Number ?? string.Empty,
                levelName,
                Math.Round(room.Area * WallFinishingConstants.SquareFeetToSquareMeters, 2),
                workItem.ValidWallCount,
                workItem.TotalWallCount,
                workItem.IssueCount,
                status,
                createdWallCount,
                isProcessed
            );
        }

        private static RoomWorkItem BuildRoomWorkItem(Document doc, Room room)
        {
            RoomWorkItem workItem = new(room);
            if (room.Area <= WallFinishingConstants.GeometryTolerance)
            {
                workItem.Message = Translate("WallFinishing_NoBoundary");
                return workItem;
            }

            SpatialElementBoundaryOptions boundaryOptions = new()
            {
                SpatialElementBoundaryLocation = SpatialElementBoundaryLocation.Finish
            };

            IList<IList<BoundarySegment>>? boundaryLoops = room.GetBoundarySegments(boundaryOptions);
            if (boundaryLoops is null || boundaryLoops.Count == 0)
            {
                workItem.Message = Translate("WallFinishing_NoBoundary");
                return workItem;
            }

            foreach (IList<BoundarySegment> boundaryLoop in boundaryLoops)
            {
                if (boundaryLoop.Count == 0)
                {
                    continue;
                }

                List<CreatingWallWorkItem> rawItems = [];
                for (int i = 0; i < boundaryLoop.Count; i++)
                {
                    BoundarySegment boundarySegment = boundaryLoop[i];
                    Curve? curve = boundarySegment.GetCurve();
                    if (curve is null || curve.Length < WallFinishingConstants.MinimumBoundaryLengthFeet)
                    {
                        continue;
                    }

                    Element? host = ResolveBoundaryHost(doc, boundaryLoop, i);
                    CreatingWallWorkItem creatingWall = new()
                    {
                        Host = host,
                        LinkElementId = boundarySegment.LinkElementId,
                        LocationCurve = curve,
                        RoomHeight = GetRoomHeight(room)
                    };

                    if (host is null || !host.IsValidObject)
                    {
                        creatingWall.HasError = true;
                        creatingWall.Message = Translate("WallFinishing_NoHost");
                        rawItems.Add(creatingWall);
                        continue;
                    }

                    creatingWall.BoundaryKind = GetBoundaryKind(host, boundarySegment.LinkElementId);
                    if (creatingWall.BoundaryKind == WallFinishingBoundaryKind.Undefined)
                    {
                        creatingWall.HasError = true;
                        creatingWall.Message = Translate("WallFinishing_UnknownHostType");
                        rawItems.Add(creatingWall);
                        continue;
                    }

                    if (creatingWall.BoundaryKind == WallFinishingBoundaryKind.Separator)
                    {
                        creatingWall.HasError = true;
                        creatingWall.Message = Translate("WallFinishing_SkippedSeparator");
                        rawItems.Add(creatingWall);
                        continue;
                    }

                    creatingWall.HostHeight = GetHostHeight(host, boundarySegment.LinkElementId).Height;
                    if (host is Wall)
                    {
                        creatingWall.WillBeJoinedHostIds.Add(host.Id);
                    }

                    rawItems.Add(creatingWall);
                }

                if (rawItems.Count == 0)
                {
                    continue;
                }

                List<CreatingWallWorkItem> mergedItems = MergeCollinearSegments(rawItems);
                if (mergedItems.Count > 0)
                {
                    workItem.CreatingWalls.Add(mergedItems);
                }
            }

            workItem.RefreshCounts();
            if (workItem.TotalWallCount == 0)
            {
                workItem.Message = Translate("WallFinishing_NoSegment");
            }

            return workItem;
        }

        private static Element? ResolveBoundaryHost(Document doc, IList<BoundarySegment> boundaryLoop, int index)
        {
            BoundarySegment boundarySegment = boundaryLoop[index];
            ElementId hostId = boundarySegment.ElementId;
            if (hostId != ElementId.InvalidElementId)
            {
                return doc.GetElement(hostId);
            }

            int previousIndex = index == 0 ? boundaryLoop.Count - 1 : index - 1;
            int nextIndex = index == boundaryLoop.Count - 1 ? 0 : index + 1;
            ElementId previousId = boundaryLoop[previousIndex].ElementId;
            if (previousId != ElementId.InvalidElementId)
            {
                return doc.GetElement(previousId);
            }

            ElementId nextId = boundaryLoop[nextIndex].ElementId;
            return nextId == ElementId.InvalidElementId ? null : doc.GetElement(nextId);
        }

        private static List<CreatingWallWorkItem> MergeCollinearSegments(List<CreatingWallWorkItem> source)
        {
            List<CreatingWallWorkItem> result = [];

            for (int i = 0; i < source.Count; i++)
            {
                CreatingWallWorkItem current = source[i];
                int nextIndex = i + 1;
                CreatingWallWorkItem merged = MergeNext(current, source, nextIndex, out nextIndex);
                result.Add(merged);
                i = nextIndex - 1;
            }

            return result;
        }

        private static CreatingWallWorkItem MergeNext(
            CreatingWallWorkItem current,
            List<CreatingWallWorkItem> source,
            int index,
            out int nextIndex)
        {
            nextIndex = index;
            if (index >= source.Count || current.HasError)
            {
                return current;
            }

            CreatingWallWorkItem next = source[index];
            if (next.HasError
                || current.Host?.Category is null
                || next.Host?.Category is null
                || current.Host.Category.Id.ToLong() != next.Host.Category.Id.ToLong()
                || current.BoundaryKind != next.BoundaryKind
                || current.LocationCurve is not Line currentLine
                || next.LocationCurve is not Line nextLine)
            {
                return current;
            }

            if (!currentLine.Direction.IsAlmostEqualTo(nextLine.Direction)
                || !current.LocationCurve.GetEndPoint(1).IsAlmostEqualTo(next.LocationCurve.GetEndPoint(0)))
            {
                return current;
            }

            current.LocationCurve = Line.CreateBound(current.LocationCurve.GetEndPoint(0), next.LocationCurve.GetEndPoint(1));
            if (current.Host is Wall && next.Host is Wall)
            {
                current.WillBeJoinedHostIds.AddRange(next.WillBeJoinedHostIds);
            }

            nextIndex++;
            return MergeNext(current, source, nextIndex, out nextIndex);
        }

        private static int CreateWallsForBoundaryLoop(
            Document doc,
            Room room,
            List<CreatingWallWorkItem> creatingWalls,
            WallFinishingSettings settings,
            WallType architecturalWallType,
            WallType structuralWallType,
            List<WallFinishingReportItem> reports)
        {
            int createdCount = 0;
            bool willTrim = true;

            for (int i = 0; i < creatingWalls.Count; i++)
            {
                CreatingWallWorkItem creatingWall = creatingWalls[i];
                if (creatingWall.HasError || creatingWall.LocationCurve is null)
                {
                    if (creatingWall.HasError)
                    {
                        reports.Add(Fail(3, room.Id.ToLong(), CategoryName(room), creatingWall.Message));
                    }

                    continue;
                }

                WallType wallType = creatingWall.BoundaryKind == WallFinishingBoundaryKind.Structural
                    ? structuralWallType
                    : architecturalWallType;

                Curve? newCurve = OffsetCurveToWallCenterline(creatingWall.LocationCurve, wallType);
                if (newCurve is null)
                {
                    reports.Add(Fail(4, room.Id.ToLong(), CategoryName(room), Translate("WallFinishing_OffsetFailed")));
                    continue;
                }

                newCurve = settings.Disjoin
                    ? TrimDisjoinedCurve(newCurve, creatingWalls, i, architecturalWallType, structuralWallType, ref willTrim)
                    : TrimJoinedCurve(newCurve, creatingWalls, i, architecturalWallType, structuralWallType);

                if (newCurve is null || newCurve.Length < WallFinishingConstants.MinimumBoundaryLengthFeet)
                {
                    reports.Add(Fail(4, room.Id.ToLong(), CategoryName(room), Translate("WallFinishing_CurveTooShort")));
                    continue;
                }

                Wall? wall;
                try
                {
                    wall = Wall.Create(doc, newCurve, wallType.Id, room.LevelId, 10, 0, false, false);
                }
                catch (Exception ex)
                {
                    reports.Add(Fail(5, room.Id.ToLong(), CategoryName(room), Translate("WallFinishing_CreateFailed", ex.Message)));
                    continue;
                }

                creatingWall.CreatedWall = wall;
                createdCount++;

                SetJoinOption(wall, settings.Disjoin, reports, room);
                SetWallHeight(wall, creatingWall, settings, reports, room);
                SetWallLocationLine(wall, reports, room);
                SetRoomBounding(wall, settings.RoomBounding, reports, room);
                CopyParameterValues(room, wall, settings.ParameterPairs, reports);
            }

            return createdCount;
        }

        private static Curve? OffsetCurveToWallCenterline(Curve curve, WallType wallType)
        {
            try
            {
                XYZ direction = CurveDirection(curve);
                if (direction.IsZeroLength())
                {
                    return null;
                }

                XYZ orientation = -direction.CrossProduct(XYZ.BasisZ).Normalize();
                Transform transform = Transform.CreateTranslation(wallType.Width / 2 * orientation);
                return curve.CreateTransformed(transform);
            }
            catch
            {
                return null;
            }
        }

        private static Curve? TrimDisjoinedCurve(
            Curve curve,
            List<CreatingWallWorkItem> creatingWalls,
            int index,
            WallType architecturalWallType,
            WallType structuralWallType,
            ref bool willTrim)
        {
            int total = creatingWalls.Count;
            if (curve is not Line)
            {
                willTrim = true;
                return curve;
            }

            if (index > 0 && willTrim)
            {
                CreatingWallWorkItem start = creatingWalls[index - 1];
                CreatingWallWorkItem end = index == total - 1 ? creatingWalls[0] : creatingWalls[index + 1];
                Curve? trimmedCurve = TrimCurveEnds(curve, creatingWalls[index], start, end, architecturalWallType, structuralWallType);
                willTrim = false;
                return trimmedCurve;
            }

            willTrim = true;
            if (index == total - 1)
            {
                CreatingWallWorkItem end = creatingWalls[0];
                return TrimCurveEnd(curve, creatingWalls[index], end, architecturalWallType, structuralWallType);
            }

            return curve;
        }

        private static Curve? TrimJoinedCurve(
            Curve curve,
            List<CreatingWallWorkItem> creatingWalls,
            int index,
            WallType architecturalWallType,
            WallType structuralWallType)
        {
            if (curve is not Line)
            {
                return curve;
            }

            int total = creatingWalls.Count;
            CreatingWallWorkItem start = index == 0 ? creatingWalls[total - 1] : creatingWalls[index - 1];
            CreatingWallWorkItem end = index == total - 1 ? creatingWalls[0] : creatingWalls[index + 1];
            return TrimCurveEnds(curve, creatingWalls[index], start, end, architecturalWallType, structuralWallType);
        }

        private static Curve? TrimCurveEnds(
            Curve curve,
            CreatingWallWorkItem current,
            CreatingWallWorkItem start,
            CreatingWallWorkItem end,
            WallType architecturalWallType,
            WallType structuralWallType)
        {
            Curve? trimmed = TrimCurveStart(curve, current, start, architecturalWallType, structuralWallType);
            return trimmed is null
                ? null
                : TrimCurveEnd(trimmed, current, end, architecturalWallType, structuralWallType);
        }

        private static Curve? TrimCurveStart(
            Curve curve,
            CreatingWallWorkItem current,
            CreatingWallWorkItem start,
            WallType architecturalWallType,
            WallType structuralWallType)
        {
            if (current.LocationCurve is null || start.LocationCurve is null || start.HasError)
            {
                return curve;
            }

            XYZ direction = CurveDirection(current.LocationCurve).Normalize();
            XYZ startDirection = CurveDirection(start.LocationCurve).Normalize();
            if (startDirection.IsAlmostEqualTo(direction))
            {
                return curve;
            }

            double wallWidth = GetWallTypeWidth(start.BoundaryKind, architecturalWallType, structuralWallType);
            if (wallWidth <= WallFinishingConstants.GeometryTolerance)
            {
                return curve;
            }

            XYZ startPoint = curve.GetEndPoint(0).Add(wallWidth * direction);
            XYZ endPoint = curve.GetEndPoint(1);
            if (direction.CrossProduct(startDirection).IsAlmostEqualTo(XYZ.BasisZ))
            {
                startPoint = startPoint.Subtract(2 * wallWidth * direction);
            }

            return Line.CreateBound(startPoint, endPoint);
        }

        private static Curve? TrimCurveEnd(
            Curve curve,
            CreatingWallWorkItem current,
            CreatingWallWorkItem end,
            WallType architecturalWallType,
            WallType structuralWallType)
        {
            if (current.LocationCurve is null || end.LocationCurve is null || end.HasError)
            {
                return curve;
            }

            XYZ direction = CurveDirection(current.LocationCurve).Normalize();
            XYZ endDirection = CurveDirection(end.LocationCurve).Normalize();
            if (endDirection.IsAlmostEqualTo(direction))
            {
                return curve;
            }

            double wallWidth = GetWallTypeWidth(end.BoundaryKind, architecturalWallType, structuralWallType);
            if (wallWidth <= WallFinishingConstants.GeometryTolerance)
            {
                return curve;
            }

            XYZ startPoint = curve.GetEndPoint(0);
            XYZ endPoint = curve.GetEndPoint(1).Subtract(wallWidth * direction);
            if (direction.CrossProduct(endDirection).IsAlmostEqualTo(-XYZ.BasisZ))
            {
                endPoint = endPoint.Add(2 * wallWidth * direction);
            }

            return Line.CreateBound(startPoint, endPoint);
        }

        private static double GetWallTypeWidth(
            WallFinishingBoundaryKind kind,
            WallType architecturalWallType,
            WallType structuralWallType)
        {
            return kind == WallFinishingBoundaryKind.Structural
                ? structuralWallType.Width
                : architecturalWallType.Width;
        }

        private static void SetJoinOption(Wall wall, bool disjoin, List<WallFinishingReportItem> reports, Room room)
        {
            try
            {
                if (disjoin)
                {
                    WallUtils.DisallowWallJoinAtEnd(wall, 0);
                    WallUtils.DisallowWallJoinAtEnd(wall, 1);
                }
                else
                {
                    WallUtils.AllowWallJoinAtEnd(wall, 0);
                    WallUtils.AllowWallJoinAtEnd(wall, 1);
                }
            }
            catch (Exception ex)
            {
                reports.Add(Fail(6, room.Id.ToLong(), CategoryName(room), Translate("WallFinishing_UpdateJoinFailed", ex.Message)));
            }
        }

        private static void SetWallHeight(
            Wall wall,
            CreatingWallWorkItem creatingWall,
            WallFinishingSettings settings,
            List<WallFinishingReportItem> reports,
            Room room)
        {
            try
            {
                Parameter? heightParameter = wall.get_Parameter(BuiltInParameter.WALL_USER_HEIGHT_PARAM);
                if (heightParameter is null || heightParameter.IsReadOnly)
                {
                    reports.Add(Fail(7, wall.Id.ToLong(), CategoryName(wall), Translate("WallFinishing_SetHeightFailed")));
                    return;
                }

                if (settings.HeightMode == WallFinishingHeightMode.Host
                    && creatingWall.HostHeight > WallFinishingConstants.GeometryTolerance)
                {
                    heightParameter.Set(creatingWall.HostHeight);
                }
                else if (settings.HeightMode == WallFinishingHeightMode.Room
                    && creatingWall.RoomHeight > WallFinishingConstants.GeometryTolerance)
                {
                    heightParameter.Set(creatingWall.RoomHeight);
                }
                else if (settings.HeightMode == WallFinishingHeightMode.Custom)
                {
                    heightParameter.Set(UnitUtils.ConvertToInternalUnits(settings.CustomHeightMillimeters, UnitTypeId.Millimeters));
                }
            }
            catch (Exception ex)
            {
                reports.Add(Fail(7, room.Id.ToLong(), CategoryName(room), Translate("WallFinishing_SetHeightError", ex.Message)));
            }
        }

        private static void SetWallLocationLine(Wall wall, List<WallFinishingReportItem> reports, Room room)
        {
            try
            {
                wall.get_Parameter(BuiltInParameter.WALL_KEY_REF_PARAM)?.Set(3);
            }
            catch (Exception ex)
            {
                reports.Add(Fail(8, room.Id.ToLong(), CategoryName(room), Translate("WallFinishing_SetLocationFailed", ex.Message)));
            }
        }

        private static void SetRoomBounding(Wall wall, bool roomBounding, List<WallFinishingReportItem> reports, Room room)
        {
            try
            {
                wall.get_Parameter(BuiltInParameter.WALL_ATTR_ROOM_BOUNDING)?.Set(roomBounding ? 1 : 0);
            }
            catch (Exception ex)
            {
                reports.Add(Fail(9, room.Id.ToLong(), CategoryName(room), Translate("WallFinishing_SetRoomBoundingFailed", ex.Message)));
            }
        }

        private static void CopyParameterValues(
            Room room,
            Wall wall,
            IEnumerable<WallFinishingParameterPairSetting> parameterPairs,
            List<WallFinishingReportItem> reports)
        {
            foreach (WallFinishingParameterPairSetting pair in parameterPairs)
            {
                if (string.IsNullOrWhiteSpace(pair.RoomParameterName)
                    || string.IsNullOrWhiteSpace(pair.WallParameterName))
                {
                    continue;
                }

                try
                {
                    Parameter? source = FindParameter(room, pair.RoomParameterName);
                    Parameter? target = FindParameter(wall, pair.WallParameterName);
                    if (!CopyParameterValue(source, target))
                    {
                        reports.Add(Fail(10, wall.Id.ToLong(), CategoryName(wall), Translate("WallFinishing_CopyFailed", pair.RoomParameterName, pair.WallParameterName), [room.Id.ToLong()]));
                    }
                }
                catch (Exception ex)
                {
                    reports.Add(Fail(10, wall.Id.ToLong(), CategoryName(wall), Translate("WallFinishing_CopyError", ex.Message), [room.Id.ToLong()]));
                }
            }
        }

        private static void JoinCreatedWallToHosts(Document doc, CreatingWallWorkItem creatingWall, List<WallFinishingReportItem> reports)
        {
            if (creatingWall.CreatedWall is null || creatingWall.WillBeJoinedHostIds.Count == 0)
            {
                return;
            }

            foreach (ElementId hostId in creatingWall.WillBeJoinedHostIds.Distinct(new ElementIdValueComparer()))
            {
                Element? host = doc.GetElement(hostId);
                if (host is null)
                {
                    continue;
                }

                try
                {
                    if (!JoinGeometryUtils.AreElementsJoined(doc, host, creatingWall.CreatedWall))
                    {
                        JoinGeometryUtils.JoinGeometry(doc, host, creatingWall.CreatedWall);
                    }
                }
                catch (Exception ex)
                {
                    reports.Add(Fail(11, creatingWall.CreatedWall.Id.ToLong(), CategoryName(creatingWall.CreatedWall), Translate("WallFinishing_JoinFailed", host.Id.ToLong(), ex.Message), [host.Id.ToLong()]));
                }
            }
        }

        private static WallFinishingBoundaryKind GetBoundaryKind(Element host, ElementId linkedElementId)
        {
            if (host.Category is null)
            {
                return WallFinishingBoundaryKind.Undefined;
            }

            if (host is Wall wall)
            {
                return IsStructuralWall(wall)
                    ? WallFinishingBoundaryKind.Structural
                    : WallFinishingBoundaryKind.Architectural;
            }

            long categoryId = host.Category.Id.ToLong();
            if (categoryId == (long)BuiltInCategory.OST_Columns)
            {
                return WallFinishingBoundaryKind.Architectural;
            }

            if (categoryId == (long)BuiltInCategory.OST_StructuralColumns)
            {
                return WallFinishingBoundaryKind.Structural;
            }

            if (categoryId == (long)BuiltInCategory.OST_RoomSeparationLines)
            {
                return WallFinishingBoundaryKind.Separator;
            }

            if (categoryId == (long)BuiltInCategory.OST_RvtLinks
                && host is RevitLinkInstance linkInstance
                && linkedElementId != ElementId.InvalidElementId)
            {
                Document? linkedDocument = linkInstance.GetLinkDocument();
                Element? linkedElement = linkedDocument?.GetElement(linkedElementId);
                return linkedElement is null
                    ? WallFinishingBoundaryKind.Undefined
                    : GetBoundaryKind(linkedElement, ElementId.InvalidElementId);
            }

            return WallFinishingBoundaryKind.Undefined;
        }

        private static ElementHeightResult GetHostHeight(Element host, ElementId linkedElementId)
        {
            if (host is Wall wall)
            {
                return new ElementHeightResult(wall.get_Parameter(BuiltInParameter.WALL_USER_HEIGHT_PARAM)?.AsDouble() ?? -1);
            }

            if (host.Category is null)
            {
                return new ElementHeightResult(-1, Translate("WallFinishing_NoHostCategory"));
            }

            long categoryId = host.Category.Id.ToLong();
            if (categoryId == (long)BuiltInCategory.OST_Columns)
            {
                return GetColumnHeight(
                    host,
                    BuiltInParameter.FAMILY_BASE_LEVEL_PARAM,
                    BuiltInParameter.SCHEDULE_TOP_LEVEL_PARAM,
                    BuiltInParameter.SCHEDULE_BASE_LEVEL_OFFSET_PARAM,
                    BuiltInParameter.SCHEDULE_TOP_LEVEL_OFFSET_PARAM,
                    Translate("WallFinishing_ArchitecturalColumn")
                );
            }

            if (categoryId == (long)BuiltInCategory.OST_StructuralColumns)
            {
                return GetColumnHeight(
                    host,
                    BuiltInParameter.SCHEDULE_BASE_LEVEL_PARAM,
                    BuiltInParameter.SCHEDULE_TOP_LEVEL_PARAM,
                    BuiltInParameter.SCHEDULE_BASE_LEVEL_OFFSET_PARAM,
                    BuiltInParameter.SCHEDULE_TOP_LEVEL_OFFSET_PARAM,
                    Translate("WallFinishing_StructuralColumn")
                );
            }

            if (categoryId == (long)BuiltInCategory.OST_RvtLinks
                && host is RevitLinkInstance linkInstance
                && linkedElementId != ElementId.InvalidElementId)
            {
                Document? linkedDocument = linkInstance.GetLinkDocument();
                Element? linkedElement = linkedDocument?.GetElement(linkedElementId);
                return linkedElement is null
                    ? new ElementHeightResult(-1, Translate("WallFinishing_NoLinkedHost"))
                    : GetHostHeight(linkedElement, ElementId.InvalidElementId);
            }

            return new ElementHeightResult(GetBoundingBoxHeight(host));
        }

        private static ElementHeightResult GetColumnHeight(
            Element column,
            BuiltInParameter baseLevelParameter,
            BuiltInParameter topLevelParameter,
            BuiltInParameter baseOffsetParameter,
            BuiltInParameter topOffsetParameter,
            string label)
        {
            try
            {
                Document doc = column.Document;
                Level? baseLevel = doc.GetElement(column.get_Parameter(baseLevelParameter)?.AsElementId()) as Level;
                Level? topLevel = doc.GetElement(column.get_Parameter(topLevelParameter)?.AsElementId()) as Level;
                if (baseLevel is null || topLevel is null)
                {
                    return new ElementHeightResult(GetBoundingBoxHeight(column));
                }

                double baseOffset = column.get_Parameter(baseOffsetParameter)?.AsDouble() ?? 0;
                double topOffset = column.get_Parameter(topOffsetParameter)?.AsDouble() ?? 0;
                return new ElementHeightResult(topLevel.Elevation + topOffset - (baseLevel.Elevation + baseOffset));
            }
            catch
            {
                return new ElementHeightResult(-1, Translate("WallFinishing_NoHostHeight", label));
            }
        }

        private static double GetRoomHeight(Room room)
        {
            try
            {
                return room.get_Parameter(BuiltInParameter.ROOM_HEIGHT)?.AsDouble() ?? -1;
            }
            catch
            {
                return -1;
            }
        }

        private static double GetBoundingBoxHeight(Element element)
        {
            try
            {
                BoundingBoxXYZ? box = element.get_BoundingBox(null);
                return box is null ? -1 : box.Max.Z - box.Min.Z;
            }
            catch
            {
                return -1;
            }
        }

        private static bool IsStructuralWall(Wall wall)
        {
            return wall.get_Parameter(BuiltInParameter.WALL_STRUCTURAL_SIGNIFICANT)?.AsInteger() != 0;
        }

        private static IReadOnlyList<WallFinishingParameterItem> GetParameterItems(Element element, bool writableOnly)
        {
            HashSet<string> names = [];
            List<WallFinishingParameterItem> items = [];

            foreach (Parameter parameter in element.GetOrderedParameters())
            {
                string name = parameter.Definition?.Name ?? string.Empty;
                if (string.IsNullOrWhiteSpace(name) || !names.Add(name))
                {
                    continue;
                }

                if (writableOnly && parameter.IsReadOnly)
                {
                    continue;
                }

                if (parameter.StorageType == StorageType.None)
                {
                    continue;
                }

                string unitTypeId = string.Empty;
                if (parameter.StorageType == StorageType.Double)
                {
                    try
                    {
                        unitTypeId = parameter.GetUnitTypeId().TypeId;
                    }
                    catch
                    {
                        unitTypeId = string.Empty;
                    }
                }

                items.Add(new WallFinishingParameterItem(
                    parameter.Id.ToLong(),
                    name,
                    parameter.StorageType.ToString(),
                    unitTypeId,
                    parameter.IsReadOnly
                ));
            }

            return [.. items.OrderBy(x => x.Name)];
        }

        private static Parameter? FindParameter(Element element, string parameterName)
        {
            return element.GetOrderedParameters()
                .FirstOrDefault(x => string.Equals(x.Definition?.Name, parameterName, StringComparison.Ordinal));
        }

        private static bool CopyParameterValue(Parameter? source, Parameter? target)
        {
            if (source is null
                || target is null
                || target.IsReadOnly
                || source.StorageType != target.StorageType
                || source.StorageType == StorageType.None)
            {
                return false;
            }

            if (source.StorageType == StorageType.Double
                && source.GetUnitTypeId().TypeId != target.GetUnitTypeId().TypeId)
            {
                return false;
            }

            return source.StorageType switch
            {
                StorageType.Double => target.Set(source.AsDouble()),
                StorageType.ElementId => target.Set(source.AsElementId()),
                StorageType.Integer => target.Set(source.AsInteger()),
                StorageType.String => target.Set(source.AsString() ?? string.Empty),
                _ => false
            };
        }

        private static XYZ CurveDirection(Curve curve)
        {
            return curve.GetEndPoint(1) - curve.GetEndPoint(0);
        }

        private static void UpdateProgress(ProgressViewModel progress, int totalRooms, int processedRooms, int createdWalls, string status)
        {
            int value = totalRooms <= 0 ? 0 : MathCompat.Clamp(processedRooms * 100 / totalRooms, 0, 100);
#if REVIT_NETFRAMEWORK
            progress.Message = Translate("WallFinishing_Progress", processedRooms, totalRooms, createdWalls);
            progress.UpdateProgress(value, status);
#else
            WpfApplication.Current?.Dispatcher.Invoke(
                DispatcherPriority.Background,
                () =>
                {
                    progress.Message = Translate("WallFinishing_Progress", processedRooms, totalRooms, createdWalls);
                    progress.UpdateProgress(value, status);
                }
            );
#endif
        }

        private static string CategoryName(Element element)
        {
            return element.Category?.Name ?? "Element";
        }

        private static WallFinishingReportItem Fail(
            int code,
            long mainElementId,
            string category,
            string message,
            IReadOnlyList<long>? relatedIds = null)
        {
            return new WallFinishingReportItem(code, mainElementId, "Error", "Tool", category, message, relatedIds);
        }

        private sealed class RoomSelectionFilter : ISelectionFilter
        {
            private readonly HashSet<long> _excludedIds;

            public RoomSelectionFilter(IEnumerable<long> excludedIds)
            {
                _excludedIds = [.. excludedIds];
            }

            public bool AllowElement(Element elem)
            {
                return elem is Room room
                    && room.Location is not null
                    && !_excludedIds.Contains(elem.Id.ToLong());
            }

            public bool AllowReference(Reference reference, XYZ position)
            {
                return true;
            }
        }

        private sealed class RoomWorkItem
        {
            public RoomWorkItem(Room room)
            {
                Room = room;
            }

            public Room Room { get; }
            public List<List<CreatingWallWorkItem>> CreatingWalls { get; } = [];
            public int ValidWallCount { get; private set; }
            public int TotalWallCount { get; private set; }
            public int IssueCount { get; private set; }
            public string Message { get; set; } = Translate("WallFinishing_NoSegment");

            public void RefreshCounts()
            {
                TotalWallCount = CreatingWalls.Sum(x => x.Count);
                ValidWallCount = CreatingWalls.Sum(x => x.Count(y => !y.HasError));
                IssueCount = CreatingWalls.Sum(x => x.Count(y => y.HasError));
                Message = ValidWallCount == 0
                    ? Translate("WallFinishing_NoSegment")
                    : Translate("Common_Ready");
            }
        }

        private sealed class CreatingWallWorkItem
        {
            public Element? Host { get; set; }
            public ElementId LinkElementId { get; set; } = ElementId.InvalidElementId;
            public Curve? LocationCurve { get; set; }
            public WallFinishingBoundaryKind BoundaryKind { get; set; } = WallFinishingBoundaryKind.Undefined;
            public double RoomHeight { get; set; }
            public double HostHeight { get; set; }
            public bool HasError { get; set; }
            public string Message { get; set; } = string.Empty;
            public List<ElementId> WillBeJoinedHostIds { get; } = [];
            public Wall? CreatedWall { get; set; }
        }

        private sealed class ElementHeightResult
        {
            public ElementHeightResult(double height, string message = "")
            {
                Height = height;
                Message = message;
            }

            public double Height { get; }
            public string Message { get; }
        }

        private sealed class WallFinishingFailurePreprocessor : IFailuresPreprocessor
        {
            public List<WallFinishingReportItem> Reports { get; } = [];

            public FailureProcessingResult PreprocessFailures(FailuresAccessor failuresAccessor)
            {
                IList<FailureMessageAccessor> failureMessages = failuresAccessor.GetFailureMessages();
                foreach (FailureMessageAccessor failure in failureMessages)
                {
                    List<long> failingIds = failure.GetFailingElementIds()
                        .Select(x => x.ToLong())
                        .ToList();
                    long mainId = failingIds.FirstOrDefault();
                    List<long> relatedIds = failure.GetAdditionalElementIds()
                        .Select(x => x.ToLong())
                        .Where(x => x != mainId)
                        .ToList();

                    Reports.Add(new WallFinishingReportItem(
                        0,
                        mainId,
                        failure.GetSeverity() == FailureSeverity.Warning ? "Warning" : "Error",
                        "Revit",
                        "Revit",
                        failure.GetDescriptionText(),
                        relatedIds
                    ));
                }

                failuresAccessor.DeleteAllWarnings();
                return FailureProcessingResult.Continue;
            }
        }

        private sealed class ElementIdValueComparer : IEqualityComparer<ElementId>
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
