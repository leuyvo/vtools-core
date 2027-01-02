// Project: vtools-core
// Component: Offset Wall
// Purpose: Finds intersecting structural geometry and applies wall top offset or profile updates in Revit.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Structure;
using Autodesk.Revit.UI;
using Autodesk.Revit.UI.Selection;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Threading;
using VToolsV4.Core;
using VToolsV4.Core._Class;
using VToolsV4.Core.Extensions;
using VToolsV4.Core.ViewModels;
using VToolsV4.Core.Views;
using VToolsV4.OffsetWall.Domain;
using VToolsV4.OffsetWall.Models;
using VToolsV4.OffsetWall.Ports;
using static VToolsV4.Core.LocalizationManager;

namespace VToolsV4.OffsetWall.Infrastructure
{
    public sealed class RevitOffsetWallGateway : IOffsetWallGateway
    {
        private static readonly ICollection<ElementId> StructureCategoryIds =
        [
            RevitElementId.Create(BuiltInCategory.OST_StructuralFraming),
            RevitElementId.Create(BuiltInCategory.OST_Floors)
        ];

        private const string NoProfileCutMessage = "OffsetWall_NoProfileCut";

        private readonly IRevitContext _context;

        public RevitOffsetWallGateway(IRevitContext context)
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

        public Task<ExecutorResult<IReadOnlyList<OffsetWallLinkItem>>> LoadLinkedModelsAsync()
        {
            return _context.Executor.RunAsync(app =>
            {
                Document? doc = app.ActiveUIDocument?.Document;
                if (doc is null)
                {
                    return ExecutorResult<IReadOnlyList<OffsetWallLinkItem>>.Failure(Translate("Common_NoActiveDocument"));
                }

                try
                {
                    IReadOnlyList<OffsetWallLinkItem> links = new FilteredElementCollector(doc)
                        .WhereElementIsNotElementType()
                        .OfClass(typeof(RevitLinkInstance))
                        .Cast<RevitLinkInstance>()
                        .Where(x => x.GetLinkDocument() is not null)
                        .OrderBy(x => x.Name, StringComparer.CurrentCultureIgnoreCase)
                        .Select(x => new OffsetWallLinkItem(x.Id.ToLong(), x.Name ?? $"Link {x.Id.ToLong()}"))
                        .ToList();

                    return ExecutorResult<IReadOnlyList<OffsetWallLinkItem>>.Success(links);
                }
                catch (Exception ex)
                {
                    return ExecutorResult<IReadOnlyList<OffsetWallLinkItem>>.Failure(ex);
                }
            });
        }

        public Task<ExecutorResult<IReadOnlyList<OffsetWallElementItem>>> PickWallsAsync(IReadOnlyCollection<long> existingWallIds)
        {
            return _context.Executor.RunAsync(app =>
            {
                UIDocument? uidoc = app.ActiveUIDocument;
                Document? doc = uidoc?.Document;
                if (uidoc is null || doc is null)
                {
                    return ExecutorResult<IReadOnlyList<OffsetWallElementItem>>.Failure(Translate("Common_NoActiveDocument"));
                }

                try
                {
                    WallSelectionFilter filter = new(existingWallIds);
                    IList<Reference> references = uidoc.Selection.PickObjects(ObjectType.Element, filter, Translate("OffsetWall_PickPrompt"));
                    List<OffsetWallElementItem> items = [];

                    foreach (Reference reference in references)
                    {
                        Element? element = doc.GetElement(reference);
                        if (element is Wall wall
                            && TryCreateWallItem(doc, wall, out OffsetWallElementItem? item)
                            && item is not null)
                        {
                            items.Add(item);
                        }
                    }

                    return ExecutorResult<IReadOnlyList<OffsetWallElementItem>>.Success(items);
                }
                catch (Autodesk.Revit.Exceptions.OperationCanceledException)
                {
                    return ExecutorResult<IReadOnlyList<OffsetWallElementItem>>.Success([]);
                }
                catch (Exception ex)
                {
                    return ExecutorResult<IReadOnlyList<OffsetWallElementItem>>.Failure(ex);
                }
            });
        }

        public Task<ExecutorResult<IReadOnlyList<OffsetWallElementItem>>> GetSelectedWallsAsync(IReadOnlyCollection<long> existingWallIds)
        {
            return _context.Executor.RunAsync(app =>
            {
                UIDocument? uidoc = app.ActiveUIDocument;
                Document? doc = uidoc?.Document;
                if (uidoc is null || doc is null)
                {
                    return ExecutorResult<IReadOnlyList<OffsetWallElementItem>>.Failure(Translate("Common_NoActiveDocument"));
                }

                try
                {
                    HashSet<long> existingIds = [.. existingWallIds];
                    List<OffsetWallElementItem> items = [];
                    foreach (ElementId id in uidoc.Selection.GetElementIds())
                    {
                        if (existingIds.Contains(id.ToLong()))
                        {
                            continue;
                        }

                        if (doc.GetElement(id) is Wall wall
                            && TryCreateWallItem(doc, wall, out OffsetWallElementItem? item)
                            && item is not null)
                        {
                            items.Add(item);
                        }
                    }

                    return ExecutorResult<IReadOnlyList<OffsetWallElementItem>>.Success(items);
                }
                catch (Exception ex)
                {
                    return ExecutorResult<IReadOnlyList<OffsetWallElementItem>>.Failure(ex);
                }
            });
        }

        public Task<ExecutorResult<OffsetWallRunResult>> RunOffsetAsync(
            IReadOnlyList<OffsetWallElementItem> walls,
            OffsetWallSettings settings,
            IReadOnlyCollection<long> selectedLinkInstanceIds)
        {
            Guard.ThrowIfNull(walls);
            Guard.ThrowIfNull(settings);

            return _context.Executor.RunAsync(app =>
            {
                UIDocument? uidoc = app.ActiveUIDocument;
                Document? doc = uidoc?.Document;
                if (uidoc is null || doc is null)
                {
                    return ExecutorResult<OffsetWallRunResult>.Failure(Translate("Common_NoActiveDocument"));
                }

                if (walls.Count == 0)
                {
                    return ExecutorResult<OffsetWallRunResult>.Failure(Translate("OffsetWall_NoInput"));
                }

                List<LinkContext> linkContexts = settings.StructureInLinkedModels
                    ? GetSelectedLinkContexts(doc, selectedLinkInstanceIds)
                    : [];

                if (!settings.StructureInThisModel && linkContexts.Count == 0)
                {
                    return ExecutorResult<OffsetWallRunResult>.Failure(Translate("OffsetWall_NoStructuralSource"));
                }

                ProgressViewModel progressViewModel = new()
                {
                    Title = Translate("OffsetWall_Title"),
                    Message = Translate("OffsetWall_Running"),
                    CanCancel = true,
                    IsIndeterminate = false
                };
                ProgressView progressView = new(progressViewModel);
                progressView.Show();

                try
                {
                    OffsetWallRunResult result = ExecuteOffsetWalls(
                        doc,
                        walls,
                        settings,
                        linkContexts,
                        progressViewModel
                    );

                    return ExecutorResult<OffsetWallRunResult>.Success(result);
                }
                catch (Exception ex)
                {
                    return ExecutorResult<OffsetWallRunResult>.Failure(ex);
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
                    .Distinct(new ElementIdValueComparer())
                    .ToList();

                if (ids.Count == 0)
                {
                    return;
                }

                uidoc.Selection.SetElementIds(ids);
                uidoc.ShowElements(ids);
            });
        }

        private static OffsetWallRunResult ExecuteOffsetWalls(
            Document doc,
            IReadOnlyList<OffsetWallElementItem> wallItems,
            OffsetWallSettings settings,
            IReadOnlyList<LinkContext> linkContexts,
            ProgressViewModel progress)
        {
            OffsetWallRunResult result = new()
            {
                TotalElements = wallItems.Count
            };

            View? activeView = doc.ActiveView;
            List<WallWorkItem> workItems = [];
            int stepsPerWall = 2
                + (settings.IntersectionDeepChecking ? 1 : 0)
                + (settings.EditWallProfile ? 1 : 0);
            int totalSteps = Math.Max(1, wallItems.Count * stepsPerWall);
            int currentStep = 0;

            foreach (OffsetWallElementItem item in wallItems)
            {
                if (progress.IsCancelled)
                {
                    return CanceledResult(result, doc, wallItems, Translate("OffsetWall_CanceledBeforeChanges"));
                }

                Wall? wall = doc.GetElement(RevitElementId.Create(item.ElementId)) as Wall;
                if (wall is null)
                {
                    result.Reports.Add(new OffsetWallReportItem(4, item.ElementId, "Missing", "Tool", "Wall", Translate("OffsetWall_WallMissing")));
                    continue;
                }

                if (!TryGetOffsetWallValidationMessage(wall, out string validationMessage))
                {
                    result.Reports.Add(new OffsetWallReportItem(
                        6,
                        item.ElementId,
                        "Skipped",
                        "Tool",
                        wall.Category?.Name ?? "Wall",
                        validationMessage
                    ));
                    currentStep++;
                    UpdateProgress(progress, currentStep, totalSteps, Translate("OffsetWall_SkippedWall", wall.Id.ToLong()));
                    continue;
                }

                if (settings.SkipModifiedTopOffsetWalls && HasModifiedTopOffset(wall))
                {
                    result.Reports.Add(new OffsetWallReportItem(
                        6,
                        item.ElementId,
                        "Skipped",
                        "Tool",
                        wall.Category?.Name ?? "Wall",
                        Translate("OffsetWall_TopOffsetAlreadyModified")
                    ));
                    currentStep++;
                    UpdateProgress(progress, currentStep, totalSteps, Translate("OffsetWall_SkippedWall", wall.Id.ToLong()));
                    continue;
                }

                WallWorkItem workItem = new(wall);
                CollectIntersectingStructure(doc, activeView, workItem, settings, linkContexts);

                if (settings.IntersectionDeepChecking)
                {
                    workItem.SetStructureRefs(FilterByDeepIntersection(workItem));
                }

                CalculateTopOffset(activeView, workItem, settings);
                workItems.Add(workItem);
                result.ProcessedElements++;
                currentStep++;
                UpdateProgress(progress, currentStep, totalSteps, Translate("OffsetWall_WallProcessed", wall.Id.ToLong()));
            }

            List<WallWorkItem> applyingItems = workItems
                .Where(x => x.HasOffset)
                .ToList();

            OffsetWallFailurePreprocessor warningSwallower = new();
            if (applyingItems.Count == 0)
            {
                foreach (WallWorkItem item in workItems)
                {
                    result.Reports.Add(CreateReport(item, 3, "Success", Translate("OffsetWall_NoOffset")));
                }

                result.RefreshedWalls = RefreshWallItems(doc, wallItems, workItems);
                result.StatusMessage = Translate("OffsetWall_NoUpdates", result.ProcessedElements);
                return result;
            }

            using (Transaction transaction = new(doc, Translate("Undo_OffsetWalls")))
            {
                transaction.Start();

                SetFailurePreprocessor(transaction, warningSwallower);

                foreach (WallWorkItem item in applyingItems)
                {
                    if (progress.IsCancelled)
                    {
                        transaction.RollBack();
                        return CanceledResult(result, doc, wallItems, Translate("OffsetWall_RolledBack"));
                    }

                    Parameter? topOffsetParameter = item.Wall.get_Parameter(BuiltInParameter.WALL_TOP_OFFSET);
                    if (topOffsetParameter is null || topOffsetParameter.IsReadOnly)
                    {
                        result.Reports.Add(CreateReport(item, 5, "Fail", Translate("OffsetWall_TopOffsetReadOnly")));
                        continue;
                    }

                    double currentTopOffset = topOffsetParameter.AsDouble();
                    double nextTopOffset = OffsetWallTopOffsetCalculator.ValueToApply(
                        currentTopOffset, item.TopOffset, item.TopOffsetDelta, settings.ApplyMode);
                    bool topOffsetChanged = Math.Abs(nextTopOffset - currentTopOffset) > OffsetWallConstants.GeometryTolerance;
                    bool topOffsetUpdated = !topOffsetChanged || topOffsetParameter.Set(nextTopOffset);
                    bool updated = topOffsetChanged && topOffsetUpdated;
                    if (!topOffsetUpdated)
                    {
                        result.Reports.Add(CreateReport(item, 5, "Fail", Translate("OffsetWall_SetTopOffsetFailed")));
                    }

                    if (Math.Abs(settings.BaseOffsetMillimeters) > OffsetWallConstants.GeometryTolerance)
                    {
                        Parameter? baseOffsetParameter = item.Wall.get_Parameter(BuiltInParameter.WALL_BASE_OFFSET);
                        if (baseOffsetParameter is null || baseOffsetParameter.IsReadOnly)
                        {
                            result.Reports.Add(CreateReport(item, 5, "Fail", Translate("OffsetWall_BaseOffsetReadOnly")));
                        }
                        else if (!baseOffsetParameter.Set(MillimetersToFeet(settings.BaseOffsetMillimeters)))
                        {
                            result.Reports.Add(CreateReport(item, 5, "Fail", Translate("OffsetWall_SetBaseOffsetFailed")));
                        }
                        else
                        {
                            updated = true;
                        }
                    }

                    if (settings.AutoDisjoinWallJoins)
                    {
                        DisallowWallJoins(item.Wall, result.Reports);
                    }

                    if (updated)
                    {
                        item.OffsetApplied = topOffsetUpdated;
                        result.UpdatedElements++;
                    }

                    currentStep++;
                    UpdateProgress(progress, currentStep, totalSteps, Translate("OffsetWall_WallApplied", item.Wall.Id.ToLong()));
                }

                transaction.Commit();
            }

            int editedProfileCount = 0;
            List<WallWorkItem> offsetAppliedItems = applyingItems
                .Where(x => x.OffsetApplied)
                .ToList();

            if (!result.IsCanceled && settings.EditWallProfile)
            {
                List<WallWorkItem> profileEditItems = offsetAppliedItems
                    .Where(x => HasDeepIntersection(x, OffsetWallConstants.DeepCheckVolumeTolerance))
                    .ToList();

                editedProfileCount = EditWallProfiles(
                    doc,
                    activeView,
                    profileEditItems,
                    settings,
                    warningSwallower,
                    result,
                    progress,
                    ref currentStep,
                    totalSteps
                );
            }

            if (!result.IsCanceled && settings.IntersectionDeepChecking)
            {
                foreach (WallWorkItem item in offsetAppliedItems)
                {
                    if (progress.IsCancelled)
                    {
                        result.IsCanceled = true;
                        result.StatusMessage = Translate("OffsetWall_CanceledDeepCheck");
                        break;
                    }

                    bool stillIntersected = HasDeepIntersection(item, OffsetWallConstants.DeepCheckVolumeTolerance);

                    string message = IntersectionMessage(item);
                    if (stillIntersected)
                    {
                        result.Reports.Add(CreateReport(item, 1, "Review", AppendProfileMessage(item, Translate("OffsetWall_ReviewMessage", message))));
                    }
                    else
                    {
                        result.Reports.Add(CreateReport(item, 2, "Success", AppendProfileMessage(item, message)));
                    }

                    currentStep++;
                    UpdateProgress(progress, currentStep, totalSteps, Translate("OffsetWall_WallDeepChecked", item.Wall.Id.ToLong()));
                }
            }
            else if (!result.IsCanceled)
            {
                foreach (WallWorkItem item in offsetAppliedItems)
                {
                    result.Reports.Add(CreateReport(item, 2, "Success", AppendProfileMessage(item, IntersectionMessage(item))));
                }
            }

            foreach (WallWorkItem item in workItems.Where(x => !x.HasOffset))
            {
                result.Reports.Add(CreateReport(item, 3, "Success", Translate("OffsetWall_NoOffset")));
            }

            result.Reports.AddRange(warningSwallower.Reports);
            result.RefreshedWalls = RefreshWallItems(doc, wallItems, workItems);
            result.StatusMessage = result.IsCanceled
                ? Translate("OffsetWall_CanceledAfterUpdate", result.UpdatedElements)
                : settings.EditWallProfile
                    ? Translate("OffsetWall_SummaryWithProfiles", result.ProcessedElements, result.UpdatedElements, editedProfileCount)
                    : Translate("OffsetWall_Summary", result.ProcessedElements, result.UpdatedElements);

            UpdateProgress(progress, totalSteps, totalSteps, Translate("OffsetWall_Done"));
            return result;
        }

        private static OffsetWallRunResult CanceledResult(
            OffsetWallRunResult result,
            Document doc,
            IReadOnlyList<OffsetWallElementItem> inputWalls,
            string message)
        {
            result.IsCanceled = true;
            result.StatusMessage = message;
            result.RefreshedWalls = RefreshWallItems(doc, inputWalls);
            return result;
        }

        private static int EditWallProfiles(
            Document doc,
            View? activeView,
            IReadOnlyList<WallWorkItem> items,
            OffsetWallSettings settings,
            OffsetWallFailurePreprocessor warningSwallower,
            OffsetWallRunResult result,
            ProgressViewModel progress,
            ref int currentStep,
            int totalSteps)
        {
            int editedCount = 0;

            foreach (WallWorkItem item in items)
            {
                if (progress.IsCancelled)
                {
                    result.IsCanceled = true;
                    result.StatusMessage = Translate("OffsetWall_CanceledAfterUpdate", result.UpdatedElements);
                    break;
                }

                if (TryEditWallProfile(
                    doc,
                    activeView,
                    item,
                    settings,
                    warningSwallower,
                    result.Reports,
                    out int reportCode,
                    out string reportType,
                    out string message))
                {
                    editedCount++;
                }
                else if (reportCode > 0)
                {
                    result.Reports.Add(CreateReport(item, reportCode, reportType, message));
                }

                currentStep++;
                UpdateProgress(progress, currentStep, totalSteps, Translate("OffsetWall_ProfileChecked", item.Wall.Id.ToLong()));
            }

            return editedCount;
        }

        private static bool TryEditWallProfile(
            Document doc,
            View? activeView,
            WallWorkItem item,
            OffsetWallSettings settings,
            OffsetWallFailurePreprocessor warningSwallower,
            List<OffsetWallReportItem> reports,
            out int reportCode,
            out string reportType,
            out string message)
        {
            reportCode = 0;
            reportType = "Success";
            message = Translate("OffsetWall_ProfileEdited");

            Wall wall = item.Wall;
            if ((wall.Location as LocationCurve)?.Curve is not Line)
            {
                reportCode = 7;
                reportType = "Skipped";
                message = Translate("OffsetWall_StraightWallsOnly");
                return false;
            }

            List<Solid> cutSolids = GetProfileCutSolids(item);
            if (cutSolids.Count == 0)
            {
                reportCode = 0;
                message = Translate("OffsetWall_NoUsableStructure");
                return false;
            }

            if (!TrySnapshotHostedInserts(doc, wall, out List<HostedInsertSnapshot> hostedInserts, out message))
            {
                reportCode = 8;
                reportType = "Fail";
                return false;
            }

            ICollection<ElementId> joinedIds = GetJoinedElementIds(doc, wall);
            XYZ orientation = wall.Orientation;
            ElementId baseLevelId = wall.LevelId;
            ElementId wallTypeId = wall.WallType.Id;
            double wallWidth = wall.Width;
            bool wasPinned = wall.Pinned;
            bool joinAllowed0 = TryIsWallJoinAllowedAtEnd(wall, 0);
            bool joinAllowed1 = TryIsWallJoinAllowedAtEnd(wall, 1);

            using TransactionGroup group = new(doc, Translate("Undo_OffsetWallEditProfile"));
            group.Start();

            try
            {
                using (Transaction transaction = new(doc, Translate("Undo_OffsetWallPrepareProfile")))
                {
                    transaction.Start();
                    SetFailurePreprocessor(transaction, warningSwallower);

                    if (wasPinned)
                    {
                        wall.Pinned = false;
                    }

                    DeleteHostedInserts(doc, hostedInserts);
                    UnjoinElements(doc, wall, joinedIds, reports);
                    doc.Regenerate();

                    transaction.Commit();
                }

                Solid? wallSolid = GetElementSolid(wall);
                if (wallSolid is null || wallSolid.Volume <= OffsetWallConstants.GeometryTolerance)
                {
                    group.RollBack();
                    reportCode = 8;
                    reportType = "Fail";
                    message = Translate("OffsetWall_NoWallSolid");
                    return false;
                }

                if (!TrySubtractCutSolids(wallSolid, cutSolids, out Solid? wallAfterCut, out message)
                    || wallAfterCut is null)
                {
                    group.RollBack();
                    reportCode = string.Equals(message, NoProfileCutMessage, StringComparison.Ordinal)
                        ? 0
                        : 8;
                    reportType = reportCode == 0 ? "Skipped" : "Fail";
                    if (reportCode == 0)
                        message = Translate(NoProfileCutMessage);
                    return false;
                }

                if (!TryGetProfileCurves(wallAfterCut, orientation, out IList<Curve> profile))
                {
                    group.RollBack();
                    reportCode = 8;
                    reportType = "Fail";
                    message = Translate("OffsetWall_NoProfileCurves");
                    return false;
                }

                Wall createdWall;
                using (Transaction transaction = new(doc, Translate("Undo_OffsetWallCreateProfile")))
                {
                    transaction.Start();
                    SetFailurePreprocessor(transaction, warningSwallower);

                    createdWall = Wall.Create(doc, profile, wallTypeId, baseLevelId, false, orientation);

                    transaction.Commit();
                }

                if (createdWall is null || !createdWall.IsValidObject)
                {
                    group.RollBack();
                    reportCode = 8;
                    reportType = "Fail";
                    message = Translate("OffsetWall_InvalidProfileWall");
                    return false;
                }

                using (Transaction transaction = new(doc, Translate("Undo_OffsetWallReplaceProfile")))
                {
                    transaction.Start();
                    SetFailurePreprocessor(transaction, warningSwallower);

                    if (settings.AutoDisjoinWallJoins && !joinAllowed0)
                    {
                        WallUtils.DisallowWallJoinAtEnd(createdWall, 0);
                    }

                    if (settings.AutoDisjoinWallJoins && !joinAllowed1)
                    {
                        WallUtils.DisallowWallJoinAtEnd(createdWall, 1);
                    }

                    CopyWritableParameterValues(wall, createdWall);
                    createdWall.Location.Move(-orientation * wallWidth / 2);
                    createdWall.Pinned = wasPinned;
                    doc.Delete(wall.Id);

                    transaction.Commit();
                }

                bool offsetAdjustedAgain = OffsetAgainForSingleFrame(doc, createdWall, item, settings, warningSwallower, reports);

                using (Transaction transaction = new(doc, Translate("Undo_OffsetWallRestore")))
                {
                    transaction.Start();
                    SetFailurePreprocessor(transaction, warningSwallower);

                    RestoreHostedInserts(doc, createdWall, hostedInserts, reports);
                    RejoinElements(doc, activeView, createdWall, joinedIds, reports);

                    transaction.Commit();
                }

                group.Assimilate();
                item.ReplaceWall(createdWall);
                item.ProfileEdited = true;
                item.ProfileEditMessage = offsetAdjustedAgain
                    ? Translate("OffsetWall_ProfileAdjusted")
                    : message;
                return true;
            }
            catch (Exception ex)
            {
                try
                {
                    group.RollBack();
                }
                catch
                {
                    // Ignore rollback exceptions and report the original failure.
                }

                reportCode = 8;
                reportType = "Fail";
                message = Translate("OffsetWall_EditError", ex.Message);
                return false;
            }
        }

        private static bool OffsetAgainForSingleFrame(
            Document doc,
            Wall createdWall,
            WallWorkItem item,
            OffsetWallSettings settings,
            OffsetWallFailurePreprocessor warningSwallower,
            List<OffsetWallReportItem> reports)
        {
            List<StructureElementRef> frames = item.StructuralFrames.ToList();
            if (frames.Count != 1 || !item.HasFrameOffset)
            {
                return false;
            }

            Solid? frameSolid = GetReferenceSolidInHost(frames[0]);
            if (frameSolid is null || frameSolid.Volume <= OffsetWallConstants.GeometryTolerance)
            {
                return false;
            }

            Solid? createdWallSolid = GetElementSolid(createdWall);
            if (createdWallSolid is null || createdWallSolid.Volume <= OffsetWallConstants.GeometryTolerance)
            {
                reports.Add(new OffsetWallReportItem(
                    13,
                    createdWall.Id.ToLong(),
                    "Fail",
                    "Tool",
                    createdWall.Category?.Name ?? "Wall",
                    Translate("OffsetWall_CannotValidateCreatedSolid"),
                    [frames[0].Element.Id.ToLong()]
                ));
                return false;
            }

            if (!SolidsIntersect(createdWallSolid, frameSolid, OffsetWallConstants.GeometryTolerance))
            {
                return false;
            }

            try
            {
                using Transaction transaction = new(doc, Translate("Undo_OffsetWallAgain"));
                transaction.Start();
                SetFailurePreprocessor(transaction, warningSwallower);

                Parameter? topOffsetParameter = createdWall.get_Parameter(BuiltInParameter.WALL_TOP_OFFSET);
                if (topOffsetParameter is null || topOffsetParameter.IsReadOnly)
                {
                    reports.Add(new OffsetWallReportItem(
                        13,
                        createdWall.Id.ToLong(),
                        "Fail",
                        "Tool",
                        createdWall.Category?.Name ?? "Wall",
                        Translate("OffsetWall_ReadOnlyAfterEdit"),
                        [frames[0].Element.Id.ToLong()]
                    ));
                    transaction.RollBack();
                    return false;
                }

                double currentTopOffset = topOffsetParameter.AsDouble();
                double nextTopOffset = OffsetWallTopOffsetCalculator.ValueToApply(
                    currentTopOffset, item.FrameTopOffset, item.FrameTopOffsetDelta, settings.ApplyMode);
                bool updated = topOffsetParameter.Set(nextTopOffset);
                if (!updated)
                {
                    reports.Add(new OffsetWallReportItem(
                        13,
                        createdWall.Id.ToLong(),
                        "Fail",
                        "Tool",
                        createdWall.Category?.Name ?? "Wall",
                        Translate("OffsetWall_CannotAdjustAfterEdit"),
                        [frames[0].Element.Id.ToLong()]
                    ));
                    transaction.RollBack();
                    return false;
                }

                transaction.Commit();
                item.TopOffset = item.FrameTopOffset;
                item.TopOffsetDelta = item.FrameTopOffsetDelta;
                item.OffsetDistance = item.FrameOffsetDistance;
                return true;
            }
            catch (Exception ex)
            {
                reports.Add(new OffsetWallReportItem(
                    13,
                    createdWall.Id.ToLong(),
                    "Fail",
                    "Tool",
                    createdWall.Category?.Name ?? "Wall",
                    Translate("OffsetWall_AdjustAfterEditError", ex.Message),
                    [frames[0].Element.Id.ToLong()]
                ));
                return false;
            }
        }

        private static List<Solid> GetProfileCutSolids(WallWorkItem item)
        {
            bool frameOnly = IsFrameOnlyForProfile(item);
            List<Solid> cutSolids = [];

            foreach (StructureElementRef reference in item.StructuralFloors)
            {
                AddReferenceSolidInHost(cutSolids, reference);
            }

            if (!frameOnly)
            {
                foreach (StructureElementRef reference in item.StructuralFrames)
                {
                    AddReferenceSolidInHost(cutSolids, reference);
                }
            }

            return cutSolids;
        }

        private static void AddReferenceSolidInHost(List<Solid> solids, StructureElementRef reference)
        {
            Solid? hostSolid = GetReferenceSolidInHost(reference);
            if (hostSolid is not null && hostSolid.Volume > OffsetWallConstants.GeometryTolerance)
            {
                solids.Add(hostSolid);
            }
        }

        private static Solid? GetReferenceSolidInHost(StructureElementRef reference)
        {
            Solid? solid = GetElementSolid(reference.Element);
            if (solid is null || solid.Volume <= OffsetWallConstants.GeometryTolerance)
            {
                return null;
            }

            return reference.IsLinked
                ? TransformSolid(solid, reference.LinkToHostTransform)
                : solid;
        }

        private static bool IsFrameOnlyForProfile(WallWorkItem item)
        {
            List<StructureElementRef> frames = item.StructuralFrames.ToList();
            if (frames.Count != 1)
            {
                return false;
            }

            if ((item.Wall.Location as LocationCurve)?.Curve is not Line wallLine)
            {
                return false;
            }

            Curve? frameCurve = (frames[0].Element.Location as LocationCurve)?.Curve;
            if (frameCurve is null)
            {
                return false;
            }

            if (frames[0].LinkToHostTransform is not null && !frames[0].LinkToHostTransform!.IsIdentity)
            {
                frameCurve = frameCurve.CreateTransformed(frames[0].LinkToHostTransform);
            }

            if (frameCurve is not Line frameLine)
            {
                return false;
            }

            XYZ wallDirection = wallLine.Direction;
            XYZ frameDirection = frameLine.Direction;
            return (frameDirection.IsAlmostEqualTo(wallDirection)
                    || frameDirection.IsAlmostEqualTo(wallDirection.Negate()))
                && wallLine.ApproximateLength <= frameLine.ApproximateLength + OffsetWallConstants.GeometryTolerance;
        }

        private static bool TrySubtractCutSolids(
            Solid wallSolid,
            IReadOnlyList<Solid> cutSolids,
            out Solid? result,
            out string message)
        {
            result = wallSolid;
            message = string.Empty;
            int appliedCount = 0;

            foreach (Solid cutSolid in cutSolids)
            {
                if (cutSolid.Volume <= OffsetWallConstants.GeometryTolerance)
                {
                    continue;
                }

                if (!SolidsIntersect(result, cutSolid, OffsetWallConstants.GeometryTolerance))
                {
                    continue;
                }

                try
                {
                    result = BooleanOperationsUtils.ExecuteBooleanOperation(result, cutSolid, BooleanOperationsType.Difference);
                    appliedCount++;
                }
                catch (Exception ex)
                {
                    message = Translate("OffsetWall_CutError", ex.Message);
                    return false;
                }
            }

            if (appliedCount == 0)
            {
                message = NoProfileCutMessage;
                return false;
            }

            if (result is null || result.Volume <= OffsetWallConstants.GeometryTolerance)
            {
                message = Translate("OffsetWall_WouldRemoveSolid");
                return false;
            }

            return true;
        }

        private static bool TryGetProfileCurves(Solid solid, XYZ orientation, out IList<Curve> profile)
        {
            profile = [];

            foreach (Face face in solid.Faces)
            {
                if (face is not PlanarFace planarFace)
                {
                    continue;
                }

                if (!planarFace.FaceNormal.IsAlmostEqualTo(orientation, 1e-6))
                {
                    continue;
                }

                List<Curve> curves = [];
                foreach (CurveLoop loop in planarFace.GetEdgesAsCurveLoops())
                {
                    foreach (Curve curve in loop)
                    {
                        curves.Add(curve);
                    }
                }

                if (curves.Count > 0)
                {
                    profile = curves;
                    return true;
                }
            }

            return false;
        }

        private static bool TrySnapshotHostedInserts(
            Document doc,
            Wall wall,
            out List<HostedInsertSnapshot> snapshots,
            out string message)
        {
            snapshots = [];
            message = string.Empty;

            IList<ElementId> insertIds;
            try
            {
                insertIds = wall.FindInserts(true, false, false, false);
            }
            catch (Exception ex)
            {
                message = Translate("OffsetWall_FindInsertsFailed", ex.Message);
                return false;
            }

            foreach (ElementId id in insertIds)
            {
                Element? element = doc.GetElement(id);
                if (element is null)
                {
                    continue;
                }

                if (element is Opening opening
                    && element.Category?.Id.ToLong() == (long)BuiltInCategory.OST_SWallRectOpening)
                {
                    if (opening.BoundaryRect is null || opening.BoundaryRect.Count < 2)
                    {
                        message = Translate("OffsetWall_SnapshotOpeningFailed", id.ToLong());
                        return false;
                    }

                    snapshots.Add(new HostedOpeningSnapshot(id, opening.BoundaryRect[0], opening.BoundaryRect[1]));
                    continue;
                }

                if (element is FamilyInstance familyInstance)
                {
                    if (!IsHostedByWall(familyInstance, wall))
                    {
                        continue;
                    }

                    if (familyInstance.Location is not LocationPoint locationPoint)
                    {
                        message = Translate("OffsetWall_SnapshotFamilyFailed", id.ToLong());
                        return false;
                    }

                    Level? level = doc.GetElement(familyInstance.LevelId) as Level;
                    if (level is null)
                    {
                        message = Translate("OffsetWall_HostedLevelFailed", id.ToLong());
                        return false;
                    }

                    Parameter? sillHeight = familyInstance.get_Parameter(BuiltInParameter.INSTANCE_SILL_HEIGHT_PARAM);
                    snapshots.Add(new HostedFamilyInsertSnapshot(
                        id,
                        locationPoint.Point,
                        familyInstance.Symbol,
                        level,
                        sillHeight?.AsDouble(),
                        familyInstance.FacingFlipped,
                        familyInstance.HandFlipped
                    ));
                    continue;
                }

                message = Translate("OffsetWall_UnsupportedInsert", id.ToLong());
                return false;
            }

            return true;
        }

        private static bool IsHostedByWall(FamilyInstance familyInstance, Wall wall)
        {
            try
            {
                return familyInstance.Host?.Id == wall.Id;
            }
            catch
            {
                return false;
            }
        }

        private static void DeleteHostedInserts(Document doc, IEnumerable<HostedInsertSnapshot> inserts)
        {
            foreach (HostedInsertSnapshot insert in inserts)
            {
                if (doc.GetElement(insert.ElementId) is not null)
                {
                    doc.Delete(insert.ElementId);
                }
            }
        }

        private static void RestoreHostedInserts(
            Document doc,
            Wall wall,
            IEnumerable<HostedInsertSnapshot> inserts,
            List<OffsetWallReportItem> reports)
        {
            foreach (HostedInsertSnapshot insert in inserts)
            {
                try
                {
                    switch (insert)
                    {
                        case HostedOpeningSnapshot opening:
                            doc.Create.NewOpening(wall, opening.PointStart, opening.PointEnd);
                            break;
                        case HostedFamilyInsertSnapshot family:
                            if (!family.Symbol.IsActive)
                            {
                                family.Symbol.Activate();
                                doc.Regenerate();
                            }

                            FamilyInstance created = doc.Create.NewFamilyInstance(
                                family.LocationPoint,
                                family.Symbol,
                                wall,
                                family.Level,
                                StructuralType.NonStructural
                            );

                            Parameter? sillHeight = created.get_Parameter(BuiltInParameter.INSTANCE_SILL_HEIGHT_PARAM);
                            if (family.SillHeight.HasValue && sillHeight is not null && !sillHeight.IsReadOnly)
                            {
                                sillHeight.Set(family.SillHeight.Value);
                            }

                            TryRestoreFamilyFlip(created, family);
                            break;
                    }
                }
                catch (Exception ex)
                {
                    reports.Add(new OffsetWallReportItem(
                        9,
                        wall.Id.ToLong(),
                        "Warning",
                        "Tool",
                        wall.Category?.Name ?? "Wall",
                        Translate("OffsetWall_RestoreInsertFailed", insert.ElementId.ToLong(), ex.Message)
                    ));
                }
            }
        }

        private static void TryRestoreFamilyFlip(FamilyInstance created, HostedFamilyInsertSnapshot snapshot)
        {
            try
            {
                if (created.FacingFlipped != snapshot.FacingFlipped)
                {
                    created.flipFacing();
                }
            }
            catch
            {
                // Some families do not support facing flips.
            }

            try
            {
                if (created.HandFlipped != snapshot.HandFlipped)
                {
                    created.flipHand();
                }
            }
            catch
            {
                // Some families do not support hand flips.
            }
        }

        private static ICollection<ElementId> GetJoinedElementIds(Document doc, Wall wall)
        {
            try
            {
                return JoinGeometryUtils.GetJoinedElements(doc, wall);
            }
            catch
            {
                return [];
            }
        }

        private static void UnjoinElements(
            Document doc,
            Wall wall,
            IEnumerable<ElementId> joinedIds,
            List<OffsetWallReportItem> reports)
        {
            foreach (ElementId joinedId in joinedIds)
            {
                Element? joinedElement = doc.GetElement(joinedId);
                if (joinedElement is null)
                {
                    continue;
                }

                try
                {
                    if (JoinGeometryUtils.AreElementsJoined(doc, wall, joinedElement))
                    {
                        JoinGeometryUtils.UnjoinGeometry(doc, wall, joinedElement);
                    }
                }
                catch (Exception ex)
                {
                    reports.Add(new OffsetWallReportItem(
                        10,
                        wall.Id.ToLong(),
                        "Warning",
                        "Tool",
                        wall.Category?.Name ?? "Wall",
                        Translate("OffsetWall_UnjoinFailed", joinedId.ToLong(), ex.Message),
                        [joinedId.ToLong()]
                    ));
                }
            }
        }

        private static void RejoinElements(
            Document doc,
            View? activeView,
            Wall wall,
            IEnumerable<ElementId> joinedIds,
            List<OffsetWallReportItem> reports)
        {
            foreach (ElementId joinedId in joinedIds)
            {
                Element? joinedElement = doc.GetElement(joinedId);
                if (joinedElement is null)
                {
                    continue;
                }

                try
                {
                    if (JoinGeometryUtils.AreElementsJoined(doc, wall, joinedElement))
                    {
                        continue;
                    }

                    if (activeView is not null && !MayIntersectInView(doc, activeView, wall, joinedElement))
                    {
                        continue;
                    }

                    JoinGeometryUtils.JoinGeometry(doc, wall, joinedElement);
                }
                catch (Exception ex)
                {
                    reports.Add(new OffsetWallReportItem(
                        11,
                        wall.Id.ToLong(),
                        "Warning",
                        "Tool",
                        wall.Category?.Name ?? "Wall",
                        Translate("OffsetWall_RejoinFailed", joinedId.ToLong(), ex.Message),
                        [joinedId.ToLong()]
                    ));
                }
            }
        }

        private static bool MayIntersectInView(Document doc, View activeView, Wall wall, Element element)
        {
            BoundingBoxIntersectsFilter? filter = CreateBoundingBoxIntersectsFilter(
                element,
                activeView,
                null,
                OffsetWallConstants.BoundingBoxTolerance
            );

            if (filter is null)
            {
                return true;
            }

            try
            {
                return new FilteredElementCollector(doc, activeView.Id)
                    .OfClass(typeof(Wall))
                    .WherePasses(filter)
                    .ToElementIds()
                    .Contains(wall.Id);
            }
            catch
            {
                return true;
            }
        }

        private static bool TryIsWallJoinAllowedAtEnd(Wall wall, int end)
        {
            try
            {
                return WallUtils.IsWallJoinAllowedAtEnd(wall, end);
            }
            catch
            {
                return true;
            }
        }

        private static void DisallowWallJoins(Wall wall, List<OffsetWallReportItem> reports)
        {
            for (int end = 0; end <= 1; end++)
            {
                try
                {
                    if (WallUtils.IsWallJoinAllowedAtEnd(wall, end))
                    {
                        WallUtils.DisallowWallJoinAtEnd(wall, end);
                    }
                }
                catch (Exception ex)
                {
                    reports.Add(new OffsetWallReportItem(
                        12,
                        wall.Id.ToLong(),
                        "Warning",
                        "Tool",
                        wall.Category?.Name ?? "Wall",
                        Translate("OffsetWall_DisallowJoinFailed", end, ex.Message)
                    ));
                }
            }
        }

        private static void CopyWritableParameterValues(Element source, Element target)
        {
            foreach (Parameter sourceParameter in source.GetOrderedParameters())
            {
                Parameter? targetParameter = FindMatchingParameter(target, sourceParameter);
                CopyParameterValue(sourceParameter, targetParameter);
            }
        }

        private static Parameter? FindMatchingParameter(Element target, Parameter sourceParameter)
        {
            long parameterId = sourceParameter.Id.ToLong();
            if (parameterId < 0 && parameterId >= int.MinValue && parameterId <= int.MaxValue)
            {
                try
                {
                    Parameter? builtInParameter = target.get_Parameter((BuiltInParameter)parameterId);
                    if (builtInParameter is not null)
                    {
                        return builtInParameter;
                    }
                }
                catch
                {
                    // Fall back to shared parameter or name matching.
                }
            }

            try
            {
                Parameter? sharedParameter = target.get_Parameter(sourceParameter.GUID);
                if (sharedParameter is not null)
                {
                    return sharedParameter;
                }
            }
            catch
            {
                // Parameter is not a shared parameter.
            }

            string sourceName = sourceParameter.Definition?.Name ?? string.Empty;
            if (string.IsNullOrWhiteSpace(sourceName))
            {
                return null;
            }

            return target.GetOrderedParameters()
                .FirstOrDefault(x =>
                    string.Equals(x.Definition?.Name, sourceName, StringComparison.Ordinal)
                    && x.StorageType == sourceParameter.StorageType);
        }

        private static bool CopyParameterValue(Parameter source, Parameter? target)
        {
            if (target is null
                || target.IsReadOnly
                || source.StorageType != target.StorageType
                || source.StorageType == StorageType.None)
            {
                return false;
            }

            if (source.StorageType == StorageType.Double)
            {
                try
                {
                    if (source.GetUnitTypeId().TypeId != target.GetUnitTypeId().TypeId)
                    {
                        return false;
                    }
                }
                catch
                {
                    return false;
                }
            }

            try
            {
                return source.StorageType switch
                {
                    StorageType.Double => target.Set(source.AsDouble()),
                    StorageType.ElementId => target.Set(source.AsElementId()),
                    StorageType.Integer => target.Set(source.AsInteger()),
                    StorageType.String => target.Set(source.AsString() ?? string.Empty),
                    _ => false
                };
            }
            catch
            {
                return false;
            }
        }

        private static void SetFailurePreprocessor(Transaction transaction, OffsetWallFailurePreprocessor warningSwallower)
        {
            FailureHandlingOptions options = transaction.GetFailureHandlingOptions();
            options = options.SetFailuresPreprocessor(warningSwallower);
            options = options.SetClearAfterRollback(true);
            transaction.SetFailureHandlingOptions(options);
        }

        private static string AppendProfileMessage(WallWorkItem item, string message)
        {
            if (!item.ProfileEdited)
            {
                return message;
            }

            return string.IsNullOrWhiteSpace(item.ProfileEditMessage)
                ? Translate("OffsetWall_ProfileEditedDetail", message)
                : $"{message}; {item.ProfileEditMessage}";
        }

        private static void CollectIntersectingStructure(
            Document doc,
            View? activeView,
            WallWorkItem item,
            OffsetWallSettings settings,
            IReadOnlyList<LinkContext> linkContexts)
        {
            List<StructureElementRef> refs = [];
            Solid? wallSolid = null;

            if (settings.StructureInThisModel)
            {
                List<Element> currentModelCandidates = CollectCandidates(doc, item.Wall, activeView, null);
                if (currentModelCandidates.Count > 0)
                {
                    wallSolid ??= GetElementSolid(item.Wall);
                    refs.AddRange(FilterByElementIntersectsSolid(doc, currentModelCandidates, wallSolid, null)
                        .Select(x => StructureElementRef.CreateCurrent(x)));
                }
            }

            foreach (LinkContext link in linkContexts)
            {
                List<Element> candidates = CollectCandidates(link.Document, item.Wall, activeView, link.Transform.Inverse);
                if (candidates.Count == 0)
                {
                    continue;
                }

                wallSolid ??= GetElementSolid(item.Wall);
                refs.AddRange(FilterByElementIntersectsSolid(link.Document, candidates, wallSolid, link.Transform.Inverse)
                    .Select(x => StructureElementRef.CreateLinked(x, link)));
            }

            item.Solid = wallSolid;
            item.SetStructureRefs(refs);
        }

        private static List<Element> CollectCandidates(Document targetDocument, Element wall, View? activeView, Transform? wallBoxTransform)
        {
            BoundingBoxIntersectsFilter? bboxFilter = CreateBoundingBoxIntersectsFilter(
                wall,
                activeView,
                wallBoxTransform,
                OffsetWallConstants.BoundingBoxTolerance
            );

            if (bboxFilter is null)
            {
                return [];
            }

            try
            {
                LogicalAndFilter filter = new(
                    new ElementMulticategoryFilter(StructureCategoryIds),
                    bboxFilter
                );

                return new FilteredElementCollector(targetDocument)
                    .WhereElementIsNotElementType()
                    .WherePasses(filter)
                    .ToElements()
                    .ToList();
            }
            catch
            {
                return [];
            }
        }

        private static List<Element> FilterByElementIntersectsSolid(
            Document targetDocument,
            IReadOnlyList<Element> candidates,
            Solid? wallSolid,
            Transform? solidTransform)
        {
            if (wallSolid is null || candidates.Count == 0)
            {
                return [];
            }

            Solid? solidForTargetDocument = TransformSolid(wallSolid, solidTransform);
            if (solidForTargetDocument is null)
            {
                return [];
            }

            List<ElementId> candidateIds = candidates.Select(x => x.Id).Distinct(new ElementIdValueComparer()).ToList();
            try
            {
                ElementIntersectsSolidFilter filter = new(solidForTargetDocument);
                return new FilteredElementCollector(targetDocument, candidateIds)
                    .WhereElementIsNotElementType()
                    .WherePasses(filter)
                    .ToElements()
                    .ToList();
            }
            catch
            {
                return candidates
                    .Where(x =>
                    {
                        Solid? candidateSolid = GetElementSolid(x);
                        return candidateSolid is not null && SolidsIntersect(solidForTargetDocument, candidateSolid);
                    })
                    .ToList();
            }
        }

        private static IReadOnlyList<StructureElementRef> FilterByDeepIntersection(WallWorkItem item)
        {
            if (item.Solid is null || item.StructureRefs.Count == 0)
            {
                return [];
            }

            return item.StructureRefs
                .Where(x => IntersectsReference(item.Solid, x, OffsetWallConstants.GeometryTolerance))
                .ToList();
        }

        private static bool IntersectsReference(Solid wallSolidInHost, StructureElementRef reference, double volumeTolerance)
        {
            Solid? referenceSolid = GetElementSolid(reference.Element);
            Solid? sourceSolid = reference.IsLinked
                ? TransformSolid(wallSolidInHost, reference.LinkToHostTransform!.Inverse)
                : wallSolidInHost;

            return sourceSolid is not null
                && referenceSolid is not null
                && SolidsIntersect(sourceSolid, referenceSolid, volumeTolerance);
        }

        private static bool HasDeepIntersection(WallWorkItem item, double volumeTolerance)
        {
            if (item.StructureRefs.Count == 0)
            {
                return false;
            }

            Solid? wallSolid = GetElementSolid(item.Wall);
            return wallSolid is not null
                && item.StructureRefs.Any(x => IntersectsReference(wallSolid, x, volumeTolerance));
        }

        private static void CalculateTopOffset(View? activeView, WallWorkItem item, OffsetWallSettings settings)
        {
            if (settings.CalculationMode == OffsetWallCalculationMode.Smart)
            {
                CalculateSmartTopOffset(activeView, item, settings);
                return;
            }

            CalculateLegacyTopOffset(activeView, item, settings);
        }

        private static void CalculateLegacyTopOffset(View? activeView, WallWorkItem item, OffsetWallSettings settings)
        {
            if (!TryGetZBounds(item.Wall, activeView, null, out _, out double wallMaxZ)
                || !TryGetCurrentTopOffset(item.Wall, out double currentTopOffset))
            {
                return;
            }

            List<double> floorDeltas = item.StructuralFloors
                .Select(x => TryGetBoundingBoxBottomZInHost(x, activeView, out double bottomZ) ? bottomZ - wallMaxZ : (double?)null)
                .Where(x => x.HasValue)
                .Select(x => x!.Value)
                .ToList();

            List<double> frameDeltas = item.StructuralFrames
                .Select(x => TryGetBoundingBoxBottomZInHost(x, activeView, out double bottomZ) ? bottomZ - wallMaxZ : (double?)null)
                .Where(x => x.HasValue)
                .Select(x => x!.Value)
                .ToList();

            var offsets = OffsetWallTopOffsetCalculator.Calculate(
                floorDeltas, frameDeltas, currentTopOffset,
                settings.TopOffsetAdditionMillimeters, OffsetWallCalculationMode.Legacy);
            SetCalculatedTopOffsets(item, offsets.Wall, offsets.Frame);
        }

        private static void CalculateSmartTopOffset(View? activeView, WallWorkItem item, OffsetWallSettings settings)
        {
            if (!TryGetWallTopConstraintElevation(item.Wall, out double wallTopElevation))
            {
                return;
            }

            if (!TryGetCurrentTopOffset(item.Wall, out double currentTopOffset))
            {
                return;
            }

            List<double> floorOffsets = item.StructuralFloors
                .Select(x => TryGetStructuralBottomZInHost(x, activeView, out double bottomZ) ? wallTopElevation - bottomZ : (double?)null)
                .Where(x => x.HasValue)
                .Select(x => x!.Value)
                .ToList();

            List<double> frameOffsets = item.StructuralFrames
                .Select(x => TryGetStructuralBottomZInHost(x, activeView, out double bottomZ) ? wallTopElevation - bottomZ : (double?)null)
                .Where(x => x.HasValue)
                .Select(x => x!.Value)
                .ToList();

            var offsets = OffsetWallTopOffsetCalculator.Calculate(
                floorOffsets, frameOffsets, currentTopOffset,
                settings.TopOffsetAdditionMillimeters, OffsetWallCalculationMode.Smart);
            SetCalculatedTopOffsets(item, offsets.Wall, offsets.Frame);
        }

        private static void SetCalculatedTopOffsets(
            WallWorkItem item,
            OffsetWallTopOffsetCalculator.Result? wall,
            OffsetWallTopOffsetCalculator.Result? frame)
        {
            if (frame is { } frameOffset)
            {
                item.FrameOffsetDistance = frameOffset.Distance;
                item.FrameTopOffset = frameOffset.Target;
                item.FrameTopOffsetDelta = frameOffset.Delta;
                item.HasFrameOffset = frameOffset.HasOffset;
            }

            if (wall is { } wallOffset)
            {
                item.OffsetDistance = wallOffset.Distance;
                item.TopOffset = wallOffset.Target;
                item.TopOffsetDelta = wallOffset.Delta;
                item.HasOffset = wallOffset.HasOffset;
            }
        }

        private static bool TryGetCurrentTopOffset(Wall wall, out double topOffset)
        {
            topOffset = 0;

            try
            {
                Parameter? parameter = wall.get_Parameter(BuiltInParameter.WALL_TOP_OFFSET);
                if (parameter is null)
                {
                    return false;
                }

                topOffset = parameter.AsDouble();
                return true;
            }
            catch
            {
                return false;
            }
        }

        private static bool TryGetWallTopConstraintElevation(Wall wall, out double elevation)
        {
            elevation = 0;

            try
            {
                ElementId topLevelId = wall.get_Parameter(BuiltInParameter.WALL_HEIGHT_TYPE)?.AsElementId()
                    ?? ElementId.InvalidElementId;
                if (topLevelId == ElementId.InvalidElementId || wall.Document.GetElement(topLevelId) is not Level topLevel)
                {
                    return false;
                }

                elevation = topLevel.Elevation;
                return true;
            }
            catch
            {
                return false;
            }
        }

        private static double MillimetersToFeet(double millimeters)
        {
            return millimeters / OffsetWallConstants.MillimetersPerFoot;
        }

        private static bool TryGetStructuralBottomZInHost(StructureElementRef reference, View? activeView, out double bottomZ)
        {
            if (TryGetStructuralParameterBottomZ(reference.Element, out double parameterBottomZ))
            {
                bottomZ = TransformZToHost(parameterBottomZ, reference.LinkToHostTransform);
                return true;
            }

            return TryGetBottomZInHost(reference, activeView, out bottomZ);
        }

        private static bool TryGetBoundingBoxBottomZInHost(StructureElementRef reference, View? activeView, out double bottomZ)
        {
            return TryGetZBounds(
                reference.Element,
                reference.IsLinked ? null : activeView,
                reference.LinkToHostTransform,
                out bottomZ,
                out _
            );
        }

        private static bool TryGetStructuralParameterBottomZ(Element element, out double bottomZ)
        {
            bottomZ = 0;

            if (element is Floor)
            {
                try
                {
                    Level? level = element.Document.GetElement(element.LevelId) as Level;
                    Parameter? heightAboveLevel = element.get_Parameter(BuiltInParameter.FLOOR_HEIGHTABOVELEVEL_PARAM);
                    Parameter? thickness = element.get_Parameter(BuiltInParameter.FLOOR_ATTR_THICKNESS_PARAM);
                    if (level is not null && heightAboveLevel is not null && thickness is not null)
                    {
                        bottomZ = level.Elevation + heightAboveLevel.AsDouble() - thickness.AsDouble();
                        return true;
                    }
                }
                catch
                {
                    return false;
                }
            }

            if (element is FamilyInstance
                && element.Category?.Id.ToLong() == (long)BuiltInCategory.OST_StructuralFraming)
            {
                try
                {
                    Parameter? bottomElevation = element.get_Parameter(BuiltInParameter.STRUCTURAL_ELEVATION_AT_BOTTOM);
                    if (bottomElevation is not null)
                    {
                        bottomZ = bottomElevation.AsDouble();
                        return true;
                    }
                }
                catch
                {
                    return false;
                }
            }

            return false;
        }

        private static double TransformZToHost(double z, Transform? linkToHostTransform)
        {
            if (linkToHostTransform is null || linkToHostTransform.IsIdentity)
            {
                return z;
            }

            return linkToHostTransform.OfPoint(new XYZ(0, 0, z)).Z;
        }

        private static bool TryGetBottomZInHost(StructureElementRef reference, View? activeView, out double bottomZ)
        {
            return TryGetZBounds(
                reference.Element,
                reference.IsLinked ? null : activeView,
                reference.LinkToHostTransform,
                out bottomZ,
                out _
            );
        }

        private static bool TryGetZBounds(Element element, View? view, Transform? transform, out double minZ, out double maxZ)
        {
            minZ = 0;
            maxZ = 0;

            BoundingBoxXYZ? bbox = null;
            try
            {
                bbox = element.get_BoundingBox(view) ?? element.get_BoundingBox(null);
            }
            catch
            {
                try
                {
                    bbox = element.get_BoundingBox(null);
                }
                catch
                {
                    bbox = null;
                }
            }

            if (bbox is null)
            {
                return false;
            }

            List<XYZ> corners = GetBoundingBoxCorners(bbox);
            if (transform is not null && !transform.IsIdentity)
            {
                corners = corners.Select(transform.OfPoint).ToList();
            }

            minZ = corners.Min(x => x.Z);
            maxZ = corners.Max(x => x.Z);
            return true;
        }

        private static BoundingBoxIntersectsFilter? CreateBoundingBoxIntersectsFilter(
            Element element,
            View? activeView,
            Transform? transform,
            double tolerance)
        {
            BoundingBoxXYZ? bbox = null;
            try
            {
                bbox = element.get_BoundingBox(activeView) ?? element.get_BoundingBox(null);
            }
            catch
            {
                try
                {
                    bbox = element.get_BoundingBox(null);
                }
                catch
                {
                    bbox = null;
                }
            }

            if (bbox is null)
            {
                return null;
            }

            List<XYZ> corners = GetBoundingBoxCorners(bbox);
            if (transform is not null && !transform.IsIdentity)
            {
                corners = corners.Select(transform.OfPoint).ToList();
            }

            XYZ min = new(
                corners.Min(x => x.X) - tolerance,
                corners.Min(x => x.Y) - tolerance,
                corners.Min(x => x.Z) - tolerance
            );
            XYZ max = new(
                corners.Max(x => x.X) + tolerance,
                corners.Max(x => x.Y) + tolerance,
                corners.Max(x => x.Z) + tolerance
            );

            return new BoundingBoxIntersectsFilter(new Outline(min, max), tolerance);
        }

        private static List<XYZ> GetBoundingBoxCorners(BoundingBoxXYZ bbox)
        {
            XYZ min = bbox.Min;
            XYZ max = bbox.Max;
            return
            [
                new XYZ(min.X, min.Y, min.Z),
                new XYZ(min.X, min.Y, max.Z),
                new XYZ(min.X, max.Y, min.Z),
                new XYZ(min.X, max.Y, max.Z),
                new XYZ(max.X, min.Y, min.Z),
                new XYZ(max.X, min.Y, max.Z),
                new XYZ(max.X, max.Y, min.Z),
                new XYZ(max.X, max.Y, max.Z)
            ];
        }

        private static Solid? GetElementSolid(Element element)
        {
            try
            {
                return element.GetUnionSolid(new Options
                {
                    DetailLevel = ViewDetailLevel.Fine,
                    IncludeNonVisibleObjects = false
                });
            }
            catch
            {
                return null;
            }
        }

        private static Solid? TransformSolid(Solid? solid, Transform? transform)
        {
            if (solid is null)
            {
                return null;
            }

            if (transform is null || transform.IsIdentity)
            {
                return solid;
            }

            try
            {
                return SolidUtils.CreateTransformed(solid, transform);
            }
            catch
            {
                return null;
            }
        }

        private static bool SolidsIntersect(Solid solid1, Solid solid2, double volumeTolerance = OffsetWallConstants.GeometryTolerance)
        {
            if (solid1.Volume <= OffsetWallConstants.GeometryTolerance || solid2.Volume <= OffsetWallConstants.GeometryTolerance)
            {
                return false;
            }

            try
            {
                Solid intersection = BooleanOperationsUtils.ExecuteBooleanOperation(solid1, solid2, BooleanOperationsType.Intersect);
                return intersection.Volume > volumeTolerance;
            }
            catch
            {
                return CurvesIntersectSolid(solid1, solid2) || CurvesIntersectSolid(solid2, solid1);
            }
        }

        private static bool CurvesIntersectSolid(Solid curveSource, Solid solidToCheck)
        {
            try
            {
                SolidCurveIntersectionOptions options = new()
                {
                    ResultType = SolidCurveIntersectionMode.CurveSegmentsInside
                };

                foreach (Face face in curveSource.Faces)
                {
                    foreach (CurveLoop loop in face.GetEdgesAsCurveLoops())
                    {
                        foreach (Curve curve in loop)
                        {
                            SolidCurveIntersection intersection = solidToCheck.IntersectWithCurve(curve, options);
                            if (intersection.SegmentCount > 0)
                            {
                                return true;
                            }
                        }
                    }
                }
            }
            catch
            {
                return false;
            }

            return false;
        }

        private static List<LinkContext> GetSelectedLinkContexts(Document doc, IReadOnlyCollection<long> selectedLinkInstanceIds)
        {
            HashSet<long> selectedIds = [.. selectedLinkInstanceIds];
            if (selectedIds.Count == 0)
            {
                return [];
            }

            return new FilteredElementCollector(doc)
                .WhereElementIsNotElementType()
                .OfClass(typeof(RevitLinkInstance))
                .Cast<RevitLinkInstance>()
                .Where(x => selectedIds.Contains(x.Id.ToLong()) && x.GetLinkDocument() is not null)
                .Select(x => new LinkContext(
                    x.Id.ToLong(),
                    x.Name ?? $"Link {x.Id.ToLong()}",
                    x.GetLinkDocument(),
                    x.GetTotalTransform()
                ))
                .ToList();
        }

        private static OffsetWallReportItem CreateReport(WallWorkItem item, int code, string type, string message)
        {
            return new OffsetWallReportItem(
                code,
                item.Wall.Id.ToLong(),
                type,
                "Tool",
                item.Wall.Category?.Name ?? "Wall",
                message,
                item.CurrentModelRelatedIds
            );
        }

        private static string IntersectionMessage(WallWorkItem item)
        {
            return Translate("OffsetWall_IntersectionCounts", item.CurrentModelIntersectionCount, item.LinkedModelIntersectionCount);
        }

        private static IReadOnlyList<OffsetWallElementItem> RefreshWallItems(
            Document doc,
            IReadOnlyList<OffsetWallElementItem> inputWalls)
        {
            return RefreshWallItems(doc, inputWalls.Select(x => x.ElementId));
        }

        private static IReadOnlyList<OffsetWallElementItem> RefreshWallItems(
            Document doc,
            IReadOnlyList<OffsetWallElementItem> inputWalls,
            IReadOnlyList<WallWorkItem> workItems)
        {
            Dictionary<long, WallWorkItem> workItemByInputId = workItems
                .GroupBy(x => x.OriginalElementId)
                .ToDictionary(x => x.Key, x => x.Last());

            List<long> wallIds = [];
            Dictionary<long, string> referencesByWallId = [];
            foreach (OffsetWallElementItem input in inputWalls)
            {
                if (workItemByInputId.TryGetValue(input.ElementId, out WallWorkItem? workItem)
                    && workItem.Wall.IsValidObject)
                {
                    long wallId = workItem.Wall.Id.ToLong();
                    wallIds.Add(wallId);
                    referencesByWallId[wallId] = string.Join(" • ", workItem.StructuralFrames.Concat(workItem.StructuralFloors)
                        .Where(reference => reference.Element.IsValidObject)
                        .Select(reference => reference.DisplayName)
                        .Distinct());
                }
                else
                {
                    wallIds.Add(input.ElementId);
                }
            }

            IReadOnlyList<OffsetWallElementItem> refreshed = RefreshWallItems(doc, wallIds);
            foreach (OffsetWallElementItem wall in refreshed)
            {
                if (referencesByWallId.TryGetValue(wall.ElementId, out string? references) && references.Length > 0)
                    wall.StructuralReferences = references;
            }

            return refreshed;
        }

        private static IReadOnlyList<OffsetWallElementItem> RefreshWallItems(Document doc, IEnumerable<long> wallIds)
        {
            List<OffsetWallElementItem> refreshed = [];
            foreach (long wallId in wallIds.Distinct())
            {
                if (doc.GetElement(RevitElementId.Create(wallId)) is Wall wall
                    && TryCreateWallItem(doc, wall, out OffsetWallElementItem? item)
                    && item is not null)
                {
                    refreshed.Add(item);
                }
            }

            return refreshed;
        }

        private static bool TryCreateWallItem(Document doc, Wall wall, out OffsetWallElementItem? item)
        {
            item = null;
            if (!TryGetOffsetWallValidationMessage(wall, out _))
            {
                return false;
            }

            try
            {
                Parameter? topOffsetParameter = wall.get_Parameter(BuiltInParameter.WALL_TOP_OFFSET);
                double? topOffsetMillimeters = topOffsetParameter?.AsDouble() * OffsetWallConstants.MillimetersPerFoot;

                string levelName = GetWallLevelName(doc, wall);
                item = new OffsetWallElementItem(
                    wall.Id.ToLong(),
                    wall.UniqueId,
                    wall.Name ?? $"Wall {wall.Id.ToLong()}",
                    levelName,
                    topOffsetMillimeters,
                    wall.Category?.Name ?? "Walls"
                );
                return true;
            }
            catch
            {
                return false;
            }
        }

        private static string GetWallLevelName(Document doc, Wall wall)
        {
            try
            {
                ElementId levelId = wall.get_Parameter(BuiltInParameter.WALL_BASE_CONSTRAINT)?.AsElementId()
                    ?? wall.LevelId;

                if (levelId != ElementId.InvalidElementId && doc.GetElement(levelId) is Level level)
                {
                    return level.Name;
                }
            }
            catch
            {
                // Fall through to empty level name.
            }

            return string.Empty;
        }

        private static bool TryGetOffsetWallValidationMessage(Wall wall, out string message)
        {
            message = string.Empty;

            try
            {
                if (wall.WallType?.Kind != WallKind.Basic)
                {
                    message = Translate("OffsetWall_BasicWallsOnly");
                    return false;
                }

                ElementId topConstraintId = wall.get_Parameter(BuiltInParameter.WALL_HEIGHT_TYPE)?.AsElementId()
                    ?? ElementId.InvalidElementId;
                if (topConstraintId == ElementId.InvalidElementId || topConstraintId.ToLong() == -1)
                {
                    message = Translate("OffsetWall_NoTopLevel");
                    return false;
                }

                int isTopAttached = wall.get_Parameter(BuiltInParameter.WALL_TOP_IS_ATTACHED)?.AsInteger() ?? 0;
                if (isTopAttached != 0)
                {
                    message = Translate("OffsetWall_TopAttached");
                    return false;
                }

                int isStructural = wall.get_Parameter(BuiltInParameter.WALL_STRUCTURAL_SIGNIFICANT)?.AsInteger() ?? 0;
                if (isStructural != 0)
                {
                    message = Translate("OffsetWall_SkippedStructural");
                    return false;
                }
            }
            catch (Exception ex)
            {
                message = Translate("OffsetWall_ValidateFailed", ex.Message);
                return false;
            }

            return true;
        }

        private static bool HasModifiedTopOffset(Wall wall)
        {
            try
            {
                Parameter? topOffsetParameter = wall.get_Parameter(BuiltInParameter.WALL_TOP_OFFSET);
                return topOffsetParameter is not null
                    && Math.Abs(topOffsetParameter.AsDouble()) > OffsetWallConstants.GeometryTolerance;
            }
            catch
            {
                return true;
            }
        }

        private static bool IsSupportedStructuralFrame(Element element)
        {
            if (element is not FamilyInstance instance)
            {
                return false;
            }

            if (element.Category?.Id.ToLong() != (long)BuiltInCategory.OST_StructuralFraming)
            {
                return false;
            }

            try
            {
                if (instance.Symbol?.Family?.IsInPlace == true)
                {
                    return false;
                }

                double end0 = instance.get_Parameter(BuiltInParameter.STRUCTURAL_BEAM_END0_ELEVATION)?.AsDouble() ?? 0;
                double end1 = instance.get_Parameter(BuiltInParameter.STRUCTURAL_BEAM_END1_ELEVATION)?.AsDouble() ?? 0;
                return Math.Abs(end1 - end0) <= 1e-6;
            }
            catch
            {
                return false;
            }
        }

        private static bool IsStructuralFloor(Element element)
        {
            if (element is not Floor)
            {
                return false;
            }

            try
            {
                return element.get_Parameter(BuiltInParameter.FLOOR_PARAM_IS_STRUCTURAL)?.AsInteger() == 1;
            }
            catch
            {
                return false;
            }
        }

        private static void UpdateProgress(ProgressViewModel progress, int current, int total, string status)
        {
            int value = total <= 0 ? 0 : current * 100 / total;
#if REVIT_NETFRAMEWORK
            progress.UpdateProgress(value, status);
#else
            System.Windows.Application.Current?.Dispatcher.Invoke(
                () => progress.UpdateProgress(value, status),
                DispatcherPriority.Background
            );
#endif
        }

        private sealed class WallWorkItem
        {
            public WallWorkItem(Wall wall)
            {
                Wall = wall;
                OriginalElementId = wall.Id.ToLong();
            }

            public long OriginalElementId { get; }
            public Wall Wall { get; private set; }
            public Solid? Solid { get; set; }
            public double TopOffset { get; set; }
            public double TopOffsetDelta { get; set; }
            public double OffsetDistance { get; set; }
            public double FrameTopOffset { get; set; }
            public double FrameTopOffsetDelta { get; set; }
            public double FrameOffsetDistance { get; set; }
            public bool HasOffset { get; set; }
            public bool HasFrameOffset { get; set; }
            public bool OffsetApplied { get; set; }
            public bool ProfileEdited { get; set; }
            public string ProfileEditMessage { get; set; } = string.Empty;
            public IReadOnlyList<StructureElementRef> StructureRefs { get; private set; } = [];

            public IEnumerable<StructureElementRef> StructuralFrames => StructureRefs.Where(x => IsSupportedStructuralFrame(x.Element));
            public IEnumerable<StructureElementRef> StructuralFloors => StructureRefs.Where(x => IsStructuralFloor(x.Element));

            public int CurrentModelIntersectionCount => StructureRefs.Count(x => !x.IsLinked);
            public int LinkedModelIntersectionCount => StructureRefs.Count(x => x.IsLinked);
            public IReadOnlyList<long> CurrentModelRelatedIds => StructureRefs
                .Where(x => !x.IsLinked)
                .Select(x => x.Element.Id.ToLong())
                .Distinct()
                .ToList();

            public void SetStructureRefs(IEnumerable<StructureElementRef> refs)
            {
                StructureRefs = refs.ToList();
            }

            public void ReplaceWall(Wall wall)
            {
                Wall = wall;
            }
        }

        private abstract class HostedInsertSnapshot
        {
            protected HostedInsertSnapshot(ElementId elementId)
            {
                ElementId = elementId;
            }

            public ElementId ElementId { get; }
        }

        private sealed class HostedOpeningSnapshot : HostedInsertSnapshot
        {
            public HostedOpeningSnapshot(ElementId elementId, XYZ pointStart, XYZ pointEnd)
                : base(elementId)
            {
                PointStart = pointStart;
                PointEnd = pointEnd;
            }

            public XYZ PointStart { get; }
            public XYZ PointEnd { get; }
        }

        private sealed class HostedFamilyInsertSnapshot : HostedInsertSnapshot
        {
            public HostedFamilyInsertSnapshot(
                ElementId elementId,
                XYZ locationPoint,
                FamilySymbol symbol,
                Level level,
                double? sillHeight,
                bool facingFlipped,
                bool handFlipped)
                : base(elementId)
            {
                LocationPoint = locationPoint;
                Symbol = symbol;
                Level = level;
                SillHeight = sillHeight;
                FacingFlipped = facingFlipped;
                HandFlipped = handFlipped;
            }

            public XYZ LocationPoint { get; }
            public FamilySymbol Symbol { get; }
            public Level Level { get; }
            public double? SillHeight { get; }
            public bool FacingFlipped { get; }
            public bool HandFlipped { get; }
        }

        private sealed class StructureElementRef
        {
            private StructureElementRef(Element element, Transform? linkToHostTransform, string? linkName = null)
            {
                Element = element;
                LinkToHostTransform = linkToHostTransform;
                LinkName = linkName;
            }

            public Element Element { get; }
            public Transform? LinkToHostTransform { get; }
            public string? LinkName { get; }
            public bool IsLinked => LinkToHostTransform is not null;
            public string DisplayName => $"{LinkName}{(LinkName is null ? "" : " / ")}{Element.Name} [{Element.Id.ToLong()}]";

            public static StructureElementRef CreateCurrent(Element element)
            {
                return new StructureElementRef(element, null);
            }

            public static StructureElementRef CreateLinked(Element element, LinkContext context)
            {
                return new StructureElementRef(element, context.Transform, context.Name);
            }
        }

        private sealed record LinkContext(long LinkInstanceId, string Name, Document Document, Transform Transform);

        private sealed class WallSelectionFilter : ISelectionFilter
        {
            private readonly HashSet<long> _excludedIds;

            public WallSelectionFilter(IEnumerable<long> excludedIds)
            {
                _excludedIds = [.. excludedIds];
            }

            public bool AllowElement(Element elem)
            {
                return elem is Wall wall
                    && !_excludedIds.Contains(elem.Id.ToLong())
                    && TryGetOffsetWallValidationMessage(wall, out _);
            }

            public bool AllowReference(Reference reference, XYZ position)
            {
                return true;
            }
        }

        private sealed class OffsetWallFailurePreprocessor : IFailuresPreprocessor
        {
            public List<OffsetWallReportItem> Reports { get; } = [];

            public FailureProcessingResult PreprocessFailures(FailuresAccessor failuresAccessor)
            {
                try
                {
                    FailureHandlingOptions options = failuresAccessor.GetFailureHandlingOptions();
                    failuresAccessor.SetFailureHandlingOptions(options.SetClearAfterRollback(true));
                }
                catch
                {
                    // Some failure accessors do not allow option changes at this point.
                }

                IList<FailureMessageAccessor> failures = failuresAccessor.GetFailureMessages();
                if (failures.Count == 0)
                {
                    return FailureProcessingResult.Continue;
                }

                foreach (FailureMessageAccessor failure in failures)
                {
                    FailureDefinitionId failureId = failure.GetFailureDefinitionId();
                    FailureSeverity severity;

                    try
                    {
                        severity = failure.GetSeverity();
                    }
                    catch
                    {
                        AddFailureReport(failure, "Fail", Translate("Report_PrefixFailed", SafeFailureDescription(failure)));
                        return FailureProcessingResult.ProceedWithRollBack;
                    }

                    if (severity == FailureSeverity.Warning)
                    {
                        if (failureId != BuiltInFailures.OverlapFailures.WallsOverlap)
                        {
                            AddFailureReport(failure, "Warning", Translate("Report_PrefixWarning", SafeFailureDescription(failure)));
                        }

                        try
                        {
                            failuresAccessor.DeleteWarning(failure);
                        }
                        catch
                        {
                            return FailureProcessingResult.ProceedWithRollBack;
                        }

                        continue;
                    }

                    AddFailureReport(failure, "Fail", Translate("Report_PrefixFailed", SafeFailureDescription(failure)));
                    return FailureProcessingResult.ProceedWithRollBack;
                }

                return FailureProcessingResult.Continue;
            }

            private void AddFailureReport(FailureMessageAccessor failure, string type, string message)
            {
                List<long> failingIds = SafeFailingElementIds(failure);
                long mainId = failingIds.FirstOrDefault();
                List<long> relatedIds = failingIds.Skip(1)
                    .Concat(SafeAdditionalElementIds(failure))
                    .Where(x => x > 0)
                    .Distinct()
                    .ToList();

                Reports.Add(new OffsetWallReportItem(
                    0,
                    mainId,
                    type,
                    "Revit",
                    string.Empty,
                    message,
                    relatedIds
                ));
            }

            private static string SafeFailureDescription(FailureMessageAccessor failure)
            {
                try
                {
                    return failure.GetDescriptionText();
                }
                catch
                {
                    return Translate("OffsetWall_RevitFailureUnknown");
                }
            }

            private static List<long> SafeFailingElementIds(FailureMessageAccessor failure)
            {
                try
                {
                    return SafeElementIds(failure.GetFailingElementIds());
                }
                catch
                {
                    return [];
                }
            }

            private static List<long> SafeAdditionalElementIds(FailureMessageAccessor failure)
            {
                try
                {
                    return SafeElementIds(failure.GetAdditionalElementIds());
                }
                catch
                {
                    return [];
                }
            }

            private static List<long> SafeElementIds(ICollection<ElementId> elementIds)
            {
                try
                {
                    return elementIds.Select(x => x.ToLong()).ToList();
                }
                catch
                {
                    return [];
                }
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
