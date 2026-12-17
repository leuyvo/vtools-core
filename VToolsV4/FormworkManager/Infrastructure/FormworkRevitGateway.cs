// Project: vtools-core
// Component: Formwork Manager
// Purpose: Connects formwork selection, analysis, highlighting, and parameter updates to Revit.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using VToolsV4.Core;
using VToolsV4.Core._Class;
using VToolsV4.Core.Constants;
using VToolsV4.Core.Extensions;
using VToolsV4.Core.Services;
using VToolsV4.Core.ViewModels;
using VToolsV4.Core.Views;
using VToolsV4.FormworkManager.Application.Ports;
using VToolsV4.FormworkManager.Domain;
using VToolsV4.FormworkManager.Models;
using Document = Autodesk.Revit.DB.Document;
using Parameter = Autodesk.Revit.DB.Parameter;
using Transaction = Autodesk.Revit.DB.Transaction;
using static VToolsV4.Core.LocalizationManager;

namespace VToolsV4.FormworkManager.Infrastructure
{
    public sealed class FormworkRevitGateway(
        IRevitContext context,
        ICacheService cacheService
    ) : IFormworkGateway
    {
        public IRevitContext Context { get; } = context ?? throw new ArgumentNullException(nameof(context));
        //private readonly ISelectionService _selection = selection ?? throw new ArgumentNullException(nameof(selection));
        private readonly HashSet<ElementId> CategoryIds = [
            RevitElementId.Create(FormworkCategory.Wall.RevitCategoryId),
            RevitElementId.Create(FormworkCategory.Floor.RevitCategoryId),
            RevitElementId.Create(FormworkCategory.Beam.RevitCategoryId),
            RevitElementId.Create(FormworkCategory.Column.RevitCategoryId),
            RevitElementId.Create(FormworkCategory.Foundation.RevitCategoryId)
        ];

        public bool HasActiveDocument()
        {
            return Context.HasActiveDocument();
        }

        public string GetRevitVersion()
        {
            return Context.GetRevitVersion();
        }

        public double ConvertSquareFeetToSquareMeters(double feetArea)
        {
            return Context.ConvertSquareFeetToSquareMeters(feetArea);
        }

        public double ConvertCubicFeetToCubicMeters(double cubicFeetVolume)
        {
            return Context.ConvertCubicFeetToCubicMeters(cubicFeetVolume);
        }

        public Task<IReadOnlyList<long>> GetSelectedElementIdsAsync()
        {
            return Context.Executor.RunAsync(app =>
            {
                var uidoc = app.ActiveUIDocument;
                return SelectionService.GetSelectedElementIds(uidoc);
            });
        }

        public Task<ExecutorResult<IReadOnlyList<FormworkItem>>> AnalyzeItemMetadata(IReadOnlyList<long> elementIds)
        {
            return Context.Executor.RunAsync(
                async app =>
                {
                    var doc = app.ActiveUIDocument?.Document;
                    if (doc == null || elementIds == null || elementIds.Count == 0)
                    {
                        return new ExecutorResult<IReadOnlyList<FormworkItem>>(LocalizationManager.Instance.GetString("Formwork_PleaseSelectValidElements"));
                    }

                    string canceledByUserText = LocalizationManager.Instance.GetString("_CancelByUser");
                    string processingElementIdText = LocalizationManager.Instance.GetString("_ProcessingElementId");
                    // Create and show progress dialog
                    var progressViewModel = new ProgressViewModel
                    {
                        Title = LocalizationManager.Instance.GetString("Progress_Title"),
                        Message = LocalizationManager.Instance.GetString("Formwork_Description"),
                        CanCancel = true,
                        IsIndeterminate = false
                    };

                    var progressView = new ProgressView(progressViewModel);
                    progressView.Show();

                    try
                    {

                        List<FormworkItem> items = new(elementIds.Count);
                        for (int i = 0; i < elementIds.Count; i++)
                        {
                            if (progressViewModel.IsCancelled)
                            {
                                return new ExecutorResult<IReadOnlyList<FormworkItem>>(canceledByUserText);
                            }
                            var id = elementIds[i];
                            progressViewModel.UpdateProgress((i + 1) * 100 / elementIds.Count, $"{processingElementIdText}: {id}");
                            //await Task.Delay(10); // Simulate some work

                            var element = doc.GetElement(RevitElementId.Create(id));
                            if (element?.Category is null)
                                continue;
                            // Minimal supported categories (same as existing)
                            //var bic = (BuiltInCategory)element.Category.Id.ToLong();
                            if (!CategoryIds.Contains(element.Category.Id))
                                continue;

                            items.Add(new FormworkItem(
                                uniqueId: element.UniqueId,
                                elementId: element.Id.ToLong(),
                                elementName: element.Name ?? "Unnamed",
                                categoryId: element.Category.Id.ToLong(),
                                categoryName: element.Category.Name ?? "Unknown"
                            ));
                        }

                        // Final progress update
                        progressViewModel.UpdateProgress(100, Translate("Common_Completed"));

                        return new ExecutorResult<IReadOnlyList<FormworkItem>>(items);
                    }
                    catch (Exception ex)
                    {
                        return new ExecutorResult<IReadOnlyList<FormworkItem>>($"{LocalizationManager.Instance.GetString("_ErrorDuringAnalysis")}: {ex.Message}");
                    }
                    finally
                    {
                        progressView.Close();
                    }

                }
            );
        }


        public Task<ExecutorResult<FormworkAnalysisBatchResult>> AnalyzeSelection(
            List<FormworkItem>? floors = null,
            List<FormworkItem>? beams = null,
            List<FormworkItem>? columns = null,
            List<FormworkItem>? walls = null,
            List<FormworkItem>? foundations = null,
            long materialId = 0,
            long nameBuiltinParameterId = 0,
            string nameSharedParameterGuid = ""
        )
        {
            return Context.Executor.RunAsync(async app =>
            {
                var doc = app.ActiveUIDocument?.Document;
                if (doc == null
                    || (
                            (floors is null || floors.Count == 0) &&
                            (beams is null || beams.Count == 0) &&
                            (columns is null || columns.Count == 0) &&
                            (walls is null || walls.Count == 0) &&
                            (foundations is null || foundations.Count == 0)
                       ))
                {
                    return new ExecutorResult<FormworkAnalysisBatchResult>(LocalizationManager.Instance.GetString("_NoValidElementToAnalyze"));
                }


                // Create and show progress dialog
                var progressViewModel = new ProgressViewModel
                {
                    Title = LocalizationManager.Instance.GetString("Progress_Title"),
                    Message = LocalizationManager.Instance.GetString("Formwork_Description"),
                    CanCancel = true,
                    IsIndeterminate = false
                };

                var progressView = new ProgressView(progressViewModel);
                progressView.Show();


                try
                {
                    FormworkAnalysisBatchResult batch = new();
                    int totalCount = (floors?.Count ?? 0) + (beams?.Count ?? 0) + (columns?.Count ?? 0) + (walls?.Count ?? 0) + (foundations?.Count ?? 0);
                    int updateInterval = Math.Max(1, totalCount / 100);
                    int elementCount = 0;

                    string canceledByUserText = LocalizationManager.Instance.GetString("_CancelByUser");
                    string processingElementIdText = LocalizationManager.Instance.GetString("_ProcessingElementId");

                    if (walls is not null && walls.Count > 0)
                    {
                        FormworkAnalysisResult categorySummary = new();

                        for (int i = 0; i < walls.Count; i++)
                        {
                            FormworkItem item = walls[i];
                            elementCount++;
                            if (progressViewModel.IsCancelled)
                            {
                                return ExecutorResult<FormworkAnalysisBatchResult>.Success(batch, canceledByUserText);
                            }
                            if (elementCount % updateInterval == 0 || elementCount == totalCount - 1)
                            {
                                UpdateProgress(progressViewModel, elementCount * 100 / totalCount, $"{processingElementIdText}: {item.ElementId}");
                            }
                            Element element = doc.GetElement(item.UniqueId);
                            FormworkItemUpdate update = CalculateFormwork(doc, element, materialId);
                            update.Volume = CalculateElementVolume(element);
                            Definition? nameDefinition = ResolveParameterDefinition(element, nameBuiltinParameterId, nameSharedParameterGuid);
                            if (nameDefinition is not null)
                            {
                                GenerateIntersectionAreaText(doc, nameDefinition, update);
                            }
                            categorySummary.ElementCount += 1;
                            categorySummary.TotalFormworkArea += update.FormworkArea;
                            categorySummary.TotalVolume += update.Volume;


                            batch.ItemUpdatesByUniqueId.TryAdd(item.UniqueId, update);
                        }
                        batch.SummaryByCategoryId.TryAdd((int)FormworkCategory.Wall.RevitCategoryId, categorySummary);
                    }

                    if (floors is not null && floors.Count > 0)
                    {
                        FormworkAnalysisResult categorySummary = new();

                        for (int i = 0; i < floors.Count; i++)
                        {
                            FormworkItem item = floors[i];
                            elementCount++;
                            if (progressViewModel.IsCancelled)
                            {
                                return ExecutorResult<FormworkAnalysisBatchResult>.Success(batch, canceledByUserText);
                            }
                            if (elementCount % updateInterval == 0 || elementCount == totalCount - 1)
                            {
                                UpdateProgress(progressViewModel, elementCount * 100 / totalCount, $"{processingElementIdText}: {item.ElementId}");
                                //await Task.Delay(100);
                            }
                            Element element = doc.GetElement(item.UniqueId);
                            FormworkItemUpdate update = CalculateFormwork(doc, element, materialId);
                            update.Volume = CalculateElementVolume(element);
                            Definition? nameDefinition = ResolveParameterDefinition(element, nameBuiltinParameterId, nameSharedParameterGuid);
                            if (nameDefinition is not null)
                            {
                                GenerateIntersectionAreaText(doc, nameDefinition, update);
                            }
                            categorySummary.ElementCount += 1;
                            categorySummary.TotalFormworkArea += update.FormworkArea;
                            categorySummary.TotalVolume += update.Volume;
                            batch.ItemUpdatesByUniqueId.TryAdd(item.UniqueId, update);
                        }

                        batch.SummaryByCategoryId.TryAdd((int)FormworkCategory.Floor.RevitCategoryId, categorySummary);
                    }

                    if (beams is not null && beams.Count > 0)
                    {
                        FormworkAnalysisResult categorySummary = new();

                        for (int i = 0; i < beams.Count; i++)
                        {
                            FormworkItem item = beams[i];
                            elementCount++;
                            if (progressViewModel.IsCancelled)
                            {
                                return ExecutorResult<FormworkAnalysisBatchResult>.Success(batch, canceledByUserText);
                            }
                            if (elementCount % updateInterval == 0 || elementCount == totalCount - 1)
                            {
                                UpdateProgress(progressViewModel, elementCount * 100 / totalCount, $"{processingElementIdText}: {item.ElementId}");
                            }
                            Element element = doc.GetElement(item.UniqueId);
                            FormworkItemUpdate update = CalculateFormwork(doc, element, materialId);
                            update.Volume = CalculateElementVolume(element);
                            Definition? nameDefinition = ResolveParameterDefinition(element, nameBuiltinParameterId, nameSharedParameterGuid);
                            if (nameDefinition is not null)
                            {
                                GenerateIntersectionAreaText(doc, nameDefinition, update);
                            }
                            batch.ItemUpdatesByUniqueId.TryAdd(item.UniqueId, update);
                            categorySummary.ElementCount += 1;
                            categorySummary.TotalFormworkArea += update.FormworkArea;
                            categorySummary.TotalVolume += update.Volume;
                        }

                        batch.SummaryByCategoryId.TryAdd((int)FormworkCategory.Beam.RevitCategoryId, categorySummary);
                    }

                    if (columns is not null && columns.Count > 0)
                    {
                        FormworkAnalysisResult categorySummary = new();

                        for (int i = 0; i < columns.Count; i++)
                        {
                            FormworkItem item = columns[i];
                            elementCount++;
                            if (progressViewModel.IsCancelled)
                            {
                                return ExecutorResult<FormworkAnalysisBatchResult>.Success(batch, canceledByUserText);
                            }
                            if (elementCount % updateInterval == 0 || elementCount == totalCount - 1)
                            {
                                UpdateProgress(progressViewModel, elementCount * 100 / totalCount, $"{processingElementIdText}: {item.ElementId}");
                            }
                            Element element = doc.GetElement(item.UniqueId);
                            FormworkItemUpdate update = CalculateFormwork(doc, element, materialId);
                            update.Volume = CalculateElementVolume(element);
                            Definition? nameDefinition = ResolveParameterDefinition(element, nameBuiltinParameterId, nameSharedParameterGuid);
                            if (nameDefinition is not null)
                            {
                                GenerateIntersectionAreaText(doc, nameDefinition, update);
                            }

                            batch.ItemUpdatesByUniqueId.TryAdd(item.UniqueId, update);
                            categorySummary.ElementCount += 1;
                            categorySummary.TotalFormworkArea += update.FormworkArea;
                            categorySummary.TotalVolume += update.Volume;
                        }

                        batch.SummaryByCategoryId.TryAdd((int)FormworkCategory.Column.RevitCategoryId, categorySummary);
                    }

                    if (foundations is not null && foundations.Count > 0)
                    {
                        FormworkAnalysisResult categorySummary = new();

                        for (int i = 0; i < foundations.Count; i++)
                        {
                            FormworkItem item = foundations[i];
                            elementCount++;
                            if (progressViewModel.IsCancelled)
                            {
                                return ExecutorResult<FormworkAnalysisBatchResult>.Success(batch, canceledByUserText);
                            }
                            if (elementCount % updateInterval == 0 || elementCount == totalCount - 1)
                            {
                                UpdateProgress(progressViewModel, elementCount * 100 / totalCount, $"{processingElementIdText}: {item.ElementId}");
                            }
                            Element element = doc.GetElement(item.UniqueId);
                            FormworkItemUpdate update = CalculateFormwork(doc, element, materialId);
                            update.Volume = CalculateElementVolume(element);

                            Definition? nameDefinition = ResolveParameterDefinition(element, nameBuiltinParameterId, nameSharedParameterGuid);
                            if (nameDefinition is not null)
                            {
                                GenerateIntersectionAreaText(doc, nameDefinition, update);
                            }

                            batch.ItemUpdatesByUniqueId.TryAdd(item.UniqueId, update);
                            categorySummary.ElementCount += 1;
                            categorySummary.TotalFormworkArea += update.FormworkArea;
                            categorySummary.TotalVolume += update.Volume;
                        }

                        batch.SummaryByCategoryId.TryAdd((int)FormworkCategory.Foundation.RevitCategoryId, categorySummary);
                    }

                    // Final progress update
                    progressViewModel.UpdateProgress(100, Translate("Common_Completed"));

                    return ExecutorResult<FormworkAnalysisBatchResult>.Success(batch);
                }
                catch (Exception ex)
                {
                    return ExecutorResult<FormworkAnalysisBatchResult>.Failure(Translate("Formwork_AnalysisError", ex.Message));
                }
                finally
                {
                    progressView.Close();
                }

            });

        }

        private void GenerateIntersectionAreaText(Document document, Definition nameDefinition, FormworkItemUpdate update)
        {

            static string FormatIntersectionAreas(List<FormworkItemIntersection> intersections, IRevitContext context, Document document, Definition nameDefinition)
            {
                if (intersections is null || intersections.Count == 0) return "";
                StringBuilder sb = new();
                foreach (FormworkItemIntersection intersection in intersections)
                {
                    Element intersectionElement = document.GetElement(RevitElementId.Create(intersection.ElementId));
                    string intersectionName = context.Api.GetParameterValueToString(intersectionElement, nameDefinition);
                    sb.Append($"{intersectionName}={context.ConvertSquareFeetToSquareMeters(intersection.IntersectionArea).ToString("F3")};");
                }
                return sb.ToString();
            }
            update.IntersectionBeamAreaText = FormatIntersectionAreas(update.IntersectionBeams, Context, document, nameDefinition);
            update.IntersectionColumnAreaText = FormatIntersectionAreas(update.IntersectionColumns, Context, document, nameDefinition);
            update.IntersectionWallAreaText = FormatIntersectionAreas(update.IntersectionWalls, Context, document, nameDefinition);
            update.IntersectionFloorAreaText = FormatIntersectionAreas(update.IntersectionFloors, Context, document, nameDefinition);
            update.IntersectionFoundationAreaText = FormatIntersectionAreas(update.IntersectionFoundations, Context, document, nameDefinition);
        }

        private FormworkItemUpdate CalculateFormwork(Document doc, Element element, long materialId = 0)
        {
            FormworkItemUpdate update = CalculateElementIntersection(doc, doc.ActiveView, element);
            if (materialId != 0)
            {
                update.OriginalFormworkArea = element.GetMaterialArea(RevitElementId.Create(materialId), false);
            }
            else
            {
                update.OriginalFormworkArea = GetOriginalFormworkArea(element, GetElementUnionSolid(element));
            }

            if (element.Category.Id.ToLong() == (int)BuiltInCategory.OST_Floors || element.Category.Id.ToLong() == element.Category.Id.ToLong())
            {
                Solid? solid = GetElementUnionSolid(element);
                if (solid is not null)
                {
                    switch (element.Category.Id.ToLong())
                    {
                        case (int)BuiltInCategory.OST_Floors:
                            foreach (Face face in solid.Faces)
                            {
                                if (Context.Api.NormalVector(face).DotProduct(-XYZ.BasisZ) > 1e-9)
                                {
                                    update.BottomFormworkArea += face.Area;
                                }
                            }
                            update.SideFormworkArea = update.FormworkArea - update.BottomFormworkArea;
                            break;
                        case (int)BuiltInCategory.OST_StructuralFraming:
                            XYZ vectorZ = (element as FamilyInstance)!.GetTotalTransform().BasisZ;
                            foreach (Face face in solid.Faces)
                            {
                                if (Context.Api.NormalVector(face).DotProduct(-vectorZ) > 1e-9)
                                {
                                    update.BottomFormworkArea += face.Area;
                                }
                            }
                            update.SideFormworkArea = update.FormworkArea - update.BottomFormworkArea;
                            break;
                        default:
                            break;
                    }
                }
            }

            return update;
        }

        private FormworkItemUpdate CalculateElementIntersection(Document doc, View activeView, Element element)
        {
            FormworkItemUpdate update = new()
            {
                UniqueId = element.UniqueId,
                Volume = 0,
                ErrorMessages = []
            };

            Solid? solidA = GetElementUnionSolid(element);
            if (solidA is null)
            {
                update.ErrorMessages.Add(LocalizationManager.Instance.GetString("_CanNotComputeSolid"));
                return update;
            }

            IList<Element> intersectElements = GetIntersectElements(doc, activeView, element);
            if (intersectElements.Count > 0)
            {
                int countError = 0;
                foreach (Element intersectElement in intersectElements)
                {
                    try
                    {
                        string cacheKey = element.Id.ToLong() < intersectElement.Id.ToLong()
                        ? $"{element.Id.ToLong()}:{intersectElement.Id.ToLong()}"
                        : $"{intersectElement.Id.ToLong()}:{element.Id.ToLong()}"
                        ;
                        Solid? solidB = GetElementUnionSolid(intersectElement);
                        if (solidB is null)
                        {
                            countError++;
                            continue;
                        }
                        ExecutorResult<double> intersectionAreaResult = GetIntersectionFormworkArea(cacheKey, solidA, solidB);
                        if (intersectionAreaResult.IsSuccess && intersectionAreaResult.Result > 1e-6) //remove very small intersections
                        {
                            update.AddIntersection(
                                new FormworkItemIntersection()
                                {
                                    ElementId = intersectElement.Id.ToLong(),
                                    IntersectionArea = intersectionAreaResult.Result
                                }
                                , intersectElement.Category.Id.ToLong()
                            );
                        }
                    }
                    catch
                    {
                        countError++;
                        continue;
                    }
                }

                if (countError > 0)
                {
                    update.ErrorMessages.Add(LocalizationManager.Instance.GetString("Formwork_IntersectionsFailedToCompute", countError, intersectElements.Count));
                }
            }
            return update;
        }

        private IList<Element> GetIntersectElements(Document doc, View activeView, Element element)
        {
            LogicalAndFilter filter = new(
                [
                    new ElementMulticategoryFilter(CategoryIds),
                    element.GetBoundingBoxIntersectsFilter(activeView, null, 0),
                    //new ElementIntersectsSolidFilter(elementSolid)
                ]
            );
            return new FilteredElementCollector(doc, activeView.Id)
                .WhereElementIsNotElementType()
                .WherePasses(filter)
                .Excluding([element.Id])
                .ToElements()
                ;

        }

        private double CalculateElementVolume(Element element)
        {
            Parameter volumeParameter = element.get_Parameter(BuiltInParameter.HOST_VOLUME_COMPUTED);
            if (volumeParameter is not null)
            {
                return volumeParameter.AsDouble();
            }
            Solid? eSolid = GetElementUnionSolid(element);
            if (eSolid is null)
            {
                return 0;
            }
            return eSolid.Volume;
        }

        private Solid? GetElementUnionSolid(Element element)
        {
            return cacheService.GetOrSet(
                key: $"{element.Id.ToLong()}",
                func: () => element.GetUnionSolid()
            );
        }

        private ExecutorResult<double> GetIntersectionFormworkArea(string cacheKey, Solid solidA, Solid solidB)
        {
            try
            {
                double intersectionArea = cacheService.GetOrSet(
                    $"intersectionArea_{cacheKey}",
                    () =>
                    {
                        Solid? unionSolid = GetUnionSolid(cacheKey, solidA, solidB)
                            ?? throw new Exception(Translate("Formwork_SolidCalculationFailed"));
                        double area = (solidA.SurfaceArea + solidB.SurfaceArea - unionSolid.SurfaceArea) / 2;
                        return area;
                    }
                );
                return ExecutorResult<double>.Success(intersectionArea);
            }
            catch (Exception ex)
            {
                // If the solids do not intersect or operation fails, return zero area
                return ExecutorResult<double>.Failure(ex.Message);
            }
        }

        private Solid? GetUnionSolid(string cacheKey, Solid solidA, Solid solidB)
        {
            try
            {
                return cacheService.GetOrSet(
                    key: $"unionSolid_{cacheKey}",
                    func: () =>
                    {
                        Solid unionSolid = BooleanOperationsUtils.ExecuteBooleanOperation(solidA, solidB, BooleanOperationsType.Union);
                        return unionSolid;
                    }
                );
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static double GetOriginalFormworkArea(
            Element element,
            Solid? eSolid = null,
            double minVolume = 1e-9
        )
        {
            if (eSolid is null) return -1;
            if (element.Category.Id.ToLong() == (int)BuiltInCategory.OST_StructuralFraming
                || element.Category.Id.ToLong() == (int)BuiltInCategory.OST_Floors)
            {
                if (element is FamilyInstance elementFamilyInstance)
                {
                    XYZ zTf = elementFamilyInstance.GetTotalTransform().BasisZ;

                    var faces = eSolid.Faces;
                    if (eSolid == null || faces.Size == 0 || eSolid.Volume < minVolume)
                    {
                        return -1;
                    }
                    double rt = 0;
                    foreach (Face f in faces)
                    {
                        if (f is PlanarFace fPlanarFace
                            && fPlanarFace.FaceNormal.IsAlmostEqualTo(zTf))
                        {
                            rt += f.Area;
                        }
                    }
                    return eSolid.SurfaceArea - rt;
                }
                else if (element is Floor)
                {
                    double area = element.get_Parameter(BuiltInParameter.HOST_AREA_COMPUTED).AsDouble();
                    if (area < minVolume) return -1;
                    var faces = eSolid.Faces;
                    if (eSolid == null || faces.Size == 0 || eSolid.Volume < minVolume) return -1;
                    double rt = 0;
                    XYZ zTf = XYZ.Zero;
                    foreach (Face f in faces)
                    {
                        if (f is PlanarFace fPlanarFace && f.Area.IsAlmostEqualTo(area))
                        {
                            zTf = fPlanarFace.FaceNormal;
                            break;
                        }
                    }
                    foreach (Face f in faces)
                    {
                        if (f is PlanarFace fPlanarFace && fPlanarFace.FaceNormal.IsAlmostEqualTo(zTf))
                        {
                            rt += f.Area;
                        }
                    }

                    return eSolid.SurfaceArea - rt;
                }
            }
            else if (element.Category.Id.ToLong() == (int)BuiltInCategory.OST_StructuralColumns
                || element.Category.Id.ToLong() == (int)BuiltInCategory.OST_StructuralFoundation
                || element.Category.Id.ToLong() == (int)BuiltInCategory.OST_Walls
                )
            {
                if (element is FamilyInstance elementFamilyInstance)
                {
                    XYZ zTf = elementFamilyInstance.GetTotalTransform().BasisZ;

                    var faces = eSolid.Faces;
                    if (eSolid == null || faces.Size == 0 || eSolid.Volume < minVolume)
                    {
                        return -1;
                    }
                    double rt = 0;
                    foreach (Face f in faces)
                    {
                        if (f is PlanarFace fPlanarFace
                                &&
                                (
                                    fPlanarFace.FaceNormal.IsAlmostEqualTo(zTf)
                                    || fPlanarFace.FaceNormal.IsAlmostEqualTo(-zTf)
                                )
                            )
                        {
                            rt += f.Area;
                        }
                    }
                    return eSolid.SurfaceArea - rt;
                }
                else if (element is Wall)
                {
                    var faces = eSolid.Faces;
                    if (eSolid == null || faces.Size == 0 || eSolid.Volume < minVolume)
                    {
                        return -1;
                    }
                    double rt = 0;
                    foreach (Face f in faces)
                    {
                        if (f is PlanarFace fPlanarFace
                            && (fPlanarFace.FaceNormal.IsAlmostEqualTo(XYZ.BasisZ)
                            || fPlanarFace.FaceNormal.IsAlmostEqualTo(-XYZ.BasisZ)))
                        {
                            rt += f.Area;
                        }
                    }
                    return eSolid.SurfaceArea - rt;
                }
            }
            return -1;
        }

        public Task<ExecutorResult<int>> ApplyParametersAsync(List<FormworkItem> items)
        {
            return Context.Executor.RunAsync(async app =>
            {
                var doc = app.ActiveUIDocument?.Document;
                if (doc == null || items == null || items.Count == 0)
                {
                    return new ExecutorResult<int>(Translate("Formwork_NoValidApplyElements"));
                }


                // Create and show progress dialog
                var progressViewModel = new ProgressViewModel
                {
                    Title = LocalizationManager.Instance.GetString("Progress_Title"),
                    Message = LocalizationManager.Instance.GetString("Formwork_Description"),
                    CanCancel = true,
                    IsIndeterminate = false
                };

                var progressView = new ProgressView(progressViewModel);
                progressView.Show();

                try
                {

                    int totalCount = items.Count;
                    int appliedCount = 0;
                    int updateInterval = Math.Max(1, totalCount / 100);
                    int elementCount = 0;

                    using TransactionGroup transactionGroup = new(doc, Translate("Undo_FormworkArea"));
                    if (transactionGroup.Start() != TransactionStatus.Started)
                    {
                        return ExecutorResult<int>.Failure(Translate("Formwork_StartGroupFailed"));
                    }

                    Dictionary<string, Definition> definitions = [];
                    try
                    {
                        using Transaction transaction = new(doc, Translate("Undo_FormworkAddParameters"));
                        transaction.Start();
                        definitions = AddParameters(app);
                        transaction.Commit();
                    }
                    catch (Exception ex)
                    {
                        return ExecutorResult<int>.Failure(Translate("Formwork_AddParametersError", ex.Message));
                    }

                    if (definitions.Count == 0)
                    {
                        transactionGroup.RollBack();
                        return ExecutorResult<int>.Failure(errorMessage: Translate("Formwork_AddParametersFailed"));
                    }

                    try
                    {
                        Definition formworkAreaDef = definitions[ParameterConstants.Parameter__Formwork_Manager_Formwork_Area];
                        Definition intersectionAreaDef = definitions[ParameterConstants.Parameter__Formwork_Manager_Intersection_Area];
                        Definition originalFormworkAreaDef = definitions[ParameterConstants.Parameter__Formwork_Manager_Original_Formwork_Area];
                        Definition bottomFormworkAreaDef = definitions[ParameterConstants.Parameter__Formwork_Manager_Bottom_Formwork_Area];
                        Definition sideFormworkAreaDef = definitions[ParameterConstants.Parameter__Formwork_Manager_Side_Formwork_Area];
                        Definition beamIntersectionAreaDef = definitions[ParameterConstants.Parameter__Formwork_Manager_Intersection_Beam_Area];
                        Definition wallIntersectionAreaDef = definitions[ParameterConstants.Parameter__Formwork_Manager_Intersection_Wall_Area];
                        Definition floorIntersectionAreaDef = definitions[ParameterConstants.Parameter__Formwork_Manager_Intersection_Floor_Area];
                        Definition columnIntersectionAreaDef = definitions[ParameterConstants.Parameter__Formwork_Manager_Intersection_Column_Area];
                        Definition foundationIntersectionAreaDef = definitions[ParameterConstants.Parameter__Formwork_Manager_Intersection_Foundation_Area];

                        Definition intersectionBeamAreaTextDef = definitions[ParameterConstants.Parameter__Formwork_Manager_Intersection_Beam_Area_Text];
                        Definition intersectionFloorAreaTextDef = definitions[ParameterConstants.Parameter__Formwork_Manager_Intersection_Floor_Area_Text];
                        Definition intersectionColumnAreaTextDef = definitions[ParameterConstants.Parameter__Formwork_Manager_Intersection_Column_Area_Text];
                        Definition intersectionWallAreaTextDef = definitions[ParameterConstants.Parameter__Formwork_Manager_Intersection_Wall_Area_Text];
                        Definition intersectionFoundationAreaTextDef = definitions[ParameterConstants.Parameter__Formwork_Manager_Intersection_Foundation_Area_Text];
                        Definition errorTextDef = definitions[ParameterConstants.Parameter__Formwork_Manager_Formwork_Error_Text];

                        if (
                            formworkAreaDef is null
                            || intersectionAreaDef is null
                            || originalFormworkAreaDef is null
                            || bottomFormworkAreaDef is null
                            || sideFormworkAreaDef is null
                            || beamIntersectionAreaDef is null
                            || wallIntersectionAreaDef is null
                            || floorIntersectionAreaDef is null
                            || columnIntersectionAreaDef is null
                            || foundationIntersectionAreaDef is null
                            || intersectionBeamAreaTextDef is null
                            || intersectionFloorAreaTextDef is null
                            || intersectionColumnAreaTextDef is null
                            || intersectionWallAreaTextDef is null
                            || intersectionFoundationAreaTextDef is null
                            || errorTextDef is null
                        )
                        {
                            return ExecutorResult<int>.Failure(errorMessage: Translate("Formwork_GetParametersFailed"));
                        }

                        string canceledByUserText = LocalizationManager.Instance.GetString("_CancelByUser");
                        string processingElementIdText = LocalizationManager.Instance.GetString("_ProcessingElementId");

                        using Transaction transaction = new(doc, Translate("Undo_FormworkApplyParameters"));
                        transaction.Start();
                        foreach (FormworkItem item in items)
                        {
                            elementCount++;
                            if (progressViewModel.IsCancelled)
                            {
                                transaction.RollBack();
                                transactionGroup.RollBack();
                                return ExecutorResult<int>.Failure(canceledByUserText);
                            }
                            if (elementCount % updateInterval == 0 || elementCount == totalCount - 1)
                            {
                                UpdateProgress(progressViewModel, elementCount * 100 / totalCount, $"{processingElementIdText}: {item.ElementId}");
                            }

                            if (item.FormworkItemUpdate is null) continue;
                            Element element = doc.GetElement(item.UniqueId);
                            if (element is null)
                            {
                                continue;
                            }

                            if (
                                Context.Api.SetParameter(element, formworkAreaDef, item.FormworkItemUpdate.FormworkArea)
                                && Context.Api.SetParameter(element, intersectionAreaDef, item.FormworkItemUpdate.TotalIntersectionFormworkArea)
                                && Context.Api.SetParameter(element, originalFormworkAreaDef, item.FormworkItemUpdate.OriginalFormworkArea)
                                && Context.Api.SetParameter(element, bottomFormworkAreaDef, item.FormworkItemUpdate.BottomFormworkArea)
                                && Context.Api.SetParameter(element, sideFormworkAreaDef, item.FormworkItemUpdate.SideFormworkArea)
                                && Context.Api.SetParameter(element, beamIntersectionAreaDef, item.FormworkItemUpdate.IntersectionBeamArea)
                                && Context.Api.SetParameter(element, wallIntersectionAreaDef, item.FormworkItemUpdate.IntersectionWallArea)
                                && Context.Api.SetParameter(element, floorIntersectionAreaDef, item.FormworkItemUpdate.IntersectionFloorArea)
                                && Context.Api.SetParameter(element, columnIntersectionAreaDef, item.FormworkItemUpdate.IntersectionColumnArea)
                                && Context.Api.SetParameter(element, foundationIntersectionAreaDef, item.FormworkItemUpdate.IntersectionFoundationArea)
                                && Context.Api.SetParameter(element, intersectionBeamAreaTextDef, item.FormworkItemUpdate.IntersectionBeamAreaText)
                                && Context.Api.SetParameter(element, intersectionFloorAreaTextDef, item.FormworkItemUpdate.IntersectionFloorAreaText)
                                && Context.Api.SetParameter(element, intersectionColumnAreaTextDef, item.FormworkItemUpdate.IntersectionColumnAreaText)
                                && Context.Api.SetParameter(element, intersectionWallAreaTextDef, item.FormworkItemUpdate.IntersectionWallAreaText)
                                && Context.Api.SetParameter(element, intersectionFoundationAreaTextDef, item.FormworkItemUpdate.IntersectionFoundationAreaText)
                                && Context.Api.SetParameter(element, errorTextDef, item.FormworkItemUpdate.BuildErrorMessage())
                            )
                            {
                                appliedCount++;
                            }
                            else
                            {

                            }
                        }
                        transaction.Commit();
                    }
                    catch (Exception ex)
                    {
                        transactionGroup.RollBack();
                        return ExecutorResult<int>.Failure($"{LocalizationManager.Instance.GetString("_CanNotSaveToParameters")}: {ex.Message}");
                    }

                    if (transactionGroup.Assimilate() != TransactionStatus.Committed)
                    {
                        return ExecutorResult<int>.Failure(LocalizationManager.Instance.GetString("_CanNotSaveChanges"));
                    }

                    // Final progress update
                    progressViewModel.UpdateProgress(100, Translate("Common_Completed"));
                    return ExecutorResult<int>.Success(appliedCount);
                }
                finally
                {
                    progressView.Close();
                }

            });
        }

        private Dictionary<string, Definition> AddParameters(UIApplication app)
        {

            static Dictionary<string, Definition> AddSharedParameter(
                Dictionary<string, Definition> definitions,
                IRevitContext Context,
                Autodesk.Revit.ApplicationServices.Application application,
                Document document,
                CustomParameter customParameter
            )
            {
                Definition? definition = Context.Api.InsertSharedInstanceParameters(
                    application: application,
                    document: document,
                    sharedParameterFilePath: ParameterConstants.ParameterSharedFilePath(Context.GetRevitVersion()),
                    definitionGroupName: ParameterConstants.Parameter__Formwork_Manager_SP_Group_Name,
                    parameter: customParameter
                );

                if (definition is not null)
                {
                    definitions.Add(customParameter.Name, definition);
                }

                return definitions;
            }

            Dictionary<string, Definition> definitions = [];
            Document document = app.ActiveUIDocument.Document;
            Autodesk.Revit.ApplicationServices.Application application = app.Application;

            CustomParameter customParameter = new()
            {
                CategorySetIds =
                [
                    FormworkCategory.Wall.RevitCategoryId,
                    FormworkCategory.Floor.RevitCategoryId,
                    FormworkCategory.Beam.RevitCategoryId,
                    FormworkCategory.Column.RevitCategoryId,
                    FormworkCategory.Foundation.RevitCategoryId
                ],
                DataTypeForgeTypeIdText = SpecTypeId.Area.TypeId,
                Description = ParameterConstants.Parameter__Formwork_Manager_Formwork_Area__Desc,
                GroupForgeTypeIdText = GroupTypeId.Construction.TypeId,
                Name = ParameterConstants.Parameter__Formwork_Manager_Formwork_Area,
                UserModifiable = true,
                Visible = true,
                Guid = Guid.Parse(ParameterConstants.Parameter__Formwork_Manager_Formwork_Area__Guid),
            };

            AddSharedParameter(
                definitions,
                Context,
                application: application,
                document: document,
                customParameter: customParameter
            );

            customParameter.Description = ParameterConstants.Parameter__Formwork_Manager_Original_Formwork_Area__Desc;
            customParameter.Name = ParameterConstants.Parameter__Formwork_Manager_Original_Formwork_Area;
            customParameter.Guid = Guid.Parse(ParameterConstants.Parameter__Formwork_Manager_Original_Formwork_Area__Guid);

            AddSharedParameter(
                definitions,
                Context,
                application: application,
                document: document,
                customParameter: customParameter
            );

            customParameter.Description = ParameterConstants.Parameter__Formwork_Manager_Intersection_Area__Desc;
            customParameter.Name = ParameterConstants.Parameter__Formwork_Manager_Intersection_Area;
            customParameter.Guid = Guid.Parse(ParameterConstants.Parameter__Formwork_Manager_Intersection_Area__Guid);

            AddSharedParameter(
                definitions,
                Context,
                application: application,
                document: document,
                customParameter: customParameter
            );

            customParameter.Description = ParameterConstants.Parameter__Formwork_Manager_Side_Formwork_Area__Desc;
            customParameter.Name = ParameterConstants.Parameter__Formwork_Manager_Side_Formwork_Area;
            customParameter.Guid = Guid.Parse(ParameterConstants.Parameter__Formwork_Manager_Side_Formwork_Area__Guid);

            AddSharedParameter(
                definitions,
                Context,
                application: application,
                document: document,
                customParameter: customParameter
            );

            customParameter.Description = ParameterConstants.Parameter__Formwork_Manager_Bottom_Formwork_Area__Desc;
            customParameter.Name = ParameterConstants.Parameter__Formwork_Manager_Bottom_Formwork_Area;
            customParameter.Guid = Guid.Parse(ParameterConstants.Parameter__Formwork_Manager_Bottom_Formwork_Area__Guid);

            AddSharedParameter(
                definitions,
                Context,
                application: application,
                document: document,
                customParameter: customParameter
            );

            customParameter.Description = ParameterConstants.Parameter__Formwork_Manager_Intersection_Beam_Area__Desc;
            customParameter.Name = ParameterConstants.Parameter__Formwork_Manager_Intersection_Beam_Area;
            customParameter.Guid = Guid.Parse(ParameterConstants.Parameter__Formwork_Manager_Intersection_Beam_Area__Guid);

            AddSharedParameter(
                definitions,
                Context,
                application: application,
                document: document,
                customParameter: customParameter
            );

            customParameter.Description = ParameterConstants.Parameter__Formwork_Manager_Intersection_Floor_Area__Desc;
            customParameter.Name = ParameterConstants.Parameter__Formwork_Manager_Intersection_Floor_Area;
            customParameter.Guid = Guid.Parse(ParameterConstants.Parameter__Formwork_Manager_Intersection_Floor_Area__Guid);

            AddSharedParameter(
                definitions,
                Context,
                application: application,
                document: document,
                customParameter: customParameter
            );

            customParameter.Description = ParameterConstants.Parameter__Formwork_Manager_Intersection_Column_Area__Desc;
            customParameter.Name = ParameterConstants.Parameter__Formwork_Manager_Intersection_Column_Area;
            customParameter.Guid = Guid.Parse(ParameterConstants.Parameter__Formwork_Manager_Intersection_Column_Area__Guid);

            AddSharedParameter(
                definitions,
                Context,
                application: application,
                document: document,
                customParameter: customParameter
            );

            customParameter.Description = ParameterConstants.Parameter__Formwork_Manager_Intersection_Wall_Area__Desc;
            customParameter.Name = ParameterConstants.Parameter__Formwork_Manager_Intersection_Wall_Area;
            customParameter.Guid = Guid.Parse(ParameterConstants.Parameter__Formwork_Manager_Intersection_Wall_Area__Guid);

            AddSharedParameter(
                definitions,
                Context,
                application: application,
                document: document,
                customParameter: customParameter
            );

            customParameter.Description = ParameterConstants.Parameter__Formwork_Manager_Intersection_Foundation_Area__Desc;
            customParameter.Name = ParameterConstants.Parameter__Formwork_Manager_Intersection_Foundation_Area;
            customParameter.Guid = Guid.Parse(ParameterConstants.Parameter__Formwork_Manager_Intersection_Foundation_Area__Guid);

            AddSharedParameter(
                definitions,
                Context,
                application: application,
                document: document,
                customParameter: customParameter
            );

            customParameter.Description = ParameterConstants.Parameter__Formwork_Manager_Intersection_Beam_Area_Text__Desc;
            customParameter.Name = ParameterConstants.Parameter__Formwork_Manager_Intersection_Beam_Area_Text;
            customParameter.Guid = Guid.Parse(ParameterConstants.Parameter__Formwork_Manager_Intersection_Beam_Area_Text__Guid);
            customParameter.DataTypeForgeTypeIdText = SpecTypeId.String.Text.TypeId;

            AddSharedParameter(
                definitions,
                Context,
                application: application,
                document: document,
                customParameter: customParameter
            );

            customParameter.Description = ParameterConstants.Parameter__Formwork_Manager_Intersection_Floor_Area_Text__Desc;
            customParameter.Name = ParameterConstants.Parameter__Formwork_Manager_Intersection_Floor_Area_Text;
            customParameter.Guid = Guid.Parse(ParameterConstants.Parameter__Formwork_Manager_Intersection_Floor_Area_Text__Guid);
            customParameter.DataTypeForgeTypeIdText = SpecTypeId.String.Text.TypeId;

            AddSharedParameter(
                definitions,
                Context,
                application: application,
                document: document,
                customParameter: customParameter
            );


            customParameter.Description = ParameterConstants.Parameter__Formwork_Manager_Intersection_Column_Area_Text__Desc;
            customParameter.Name = ParameterConstants.Parameter__Formwork_Manager_Intersection_Column_Area_Text;
            customParameter.Guid = Guid.Parse(ParameterConstants.Parameter__Formwork_Manager_Intersection_Column_Area_Text__Guid);
            customParameter.DataTypeForgeTypeIdText = SpecTypeId.String.Text.TypeId;

            AddSharedParameter(
                definitions,
                Context,
                application: application,
                document: document,
                customParameter: customParameter
            );


            customParameter.Description = ParameterConstants.Parameter__Formwork_Manager_Intersection_Wall_Area_Text__Desc;
            customParameter.Name = ParameterConstants.Parameter__Formwork_Manager_Intersection_Wall_Area_Text;
            customParameter.Guid = Guid.Parse(ParameterConstants.Parameter__Formwork_Manager_Intersection_Wall_Area_Text__Guid);
            customParameter.DataTypeForgeTypeIdText = SpecTypeId.String.Text.TypeId;

            AddSharedParameter(
                definitions,
                Context,
                application: application,
                document: document,
                customParameter: customParameter
            );


            customParameter.Description = ParameterConstants.Parameter__Formwork_Manager_Intersection_Foundation_Area_Text__Desc;
            customParameter.Name = ParameterConstants.Parameter__Formwork_Manager_Intersection_Foundation_Area_Text;
            customParameter.Guid = Guid.Parse(ParameterConstants.Parameter__Formwork_Manager_Intersection_Foundation_Area_Text__Guid);
            customParameter.DataTypeForgeTypeIdText = SpecTypeId.String.Text.TypeId;

            AddSharedParameter(
                definitions,
                Context,
                application: application,
                document: document,
                customParameter: customParameter
            );


            customParameter.Description = ParameterConstants.Parameter__Formwork_Manager_Formwork_Error_Text__Desc;
            customParameter.Name = ParameterConstants.Parameter__Formwork_Manager_Formwork_Error_Text;
            customParameter.Guid = Guid.Parse(ParameterConstants.Parameter__Formwork_Manager_Formwork_Error_Text__Guid);
            customParameter.DataTypeForgeTypeIdText = SpecTypeId.String.Text.TypeId;

            AddSharedParameter(
                definitions,
                Context,
                application: application,
                document: document,
                customParameter: customParameter
            );

            return definitions;
        }

        private Definition? ResolveParameterDefinition(Element element, long builtInParameterId = 0, string sharedParameterGuid = "")
        {
            return cacheService.GetOrSet(
                key: $"paramDef_{builtInParameterId}_{sharedParameterGuid}",
                func: () =>
                {
                    Parameter? parameter = ResolveParameter(element, builtInParameterId, sharedParameterGuid, "");
                    return parameter?.Definition;
                }
            );

        }

        private static Parameter? ResolveParameter(
            Element element,
            long parameterId,
            string sharedParameterGuid,
            string parameterName
        )
        {
            if (!string.IsNullOrWhiteSpace(sharedParameterGuid)
                && Guid.TryParse(sharedParameterGuid, out Guid guid)
                && guid != Guid.Empty)
            {
                return element.get_Parameter(guid);
            }

            if (parameterId < 0)
            {
                return element.get_Parameter((BuiltInParameter)parameterId);
            }

            if (parameterId > 0)
            {
                foreach (Parameter parameter in element.Parameters)
                {
                    if (parameter.Id.ToLong() == parameterId)
                    {
                        return parameter;
                    }
                }
            }

            if (!string.IsNullOrWhiteSpace(parameterName))
            {
                foreach (Parameter parameter in element.Parameters)
                {
                    if (string.Equals(parameter.Definition?.Name, parameterName, StringComparison.Ordinal))
                    {
                        return parameter;
                    }
                }
            }

            return null;
        }

        private static string GetParameterValueString(Parameter parameter)
        {
            if (!parameter.HasValue)
            {
                return string.Empty;
            }

            return parameter.StorageType switch
            {
                StorageType.String => parameter.AsString() ?? parameter.AsValueString() ?? string.Empty,
                StorageType.Integer => parameter.AsValueString() ?? parameter.AsInteger().ToString(),
                StorageType.Double => parameter.AsValueString() ?? parameter.AsDouble().ToString(),
                StorageType.ElementId => parameter.AsValueString() ?? parameter.AsElementId().ToString(),
                _ => parameter.AsValueString() ?? string.Empty
            };
        }

        public Task<ExecutorResult<IReadOnlyList<ParameterInfo>>> GetAvailableParametersAsync(string uniqueIdElementProxy)
        {
            return Context.Executor.RunAsync(app =>
            {
                var doc = app.ActiveUIDocument?.Document;
                if (doc == null)
                {
                    return ExecutorResult<IReadOnlyList<ParameterInfo>>.Failure(LocalizationManager.Instance.GetString("_NoActiveDocument"));
                }
                Element? elementProxy = doc.GetElement(uniqueIdElementProxy);
                if (elementProxy == null)
                {
                    return ExecutorResult<IReadOnlyList<ParameterInfo>>.Failure(LocalizationManager.Instance.GetString("_ElementNotFound"));
                }
                IReadOnlyList<ParameterInfo> parameterInfos = GetParameterInfosFromElement(elementProxy);
                return ExecutorResult<IReadOnlyList<ParameterInfo>>.Success(parameterInfos);
            });
        }

        public Task<ExecutorResult<IReadOnlyDictionary<string, string>>> GetElementNamesFromParameterAsync(
            IReadOnlyList<string> uniqueIds,
            long parameterId,
            string sharedParameterGuid,
            string parameterName
        )
        {
            return Context.Executor.RunAsync(app =>
            {
                var doc = app.ActiveUIDocument?.Document;
                if (doc == null)
                {
                    return ExecutorResult<IReadOnlyDictionary<string, string>>.Failure(LocalizationManager.Instance.GetString("_NoActiveDocument"));
                }

                Dictionary<string, string> namesByUniqueId = new(StringComparer.Ordinal);

                foreach (string uniqueId in uniqueIds)
                {
                    if (string.IsNullOrWhiteSpace(uniqueId))
                    {
                        continue;
                    }

                    Element? element = doc.GetElement(uniqueId);
                    if (element is null)
                    {
                        continue;
                    }

                    Parameter? parameter = ResolveParameter(element, parameterId, sharedParameterGuid, parameterName);
                    if (parameter is null)
                    {
                        continue;
                    }

                    string parameterValue = GetParameterValueString(parameter);
                    if (string.IsNullOrWhiteSpace(parameterValue))
                    {
                        continue;
                    }

                    namesByUniqueId[element.UniqueId] = parameterValue.Trim();
                }

                return ExecutorResult<IReadOnlyDictionary<string, string>>.Success(namesByUniqueId);
            });
        }

        private static void UpdateProgress(ProgressViewModel progressViewModel, int progressValue, string status)
        {
#if REVIT_NETFRAMEWORK
            progressViewModel.UpdateProgress(progressValue, status);
#else
            System.Windows.Application.Current.Dispatcher.Invoke(
                priority: System.Windows.Threading.DispatcherPriority.Background,
                callback: () =>
                {
                    progressViewModel.UpdateProgress(progressValue, status);
                }
            );
#endif
        }

        private static ParameterInfo[] GetParameterInfosFromElement(Element element)
        {
            ParameterInfo[] arr = new ParameterInfo[element.Parameters.Size];
            int i = 0;


            foreach (Parameter param in element.Parameters)
            {
                if (param.IsShared)
                {
                    arr[i++] = new ParameterInfo(param.Id.ToLong(), param.GUID, param.Definition.Name);
                }
                else
                {
                    arr[i++] = new ParameterInfo(param.Id.ToLong(), Guid.Empty, param.Definition.Name);
                }
            }

            return arr;
        }

        public Task<ExecutorResult<IReadOnlyList<MaterialInfo>>> GetAvailableMaterialsAsync()
        {
            return Context.Executor.RunAsync(app =>
            {
                var doc = app.ActiveUIDocument?.Document;
                if (doc == null)
                {
                    return ExecutorResult<IReadOnlyList<MaterialInfo>>.Failure(LocalizationManager.Instance.GetString("_NoActiveDocument"));
                }

                var materials = new FilteredElementCollector(doc)
                    .OfClass(typeof(Material))
                    ;
                MaterialInfo[] arr = new MaterialInfo[materials.GetElementCount()];
                int i = 0;
                foreach (var mat in materials)
                {
                    arr[i++] = new MaterialInfo(mat.Id.ToLong(), mat.Name);
                }
                return ExecutorResult<IReadOnlyList<MaterialInfo>>.Success(arr);
            });
        }

        public Task HighlightElementAsync(long elementId)
        {
            return Context.Executor.RunAsync(app =>
            {
                var uidoc = app.ActiveUIDocument;
                if (uidoc == null)
                {
                    return;
                }

                ElementId[] ids = [RevitElementId.Create(elementId)];
                uidoc.Selection.SetElementIds(ids);
                uidoc.ShowElements(ids);
            });
        }
    }
}
