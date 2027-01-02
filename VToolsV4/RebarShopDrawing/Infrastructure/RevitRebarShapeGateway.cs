using VToolsV4.Core._Class;
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.ExtensibleStorage;
using Autodesk.Revit.DB.Structure;
using Autodesk.Revit.UI;
using Autodesk.Revit.UI.Selection;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using VToolsV4.Core;
using VToolsV4.Core.Logging;
using VToolsV4.RebarShopDrawing.Models;
using VToolsV4.RebarShopDrawing.Ports;
using VToolsV4.RebarShopDrawing.Services;
using VToolsV4.RebarShopDrawing.Views;
using static VToolsV4.Core.LocalizationManager;

namespace VToolsV4.RebarShopDrawing.Infrastructure;

public sealed class RevitRebarShapeGateway(IRevitContext context) : IRebarShapeGateway
{
    private static readonly Guid SchemaId = new("ca7f6c80-c398-48a1-8552-9d95ac30d036");
    private Document? _document;

    public Task<ShapeOptions> LoadAsync() => context.Executor.RunAsync(app =>
    {
        _document = app.ActiveUIDocument?.Document ?? throw new InvalidOperationException(Translate("Common_NoActiveDocument"));
        ShapeOptions options = ReadOptions(_document);
        LogManagerProvider.Current.Info(LogFeatures.RebarShopDrawing,
            $"Rebar Shape: loaded {options.Lines.Count} line styles, {options.Texts.Count} text types, and {options.Tags.Count} tag types.");
        return options;
    });

    public Task<ExecutorResult<bool>> PlaceAsync(ShapeSettings settings) => context.Executor.RunAsync(app =>
    {
        if (app.ActiveUIDocument?.Document.Equals(_document) != true)
            return ExecutorResult<bool>.Failure(Translate("Rebar_DocumentChanged"));
        Place(app, settings);
        return ExecutorResult<bool>.Success(true);
    });

    public static ShapeOptions ReadOptions(Document doc) => new(
        doc.Settings.Categories.get_Item(BuiltInCategory.OST_Lines).SubCategories.Cast<Category>()
            .Select(c => c.GetGraphicsStyle(GraphicsStyleType.Projection)).Where(c => c != null)
            .Select(c => new NamedOption(c.Id.ToLong(), c.Name)).OrderBy(c => c.Name).ToList(),
        new FilteredElementCollector(doc).OfClass(typeof(TextNoteType)).Cast<TextNoteType>()
            .Select(c => new NamedOption(c.Id.ToLong(), c.Name)).OrderBy(c => c.Name).ToList(),
        new FilteredElementCollector(doc).OfClass(typeof(FamilySymbol)).OfCategory(BuiltInCategory.OST_RebarTags)
            .Cast<FamilySymbol>().Select(c => new NamedOption(c.Id.ToLong(), c.FamilyName + ": " + c.Name))
            .OrderBy(c => c.Name).ToList());

    public static void Place(UIApplication app, ShapeSettings settings)
    {
        UIDocument ui = app.ActiveUIDocument;
        Document doc = ui.Document;
        View view = ui.ActiveView;
        if (view.IsTemplate || view is not ViewPlan && view is not ViewSection && view is not ViewDrafting)
            throw new InvalidOperationException(Translate("Rebar_InvalidView"));
        ShapeOptions options = ReadOptions(doc);
        if (!RebarShapeValidator.IsValid(settings, options)) throw new InvalidOperationException(Translate("Rebar_InvalidOptions"));
        var lineOption = RebarShapeValidator.FindType(options.Lines, settings.LineStyleId, settings.LineStyle)!;
        var line = (GraphicsStyle)doc.GetElement(RevitElementId.Create(lineOption.Id));
        var textType = settings.AutoDimension
            ? (TextNoteType)doc.GetElement(RevitElementId.Create(RebarShapeValidator.FindType(options.Texts, settings.TextTypeId, settings.TextType)!.Id)) : null;
        var tagType = settings.AutoTag
            ? RevitElementId.Create(RebarShapeValidator.FindType(options.Tags, settings.TagTypeId, settings.TagType)!.Id) : ElementId.InvalidElementId;
        var reader = new RebarGeometryReader();
        ILogManager log = LogManagerProvider.Current;
        long viewId = view.Id.ToLong();
        int placed = 0;
        int failed = 0;
        var placedBars = new List<RebarPlacementOverlay.Bar>();
        using UIView? uiView = ui.GetOpenUIViews().FirstOrDefault(candidate => candidate.ViewId == view.Id);
        var drawingArea = uiView?.GetWindowRectangle();
        using var overlay = drawingArea is null ? null : RebarPlacementOverlay.TryCreate(app.MainWindowHandle,
            new Int32Rect(drawingArea.Left, drawingArea.Top, drawingArea.Right - drawingArea.Left, drawingArea.Bottom - drawingArea.Top),
            view.Name, lineOption.Name, settings.Unit);
        log.Info(LogFeatures.RebarShopDrawing, $"Rebar Shape: started placement in view {viewId}.");
        while (true)
        {
            Rebar? rebar = null;
            try
            {
                string pickBarPrompt = Translate("Rebar_ShapePickBar");
                overlay?.Show(pickBarPrompt, placedBars);
                var reference = ui.Selection.PickObject(ObjectType.Element, new RebarFilter(), pickBarPrompt);
                rebar = (Rebar)doc.GetElement(reference);
                RebarDrawing drawing = reader.Read(rebar, settings.AutoDimension);
                var bar = DescribeBar(rebar);
                string prompt = Translate(settings.Replace ? "Rebar_ShapePickReplacePoint" : "Rebar_ShapePickPoint");
                overlay?.Show(prompt, placedBars, bar, drawing);
                XYZ point = PickPoint(ui, view, prompt);
                overlay?.Show(prompt, placedBars);
                using var tx = new Transaction(doc, Translate("Ribbon_RebarShape"));
                tx.Start();
                var failures = RebarTransactionFailures.Configure(tx);
                if (settings.Replace) DeleteOld(doc, view, rebar.Id);
                var created = new List<ElementId>();
                XYZ Map(DrawingPoint p) => point + view.RightDirection * p.X + view.UpDirection * p.Y;
                var schema = GetSchema();
                string source = rebar.UniqueId;
                foreach (var c in drawing.Curves)
                {
                    Curve curve = c.Middle == null ? Line.CreateBound(Map(c.Start), Map(c.End)) :
                        Arc.Create(Map(c.Start), Map(c.End), Map(c.Middle));
                    DetailCurve detail = doc.Create.NewDetailCurve(view, curve);
                    detail.LineStyle = line;
                    Mark(detail, schema, source);
                    created.Add(detail.Id);
                }
                if (textType != null)
                {
                    double offset = textType.get_Parameter(BuiltInParameter.TEXT_SIZE).AsDouble() * view.Scale * settings.Distance;
                    foreach (var label in drawing.Dimensions)
                    {
                        var c = label.Curve;
                        XYZ a = Map(c.Start), b = Map(c.End);
                        XYZ mid = c.Middle == null ? (a + b) / 2 : Map(c.Middle);
                        XYZ direction = (b - a).Normalize();
                        if (direction.DotProduct(view.RightDirection) < 0) direction = -direction;
                        XYZ normal = view.ViewDirection.CrossProduct(direction).Normalize();
                        double rotation = Math.Atan2(direction.DotProduct(view.UpDirection), direction.DotProduct(view.RightDirection));
                        var noteOptions = new TextNoteOptions(textType.Id)
                        { HorizontalAlignment = HorizontalTextAlignment.Center, Rotation = rotation };
                        var note = TextNote.Create(doc, view.Id, mid + normal * offset,
                            RebarLengthFormatter.Format(label, drawing, settings.Unit), noteOptions);
                        Mark(note, schema, source);
                        created.Add(note.Id);
                    }
                }
                if (settings.Group)
                {
                    Group group = doc.Create.NewGroup(created);
                    group.GroupType.Name = "Rebar Shape " + rebar.Id.ToLong() + " " + Guid.NewGuid().ToString("N").Substring(0, 8);
                    Mark(group, schema, source);
                }
                if (settings.AutoTag)
                {
                    var points = drawing.Curves.SelectMany(c => c.Samples ?? new[] { c.Start, c.End }).ToList();
                    double right = points.Max(p => p.X);
                    double up = points.Max(p => p.Y);
                    var tag = IndependentTag.Create(doc, tagType, view.Id, new Reference(rebar), false,
                        TagOrientation.Horizontal, Map(new DrawingPoint(right, up)) + view.UpDirection * (view.Scale * 0.01));
                    Mark(tag, schema, source);
                }
                if (tx.Commit() != TransactionStatus.Committed)
                    throw new InvalidOperationException(string.IsNullOrEmpty(failures.ErrorMessage) ?
                        Translate("Rebar_CommitFailed") : failures.ErrorMessage);
                placed++;
                if (settings.Replace)
                    placedBars.RemoveAll(item => item.Id == bar.Id);
                placedBars.Insert(0, bar);
                if (placedBars.Count > 4)
                    placedBars.RemoveAt(4);
                log.Info(LogFeatures.RebarShopDrawing, $"Rebar Shape: placed rebar {rebar.Id.ToLong()} in view {viewId}.");
            }
            catch (Autodesk.Revit.Exceptions.OperationCanceledException)
            {
                log.Info(LogFeatures.RebarShopDrawing,
                    $"Rebar Shape: placement ended by user in view {viewId}. Placed: {placed}, failed: {failed}.");
                return;
            }
            catch (Exception ex) when (rebar is not null)
            {
                overlay?.Show(Translate("Rebar_ShapePickBar"), placedBars);
                failed++;
                log.Error(LogFeatures.RebarShopDrawing,
                    $"Rebar Shape: placement failed for rebar {rebar.Id.ToLong()} in view {viewId}.", ex);
                TaskDialog.Show(Translate("Ribbon_RebarShape"), $"{rebar.Id.ToLong()}: {ex.Message}");
            }
        }
    }

    private static RebarPlacementOverlay.Bar DescribeBar(Rebar rebar)
    {
        long id = rebar.Id.ToLong();
        var diameter = rebar.Document.GetElement(rebar.GetTypeId())?.get_Parameter(BuiltInParameter.REBAR_BAR_DIAMETER);
        string diameterLabel = diameter?.AsValueString() is { Length: > 0 } value ? $"Ø{value}" : "—";
        string? mark = rebar.get_Parameter(BuiltInParameter.ALL_MODEL_MARK)?.AsString();
        return new RebarPlacementOverlay.Bar(id, string.IsNullOrWhiteSpace(mark) ? id.ToString() : mark!, diameterLabel);
    }

    private static XYZ PickPoint(UIDocument ui, View view, string prompt)
    {
        if (view.SketchPlane != null) return ui.Selection.PickPoint(prompt);
        using var tx = new Transaction(ui.Document, Translate("Rebar_PickPoint"));
        tx.Start();
        try
        {
            view.SketchPlane = SketchPlane.Create(ui.Document, Plane.CreateByNormalAndOrigin(view.ViewDirection, view.Origin));
            ui.Document.Regenerate();
            return ui.Selection.PickPoint(prompt);
        }
        finally { tx.RollBack(); }
    }

    private static Schema GetSchema()
    {
        var schema = Schema.Lookup(SchemaId);
        if (schema != null) return schema;
        var builder = new SchemaBuilder(SchemaId);
        builder.SetSchemaName("VToolsRebarShape");
        builder.AddSimpleField("Source", typeof(string));
        return builder.Finish();
    }

    private static void Mark(Element element, Schema schema, string source)
    {
        var entity = new Entity(schema);
        entity.Set("Source", source);
        element.SetEntity(entity);
    }

    private static void DeleteOld(Document doc, View view, ElementId rebarId)
    {
        string source = doc.GetElement(rebarId).UniqueId;
        var schema = GetSchema();
        var elements = new FilteredElementCollector(doc, view.Id).WhereElementIsNotElementType()
            .ToElements().Where(e => e.OwnerViewId == view.Id).ToList();
        bool Owned(Element e)
        {
            var entity = e.GetEntity(schema);
            return entity.IsValid() && entity.Get<string>("Source") == source;
        }
        var groups = elements.OfType<Group>().Where(g => Owned(g) ||
            g.GroupType.Name == "Rebar Shape and Detail of " + rebarId.ToLong()).Select(g => g.Id).ToList();
        if (groups.Count > 0) doc.Delete(groups);
        var remaining = elements.Where(e => e.IsValidObject && e.GroupId == ElementId.InvalidElementId &&
            (e is DetailCurve || e is TextNote || e is IndependentTag) && Owned(e)).Select(e => e.Id).ToList();
        if (remaining.Count > 0) doc.Delete(remaining);
    }

    internal sealed class RebarFilter : ISelectionFilter
    {
        public bool AllowElement(Element element) => element is Rebar;
        public bool AllowReference(Reference reference, XYZ position) => false;
    }
}

