// Project: vtools-core
// Component: Section for Beam
// Purpose: Creates section or detail views for selected structural beams through the Revit API.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using Autodesk.Revit.DB;
using Autodesk.Revit.UI.Selection;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using VToolsV4.BeamViewSection.Models;
using VToolsV4.BeamViewSection.Ports;
using VToolsV4.Core;
using VToolsV4.Core._Class;
using VToolsV4.Core.Services;
using Document = Autodesk.Revit.DB.Document;
using Parameter = Autodesk.Revit.DB.Parameter;
using Transaction = Autodesk.Revit.DB.Transaction;
using static VToolsV4.Core.LocalizationManager;

namespace VToolsV4.BeamViewSection.Infrastructure
{
    public sealed class RevitBeamViewSectionGateway(IRevitContext context) : IBeamViewSectionGateway
    {
        private const double MinInternalLength = 1e-9;
        private const int HorizontalSectionCount = 3;
        private static readonly Regex ParameterTokenRegex = new(@"\{(.*?)\}", RegexOptions.Compiled);

        private readonly IRevitContext _context = context ?? throw new ArgumentNullException(nameof(context));

        public bool HasActiveDocument() => _context.HasActiveDocument();

        public string GetRevitVersion() => _context.GetRevitVersion();

        public Task<ExecutorResult<BeamViewSectionStartupData>> GetStartupDataAsync()
        {
            return _context.Executor.RunAsync(app =>
            {
                Document? doc = app.ActiveUIDocument?.Document;
                if (doc is null)
                {
                    return ExecutorResult<BeamViewSectionStartupData>.Failure(Translate("Common_NoActiveDocument"));
                }

                BeamViewSectionStartupData data = new()
                {
                    ViewFamilyTypes = new FilteredElementCollector(doc)
                        .OfClass(typeof(ViewFamilyType))
                        .Cast<ViewFamilyType>()
                        .Where(x => x.ViewFamily == ViewFamily.Section || x.ViewFamily == ViewFamily.Detail)
                        .OrderBy(x => x.ViewFamily)
                        .ThenBy(x => x.Name, StringComparer.CurrentCultureIgnoreCase)
                        .Select(ToOption)
                        .ToList(),
                    ViewTemplates = new FilteredElementCollector(doc)
                        .OfClass(typeof(ViewSection))
                        .Cast<ViewSection>()
                        .Where(x => x.IsTemplate)
                        .OrderBy(x => x.Name, StringComparer.CurrentCultureIgnoreCase)
                        .Select(ToOption)
                        .ToList(),
                    DimensionTypes = new FilteredElementCollector(doc)
                        .WhereElementIsElementType()
                        .OfClass(typeof(DimensionType))
                        .Cast<DimensionType>()
                        .OrderBy(x => x.Name, StringComparer.CurrentCultureIgnoreCase)
                        .Select(ToOption)
                        .ToList(),
                    BeamParameterNames = GetBeamParameterNames(doc)
                };

                return ExecutorResult<BeamViewSectionStartupData>.Success(data);
            });
        }

        public Task<ExecutorResult<IReadOnlyList<BeamElementItem>>> GetSelectedBeamsAsync()
        {
            return _context.Executor.RunAsync(app =>
            {
                var uidoc = app.ActiveUIDocument;
                if (uidoc is null)
                {
                    return ExecutorResult<IReadOnlyList<BeamElementItem>>.Failure(Translate("Common_NoActiveDocument"));
                }

                IReadOnlyList<long> selectedIds = SelectionService.GetSelectedElementIds(uidoc);
                return ExecutorResult<IReadOnlyList<BeamElementItem>>.Success(
                    BuildBeamItems(uidoc.Document, selectedIds)
                );
            });
        }

        public Task<ExecutorResult<IReadOnlyList<BeamElementItem>>> PickBeamsAsync(
            IReadOnlyList<long> currentSelectionIds
        )
        {
            return _context.Executor.RunAsync(app =>
            {
                var uidoc = app.ActiveUIDocument;
                if (uidoc is null)
                {
                    return ExecutorResult<IReadOnlyList<BeamElementItem>>.Failure(Translate("Common_NoActiveDocument"));
                }

                IReadOnlyList<PickedElement> picked = SelectionService.PickElements(
                    uidoc,
                    prompt: Translate("BeamViewSection_PickPrompt"),
                    currentSelectionIds: currentSelectionIds,
                    builtInCategoryIds: [(long)BuiltInCategory.OST_StructuralFraming]
                );

                return ExecutorResult<IReadOnlyList<BeamElementItem>>.Success(
                    BuildBeamItems(uidoc.Document, picked.Select(x => x.ElementId).ToList())
                );
            });
        }

        public Task<ExecutorResult<IReadOnlyList<BeamSectionNamePreview>>> PreviewSectionNamesAsync(
            IReadOnlyList<BeamElementItem> beams,
            BeamViewSectionProfile profile)
        {
            return _context.Executor.RunAsync(app =>
            {
                Document? doc = app.ActiveUIDocument?.Document;
                if (doc is null)
                {
                    return ExecutorResult<IReadOnlyList<BeamSectionNamePreview>>.Failure(Translate("Common_NoActiveDocument"));
                }

                HashSet<string> existingNames = GetExistingViewNames(doc);
                var requestedNames = new List<(BeamElementItem Item, bool Available, string Vertical, string[] Horizontal)>();
                foreach (BeamElementItem item in beams)
                {
                    if (ResolveElement(doc, item) is not FamilyInstance beam || !IsStructuralFraming(beam))
                    {
                        requestedNames.Add((item, false, string.Empty, []));
                        continue;
                    }

                    string vertical = profile.CreateVerticalSection
                        ? SanitizeViewName(BuildViewName(beam, profile.VerticalViewNamePattern))
                        : string.Empty;
                    string[] horizontal = profile.CreateHorizontalSection
                        ? Enumerable.Range(1, HorizontalSectionCount)
                            .Select(index => SanitizeViewName(BuildHorizontalViewName(beam, profile, index)))
                            .ToArray()
                        : [];
                    requestedNames.Add((item, true, vertical, horizontal));
                }

                var duplicates = requestedNames.SelectMany(row => row.Horizontal.Prepend(row.Vertical))
                    .Where(name => name.Length > 0)
                    .GroupBy(name => name, existingNames.Comparer)
                    .Where(group => group.Count() > 1 || existingNames.Contains(group.Key))
                    .Select(group => group.Key)
                    .ToHashSet(existingNames.Comparer);

                List<BeamSectionNamePreview> rows = [];
                foreach (var row in requestedNames)
                {
                    string status = string.Empty;
                    if (!row.Available)
                    {
                        status = Translate("BeamViewSection_NotABeam");
                    }
                    else if (row.Horizontal.Prepend(row.Vertical).Any(duplicates.Contains))
                    {
                        status = Translate("BeamViewSection_NameConflict");
                    }

                    rows.Add(new BeamSectionNamePreview(row.Item.ElementId, row.Item.Name, row.Vertical,
                        string.Join(", ", row.Horizontal), status));
                }
                return ExecutorResult<IReadOnlyList<BeamSectionNamePreview>>.Success(rows);
            });
        }

        public Task<ExecutorResult<BeamViewSectionRunResult>> CreateSectionsAsync(
            IReadOnlyList<BeamElementItem> beams,
            BeamViewSectionProfile profile
        )
        {
            return _context.Executor.RunAsync(app =>
            {
                Document? doc = app.ActiveUIDocument?.Document;
                if (doc is null)
                {
                    return ExecutorResult<BeamViewSectionRunResult>.Failure(Translate("Common_NoActiveDocument"));
                }

                if (beams.Count == 0)
                {
                    return ExecutorResult<BeamViewSectionRunResult>.Failure(Translate("BeamViewSection_NoBeams"));
                }

                if (!profile.CreateVerticalSection && !profile.CreateHorizontalSection)
                {
                    return ExecutorResult<BeamViewSectionRunResult>.Failure(Translate("BeamViewSection_NoDirection"));
                }

                BeamViewSectionRunResult result = new()
                {
                    TotalBeams = beams.Count
                };

                ViewFamilyType? verticalViewFamilyType = null;
                ViewFamilyType? horizontalViewFamilyType = null;
                ViewSection? verticalViewTemplate = null;
                ViewSection? horizontalViewTemplate = null;
                DimensionType? verticalDimensionType = null;
                DimensionType? horizontalDimensionType = null;

                if (profile.CreateVerticalSection)
                {
                    verticalViewFamilyType = FindViewFamilyType(doc, profile.VerticalViewSectionName);
                    if (verticalViewFamilyType is null)
                    {
                        return ExecutorResult<BeamViewSectionRunResult>.Failure(
                            Translate("BeamViewSection_VerticalTypeNotFound", profile.VerticalViewSectionName)
                        );
                    }

                    if (profile.ApplyVerticalTemplate)
                    {
                        verticalViewTemplate = FindViewTemplate(doc, profile.VerticalViewTemplateName);
                    }

                    if (profile.CreateVerticalDimension)
                    {
                        verticalDimensionType = FindDimensionType(doc, profile.VerticalDimensionTypeName);
                    }
                }

                if (profile.CreateHorizontalSection)
                {
                    horizontalViewFamilyType = FindViewFamilyType(doc, profile.HorizontalViewSectionName);
                    if (horizontalViewFamilyType is null)
                    {
                        return ExecutorResult<BeamViewSectionRunResult>.Failure(
                            Translate("BeamViewSection_HorizontalTypeNotFound", profile.HorizontalViewSectionName)
                        );
                    }

                    if (profile.ApplyHorizontalTemplate)
                    {
                        horizontalViewTemplate = FindViewTemplate(doc, profile.HorizontalViewTemplateName);
                    }

                    if (profile.CreateHorizontalDimension)
                    {
                        horizontalDimensionType = FindDimensionType(doc, profile.HorizontalDimensionTypeName);
                    }
                }

                using TransactionGroup group = new(doc, Translate("Undo_BeamSections"));
                group.Start();

                try
                {
                    foreach (BeamElementItem item in beams)
                    {
                        Element? element = ResolveElement(doc, item);
                        if (element is not FamilyInstance beam)
                        {
                            result.Reports.Add(CreateReport(1, item.ElementId, "FAIL", "REVIT", Translate("BeamViewSection_NotABeam")));
                            continue;
                        }

                        if (!IsStructuralFraming(beam))
                        {
                            result.Reports.Add(CreateReport(2, beam.Id.ToLong(), "FAIL", "REVIT", Translate("BeamViewSection_NotStructuralFraming")));
                            continue;
                        }

                        result.ProcessedBeams++;

                        Curve? curve = (beam.Location as LocationCurve)?.Curve;
                        if (curve is null)
                        {
                            result.Reports.Add(CreateReport(3, beam.Id.ToLong(), "FAIL", "REVIT", Translate("BeamViewSection_NoCurve")));
                            continue;
                        }

                        if (!TryGetBeamDimensions(beam, out double width, out double height))
                        {
                            result.Reports.Add(CreateReport(4, beam.Id.ToLong(), "FAIL", "REVIT", Translate("BeamViewSection_NoDimensions")));
                            continue;
                        }

                        if (profile.CreateVerticalSection && verticalViewFamilyType is not null)
                        {
                            CreateVerticalSection(
                                doc,
                                beam,
                                curve,
                                width,
                                height,
                                verticalViewFamilyType,
                                verticalViewTemplate,
                                verticalDimensionType,
                                profile,
                                result
                            );
                        }

                        if (profile.CreateHorizontalSection && horizontalViewFamilyType is not null)
                        {
                            for (int index = 1; index <= HorizontalSectionCount; index++)
                            {
                                CreateHorizontalSection(
                                    doc,
                                    beam,
                                    curve,
                                    width,
                                    height,
                                    index,
                                    horizontalViewFamilyType,
                                    horizontalViewTemplate,
                                    horizontalDimensionType,
                                    profile,
                                    result
                                );
                            }
                        }
                    }

                    group.Assimilate();
                    return ExecutorResult<BeamViewSectionRunResult>.Success(result);
                }
                catch (Exception ex)
                {
                    group.RollBack();
                    return ExecutorResult<BeamViewSectionRunResult>.Failure(ex);
                }
            });
        }

        public Task ShowElementsAsync(IReadOnlyList<long> elementIds)
        {
            return _context.Executor.RunAsync(app =>
            {
                var uidoc = app.ActiveUIDocument;
                if (uidoc is null || elementIds.Count == 0)
                {
                    return;
                }

                List<ElementId> ids = [.. elementIds.Select(x => RevitElementId.Create(x))];
                uidoc.Selection.SetElementIds(ids);
                uidoc.ShowElements(ids);
            });
        }

        private static void CreateVerticalSection(
            Document doc,
            FamilyInstance beam,
            Curve curve,
            double width,
            double height,
            ViewFamilyType viewFamilyType,
            ViewSection? viewTemplate,
            DimensionType? dimensionType,
            BeamViewSectionProfile profile,
            BeamViewSectionRunResult result
        )
        {
            BoundingBoxXYZ? beamBox = beam.get_BoundingBox(null);
            if (beamBox is null)
            {
                result.Reports.Add(CreateReport(5, beam.Id.ToLong(), "FAIL", "REVIT", Translate("BeamViewSection_NoBounds")));
                return;
            }

            Transform beamTransform = beam.GetTotalTransform();
            Transform sectionTransform = Transform.Identity;
            sectionTransform.BasisZ = beamTransform.BasisY;
            sectionTransform.BasisY = beamTransform.BasisZ;
            sectionTransform.BasisX = -sectionTransform.BasisZ.CrossProduct(sectionTransform.BasisY);
            sectionTransform.Origin = (beamBox.Min + beamBox.Max) / 2;

            double length = curve.Length;
            BoundingBoxXYZ sectionBox = new()
            {
                Transform = sectionTransform,
                Min = new XYZ(
                    -length / 2 - MmToInternal(profile.VerticalLeftOffsetMm),
                    -(height / 2 + MmToInternal(profile.VerticalBottomOffsetMm)),
                    -width / 4
                ),
                Max = new XYZ(
                    length / 2 + MmToInternal(profile.VerticalRightOffsetMm),
                    height / 2 + MmToInternal(profile.VerticalTopOffsetMm),
                    -width / 4 + MmToInternal(profile.VerticalFarClipOffsetMm)
                )
            };

            ViewSection? view = CreateSectionOrDetail(doc, viewFamilyType, sectionBox, beam.Id.ToLong(), result, "vertical");
            if (view is null)
            {
                return;
            }

            result.CreatedViews++;
            ConfigureView(doc, view, viewTemplate, BuildViewName(beam, profile.VerticalViewNamePattern), beam.Id.ToLong(), result, "vertical");
            CreateDimensions(doc, beam, view, dimensionType, height, length, profile.VerticalBottomOffsetMm, profile.VerticalLeftOffsetMm, result);
        }

        private static void CreateHorizontalSection(
            Document doc,
            FamilyInstance beam,
            Curve curve,
            double width,
            double height,
            int sectionIndex,
            ViewFamilyType viewFamilyType,
            ViewSection? viewTemplate,
            DimensionType? dimensionType,
            BeamViewSectionProfile profile,
            BeamViewSectionRunResult result
        )
        {
            Transform beamTransform = beam.GetTotalTransform();
            Transform sectionTransform = Transform.Identity;
            sectionTransform.BasisZ = beamTransform.BasisX;
            sectionTransform.BasisY = beamTransform.BasisZ;
            sectionTransform.BasisX = -sectionTransform.BasisZ.CrossProduct(sectionTransform.BasisY);
            sectionTransform.Origin = curve.Evaluate((double)sectionIndex / 4, true);

            BoundingBoxXYZ sectionBox = new()
            {
                Transform = sectionTransform,
                Min = new XYZ(
                    -width / 2 - MmToInternal(profile.HorizontalLeftOffsetMm),
                    -(height + MmToInternal(profile.HorizontalBottomOffsetMm)),
                    0
                ),
                Max = new XYZ(
                    width / 2 + MmToInternal(profile.HorizontalRightOffsetMm),
                    MmToInternal(profile.HorizontalTopOffsetMm),
                    MmToInternal(profile.HorizontalFarClipOffsetMm)
                )
            };

            ViewSection? view = CreateSectionOrDetail(doc, viewFamilyType, sectionBox, beam.Id.ToLong(), result, "horizontal");
            if (view is null)
            {
                return;
            }

            result.CreatedViews++;
            ConfigureView(doc, view, viewTemplate, BuildHorizontalViewName(beam, profile, sectionIndex), beam.Id.ToLong(), result, "horizontal");
            CreateDimensions(doc, beam, view, dimensionType, height, width, profile.HorizontalBottomOffsetMm, profile.HorizontalLeftOffsetMm, result);
        }

        private static ViewSection? CreateSectionOrDetail(
            Document doc,
            ViewFamilyType viewFamilyType,
            BoundingBoxXYZ sectionBox,
            long beamId,
            BeamViewSectionRunResult result,
            string direction
        )
        {
            using Transaction transaction = new(doc, Translate("Undo_BeamSectionCreate", GetDirectionLabel(direction)));
            transaction.Start();

            try
            {
                ViewSection view = ViewSection.CreateSection(doc, viewFamilyType.Id, sectionBox);
                transaction.Commit();
                return view;
            }
            catch
            {
                try
                {
                    ViewSection view = ViewSection.CreateDetail(doc, viewFamilyType.Id, sectionBox);
                    transaction.Commit();
                    return view;
                }
                catch (Exception ex)
                {
                    transaction.RollBack();
                    result.Reports.Add(CreateReport(6, beamId, "FAIL", "REVIT", Translate("BeamViewSection_CreateViewFailed", GetDirectionLabel(direction), ex.Message)));
                    return null;
                }
            }
        }

        private static void ConfigureView(
            Document doc,
            ViewSection view,
            ViewSection? viewTemplate,
            string requestedName,
            long beamId,
            BeamViewSectionRunResult result,
            string direction
        )
        {
            using Transaction transaction = new(doc, Translate("Undo_BeamSectionConfigure", GetDirectionLabel(direction)));
            transaction.Start();

            try
            {
                if (!string.IsNullOrWhiteSpace(requestedName))
                {
                    view.Name = GetUniqueViewName(doc, requestedName);
                }

                if (viewTemplate is not null)
                {
                    view.ViewTemplateId = viewTemplate.Id;
                }

                transaction.Commit();
            }
            catch (Exception ex)
            {
                transaction.RollBack();
                result.Reports.Add(CreateReport(7, beamId, "FAIL", "REVIT", Translate("BeamViewSection_ConfigureViewFailed", GetDirectionLabel(direction), ex.Message)));
            }
        }

        private static void CreateDimensions(
            Document doc,
            FamilyInstance beam,
            ViewSection view,
            DimensionType? dimensionType,
            double upDimension,
            double rightDimension,
            double bottomOffsetMm,
            double leftOffsetMm,
            BeamViewSectionRunResult result
        )
        {
            if (dimensionType is null)
            {
                return;
            }

            Solid? solid = GetBeamSolidWithReferences(beam);
            if (solid is null)
            {
                result.Reports.Add(CreateReport(8, beam.Id.ToLong(), "FAIL", "REVIT", Translate("BeamViewSection_NoSolid")));
                return;
            }

            Reference? leftRef = null;
            Reference? rightRef = null;
            Reference? topRef = null;
            Reference? bottomRef = null;

            foreach (Face face in solid.Faces)
            {
                if (face is not PlanarFace planarFace || planarFace.Reference is null)
                {
                    continue;
                }

                if (planarFace.FaceNormal.IsAlmostEqualTo(view.RightDirection))
                {
                    rightRef = planarFace.Reference;
                }
                else if (planarFace.FaceNormal.IsAlmostEqualTo(-view.RightDirection))
                {
                    leftRef = planarFace.Reference;
                }
                else if (planarFace.FaceNormal.IsAlmostEqualTo(view.UpDirection))
                {
                    topRef = planarFace.Reference;
                }
                else if (planarFace.FaceNormal.IsAlmostEqualTo(-view.UpDirection))
                {
                    bottomRef = planarFace.Reference;
                }
            }

            if ((leftRef is null || rightRef is null) && (topRef is null || bottomRef is null))
            {
                result.Reports.Add(CreateReport(9, beam.Id.ToLong(), "FAIL", "REVIT", Translate("BeamViewSection_NoFaceReference")));
                return;
            }

            using Transaction transaction = new(doc, Translate("Undo_BeamDimensions"));
            transaction.Start();

            try
            {
                if (leftRef is not null && rightRef is not null)
                {
                    ReferenceArray references = new();
                    references.Append(leftRef);
                    references.Append(rightRef);

                    XYZ lineOrigin = beam.GetTotalTransform().Origin
                        - (upDimension / 2 + MmToInternal(bottomOffsetMm) / 2) * view.UpDirection;
                    Line dimensionLine = Line.CreateUnbound(lineOrigin, view.RightDirection);
                    Dimension dimension = doc.Create.NewDimension(view, dimensionLine, references);
                    dimension.ChangeTypeId(dimensionType.Id);
                }

                if (topRef is not null && bottomRef is not null)
                {
                    ReferenceArray references = new();
                    references.Append(topRef);
                    references.Append(bottomRef);

                    XYZ lineOrigin = beam.GetTotalTransform().Origin
                        - (rightDimension / 2 + MmToInternal(leftOffsetMm) / 2) * view.RightDirection;
                    Line dimensionLine = Line.CreateUnbound(lineOrigin, view.UpDirection);
                    Dimension dimension = doc.Create.NewDimension(view, dimensionLine, references);
                    dimension.ChangeTypeId(dimensionType.Id);
                }

                transaction.Commit();
            }
            catch (Exception ex)
            {
                transaction.RollBack();
                result.Reports.Add(CreateReport(10, beam.Id.ToLong(), "FAIL", "REVIT", Translate("BeamViewSection_DimensionFailed", ex.Message)));
            }
        }

        private static IReadOnlyList<BeamElementItem> BuildBeamItems(Document doc, IEnumerable<long> elementIds)
        {
            List<BeamElementItem> items = [];
            HashSet<long> uniqueIds = [];

            foreach (long id in elementIds)
            {
                if (!uniqueIds.Add(id))
                {
                    continue;
                }

                Element? element = doc.GetElement(RevitElementId.Create(id));
                if (element is not FamilyInstance beam || !IsStructuralFraming(beam))
                {
                    continue;
                }

                Element? type = doc.GetElement(beam.GetTypeId());
                items.Add(new BeamElementItem
                {
                    ElementId = beam.Id.ToLong(),
                    UniqueId = beam.UniqueId,
                    Name = beam.Name ?? string.Empty,
                    FamilyName = beam.Symbol?.FamilyName ?? string.Empty,
                    TypeName = type?.Name ?? beam.Name ?? string.Empty,
                    Length = (beam.Location as LocationCurve)?.Curve.Length ?? 0
                });
            }

            return items;
        }

        private static IReadOnlyList<string> GetBeamParameterNames(Document doc)
        {
            FamilyInstance? beam = new FilteredElementCollector(doc)
                .OfClass(typeof(FamilyInstance))
                .OfCategory(BuiltInCategory.OST_StructuralFraming)
                .WhereElementIsNotElementType()
                .Cast<FamilyInstance>()
                .FirstOrDefault();

            if (beam is null)
            {
                return [];
            }

            SortedSet<string> names = new(StringComparer.CurrentCultureIgnoreCase);
            AddParameterNames(beam, names);

            Element? type = doc.GetElement(beam.GetTypeId());
            if (type is not null)
            {
                AddParameterNames(type, names);
            }

            return [.. names];
        }

        private static void AddParameterNames(Element element, ISet<string> names)
        {
            foreach (Parameter parameter in element.GetOrderedParameters())
            {
                string? name = parameter.Definition?.Name;
                if (name is not null && !string.IsNullOrWhiteSpace(name))
                {
                    names.Add(name);
                }
            }
        }

        private static NamedElementOption ToOption(Element element)
        {
            return new NamedElementOption
            {
                ElementId = element.Id.ToLong(),
                Name = element.Name ?? string.Empty
            };
        }

        private static ViewFamilyType? FindViewFamilyType(Document doc, string name)
        {
            return new FilteredElementCollector(doc)
                .OfClass(typeof(ViewFamilyType))
                .Cast<ViewFamilyType>()
                .FirstOrDefault(x => string.Equals(x.Name, name, StringComparison.CurrentCultureIgnoreCase));
        }

        private static ViewSection? FindViewTemplate(Document doc, string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return null;
            }

            return new FilteredElementCollector(doc)
                .OfClass(typeof(ViewSection))
                .Cast<ViewSection>()
                .FirstOrDefault(x => x.IsTemplate && string.Equals(x.Name, name, StringComparison.CurrentCultureIgnoreCase));
        }

        private static DimensionType? FindDimensionType(Document doc, string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return null;
            }

            return new FilteredElementCollector(doc)
                .WhereElementIsElementType()
                .OfClass(typeof(DimensionType))
                .Cast<DimensionType>()
                .FirstOrDefault(x => string.Equals(x.Name, name, StringComparison.CurrentCultureIgnoreCase));
        }

        private static Element? ResolveElement(Document doc, BeamElementItem item)
        {
            if (!string.IsNullOrWhiteSpace(item.UniqueId))
            {
                Element? byUniqueId = doc.GetElement(item.UniqueId);
                if (byUniqueId is not null)
                {
                    return byUniqueId;
                }
            }

            return doc.GetElement(RevitElementId.Create(item.ElementId));
        }

        private static bool IsStructuralFraming(Element element)
        {
            return element.Category?.Id.ToLong() == (long)BuiltInCategory.OST_StructuralFraming;
        }

        private static bool TryGetBeamDimensions(FamilyInstance beam, out double width, out double height)
        {
            width = GetTypeParameterDouble(beam, "b");
            height = GetTypeParameterDouble(beam, "h");

            if (width > MinInternalLength && height > MinInternalLength)
            {
                return true;
            }

            BoundingBoxXYZ? box = beam.get_BoundingBox(null);
            if (box is null)
            {
                return false;
            }

            Transform inverse = beam.GetTotalTransform().Inverse;
            List<XYZ> corners =
            [
                new XYZ(box.Min.X, box.Min.Y, box.Min.Z),
                new XYZ(box.Min.X, box.Min.Y, box.Max.Z),
                new XYZ(box.Min.X, box.Max.Y, box.Min.Z),
                new XYZ(box.Min.X, box.Max.Y, box.Max.Z),
                new XYZ(box.Max.X, box.Min.Y, box.Min.Z),
                new XYZ(box.Max.X, box.Min.Y, box.Max.Z),
                new XYZ(box.Max.X, box.Max.Y, box.Min.Z),
                new XYZ(box.Max.X, box.Max.Y, box.Max.Z)
            ];

            List<XYZ> local = [.. corners.Select(inverse.OfPoint)];
            width = local.Max(x => x.Y) - local.Min(x => x.Y);
            height = local.Max(x => x.Z) - local.Min(x => x.Z);

            return width > MinInternalLength && height > MinInternalLength;
        }

        private static double GetTypeParameterDouble(Element element, string parameterName)
        {
            Element? type = element.Document.GetElement(element.GetTypeId());
            Parameter? parameter = type?.LookupParameter(parameterName);
            return parameter?.HasValue == true && parameter.StorageType == StorageType.Double
                ? parameter.AsDouble()
                : 0;
        }

        private static Solid? GetBeamSolidWithReferences(FamilyInstance beam)
        {
            Options options = new()
            {
                ComputeReferences = true,
                DetailLevel = ViewDetailLevel.Fine,
                IncludeNonVisibleObjects = false
            };

            GeometryElement? geometry = beam.get_Geometry(options);
            if (geometry is null)
            {
                return null;
            }

            return ExtractSolids(geometry)
                .OrderByDescending(x => x.Volume)
                .FirstOrDefault(x => x.Volume > MinInternalLength && x.Faces.Size > 0);
        }

        private static IEnumerable<Solid> ExtractSolids(GeometryElement geometryElement)
        {
            foreach (GeometryObject geometryObject in geometryElement)
            {
                if (geometryObject is Solid solid && solid.Volume > MinInternalLength && solid.Faces.Size > 0)
                {
                    yield return solid;
                    continue;
                }

                if (geometryObject is GeometryInstance instance)
                {
                    GeometryElement? instanceGeometry = instance.GetInstanceGeometry();
                    if (instanceGeometry is null)
                    {
                        continue;
                    }

                    foreach (Solid nestedSolid in ExtractSolids(instanceGeometry))
                    {
                        yield return nestedSolid;
                    }
                }
            }
        }

        private static string BuildHorizontalViewName(FamilyInstance beam, BeamViewSectionProfile profile, int index)
        {
            return $"{BuildViewName(beam, profile.HorizontalViewNamePattern)}_{index}";
        }

        private static string BuildViewName(FamilyInstance beam, string pattern)
        {
            string result = string.IsNullOrWhiteSpace(pattern)
                ? $"Beam_{beam.Id.ToLong()}"
                : pattern.Trim();

            foreach (Match match in ParameterTokenRegex.Matches(result))
            {
                string parameterName = match.Groups[1].Value;
                Parameter? parameter = GetParameter(beam, parameterName);
                string replacement = parameter is null || !parameter.HasValue
                    ? string.Empty
                    : ToReadableValue(parameter);
                result = result.Replace(match.Value, replacement);
            }

            return string.IsNullOrWhiteSpace(result)
                ? $"Beam_{beam.Id.ToLong()}"
                : SanitizeViewName(result);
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
            if (parameter.StorageType == StorageType.Double)
            {
                return parameter.AsValueString()
                    ?? parameter.AsDouble().ToString("0.###", CultureInfo.InvariantCulture);
            }

            if (parameter.StorageType == StorageType.ElementId)
            {
                return parameter.AsValueString() ?? parameter.AsElementId().ToLong().ToString(CultureInfo.InvariantCulture);
            }

            if (parameter.StorageType == StorageType.Integer)
            {
                return parameter.AsValueString() ?? parameter.AsInteger().ToString(CultureInfo.InvariantCulture);
            }

            return parameter.AsString() ?? string.Empty;
        }

        private static string SanitizeViewName(string name)
        {
            char[] invalidChars = ['\\', '/', ':', '{', '}', '[', ']', '|', ';', '<', '>', '?', '`', '~'];
            string sanitized = name;
            foreach (char invalidChar in invalidChars)
            {
                sanitized = sanitized.Replace(invalidChar, '_');
            }

            return sanitized.Trim();
        }

        private static string GetDirectionLabel(string direction)
        {
            return direction == "vertical"
                ? Translate("BeamViewSection_DirectionVertical")
                : Translate("BeamViewSection_DirectionHorizontal");
        }

        private static string GetUniqueViewName(Document doc, string requestedName)
        {
            string cleanName = SanitizeViewName(requestedName);
            if (string.IsNullOrWhiteSpace(cleanName))
            {
                cleanName = "Beam Section";
            }

            HashSet<string> existingNames = GetExistingViewNames(doc);

            if (!existingNames.Contains(cleanName))
            {
                return cleanName;
            }

            for (int i = 1; i < 10000; i++)
            {
                string candidate = $"{cleanName}_{i}";
                if (!existingNames.Contains(candidate))
                {
                    return candidate;
                }
            }

            return $"{cleanName}_{Guid.NewGuid():N}";
        }

        private static HashSet<string> GetExistingViewNames(Document doc) => new FilteredElementCollector(doc)
            .OfClass(typeof(View))
            .Cast<View>()
            .Select(view => view.Name)
            .ToHashSet(StringComparer.CurrentCultureIgnoreCase);

        private static double MmToInternal(double millimeters)
        {
            return UnitUtils.ConvertToInternalUnits(millimeters, UnitTypeId.Millimeters);
        }

        private static BeamViewSectionReportItem CreateReport(
            int codeNumber,
            long elementId,
            string reportType,
            string reportLevel,
            string message
        )
        {
            return new BeamViewSectionReportItem
            {
                BeamElementId = elementId,
                Code = $"#E{codeNumber:D3}",
                ReportType = reportType,
                ReportLevel = reportLevel,
                Category = Translate("Category_StructuralFraming"),
                Message = message
            };
        }
    }
}
