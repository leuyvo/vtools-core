// Project: vtools-core
// Component: Shaded On Plane
// Purpose: Uses the Revit view's sun position to generate shaded geometry on a selected level.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Autodesk.Revit.UI.Selection;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Threading;
using VToolsV4.Core;
using VToolsV4.Core._Class;
using VToolsV4.Core.Constants;
using VToolsV4.Core.Extensions;
using VToolsV4.Core.ViewModels;
using VToolsV4.Core.Views;
using VToolsV4.ShadedOnPlane.Models;
using VToolsV4.ShadedOnPlane.Ports;
using WpfApplication = System.Windows.Application;
using RevitApplication = Autodesk.Revit.ApplicationServices.Application;
using static VToolsV4.Core.LocalizationManager;

namespace VToolsV4.ShadedOnPlane.Infrastructure
{
    public sealed class RevitShadedOnPlaneGateway : IShadedOnPlaneGateway
    {
        private const double MinimumSolidVolume = 1e-9;
        private const double ShadingThicknessFeet = 10.0 / 304.8;
        private const string DirectShapeApplicationId = "VToolsV4.Shading_On_GroundPlane";

        private static readonly HashSet<long> AllowableCategoryIds =
        [
            (long)BuiltInCategory.OST_Floors,
            (long)BuiltInCategory.OST_Walls,
            (long)BuiltInCategory.OST_Columns,
            (long)BuiltInCategory.OST_StructuralColumns,
            (long)BuiltInCategory.OST_GenericModel,
            (long)BuiltInCategory.OST_Roofs,
            (long)BuiltInCategory.OST_RoofSoffit,
            (long)BuiltInCategory.OST_Ceilings,
            (long)BuiltInCategory.OST_Doors,
            (long)BuiltInCategory.OST_Windows,
            (long)BuiltInCategory.OST_StructuralFraming
        ];

        private readonly IRevitContext _context;
        private Document? _document;

        public RevitShadedOnPlaneGateway(IRevitContext context)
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

        public Task<ExecutorResult<ShadedOnPlaneStartupData>> LoadStartupDataAsync()
        {
            return _context.Executor.RunAsync(app =>
            {
                Document? doc = app.ActiveUIDocument?.Document;
                if (doc is null)
                {
                    return ExecutorResult<ShadedOnPlaneStartupData>.Failure(Translate("Common_NoActiveDocument"));
                }

                if (_document is not null && !_document.Equals(doc))
                {
                    return ExecutorResult<ShadedOnPlaneStartupData>.Failure(Translate("ShadedOnPlane_ModelChanged"));
                }

                _document = doc;

                try
                {
                    List<Level> revitLevels = new FilteredElementCollector(doc)
                        .OfClass(typeof(Level))
                        .Cast<Level>()
                        .OrderBy(x => x.ProjectElevation)
                        .ToList();

                    IReadOnlyList<NamedElementOption> levels = revitLevels
                        .Select(x => new NamedElementOption
                        {
                            ElementId = x.Id.ToLong(),
                            Name = x.Name,
                            ElevationMeters = UnitUtils.ConvertFromInternalUnits(x.ProjectElevation, UnitTypeId.Meters)
                        })
                        .ToList();

                    View activeView = doc.ActiveView;
                    long defaultLevelId = FindDefaultLevelId(activeView, revitLevels);
                    return ExecutorResult<ShadedOnPlaneStartupData>.Success(new ShadedOnPlaneStartupData
                    {
                        Levels = levels,
                        DefaultLevelId = defaultLevelId,
                        ViewName = activeView.Name,
                        SunContext = activeView is View3D view3D ? ReadSunContext(view3D) : null
                    });
                }
                catch (Exception ex)
                {
                    return ExecutorResult<ShadedOnPlaneStartupData>.Failure(ex);
                }
            });
        }

        public Task<ExecutorResult<IReadOnlyList<ShadedOnPlaneElementItem>>> PickElementsAsync()
        {
            return _context.Executor.RunAsync(app =>
            {
                UIDocument? uidoc = app.ActiveUIDocument;
                Document? doc = uidoc?.Document;
                if (uidoc is null || doc is null)
                {
                    return ExecutorResult<IReadOnlyList<ShadedOnPlaneElementItem>>.Failure(Translate("Common_NoActiveDocument"));
                }

                if (_document?.Equals(doc) != true)
                {
                    return ExecutorResult<IReadOnlyList<ShadedOnPlaneElementItem>>.Failure(Translate("ShadedOnPlane_ModelChanged"));
                }

                try
                {
                    IList<Reference> references = uidoc.Selection.PickObjects(
                        ObjectType.Element,
                        new AllowedElementSelectionFilter(),
                        Translate("ShadedOnPlane_PickPrompt"));

                    List<ShadedOnPlaneElementItem> items = [];
                    foreach (Reference reference in references)
                    {
                        Element? element = doc.GetElement(reference);
                        if (element is not null && IsAllowedElement(element))
                        {
                            items.Add(CreateModelItem(doc, element));
                        }
                    }

                    return ExecutorResult<IReadOnlyList<ShadedOnPlaneElementItem>>.Success(items);
                }
                catch (Autodesk.Revit.Exceptions.OperationCanceledException)
                {
                    return ExecutorResult<IReadOnlyList<ShadedOnPlaneElementItem>>.Success([]);
                }
                catch (Exception ex)
                {
                    return ExecutorResult<IReadOnlyList<ShadedOnPlaneElementItem>>.Failure(ex);
                }
            });
        }

        public Task<ExecutorResult<IReadOnlyList<ShadedOnPlaneElementItem>>> PickLinkedElementsAsync()
        {
            return _context.Executor.RunAsync(app =>
            {
                UIDocument? uidoc = app.ActiveUIDocument;
                Document? doc = uidoc?.Document;
                if (uidoc is null || doc is null)
                {
                    return ExecutorResult<IReadOnlyList<ShadedOnPlaneElementItem>>.Failure(Translate("Common_NoActiveDocument"));
                }

                if (_document?.Equals(doc) != true)
                {
                    return ExecutorResult<IReadOnlyList<ShadedOnPlaneElementItem>>.Failure(Translate("ShadedOnPlane_ModelChanged"));
                }

                try
                {
                    IList<Reference> references = uidoc.Selection.PickObjects(
                        ObjectType.LinkedElement,
                        new LinkedElementSelectionFilter(),
                        Translate("ShadedOnPlane_PickLinkedPrompt"));

                    List<ShadedOnPlaneElementItem> items = [];
                    foreach (Reference reference in references)
                    {
                        ShadedOnPlaneElementItem? item = CreateLinkedItem(doc, reference);
                        if (item is not null)
                        {
                            items.Add(item);
                        }
                    }

                    return ExecutorResult<IReadOnlyList<ShadedOnPlaneElementItem>>.Success(items);
                }
                catch (Autodesk.Revit.Exceptions.OperationCanceledException)
                {
                    return ExecutorResult<IReadOnlyList<ShadedOnPlaneElementItem>>.Success([]);
                }
                catch (Exception ex)
                {
                    return ExecutorResult<IReadOnlyList<ShadedOnPlaneElementItem>>.Failure(ex);
                }
            });
        }

        public Task<ExecutorResult<IReadOnlyList<ShadedOnPlaneElementItem>>> GetSelectedElementsAsync()
        {
            return _context.Executor.RunAsync(app =>
            {
                UIDocument? uidoc = app.ActiveUIDocument;
                Document? doc = uidoc?.Document;
                if (uidoc is null || doc is null)
                {
                    return ExecutorResult<IReadOnlyList<ShadedOnPlaneElementItem>>.Failure(Translate("Common_NoActiveDocument"));
                }

                if (_document?.Equals(doc) != true)
                {
                    return ExecutorResult<IReadOnlyList<ShadedOnPlaneElementItem>>.Failure(Translate("ShadedOnPlane_ModelChanged"));
                }

                try
                {
                    List<ShadedOnPlaneElementItem> items = [];
                    foreach (ElementId elementId in uidoc.Selection.GetElementIds())
                    {
                        Element? element = doc.GetElement(elementId);
                        if (element is not null && IsAllowedElement(element))
                        {
                            items.Add(CreateModelItem(doc, element));
                        }
                    }

                    return ExecutorResult<IReadOnlyList<ShadedOnPlaneElementItem>>.Success(items);
                }
                catch (Exception ex)
                {
                    return ExecutorResult<IReadOnlyList<ShadedOnPlaneElementItem>>.Failure(ex);
                }
            });
        }

        public Task<ExecutorResult<ShadedOnPlaneRunResult>> GenerateAsync(
            IReadOnlyList<ShadedOnPlaneElementItem> modelElements,
            IReadOnlyList<ShadedOnPlaneElementItem> linkedElements,
            long levelId,
            ShadedOnPlaneSunContext sunContext)
        {
            return _context.Executor.RunAsync(app =>
            {
                UIDocument? uidoc = app.ActiveUIDocument;
                Document? doc = uidoc?.Document;
                if (uidoc is null || doc is null)
                {
                    return ExecutorResult<ShadedOnPlaneRunResult>.Failure(Translate("Common_NoActiveDocument"));
                }

                if (_document?.Equals(doc) != true)
                {
                    return ExecutorResult<ShadedOnPlaneRunResult>.Failure(Translate("ShadedOnPlane_ModelChanged"));
                }

                if (doc.ActiveView is not View3D activeView)
                {
                    return ExecutorResult<ShadedOnPlaneRunResult>.Failure(Translate("ShadedOnPlane_Only3D"));
                }

                if (ReadSunContext(activeView) != sunContext)
                {
                    return ExecutorResult<ShadedOnPlaneRunResult>.Failure(Translate("ShadedOnPlane_ViewChanged"));
                }

                if (doc.GetElement(RevitElementId.Create(levelId)) is not Level level)
                {
                    return ExecutorResult<ShadedOnPlaneRunResult>.Failure(Translate("ShadedOnPlane_SelectLevel"));
                }

                long levelElementId = level.Id.ToLong();
                string levelName = level.Name;
                double levelElevation = level.ProjectElevation;

                List<ShadedOnPlaneReportItem> reports = [];
                int totalElements = (modelElements?.Count ?? 0) + (linkedElements?.Count ?? 0);
                if (totalElements == 0)
                {
                    return ExecutorResult<ShadedOnPlaneRunResult>.Failure(Translate("ShadedOnPlane_NoInputs"));
                }

                ProgressViewModel progressViewModel = new()
                {
                    Title = Translate("ShadedOnPlane_Title"),
                    Message = Translate("ShadedOnPlane_Calculating"),
                    CanCancel = true,
                    IsIndeterminate = false
                };
                ProgressView progressView = new(progressViewModel);
                progressView.Show();

                TransactionGroup? transactionGroup = null;
                try
                {
                    transactionGroup = new TransactionGroup(doc, Translate("ShadedOnPlane_Title"));
                    transactionGroup.Start();

                    Definition areaDefinition = EnsureAreaParameter(app.Application, doc);

                    Plane groundPlane = Plane.CreateByNormalAndOrigin(
                        XYZ.BasisZ,
                        new XYZ(0, 0, levelElevation));
                    XYZ sunDirection = GetSunDirection(activeView, sunContext);

                    Solid? joinedShadingSolid = null;
                    Dictionary<string, double> sourceAreas = [];
                    int processedElements = 0;
                    int geometryWarnings = 0;

                    foreach (ShadedOnPlaneElementItem item in modelElements ?? [])
                    {
                        processedElements++;
                        if (progressViewModel.IsCancelled)
                        {
                            transactionGroup.RollBack();
                            return ExecutorResult<ShadedOnPlaneRunResult>.Success(CanceledResult(totalElements, processedElements, reports));
                        }

                        Element? element = doc.GetElement(RevitElementId.Create(item.ElementId));
                        double? area = ProcessElement(
                            element,
                            Transform.Identity,
                            groundPlane,
                            sunDirection,
                            ref joinedShadingSolid,
                            reports,
                            ref geometryWarnings,
                            item.DisplayElementId);
                        if (area.HasValue)
                            sourceAreas[item.Key] = _context.ConvertSquareFeetToSquareMeters(area.Value);
                        UpdateProgress(progressViewModel, processedElements, totalElements, reports.Count, Translate("ShadedOnPlane_AnalyzingModel"));
                    }

                    foreach (ShadedOnPlaneElementItem item in linkedElements ?? [])
                    {
                        processedElements++;
                        if (progressViewModel.IsCancelled)
                        {
                            transactionGroup.RollBack();
                            return ExecutorResult<ShadedOnPlaneRunResult>.Success(CanceledResult(totalElements, processedElements, reports));
                        }

                        RevitLinkInstance? linkInstance = doc.GetElement(RevitElementId.Create(item.LinkInstanceId)) as RevitLinkInstance;
                        Document? linkDocument = linkInstance?.GetLinkDocument();
                        Element? linkedElement = linkDocument?.GetElement(RevitElementId.Create(item.LinkedElementId));
                        double? area = ProcessElement(
                            linkedElement,
                            linkInstance?.GetTotalTransform() ?? Transform.Identity,
                            groundPlane,
                            sunDirection,
                            ref joinedShadingSolid,
                            reports,
                            ref geometryWarnings,
                            item.DisplayElementId);
                        if (area.HasValue)
                            sourceAreas[item.Key] = _context.ConvertSquareFeetToSquareMeters(area.Value);
                        UpdateProgress(progressViewModel, processedElements, totalElements, reports.Count, Translate("ShadedOnPlane_AnalyzingLinks"));
                    }

                    if (joinedShadingSolid is null)
                    {
                        transactionGroup.RollBack();
                        return ExecutorResult<ShadedOnPlaneRunResult>.Success(new ShadedOnPlaneRunResult
                        {
                            TotalElements = totalElements,
                            ProcessedElements = processedElements,
                            GeometryWarnings = geometryWarnings,
                            Reports = reports,
                            StatusMessage = Translate("ShadedOnPlane_NoResult")
                        });
                    }

                    UpdateProgress(progressViewModel, totalElements, totalElements, reports.Count, Translate("ShadedOnPlane_CreatingShape"));

                    long createdElementId = 0;
                    string createdCategory = "Generic Models";
                    double shadingArea = ShadedOnPlaneGeometry.CalculateTopFaceArea(joinedShadingSolid);
                    using (Transaction transaction = new(doc, Translate("Undo_ShadedOnPlaneCreate")))
                    {
                        transaction.Start();
                        DirectShape directShape = DirectShape.CreateElement(doc, RevitElementId.Create(BuiltInCategory.OST_GenericModel));
                        createdElementId = directShape.Id.ToLong();
                        createdCategory = CategoryName(directShape);
                        directShape.ApplicationId = DirectShapeApplicationId;
                        directShape.ApplicationDataId = $"{levelElementId}:{Guid.NewGuid():N}";
                        directShape.SetName($"Shaded on plane - {levelName}");
                        directShape.SetShape(new GeometryObject[] { joinedShadingSolid });

                        if (!_context.Api.SetParameter(directShape, areaDefinition, shadingArea))
                        {
                            reports.Add(Fail(4, createdElementId, createdCategory, Translate("ShadedOnPlane_SetAreaFailed")));
                        }

                        transaction.Commit();
                    }

                    TransactionStatus groupStatus = transactionGroup.Assimilate();
                    if (groupStatus != TransactionStatus.Committed)
                    {
                        return ExecutorResult<ShadedOnPlaneRunResult>.Failure(Translate("ShadedOnPlane_CommitFailed"));
                    }

                    reports.Add(Success(
                        10,
                        createdElementId,
                        createdCategory,
                        Translate("ShadedOnPlane_ShapeCreated"),
                        [createdElementId]));

                    progressViewModel.UpdateProgress(100, Translate("Common_Completed"));
                    return ExecutorResult<ShadedOnPlaneRunResult>.Success(new ShadedOnPlaneRunResult
                    {
                        TotalElements = totalElements,
                        ProcessedElements = processedElements,
                        CreatedElements = 1,
                        CreatedElementId = createdElementId,
                        GeometryWarnings = geometryWarnings,
                        ShadingAreaInternal = shadingArea,
                        ShadingAreaSquareMeters = _context.ConvertSquareFeetToSquareMeters(shadingArea),
                        SourceAreas = sourceAreas,
                        Reports = reports,
                        StatusMessage = Translate("ShadedOnPlane_Result", levelName)
                    });
                }
                catch (Exception ex)
                {
                    try
                    {
                        if (transactionGroup?.GetStatus() == TransactionStatus.Started)
                        {
                            transactionGroup.RollBack();
                        }
                    }
                    catch
                    {
                        // Ignore rollback errors and return the original failure.
                    }

                    return ExecutorResult<ShadedOnPlaneRunResult>.Failure(ex);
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
                if (uidoc is null || doc is null || _document?.Equals(doc) != true)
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

        private Definition EnsureAreaParameter(RevitApplication application, Document doc)
        {
            using Transaction transaction = new(doc, Translate("Undo_ShadedOnPlaneParameter"));
            transaction.Start();
            CustomParameter parameter = new()
            {
                CategorySetIds = [(long)BuiltInCategory.OST_GenericModel],
                DataTypeForgeTypeIdText = SpecTypeId.Area.TypeId,
                Description = ParameterConstants.Parameter__Shaded_On_Plane_Shading_Area__Desc,
                GroupForgeTypeIdText = GroupTypeId.Construction.TypeId,
                Name = ParameterConstants.Parameter__Shaded_On_Plane_Shading_Area,
                UserModifiable = true,
                Visible = true,
                Guid = Guid.Parse(ParameterConstants.Parameter__Shaded_On_Plane_Shading_Area__Guid)
            };

            Definition definition = _context.Api.InsertSharedInstanceParameters(
                application,
                doc,
                ParameterConstants.ParameterSharedFilePath(GetRevitVersion()),
                ParameterConstants.Parameter__Shaded_On_Plane_SP_Group_Name,
                parameter);
            transaction.Commit();
            return definition;
        }

        private static double? ProcessElement(
            Element? element,
            Transform transform,
            Plane groundPlane,
            XYZ sunDirection,
            ref Solid? joinedShadingSolid,
            List<ShadedOnPlaneReportItem> reports,
            ref int geometryWarnings,
            long reportElementId)
        {
            if (element is null || !IsAllowedElement(element))
            {
                reports.Add(Fail(2, reportElementId, "Unknown", Translate("ShadedOnPlane_ElementMissing")));
                return null;
            }

            Solid? elementSolid = GetElementSolid(element);
            if (elementSolid is null)
            {
                reports.Add(Fail(5, reportElementId, CategoryName(element), Translate("ShadedOnPlane_NoSolid")));
                return null;
            }

            if (!transform.IsIdentity)
            {
                elementSolid = SolidManager.TransformSolid(elementSolid, transform);
                if (elementSolid is null)
                {
                    reports.Add(Fail(6, reportElementId, CategoryName(element), Translate("ShadedOnPlane_TransformFailed")));
                    return null;
                }
            }

            Solid? shadingSolid = ShadedOnPlaneGeometry.CreateShadingSolid(
                elementSolid,
                groundPlane,
                sunDirection,
                ShadingThicknessFeet,
                out int warnings);
            geometryWarnings += warnings;

            if (shadingSolid is null)
            {
                reports.Add(Fail(7, reportElementId, CategoryName(element), Translate("ShadedOnPlane_CalculationFailed")));
                return null;
            }

            Solid? joined = ShadedOnPlaneGeometry.JoinSolids(joinedShadingSolid, shadingSolid);
            if (joined is null)
            {
                reports.Add(Fail(8, reportElementId, CategoryName(element), Translate("ShadedOnPlane_SolidJoinFailed")));
                return null;
            }

            joinedShadingSolid = joined;
            return ShadedOnPlaneGeometry.CalculateTopFaceArea(shadingSolid);
        }

        private static Solid? GetElementSolid(Element element)
        {
            Options options = new()
            {
                DetailLevel = ViewDetailLevel.Fine,
                IncludeNonVisibleObjects = false
            };

            List<Solid> solids = SolidManager.GetSolidsFromElement(element, options)
                .Where(x => x is not null && x.Volume > MinimumSolidVolume)
                .ToList();
            if (solids.Count == 0)
            {
                return null;
            }

            Solid? result = null;
            foreach (Solid solid in solids)
            {
                result = ShadedOnPlaneGeometry.JoinSolids(result, solid) ?? result;
            }

            return result;
        }

        private static ShadedOnPlaneSunContext ReadSunContext(View3D view)
        {
            SunAndShadowSettings sunSettings = view.SunAndShadowSettings;
            double frame = sunSettings.ActiveFrame;
            return new ShadedOnPlaneSunContext(view.UniqueId, sunSettings.GetFrameAltitude(frame), sunSettings.GetFrameAzimuth(frame));
        }

        private static XYZ GetSunDirection(View view, ShadedOnPlaneSunContext sunContext)
        {
            XYZ initialDirection = XYZ.BasisY;

            Transform altitudeRotation = Transform.CreateRotation(XYZ.BasisX, sunContext.Altitude);
            XYZ altitudeDirection = altitudeRotation.OfVector(initialDirection);

            double actualAzimuth = 2 * Math.PI - sunContext.Azimuth;
            Transform azimuthRotation = Transform.CreateRotation(XYZ.BasisZ, actualAzimuth);
            XYZ sunDirection = azimuthRotation.OfVector(altitudeDirection);

            Element? projectBasePoint = new FilteredElementCollector(view.Document)
                .OfCategory(BuiltInCategory.OST_ProjectBasePoint)
                .WhereElementIsNotElementType()
                .FirstElement();
            double angleToTrueNorth = projectBasePoint?
                .get_Parameter(BuiltInParameter.BASEPOINT_ANGLETON_PARAM)?
                .AsDouble() ?? 0;

            if (!angleToTrueNorth.IsAlmostEqualTo(0))
            {
                Transform trueNorthRotation = Transform.CreateRotation(XYZ.BasisZ, angleToTrueNorth);
                sunDirection = trueNorthRotation.OfVector(sunDirection);
            }

            return sunDirection;
        }

        private static long FindDefaultLevelId(View? activeView, IReadOnlyList<Level> levels)
        {
            if (levels.Count == 0)
            {
                return 0;
            }

            double groundPlaneHeight = activeView?.SunAndShadowSettings?.GroundPlaneHeight ?? levels[0].ProjectElevation;
            Level? level = levels.FirstOrDefault(x => x.ProjectElevation.IsAlmostEqualTo(groundPlaneHeight));
            return (level ?? levels[0]).Id.ToLong();
        }

        private static ShadedOnPlaneElementItem CreateModelItem(Document doc, Element element)
        {
            return new ShadedOnPlaneElementItem
            {
                ElementId = element.Id.ToLong(),
                Source = "Model",
                SourceDocument = doc.Title,
                Category = CategoryName(element),
                Name = ElementName(element),
                Key = $"M:{element.Id.ToLong()}"
            };
        }

        private static ShadedOnPlaneElementItem? CreateLinkedItem(Document hostDocument, Reference reference)
        {
            if (hostDocument.GetElement(reference.ElementId) is not RevitLinkInstance linkInstance)
            {
                return null;
            }

            Document? linkDocument = linkInstance.GetLinkDocument();
            Element? linkedElement = linkDocument?.GetElement(reference.LinkedElementId);
            if (linkedElement is null || !IsAllowedElement(linkedElement))
            {
                return null;
            }

            return new ShadedOnPlaneElementItem
            {
                ElementId = linkInstance.Id.ToLong(),
                LinkInstanceId = linkInstance.Id.ToLong(),
                LinkedElementId = linkedElement.Id.ToLong(),
                Source = "Link",
                SourceDocument = linkDocument?.Title ?? linkInstance.Name,
                Category = CategoryName(linkedElement),
                Name = ElementName(linkedElement),
                Key = $"L:{linkInstance.Id.ToLong()}:{linkedElement.Id.ToLong()}"
            };
        }

        private static bool IsAllowedElement(Element element)
        {
            return element.Category is not null && AllowableCategoryIds.Contains(element.Category.Id.ToLong());
        }

        private static string CategoryName(Element element)
        {
            return element.Category?.Name ?? "Unknown";
        }

        private static string ElementName(Element element)
        {
            return string.IsNullOrWhiteSpace(element.Name)
                ? $"Element {element.Id.ToLong()}"
                : element.Name;
        }

        private static void UpdateProgress(
            ProgressViewModel progress,
            int processed,
            int total,
            int reportCount,
            string status)
        {
            int percent = total == 0 ? 0 : Math.Min(99, processed * 100 / total);
            progress.UpdateProgress(percent, Translate("ShadedOnPlane_Progress", status, processed, total, reportCount));
#if !REVIT_NETFRAMEWORK
            WpfApplication.Current?.Dispatcher.Invoke(
                DispatcherPriority.Background,
                new Action(() => { }));
#endif
        }

        private static ShadedOnPlaneRunResult CanceledResult(
            int totalElements,
            int processedElements,
            IReadOnlyList<ShadedOnPlaneReportItem> reports)
        {
            return new ShadedOnPlaneRunResult
            {
                TotalElements = totalElements,
                ProcessedElements = processedElements,
                WasCanceled = true,
                Reports = reports,
                StatusMessage = Translate("Common_CanceledNoChanges")
            };
        }

        private static ShadedOnPlaneReportItem Fail(int code, long elementId, string category, string message)
        {
            return new ShadedOnPlaneReportItem(code, elementId, "Missing", "Tool", category, message);
        }

        private static ShadedOnPlaneReportItem Success(
            int code,
            long elementId,
            string category,
            string message,
            IReadOnlyList<long>? relatedIds = null)
        {
            return new ShadedOnPlaneReportItem(code, elementId, "Success", "Tool", category, message, relatedIds);
        }

        private sealed class AllowedElementSelectionFilter : ISelectionFilter
        {
            public bool AllowElement(Element elem)
            {
                return IsAllowedElement(elem);
            }

            public bool AllowReference(Reference reference, XYZ position)
            {
                return true;
            }
        }

        private sealed class LinkedElementSelectionFilter : ISelectionFilter
        {
            public bool AllowElement(Element elem)
            {
                return true;
            }

            public bool AllowReference(Reference reference, XYZ position)
            {
                return true;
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
