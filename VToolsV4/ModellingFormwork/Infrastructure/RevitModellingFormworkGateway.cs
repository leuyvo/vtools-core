// Project: vtools-core
// Component: Modelling Formwork
// Purpose: Generates formwork DirectShape elements from linked structural geometry in Revit.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Autodesk.Revit.UI.Selection;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Threading;
using VToolsV4.Core;
using VToolsV4.Core._Class;
using VToolsV4.Core.Constants;
using VToolsV4.Core.ViewModels;
using VToolsV4.Core.Views;
using VToolsV4.ModellingFormwork.Models;
using VToolsV4.ModellingFormwork.Ports;
using WpfApplication = System.Windows.Application;
using RevitApplication = Autodesk.Revit.ApplicationServices.Application;
using static VToolsV4.Core.LocalizationManager;

namespace VToolsV4.ModellingFormwork.Infrastructure
{
    public sealed class RevitModellingFormworkGateway : IModellingFormworkGateway
    {
        private const double MinimumVolume = 1e-6;
        private const double BooleanTolerance = 1e-9;

        private static readonly long[] AllowedCategoryIds =
        [
            (long)BuiltInCategory.OST_Floors,
            (long)BuiltInCategory.OST_StructuralFraming,
            (long)BuiltInCategory.OST_Walls,
            (long)BuiltInCategory.OST_StructuralColumns,
            (long)BuiltInCategory.OST_StructuralFoundation
        ];

        private static readonly long[] ParameterCategoryIds =
        [
            (long)BuiltInCategory.OST_Floors,
            (long)BuiltInCategory.OST_StructuralFraming,
            (long)BuiltInCategory.OST_Walls,
            (long)BuiltInCategory.OST_StructuralColumns,
            (long)BuiltInCategory.OST_StructuralFoundation,
            (long)BuiltInCategory.OST_GenericModel
        ];

        private readonly IRevitContext _context;

        public RevitModellingFormworkGateway(IRevitContext context)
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

        public Task<ExecutorResult<IReadOnlyList<ModellingFormworkElementItem>>> PickLinkedElementsAsync(
            IReadOnlyCollection<string> excludedKeys)
        {
            return _context.Executor.RunAsync(app =>
            {
                UIDocument? uidoc = app.ActiveUIDocument;
                Document? doc = uidoc?.Document;
                if (uidoc is null || doc is null)
                {
                    return ExecutorResult<IReadOnlyList<ModellingFormworkElementItem>>.Failure(Translate("Common_NoActiveDocument"));
                }

                try
                {
                    HashSet<string> existing = new(excludedKeys ?? [], StringComparer.Ordinal);
                    IList<Reference> references = uidoc.Selection.PickObjects(
                        ObjectType.LinkedElement,
                        new LinkedElementSelectionFilter(),
                        Translate("ModellingFormwork_PickPrompt"));

                    List<ModellingFormworkElementItem> items = [];
                    foreach (Reference reference in references)
                    {
                        ModellingFormworkElementItem? item = CreateLinkedElementItem(doc, reference);
                        if (item is null || existing.Contains(item.Key))
                        {
                            continue;
                        }

                        existing.Add(item.Key);
                        items.Add(item);
                    }

                    return ExecutorResult<IReadOnlyList<ModellingFormworkElementItem>>.Success(items);
                }
                catch (Autodesk.Revit.Exceptions.OperationCanceledException)
                {
                    return ExecutorResult<IReadOnlyList<ModellingFormworkElementItem>>.Success([]);
                }
                catch (Exception ex)
                {
                    return ExecutorResult<IReadOnlyList<ModellingFormworkElementItem>>.Failure(ex);
                }
            });
        }

        public Task<ExecutorResult<IReadOnlyList<ModellingFormworkParameterItem>>> LoadParametersAsync(
            IReadOnlyList<ModellingFormworkElementItem> elements)
        {
            return _context.Executor.RunAsync(app =>
            {
                Document? doc = app.ActiveUIDocument?.Document;
                if (doc is null)
                {
                    return ExecutorResult<IReadOnlyList<ModellingFormworkParameterItem>>.Failure(Translate("Common_NoActiveDocument"));
                }

                try
                {
                    Dictionary<string, ModellingFormworkParameterItem> parametersByName =
                        new(StringComparer.CurrentCultureIgnoreCase);

                    foreach (ModellingFormworkElementItem item in elements ?? [])
                    {
                        Element? sourceElement = ResolveLinkedElement(doc, item, out _);
                        if (sourceElement is null)
                        {
                            continue;
                        }

                        if (!IsAllowedElement(sourceElement))
                        {
                            continue;
                        }

                        foreach (Parameter parameter in GetOrderedParameters(sourceElement))
                        {
                            string? parameterName = parameter.Definition?.Name;
                            if (parameterName is null || string.IsNullOrWhiteSpace(parameterName))
                            {
                                continue;
                            }

                            if (!parametersByName.ContainsKey(parameterName))
                            {
                                parametersByName[parameterName] = new ModellingFormworkParameterItem
                                {
                                    Id = parameter.Id.ToLong(),
                                    Guid = GetParameterGuid(parameter),
                                    Name = parameterName
                                };
                            }
                        }
                    }

                    IReadOnlyList<ModellingFormworkParameterItem> result = parametersByName.Values
                        .OrderBy(x => x.Name, StringComparer.CurrentCultureIgnoreCase)
                        .ToList();
                    return ExecutorResult<IReadOnlyList<ModellingFormworkParameterItem>>.Success(result);
                }
                catch (Exception ex)
                {
                    return ExecutorResult<IReadOnlyList<ModellingFormworkParameterItem>>.Failure(ex);
                }
            });
        }

        public Task<ExecutorResult<ModellingFormworkRunResult>> GenerateAsync(
            IReadOnlyList<ModellingFormworkElementItem> elements,
            IReadOnlyList<ModellingFormworkParameterItem> parameters,
            ModellingFormworkOptions options)
        {
            return _context.Executor.RunAsync(app =>
            {
                UIDocument? uidoc = app.ActiveUIDocument;
                Document? doc = uidoc?.Document;
                if (uidoc is null || doc is null)
                {
                    return ExecutorResult<ModellingFormworkRunResult>.Failure(Translate("Common_NoActiveDocument"));
                }

                if (elements is null || elements.Count == 0)
                {
                    return ExecutorResult<ModellingFormworkRunResult>.Failure(Translate("ModellingFormwork_NoInput"));
                }

                options ??= new ModellingFormworkOptions();
                List<ModellingFormworkReportItem> reports = [];
                List<WorkItem> workItems = [];
                List<ModellingFormworkParameterItem> availableParameters =
                    (parameters ?? [])
                    .GroupBy(x => x.Name, StringComparer.CurrentCultureIgnoreCase)
                    .Select(x => x.First())
                    .ToList();
                List<ModellingFormworkParameterItem> selectedParameters = options.CopyAllParameters
                    ? availableParameters
                    : availableParameters.Where(x => x.IsSelected).ToList();

                ProgressViewModel progressViewModel = new()
                {
                    Title = Translate("ModellingFormwork_Title"),
                    Message = Translate("ModellingFormwork_CreatingShapes"),
                    CanCancel = true,
                    IsIndeterminate = false
                };
                ProgressView progressView = new(progressViewModel);
                progressView.Show();

                TransactionGroup? transactionGroup = null;
                int processed = 0;
                int intersectionOperations = 0;
                int deletedEmpty = 0;

                try
                {
                    transactionGroup = new TransactionGroup(doc, Translate("ModellingFormwork_Title"));
                    transactionGroup.Start();

                    foreach (ModellingFormworkElementItem item in elements)
                    {
                        processed++;
                        if (progressViewModel.IsCancelled)
                        {
                            transactionGroup.RollBack();
                            return ExecutorResult<ModellingFormworkRunResult>.Success(
                                CanceledResult(elements.Count, processed, reports));
                        }

                        Element? sourceElement = ResolveLinkedElement(doc, item, out RevitLinkInstance? linkInstance);
                        if (sourceElement is null || linkInstance is null)
                        {
                            reports.Add(Fail(20, 0, item.LinkInstanceId, item.LinkedElementId, item.CategoryName, Translate("ModellingFormwork_LinkedMissing"), true));
                            UpdateProgress(progressViewModel, processed, elements.Count, reports.Count, Translate("ModellingFormwork_ResolvingLinked"));
                            continue;
                        }

                        if (!IsAllowedElement(sourceElement))
                        {
                            string reason = IsNonStructuralWall(sourceElement)
                                ? Translate("ModellingFormwork_NonStructuralWall")
                                : Translate("ModellingFormwork_UnsupportedElement");
                            reports.Add(Fail(26, 0, item.LinkInstanceId, item.LinkedElementId, CategoryName(sourceElement), reason, true));
                            UpdateProgress(progressViewModel, processed, elements.Count, reports.Count, Translate("ModellingFormwork_Filtering"));
                            continue;
                        }

                        Solid? sourceSolid = GetElementSolid(sourceElement);
                        if (sourceSolid is null)
                        {
                            reports.Add(Fail(21, 0, item.LinkInstanceId, item.LinkedElementId, CategoryName(sourceElement), Translate("ModellingFormwork_NoSourceSolid"), true));
                            UpdateProgress(progressViewModel, processed, elements.Count, reports.Count, Translate("ModellingFormwork_ReadingGeometry"));
                            continue;
                        }

                        FormworkSolidData formworkSolid = CreateFormworkSolid(sourceElement, sourceSolid, options.FormworkThicknessFeet, options);
                        if (formworkSolid.FormworkSolid is null)
                        {
                            reports.Add(Fail(0, 0, item.LinkInstanceId, item.LinkedElementId, CategoryName(sourceElement), Translate("ModellingFormwork_NoFormworkSolid"), true));
                            UpdateProgress(progressViewModel, processed, elements.Count, reports.Count, Translate("ModellingFormwork_CreatingSolids"));
                            continue;
                        }

                        Solid currentLinkSolid = formworkSolid.FormworkSolid;
                        XYZ? separatePoint = null;
                        foreach (Element intersectElement in GetIntersectingSourceElements(sourceElement))
                        {
                            Solid? intersectSolid = GetElementSolid(intersectElement);
                            if (intersectSolid is null || !DoSolidsIntersect(currentLinkSolid, intersectSolid))
                            {
                                continue;
                            }

                            if (options.SeparateColumnFormwork
                                && IsStructuralColumn(sourceElement)
                                && IsStructuralFraming(intersectElement))
                            {
                                separatePoint = GetColumnSeparatePoint(
                                    separatePoint,
                                    intersectSolid,
                                    options.DistanceFromBottomOfBeamToSeparatePlaneFeet);
                            }

                            Solid? difference = Subtract(currentLinkSolid, intersectSolid);
                            if (difference is not null && difference.Volume > MinimumVolume)
                            {
                                currentLinkSolid = difference;
                            }
                            else if (difference is null)
                            {
                                reports.Add(Fail(2, 0, item.LinkInstanceId, item.LinkedElementId, CategoryName(sourceElement), Translate("ModellingFormwork_SubtractFailed", intersectElement.Id.ToLong()), true));
                            }

                            intersectionOperations++;
                        }

                        Solid? currentHostSolid = TransformSolid(currentLinkSolid, linkInstance.GetTotalTransform());
                        Solid? sourceHostSolid = TransformSolid(sourceSolid, linkInstance.GetTotalTransform());
                        if (currentHostSolid is null || sourceHostSolid is null)
                        {
                            reports.Add(Fail(22, 0, item.LinkInstanceId, item.LinkedElementId, CategoryName(sourceElement), Translate("ModellingFormwork_TransformFailed"), true));
                            UpdateProgress(progressViewModel, processed, elements.Count, reports.Count, Translate("ModellingFormwork_Transforming"));
                            continue;
                        }

                        foreach (WorkItem workItem in CreateWorkItems(
                            item,
                            sourceElement,
                            currentHostSolid,
                            sourceHostSolid,
                            linkInstance.GetTotalTransform(),
                            separatePoint,
                            options,
                            reports))
                        {
                            workItems.Add(workItem);
                        }

                        UpdateProgress(progressViewModel, processed, elements.Count, reports.Count, Translate("ModellingFormwork_AnalyzingIntersections"));
                    }

                    if (workItems.Count == 0)
                    {
                        transactionGroup.RollBack();
                        return ExecutorResult<ModellingFormworkRunResult>.Success(new ModellingFormworkRunResult
                        {
                            TotalElements = elements.Count,
                            ProcessedElements = processed,
                            Reports = reports,
                            StatusMessage = Translate("ModellingFormwork_NoShapes")
                        });
                    }

                    Dictionary<string, Definition> definitions = EnsureParameters(app.Application, doc, selectedParameters, reports);
                    definitions.TryGetValue(ModellingFormworkConstants.FormworkAreaParameterName, out Definition? areaDefinition);

                    if (progressViewModel.IsCancelled)
                    {
                        transactionGroup.RollBack();
                        return ExecutorResult<ModellingFormworkRunResult>.Success(CanceledResult(elements.Count, processed, reports));
                    }

                    using (Transaction transaction = new(doc, Translate("Undo_ModellingFormworkCreate")))
                    {
                        transaction.Start();
                        foreach (WorkItem workItem in workItems)
                        {
                            DirectShape? directShape = CreateDirectShape(doc, workItem);
                            if (directShape is null)
                            {
                                reports.Add(Fail(1, 0, workItem.Item.LinkInstanceId, workItem.Item.LinkedElementId, CategoryName(workItem.SourceElement), Translate("ModellingFormwork_ElementFailed"), true));
                                continue;
                            }

                            workItem.DirectShape = directShape;
                            reports.Add(Success(4, directShape.Id.ToLong(), workItem.Item.LinkInstanceId, workItem.Item.LinkedElementId, CategoryName(directShape), Translate("ModellingFormwork_ElementCreated")));
                        }

                        transaction.Commit();
                    }

                    workItems = workItems
                        .Where(x => x.DirectShape is not null)
                        .ToList();

                    if (workItems.Count == 0)
                    {
                        transactionGroup.RollBack();
                        return ExecutorResult<ModellingFormworkRunResult>.Success(new ModellingFormworkRunResult
                        {
                            TotalElements = elements.Count,
                            ProcessedElements = processed,
                            Reports = reports,
                            StatusMessage = Translate("ModellingFormwork_NoShapes")
                        });
                    }

                    if (progressViewModel.IsCancelled)
                    {
                        transactionGroup.RollBack();
                        return ExecutorResult<ModellingFormworkRunResult>.Success(CanceledResult(elements.Count, processed, reports));
                    }

                    using (Transaction transaction = new(doc, Translate("Undo_ModellingFormworkTrim")))
                    {
                        transaction.Start();
                        TrimCreatedFormwork(workItems, reports, ref deletedEmpty, progressViewModel);
                        transaction.Commit();
                    }

                    workItems = workItems
                        .Where(x => x.DirectShape is not null && x.HostFormworkSolid is not null)
                        .ToList();

                    using (Transaction transaction = new(doc, Translate("Undo_ModellingFormworkSet")))
                    {
                        transaction.Start();
                        foreach (WorkItem workItem in workItems)
                        {
                            if (workItem.DirectShape is null || workItem.HostFormworkSolid is null)
                            {
                                continue;
                            }

                            double area = IntersectionArea(workItem.HostFormworkSolid, workItem.SourceHostSolid);
                            if (area < 0)
                            {
                                area = ApproximateArea(workItem.HostFormworkSolid);
                                reports.Add(Fail(3, workItem.DirectShape.Id.ToLong(), workItem.Item.LinkInstanceId, workItem.Item.LinkedElementId, CategoryName(workItem.DirectShape), Translate("ModellingFormwork_ApproximateArea")));
                            }

                            workItem.FormworkArea = area;
                            if (!SetDoubleParameter(workItem.DirectShape, areaDefinition, ModellingFormworkConstants.FormworkAreaParameterName, area))
                            {
                                reports.Add(Fail(23, workItem.DirectShape.Id.ToLong(), workItem.Item.LinkInstanceId, workItem.Item.LinkedElementId, CategoryName(workItem.DirectShape), Translate("ModellingFormwork_SetAreaFailed")));
                            }

                            foreach (ModellingFormworkParameterItem parameterItem in selectedParameters)
                            {
                                string value = ReadParameterValue(workItem.SourceElement, parameterItem.Name);
                                definitions.TryGetValue(parameterItem.Name, out Definition? parameterDefinition);
                                if (!SetStringParameter(workItem.DirectShape, parameterDefinition, parameterItem.Name, value))
                                {
                                    reports.Add(Fail(24, workItem.DirectShape.Id.ToLong(), workItem.Item.LinkInstanceId, workItem.Item.LinkedElementId, CategoryName(workItem.DirectShape), Translate("ModellingFormwork_CopyParameterFailed", parameterItem.Name)));
                                }
                            }
                        }

                        transaction.Commit();
                    }

                    TransactionStatus status = transactionGroup.Assimilate();
                    if (status != TransactionStatus.Committed)
                    {
                        return ExecutorResult<ModellingFormworkRunResult>.Failure(Translate("ModellingFormwork_CommitFailed"));
                    }

                    double totalArea = workItems.Sum(x => x.FormworkArea);
                    progressViewModel.UpdateProgress(100, Translate("Common_Completed"));
                    return ExecutorResult<ModellingFormworkRunResult>.Success(new ModellingFormworkRunResult
                    {
                        TotalElements = elements.Count,
                        ProcessedElements = processed,
                        CreatedFormwork = workItems.Count,
                        IntersectionOperations = intersectionOperations,
                        DeletedEmptyFormwork = deletedEmpty,
                        TotalAreaInternal = totalArea,
                        TotalAreaSquareMeters = _context.ConvertSquareFeetToSquareMeters(totalArea),
                        Reports = reports,
                        StatusMessage = Translate("ModellingFormwork_Result", workItems.Count, elements.Count)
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
                        // Keep the original exception as the command result.
                    }

                    return ExecutorResult<ModellingFormworkRunResult>.Failure(ex);
                }
                finally
                {
                    progressView.Close();
                }
            });
        }

        public Task ShowReportItemAsync(ModellingFormworkReportItem reportItem)
        {
            return _context.Executor.RunAsync(app =>
            {
                UIDocument? uidoc = app.ActiveUIDocument;
                Document? doc = uidoc?.Document;
                if (uidoc is null || doc is null || reportItem is null)
                {
                    return;
                }

                if (reportItem.ElementId > 0)
                {
                    ElementId elementId = RevitElementId.Create(reportItem.ElementId);
                    if (doc.GetElement(elementId) is not null)
                    {
                        List<ElementId> ids = [elementId];
                        uidoc.Selection.SetElementIds(ids);
                        uidoc.ShowElements(ids);
                        return;
                    }
                }

                RevitLinkInstance? linkInstance = doc.GetElement(RevitElementId.Create(reportItem.LinkInstanceId)) as RevitLinkInstance;
                Document? linkDocument = linkInstance?.GetLinkDocument();
                Element? linkedElement = linkDocument?.GetElement(RevitElementId.Create(reportItem.LinkedElementId));
                if (linkInstance is null || linkedElement is null)
                {
                    return;
                }

                uidoc.Selection.SetElementIds(new List<ElementId> { linkInstance.Id });
                BoundingBoxXYZ? bbox = linkedElement.get_BoundingBox(null);
                UIView? uiView = uidoc.GetOpenUIViews().FirstOrDefault(x => x.ViewId == doc.ActiveView.Id);
                if (bbox is not null && uiView is not null)
                {
                    Transform transform = linkInstance.GetTotalTransform();
                    XYZ min = transform.OfPoint(bbox.Min);
                    XYZ max = transform.OfPoint(bbox.Max);
                    uiView.ZoomAndCenterRectangle(min, max);
                }
            });
        }

        private Dictionary<string, Definition> EnsureParameters(
            RevitApplication application,
            Document doc,
            IReadOnlyList<ModellingFormworkParameterItem> selectedParameters,
            List<ModellingFormworkReportItem> reports)
        {
            Dictionary<string, Definition> definitions = new(StringComparer.CurrentCultureIgnoreCase);

            using Transaction transaction = new(doc, Translate("Undo_ModellingFormworkParameters"));
            transaction.Start();

            InsertParameter(
                application,
                doc,
                definitions,
                ModellingFormworkConstants.FormworkAreaParameterName,
                "Formwork area.",
                SpecTypeId.Area.TypeId,
                GroupTypeId.Construction.TypeId,
                Guid.Parse(ModellingFormworkConstants.FormworkAreaParameterGuid),
                reports);

            foreach (ModellingFormworkParameterItem parameter in selectedParameters)
            {
                InsertParameter(
                    application,
                    doc,
                    definitions,
                    parameter.Name,
                    "This parameter copies a value from the linked source element.",
                    SpecTypeId.String.Text.TypeId,
                    GroupTypeId.IdentityData.TypeId,
                    parameter.Guid == Guid.Empty ? CreateStableGuid(parameter.Name) : parameter.Guid,
                    reports);
            }

            transaction.Commit();
            return definitions;
        }

        private void InsertParameter(
            RevitApplication application,
            Document doc,
            Dictionary<string, Definition> definitions,
            string name,
            string description,
            string dataTypeId,
            string groupTypeId,
            Guid guid,
            List<ModellingFormworkReportItem> reports)
        {
            try
            {
                CustomParameter parameter = new()
                {
                    CategorySetIds = ParameterCategoryIds,
                    DataTypeForgeTypeIdText = dataTypeId,
                    Description = description,
                    GroupForgeTypeIdText = groupTypeId,
                    Name = name,
                    UserModifiable = true,
                    Visible = true,
                    Guid = guid
                };

                Definition definition = _context.Api.InsertSharedInstanceParameters(
                    application,
                    doc,
                    ParameterConstants.ParameterSharedFilePath(GetRevitVersion()),
                    ModellingFormworkConstants.SharedParameterGroupName,
                    parameter);
                definitions[name] = definition;
            }
            catch (Exception ex)
            {
                reports.Add(Fail(25, 0, 0, 0, "Parameters", Translate("ModellingFormwork_CreateParameterFailed", name, ex.Message)));
            }
        }

        private static ModellingFormworkElementItem? CreateLinkedElementItem(Document hostDocument, Reference reference)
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

            long linkId = linkInstance.Id.ToLong();
            long linkedId = linkedElement.Id.ToLong();
            return new ModellingFormworkElementItem
            {
                Key = $"L:{linkId}:{linkedId}",
                LinkInstanceId = linkId,
                LinkedElementId = linkedId,
                CategoryId = linkedElement.Category?.Id.ToLong() ?? 0,
                IsColumn = IsStructuralColumn(linkedElement),
                IsFraming = linkedElement.Category?.Id.ToLong() == (long)BuiltInCategory.OST_StructuralFraming,
                IsFloor = linkedElement.Category?.Id.ToLong() == (long)BuiltInCategory.OST_Floors,
                LinkName = linkInstance.Name ?? Translate("ModellingFormwork_LinkedModelLabel"),
                SourceDocument = linkDocument?.Title ?? linkInstance.Name ?? Translate("ModellingFormwork_LinkedModelLabel"),
                CategoryName = CategoryName(linkedElement),
                Name = ElementName(linkedElement)
            };
        }

        private static Element? ResolveLinkedElement(
            Document hostDocument,
            ModellingFormworkElementItem item,
            out RevitLinkInstance? linkInstance)
        {
            linkInstance = hostDocument.GetElement(RevitElementId.Create(item.LinkInstanceId)) as RevitLinkInstance;
            Document? linkDocument = linkInstance?.GetLinkDocument();
            return linkDocument?.GetElement(RevitElementId.Create(item.LinkedElementId));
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

        private static bool IsAllowedElement(Element element)
        {
            return element.Category is not null
                && AllowedCategoryIds.Contains(element.Category.Id.ToLong())
                && !IsNonStructuralWall(element);
        }

        private static Solid? GetElementSolid(Element element)
        {
            Options options = new()
            {
                DetailLevel = ViewDetailLevel.Fine,
                IncludeNonVisibleObjects = false
            };

            List<Solid> solids = SolidManager.GetSolidsFromElement(element, options)
                .Where(x => x is not null && x.Volume > MinimumVolume)
                .ToList();
            return JoinSolids(solids);
        }

        private static FormworkSolidData CreateFormworkSolid(
            Element element,
            Solid elementSolid,
            double offsetDistance,
            ModellingFormworkOptions options)
        {
            try
            {
                XYZ upVector = GetUpVectorForFormwork(element);
                List<XYZ> points = GetSolidPoints(elementSolid);
                if (points.Count == 0)
                {
                    return new FormworkSolidData(null);
                }

                double minZ = points.Min(x => x.Z);
                double maxZ = points.Max(x => x.Z);
                double cosToWorldZ = Math.Max(Math.Abs(Math.Cos(upVector.AngleTo(XYZ.BasisZ))), 0.05);
                double sampleHeight = Math.Max(maxZ - minZ, offsetDistance) / cosToWorldZ + offsetDistance * 2;

                List<Solid> upperSolids = [];
                List<Solid> lowerSolids = [];
                List<(XYZ Origin, XYZ Normal)> faceOrigins = [];

                foreach (Face face in elementSolid.Faces)
                {
                    if (face is not PlanarFace planarFace)
                    {
                        continue;
                    }

                    XYZ normal = planarFace.FaceNormal;
                    double dot = normal.DotProduct(upVector);
                    if (Math.Abs(dot) <= BooleanTolerance)
                    {
                        continue;
                    }

                    faceOrigins.Add((planarFace.Origin, normal));
                    IList<CurveLoop> loops = BuildOffsetLoops(planarFace, dot > 0 ? offsetDistance * 2 : offsetDistance, normal);
                    if (loops.Count == 0)
                    {
                        continue;
                    }

                    if (dot > BooleanTolerance)
                    {
                        Solid? upper = TryCreateExtrusion(loops, -upVector, sampleHeight);
                        if (upper is not null)
                        {
                            upperSolids.Add(upper);
                        }
                    }
                    else if (dot < -BooleanTolerance)
                    {
                        Transform translation = Transform.CreateTranslation(offsetDistance * normal);
                        IList<CurveLoop> translatedLoops = loops
                            .Select(loop => CurveLoop.CreateViaTransform(loop, translation))
                            .ToList();
                        Solid? lower = TryCreateExtrusion(translatedLoops, upVector, sampleHeight);
                        if (lower is not null)
                        {
                            lowerSolids.Add(lower);
                        }
                    }
                }

                Solid? upperSolid = JoinSolids(upperSolids);
                Solid? lowerSolid = JoinSolids(lowerSolids);
                Solid? original = upperSolid is null
                    ? lowerSolid
                    : lowerSolid is null
                        ? upperSolid
                        : Intersect(upperSolid, lowerSolid);

                if (original is null)
                {
                    return new FormworkSolidData(null);
                }

                if (!ShouldIncludeBottomFormwork(element, options) && faceOrigins.Count > 0)
                {
                    (XYZ origin, XYZ normal) = faceOrigins.Aggregate((left, right) => left.Origin.Z < right.Origin.Z ? left : right);
                    try
                    {
                        Plane plane = Plane.CreateByNormalAndOrigin(-normal, origin);
                        original = BooleanOperationsUtils.CutWithHalfSpace(original, plane);
                    }
                    catch
                    {
                        // Keep the uncut solid, matching the legacy best-effort behavior.
                    }
                }

                Solid? formwork = Subtract(original, elementSolid);
                return new FormworkSolidData(formwork);
            }
            catch
            {
                return new FormworkSolidData(null);
            }
        }

        private static IEnumerable<Element> GetIntersectingSourceElements(Element sourceElement)
        {
            BoundingBoxIntersectsFilter? filter = CreateBoundingBoxFilter(sourceElement, 1e-3);
            if (filter is null)
            {
                return [];
            }

            List<ElementId> categoryIds = AllowedCategoryIds
                .Select(RevitElementId.Create)
                .ToList();

            return new FilteredElementCollector(sourceElement.Document)
                .WhereElementIsNotElementType()
                .WherePasses(new ElementMulticategoryFilter(categoryIds))
                .WherePasses(filter)
                .Where(x => x.Id.ToLong() != sourceElement.Id.ToLong())
                .Where(IsAllowedElement)
                .ToList();
        }

        private static BoundingBoxIntersectsFilter? CreateBoundingBoxFilter(Element element, double tolerance)
        {
            BoundingBoxXYZ? bbox = element.get_BoundingBox(null);
            if (bbox is null)
            {
                return null;
            }

            XYZ min = new(
                Math.Min(bbox.Min.X, bbox.Max.X) - tolerance,
                Math.Min(bbox.Min.Y, bbox.Max.Y) - tolerance,
                Math.Min(bbox.Min.Z, bbox.Max.Z) - tolerance);
            XYZ max = new(
                Math.Max(bbox.Min.X, bbox.Max.X) + tolerance,
                Math.Max(bbox.Min.Y, bbox.Max.Y) + tolerance,
                Math.Max(bbox.Min.Z, bbox.Max.Z) + tolerance);
            return new BoundingBoxIntersectsFilter(new Outline(min, max));
        }

        private static IReadOnlyList<WorkItem> CreateWorkItems(
            ModellingFormworkElementItem item,
            Element sourceElement,
            Solid hostFormworkSolid,
            Solid sourceHostSolid,
            Transform linkTransform,
            XYZ? separatePoint,
            ModellingFormworkOptions options,
            List<ModellingFormworkReportItem> reports)
        {
            List<WorkItem> result = [];

            if (options.SeparateColumnFormwork && IsStructuralColumn(sourceElement) && separatePoint is not null)
            {
                XYZ hostSeparatePoint = linkTransform.OfPoint(separatePoint);
                XYZ hostSeparateNormal = TransformDirection(linkTransform, XYZ.BasisZ);

                AddHalfSpaceWorkItem(
                    result,
                    item,
                    sourceElement,
                    sourceHostSolid,
                    hostFormworkSolid,
                    Plane.CreateByNormalAndOrigin(hostSeparateNormal, hostSeparatePoint),
                    FormworkPartKind.ColumnTop);
                AddHalfSpaceWorkItem(
                    result,
                    item,
                    sourceElement,
                    sourceHostSolid,
                    hostFormworkSolid,
                    Plane.CreateByNormalAndOrigin(-hostSeparateNormal, hostSeparatePoint),
                    FormworkPartKind.ColumnBody);

                if (result.Count > 0)
                {
                    return result;
                }

                reports.Add(Fail(27, 0, item.LinkInstanceId, item.LinkedElementId, CategoryName(sourceElement), Translate("ModellingFormwork_SplitColumnFailed"), true));
            }

            if (options.SeparateSidesAndBottom && IsStructuralFramingOrFloor(sourceElement))
            {
                PlanarFace? bottomFace = GetBottomFace(sourceHostSolid);
                if (bottomFace is not null)
                {
                    AddHalfSpaceWorkItem(
                        result,
                        item,
                        sourceElement,
                        sourceHostSolid,
                        hostFormworkSolid,
                        Plane.CreateByNormalAndOrigin(bottomFace.FaceNormal, bottomFace.Origin),
                        FormworkPartKind.Bottom);
                    AddHalfSpaceWorkItem(
                        result,
                        item,
                        sourceElement,
                        sourceHostSolid,
                        hostFormworkSolid,
                        Plane.CreateByNormalAndOrigin(-bottomFace.FaceNormal, bottomFace.Origin),
                        FormworkPartKind.Side);

                    if (result.Count > 0)
                    {
                        return result;
                    }
                }

                reports.Add(Fail(28, 0, item.LinkInstanceId, item.LinkedElementId, CategoryName(sourceElement), Translate("ModellingFormwork_SplitSidesFailed"), true));
            }

            result.Add(new WorkItem(item, sourceElement, hostFormworkSolid, sourceHostSolid, FormworkPartKind.Normal));
            return result;
        }

        private static void AddHalfSpaceWorkItem(
            List<WorkItem> result,
            ModellingFormworkElementItem item,
            Element sourceElement,
            Solid sourceHostSolid,
            Solid hostFormworkSolid,
            Plane plane,
            FormworkPartKind partKind)
        {
            try
            {
                Solid splitSolid = BooleanOperationsUtils.CutWithHalfSpace(hostFormworkSolid, plane);
                if (splitSolid.Volume > MinimumVolume)
                {
                    result.Add(new WorkItem(item, sourceElement, splitSolid, sourceHostSolid, partKind));
                }
            }
            catch
            {
                // Best effort: the caller falls back to unsplit formwork when no part is created.
            }
        }

        private static XYZ? GetColumnSeparatePoint(XYZ? currentPoint, Solid beamSolid, double distanceFromBottom)
        {
            List<XYZ> points = GetSolidPoints(beamSolid);
            if (points.Count == 0)
            {
                return currentPoint;
            }

            XYZ minPoint = points.Aggregate((left, right) => left.Z < right.Z ? left : right);
            XYZ candidate = new(minPoint.X, minPoint.Y, minPoint.Z - distanceFromBottom);
            return currentPoint is null || currentPoint.Z > candidate.Z
                ? candidate
                : currentPoint;
        }

        private static DirectShape? CreateDirectShape(Document doc, WorkItem workItem)
        {
            try
            {
                ElementId categoryId = RevitElementId.Create(workItem.Item.CategoryId);
                Category? category = Category.GetCategory(doc, categoryId);
                if (category is null)
                {
                    categoryId = RevitElementId.Create(BuiltInCategory.OST_GenericModel);
                }

                DirectShape directShape;
                try
                {
                    directShape = DirectShape.CreateElement(doc, categoryId);
                }
                catch
                {
                    directShape = DirectShape.CreateElement(doc, RevitElementId.Create(BuiltInCategory.OST_GenericModel));
                }

                directShape.ApplicationId = ModellingFormworkConstants.DirectShapeApplicationId;
                directShape.ApplicationDataId = workItem.Item.Key + ":" + workItem.PartKind;
                directShape.SetName(ModellingFormworkConstants.DirectShapePrefix + PartName(workItem.PartKind) + ElementName(workItem.SourceElement));
                directShape.SetShape(new List<GeometryObject> { workItem.HostFormworkSolid! });
                return directShape;
            }
            catch
            {
                return null;
            }
        }

        private static void TrimCreatedFormwork(
            List<WorkItem> workItems,
            List<ModellingFormworkReportItem> reports,
            ref int deletedEmpty,
            ProgressViewModel progress)
        {
            List<WorkItem> orderedItems = workItems
                .OrderBy(x => CategoryOrder(x.Item.CategoryId))
                .ToList();

            for (int i = 0; i < orderedItems.Count; i++)
            {
                if (progress.IsCancelled)
                {
                    return;
                }

                WorkItem current = orderedItems[i];
                if (current.DirectShape is null || current.HostFormworkSolid is null)
                {
                    continue;
                }

                Solid currentSolid = current.HostFormworkSolid;
                for (int j = i + 1; j < orderedItems.Count; j++)
                {
                    WorkItem other = orderedItems[j];
                    if (other.HostFormworkSolid is null || !DoSolidsIntersect(currentSolid, other.HostFormworkSolid))
                    {
                        continue;
                    }

                    Solid? difference = Subtract(currentSolid, other.HostFormworkSolid);
                    if (difference is not null && difference.Volume > MinimumVolume)
                    {
                        currentSolid = difference;
                    }
                    else if (difference is null)
                    {
                        reports.Add(Fail(6, current.DirectShape.Id.ToLong(), current.Item.LinkInstanceId, current.Item.LinkedElementId, CategoryName(current.DirectShape), Translate("ModellingFormwork_TrimWarning")));
                    }
                }

                if (currentSolid.Volume < MinimumVolume)
                {
                    ElementId deleteId = current.DirectShape.Id;
                    current.DirectShape.Document.Delete(deleteId);
                    current.DirectShape = null;
                    current.HostFormworkSolid = null;
                    deletedEmpty++;
                    reports.Add(Success(8, deleteId.ToLong(), current.Item.LinkInstanceId, current.Item.LinkedElementId, current.Item.CategoryName, Translate("ModellingFormwork_EmptyElement")));
                    continue;
                }

                if (!ReferenceEquals(currentSolid, current.HostFormworkSolid))
                {
                    current.DirectShape.SetShape(new List<GeometryObject> { currentSolid });
                    current.HostFormworkSolid = currentSolid;
                }
            }
        }

        private bool SetDoubleParameter(Element element, Definition? definition, string name, double value)
        {
            if (definition is not null && _context.Api.SetParameter(element, definition, value))
            {
                return true;
            }

            Parameter? parameter = element.LookupParameter(name);
            return parameter is not null
                && !parameter.IsReadOnly
                && parameter.StorageType == StorageType.Double
                && parameter.Set(value);
        }

        private bool SetStringParameter(Element element, Definition? definition, string name, string value)
        {
            if (definition is not null && _context.Api.SetParameter(element, definition, value))
            {
                return true;
            }

            Parameter? parameter = element.LookupParameter(name);
            return parameter is not null
                && !parameter.IsReadOnly
                && parameter.StorageType == StorageType.String
                && parameter.Set(value);
        }

        private static string ReadParameterValue(Element sourceElement, string parameterName)
        {
            Parameter? parameter = sourceElement.LookupParameter(parameterName)
                ?? sourceElement.Document.GetElement(sourceElement.GetTypeId())?.LookupParameter(parameterName);
            if (parameter is null || !parameter.HasValue)
            {
                return string.Empty;
            }

            return parameter.StorageType switch
            {
                StorageType.Double => parameter.AsValueString()
                    ?? parameter.AsDouble().ToString("0.###", CultureInfo.InvariantCulture),
                StorageType.ElementId => parameter.AsValueString()
                    ?? parameter.AsElementId().ToLong().ToString(CultureInfo.InvariantCulture),
                StorageType.Integer => parameter.AsValueString()
                    ?? parameter.AsInteger().ToString(CultureInfo.InvariantCulture),
                StorageType.String => parameter.AsString() ?? string.Empty,
                _ => parameter.AsValueString() ?? string.Empty
            };
        }

        private static Solid? JoinSolids(IReadOnlyList<Solid> solids)
        {
            if (solids.Count == 0)
            {
                return null;
            }

            Solid? result = null;
            foreach (Solid solid in solids)
            {
                if (solid is null || solid.Volume < MinimumVolume)
                {
                    continue;
                }

                if (result is null)
                {
                    result = CloneSolid(solid);
                    continue;
                }

                Solid? joined = Union(result, solid);
                if (joined is not null && joined.Volume > MinimumVolume)
                {
                    result = joined;
                }
            }

            return result;
        }

        private static Solid? Union(Solid left, Solid right)
        {
            try
            {
                return BooleanOperationsUtils.ExecuteBooleanOperation(left, right, BooleanOperationsType.Union);
            }
            catch
            {
                try
                {
                    return BooleanOperationsUtils.ExecuteBooleanOperation(right, left, BooleanOperationsType.Union);
                }
                catch
                {
                    return null;
                }
            }
        }

        private static Solid? Intersect(Solid left, Solid right)
        {
            try
            {
                return BooleanOperationsUtils.ExecuteBooleanOperation(left, right, BooleanOperationsType.Intersect);
            }
            catch
            {
                try
                {
                    return BooleanOperationsUtils.ExecuteBooleanOperation(right, left, BooleanOperationsType.Intersect);
                }
                catch
                {
                    return null;
                }
            }
        }

        private static Solid? Subtract(Solid left, Solid right)
        {
            try
            {
                return BooleanOperationsUtils.ExecuteBooleanOperation(left, right, BooleanOperationsType.Difference);
            }
            catch
            {
                return null;
            }
        }

        private static bool DoSolidsIntersect(Solid left, Solid right)
        {
            Solid? intersection = Intersect(left, right);
            return intersection is not null && intersection.Volume > MinimumVolume;
        }

        private static double IntersectionArea(Solid left, Solid right)
        {
            try
            {
                Solid? union = Union(left, right);
                if (union is null)
                {
                    return -1;
                }

                return Math.Max(0, (left.SurfaceArea + right.SurfaceArea - union.SurfaceArea) / 2);
            }
            catch
            {
                return -1;
            }
        }

        private static double ApproximateArea(Solid solid)
        {
            return solid is null ? 0 : Math.Max(0, solid.SurfaceArea / 2);
        }

        private static Solid? TransformSolid(Solid solid, Transform transform)
        {
            if (transform.IsIdentity)
            {
                return CloneSolid(solid);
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

        private static Solid? CloneSolid(Solid solid)
        {
            try
            {
                return SolidUtils.CreateTransformed(solid, Transform.Identity);
            }
            catch
            {
                return solid;
            }
        }

        private static IList<CurveLoop> BuildOffsetLoops(PlanarFace face, double offsetDistance, XYZ normal)
        {
            List<CurveLoop> loops = [];
            foreach (CurveLoop loop in face.GetEdgesAsCurveLoops())
            {
                try
                {
                    loops.Add(CurveLoop.CreateViaOffset(loop, offsetDistance, normal));
                }
                catch
                {
                    try
                    {
                        loops.Add(CurveLoop.CreateViaTransform(loop, Transform.Identity));
                    }
                    catch
                    {
                        // Skip malformed loops.
                    }
                }
            }

            return loops;
        }

        private static Solid? TryCreateExtrusion(IList<CurveLoop> loops, XYZ direction, double height)
        {
            try
            {
                return GeometryCreationUtilities.CreateExtrusionGeometry(loops, direction, height);
            }
            catch
            {
                return null;
            }
        }

        private static List<XYZ> GetSolidPoints(Solid solid)
        {
            List<XYZ> points = [];
            foreach (Face face in solid.Faces)
            {
                foreach (CurveLoop loop in face.GetEdgesAsCurveLoops())
                {
                    foreach (Curve curve in loop)
                    {
                        points.Add(curve.GetEndPoint(0));
                        points.Add(curve.GetEndPoint(1));
                        points.AddRange(curve.Tessellate());
                    }
                }
            }

            if (points.Count == 0)
            {
                BoundingBoxXYZ? bbox = solid.GetBoundingBox();
                if (bbox is not null)
                {
                    points.Add(bbox.Min);
                    points.Add(bbox.Max);
                }
            }

            return points;
        }

        private static XYZ GetUpVectorForFormwork(Element element)
        {
            if (element is FamilyInstance familyInstance
                && element.Category is not null
                && (element.Category.Id.ToLong() == (long)BuiltInCategory.OST_StructuralFraming
                    || element.Category.Id.ToLong() == (long)BuiltInCategory.OST_StructuralColumns
                    || element.Category.Id.ToLong() == (long)BuiltInCategory.OST_StructuralFoundation))
            {
                return familyInstance.GetTotalTransform().BasisZ;
            }

            return XYZ.BasisZ;
        }

        private static XYZ TransformDirection(Transform transform, XYZ direction)
        {
            try
            {
                XYZ transformed = transform.OfVector(direction);
                return transformed.GetLength() > BooleanTolerance
                    ? transformed.Normalize()
                    : direction;
            }
            catch
            {
                return direction;
            }
        }

        private static bool ShouldIncludeBottomFormwork(Element element, ModellingFormworkOptions options)
        {
            if (IsVerticalBehaviorElement(element))
            {
                return false;
            }

            if (options.SeparateSidesAndBottom && IsStructuralFramingOrFloor(element))
            {
                return true;
            }

            if (options.IgnoreBeamBottomFormwork && IsStructuralFraming(element))
            {
                return false;
            }

            if (options.IgnoreSlabBottomFormwork && IsFloor(element))
            {
                return false;
            }

            return true;
        }

        private static bool IsVerticalBehaviorElement(Element element)
        {
            long categoryId = element.Category?.Id.ToLong() ?? 0;
            return categoryId == (long)BuiltInCategory.OST_StructuralColumns
                || categoryId == (long)BuiltInCategory.OST_Walls
                || categoryId == (long)BuiltInCategory.OST_StructuralFoundation;
        }

        private static bool IsStructuralColumn(Element element)
        {
            return IsCategory(element, BuiltInCategory.OST_StructuralColumns);
        }

        private static bool IsStructuralFraming(Element element)
        {
            return IsCategory(element, BuiltInCategory.OST_StructuralFraming);
        }

        private static bool IsFloor(Element element)
        {
            return IsCategory(element, BuiltInCategory.OST_Floors);
        }

        private static bool IsStructuralFramingOrFloor(Element element)
        {
            return IsStructuralFraming(element) || IsFloor(element);
        }

        private static bool IsCategory(Element element, BuiltInCategory category)
        {
            return element.Category?.Id.ToLong() == (long)category;
        }

        private static bool IsNonStructuralWall(Element element)
        {
            if (element is not Wall)
            {
                return false;
            }

            try
            {
                Parameter? structuralParameter = element.get_Parameter(BuiltInParameter.WALL_STRUCTURAL_SIGNIFICANT);
                return structuralParameter is not null && structuralParameter.AsInteger() == 0;
            }
            catch
            {
                return false;
            }
        }

        private static PlanarFace? GetBottomFace(Solid solid)
        {
            PlanarFace? result = null;
            foreach (Face face in solid.Faces)
            {
                if (face is not PlanarFace planarFace
                    || planarFace.FaceNormal.DotProduct(XYZ.BasisZ) >= -BooleanTolerance)
                {
                    continue;
                }

                if (result is null || result.Origin.Z > planarFace.Origin.Z)
                {
                    result = planarFace;
                }
            }

            return result;
        }

        private static string PartName(FormworkPartKind partKind)
        {
            return partKind switch
            {
                FormworkPartKind.ColumnTop => "Top Column Formwork - ",
                FormworkPartKind.ColumnBody => "Column Formwork - ",
                FormworkPartKind.Side => "Side Formwork - ",
                FormworkPartKind.Bottom => "Bottom Formwork - ",
                _ => string.Empty
            };
        }

        private static int CategoryOrder(long categoryId)
        {
            if (categoryId == (long)BuiltInCategory.OST_Floors) return 0;
            if (categoryId == (long)BuiltInCategory.OST_StructuralFraming) return 1;
            if (categoryId == (long)BuiltInCategory.OST_StructuralColumns) return 2;
            if (categoryId == (long)BuiltInCategory.OST_Walls) return 3;
            if (categoryId == (long)BuiltInCategory.OST_StructuralFoundation) return 4;
            return 5;
        }

        private static string CategoryName(Element element)
        {
            return element.Category?.Name ?? "Unknown";
        }

        private static string ElementName(Element element)
        {
            try
            {
                return string.IsNullOrWhiteSpace(element.Name)
                    ? $"Element {element.Id.ToLong()}"
                    : element.Name;
            }
            catch
            {
                return $"Element {element.Id.ToLong()}";
            }
        }

        private static void UpdateProgress(
            ProgressViewModel progress,
            int processed,
            int total,
            int reportCount,
            string status)
        {
            int percent = total == 0 ? 0 : Math.Min(99, processed * 100 / total);
            progress.UpdateProgress(percent, Translate("ModellingFormwork_Progress", status, processed, total, reportCount));
            WpfApplication.Current?.Dispatcher.Invoke(DispatcherPriority.Background, new Action(() => { }));
        }

        private static ModellingFormworkRunResult CanceledResult(
            int total,
            int processed,
            IReadOnlyList<ModellingFormworkReportItem> reports)
        {
            return new ModellingFormworkRunResult
            {
                TotalElements = total,
                ProcessedElements = processed,
                WasCanceled = true,
                Reports = reports,
                StatusMessage = Translate("Common_CanceledNoChanges")
            };
        }

        private static ModellingFormworkReportItem Fail(
            int code,
            long elementId,
            long linkInstanceId,
            long linkedElementId,
            string category,
            string message,
            bool isLinkedElement = false)
        {
            return new ModellingFormworkReportItem(
                code,
                elementId,
                linkInstanceId,
                linkedElementId,
                "Missing",
                "Tool",
                category,
                message,
                isLinkedElement);
        }

        private static ModellingFormworkReportItem Success(
            int code,
            long elementId,
            long linkInstanceId,
            long linkedElementId,
            string category,
            string message)
        {
            return new ModellingFormworkReportItem(
                code,
                elementId,
                linkInstanceId,
                linkedElementId,
                "Success",
                "Tool",
                category,
                message);
        }

        private static Guid CreateStableGuid(string value)
        {
            using MD5 md5 = MD5.Create();
            byte[] hash = md5.ComputeHash(Encoding.UTF8.GetBytes("VToolsV4.ModellingFormwork:" + value));
            return new Guid(hash.Take(16).ToArray());
        }

        private sealed class LinkedElementSelectionFilter : ISelectionFilter
        {
            public bool AllowElement(Element elem)
            {
                return elem is RevitLinkInstance;
            }

            public bool AllowReference(Reference reference, XYZ position)
            {
                return reference.LinkedElementId != ElementId.InvalidElementId;
            }
        }

        private enum FormworkPartKind
        {
            Normal,
            ColumnTop,
            ColumnBody,
            Side,
            Bottom
        }

        private sealed class WorkItem
        {
            public WorkItem(
                ModellingFormworkElementItem item,
                Element sourceElement,
                Solid hostFormworkSolid,
                Solid sourceHostSolid,
                FormworkPartKind partKind)
            {
                Item = item;
                SourceElement = sourceElement;
                HostFormworkSolid = hostFormworkSolid;
                SourceHostSolid = sourceHostSolid;
                PartKind = partKind;
            }

            public ModellingFormworkElementItem Item { get; }
            public Element SourceElement { get; }
            public Solid? HostFormworkSolid { get; set; }
            public Solid SourceHostSolid { get; }
            public FormworkPartKind PartKind { get; }
            public DirectShape? DirectShape { get; set; }
            public double FormworkArea { get; set; }
        }

        private readonly struct FormworkSolidData
        {
            public FormworkSolidData(Solid? formworkSolid)
            {
                FormworkSolid = formworkSolid;
            }

            public Solid? FormworkSolid { get; }
        }
    }
}
