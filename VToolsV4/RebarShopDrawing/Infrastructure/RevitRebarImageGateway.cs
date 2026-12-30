using VToolsV4.Core._Class;
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Structure;
using Autodesk.Revit.UI;
using Autodesk.Revit.UI.Selection;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using VToolsV4.Core;
using VToolsV4.Core.Logging;
using VToolsV4.RebarShopDrawing.Models;
using VToolsV4.RebarShopDrawing.Ports;
using VToolsV4.RebarShopDrawing.Services;
using static VToolsV4.Core.LocalizationManager;

namespace VToolsV4.RebarShopDrawing.Infrastructure;

public sealed class RevitRebarImageGateway(IRevitContext context) : IRebarImageGateway
{
    private static readonly BuiltInCategory[] HostCategories =
    [
        BuiltInCategory.OST_StructuralFoundation, BuiltInCategory.OST_StructuralFraming,
        BuiltInCategory.OST_StructuralColumns, BuiltInCategory.OST_Walls, BuiltInCategory.OST_Floors
    ];
    private Document? _document;

    public Task<IReadOnlyList<HostCategory>> CategoriesAsync() => context.Executor.RunAsync<IReadOnlyList<HostCategory>>(app =>
    {
        var doc = app.ActiveUIDocument?.Document ?? throw new InvalidOperationException(Translate("Common_NoActiveDocument"));
        var categories = HostCategories.Select(c => new HostCategory((long)c, doc.Settings.Categories.get_Item(c).Name)).ToList();
        LogManagerProvider.Current.Info(LogFeatures.RebarShopDrawing, $"Rebar Image: loaded {categories.Count} host categories.");
        return categories;
    });

    public Task<ImageSelection?> SelectAsync(RebarSelectionMode mode, IReadOnlyList<long> categories, ImageSettings settings, string folder)
        => context.Executor.RunAsync<ImageSelection?>(app =>
        {
            try { return Select(app, mode, categories, settings, folder); }
            catch (Autodesk.Revit.Exceptions.OperationCanceledException) { return null; }
        });

    private ImageSelection Select(UIApplication app, RebarSelectionMode mode, IReadOnlyList<long> categories,
        ImageSettings settings, string folder)
    {
        var ui = app.ActiveUIDocument ?? throw new InvalidOperationException(Translate("Common_NoActiveDocument"));
        var doc = ui.Document;
        var selected = ui.Selection.GetElementIds().Select(doc.GetElement).Where(e => e != null).ToList();
        var allowed = HostCategories.Select(c => (long)c).ToList();
        var filter = new HostFilter(allowed);
        if (mode == RebarSelectionMode.Rebar && !selected.Any(e => e is Rebar))
            selected = ui.Selection.PickObjects(ObjectType.Element, new RevitRebarShapeGateway.RebarFilter(), Translate("Rebar_Pick"))
                .Select(r => doc.GetElement(r)).ToList();
        if (mode == RebarSelectionMode.Host && !selected.Any(filter.AllowElement))
            selected = ui.Selection.PickObjects(ObjectType.Element, filter, Translate("Rebar_PickHost"))
                .Select(r => doc.GetElement(r)).ToList();
        var ids = new HashSet<ElementId>(selected.Where(e => mode == RebarSelectionMode.Host
            ? filter.AllowElement(e) : e is Rebar).Select(e => e.Id));
        IEnumerable<Rebar> rebars = new FilteredElementCollector(doc).OfClass(typeof(Rebar)).Cast<Rebar>();
        rebars = mode switch
        {
            RebarSelectionMode.Rebar => rebars.Where(r => ids.Contains(r.Id)),
            RebarSelectionMode.Host => rebars.Where(r => ids.Contains(r.GetHostId())),
            _ => rebars.Where(r => doc.GetElement(r.GetHostId())?.Category is Category c && categories.Contains(c.Id.ToLong()))
        };
        if (string.IsNullOrWhiteSpace(folder) || _document != null && !doc.Equals(_document))
            folder = doc.IsModelInCloud || string.IsNullOrEmpty(doc.PathName) || !Path.IsPathRooted(doc.PathName)
                ? "" : Path.Combine(Path.GetDirectoryName(doc.PathName)!, "Project Content", "Rebar Images");
        var selectedRebars = rebars.ToList();
        var rows = selectedRebars.Select(r => Row(doc, r, settings, folder)).Where(r => !settings.SkipAssigned || !r.Assigned)
            .OrderBy(r => r.Id).ToList();
        _document = doc;
        var parameterNames = selectedRebars.SelectMany(r => r.Parameters.Cast<Parameter>())
            .Where(p => p.Definition != null).Select(p => p.Definition.Name)
            .Distinct().OrderBy(n => n, StringComparer.CurrentCultureIgnoreCase).ToList();
        LogManagerProvider.Current.Info(LogFeatures.RebarShopDrawing,
            $"Rebar Image: selection by {mode} loaded {rows.Count} of {selectedRebars.Count} rebars. Skip assigned: {settings.SkipAssigned}.");
        return new ImageSelection(folder, rows, parameterNames);
    }

    public Task<IReadOnlyList<ImageRow>> RefreshAsync(IReadOnlyList<ImageRow> rows, ImageSettings settings, string folder) =>
        context.Executor.RunAsync<IReadOnlyList<ImageRow>>(app =>
        {
            var doc = app.ActiveUIDocument?.Document;
            if (doc == null || !doc.Equals(_document)) throw new InvalidOperationException(Translate("Rebar_DocumentChanged"));
            var refreshed = rows.Select(row => doc.GetElement(RevitElementId.Create(row.Id)) is Rebar rebar && rebar.UniqueId == row.UniqueId
                ? Row(doc, rebar, settings, folder)
                : row with { Status = Translate("Rebar_Error"), Error = Translate("Rebar_MissingElement") }).ToList();
            int missing = refreshed.Count(row => !string.IsNullOrEmpty(row.Error));
            LogManagerProvider.Current.Info(LogFeatures.RebarShopDrawing,
                $"Rebar Image: refreshed {refreshed.Count} rows. Missing: {missing}.");
            return refreshed;
        });

    public Task<ExecutorResult<IReadOnlyList<ImageRow>>> RunAsync(ImageOperation operation, IReadOnlyList<ImageRow> rows,
        ImageSettings settings, string folder, IRebarImageProgress progress) => context.Executor.RunAsync<ExecutorResult<IReadOnlyList<ImageRow>>>(app =>
    {
        ILogManager log = LogManagerProvider.Current;
        log.Info(LogFeatures.RebarShopDrawing,
            $"Rebar Image: started {operation} for {rows.Count} rebars. Overwrite: {settings.Overwrite}.");
        var doc = app.ActiveUIDocument?.Document;
        if (doc == null || !doc.Equals(_document) || !doc.IsValidObject)
            return ExecutorResult<IReadOnlyList<ImageRow>>.Failure(Translate("Rebar_DocumentChanged"));
        if (string.IsNullOrWhiteSpace(folder)) return ExecutorResult<IReadOnlyList<ImageRow>>.Failure(Translate("Rebar_SelectFolder"));
        if (operation == ImageOperation.Create) Directory.CreateDirectory(folder);
        var result = new List<ImageRow>();
        using var group = operation == ImageOperation.Create ? null : new TransactionGroup(doc, Translate("Ribbon_RebarImage"));
        group?.Start();
        int completed = 0;
        int succeeded = 0;
        int reused = 0;
        int skipped = 0;
        int failed = 0;
        int cancelled = 0;
        foreach (var previous in rows)
        {
            if (progress.IsCancelled) { cancelled++; result.Add(previous); continue; }
            var rebar = doc.GetElement(RevitElementId.Create(previous.Id)) as Rebar;
            if (rebar == null || rebar.UniqueId != previous.UniqueId)
            {
                failed++;
                log.Error(LogFeatures.RebarShopDrawing, $"Rebar Image: {operation} failed for rebar {previous.Id}. Element is missing or replaced.");
                result.Add(previous with { Status = Translate("Rebar_Error"), Error = Translate("Rebar_MissingElement") });
                progress.UpdateProgress(++completed * 100 / Math.Max(1, rows.Count), $"{completed}/{rows.Count}");
                continue;
            }
            try
            {
                var current = Row(doc, rebar, settings, folder);
                bool shouldProcess = operation == ImageOperation.Reload ? current.Assigned : settings.Overwrite || !current.Assigned;
                bool reuseFile = shouldProcess && operation == ImageOperation.Create && !settings.Overwrite && File.Exists(current.File);
                if (shouldProcess)
                {
                    if (operation == ImageOperation.Create)
                    {
                        if (!reuseFile)
                        {
                            var drawing = new RebarGeometryReader().ReadImage(rebar);
                            RebarImageRenderer.Save(drawing, settings, current.File);
                        }
                    }
                    else
                    {
                        if (!File.Exists(current.File)) throw new FileNotFoundException(Translate("Rebar_MissingFile"), current.File);
                        var parameter = rebar.get_Parameter(BuiltInParameter.ALL_MODEL_IMAGE);
                        if (parameter == null || parameter.IsReadOnly || parameter.StorageType != StorageType.ElementId)
                            throw new InvalidOperationException(Translate("Rebar_InvalidImageParameter"));
                        using var tx = new Transaction(doc, Translate("Ribbon_RebarImage"));
                        tx.Start();
                        var failures = RebarTransactionFailures.Configure(tx);
                        // Import a fresh image to preserve all other references to the original ImageType.
                        var image = ImageType.Create(doc, new ImageTypeOptions(current.File, false, ImageTypeSource.Import));
                        if (!parameter.Set(image.Id) || tx.Commit() != TransactionStatus.Committed)
                            throw new InvalidOperationException(string.IsNullOrEmpty(failures.ErrorMessage) ?
                                Translate("Rebar_CommitFailed") : failures.ErrorMessage);
                    }
                }
                var refreshed = Row(doc, rebar, settings, folder);
                if (shouldProcess && File.Exists(refreshed.File))
                    refreshed = refreshed with { FileStatus = Translate(operation == ImageOperation.Create ? "Rebar_Ready" : "Rebar_FileApplied") };
                result.Add(refreshed);
                if (!shouldProcess) skipped++;
                else if (reuseFile) reused++;
                else succeeded++;
            }
            catch (Exception ex)
            {
                failed++;
                log.Error(LogFeatures.RebarShopDrawing, $"Rebar Image: {operation} failed for rebar {previous.Id}.", ex);
                ImageRow failedRow = previous;
                try { failedRow = Row(doc, rebar, settings, folder); }
                catch (Exception readError)
                {
                    log.Error(LogFeatures.RebarShopDrawing, $"Rebar Image: state refresh failed for rebar {previous.Id}.", readError);
                }
                result.Add(failedRow with { Status = Translate("Rebar_Error"), Error = ex.Message });
            }
            progress.UpdateProgress(++completed * 100 / Math.Max(1, rows.Count), $"{completed}/{rows.Count}");
            progress.ProcessPendingCancellation();
        }
        if (group != null && group.Assimilate() != TransactionStatus.Committed)
            throw new InvalidOperationException(Translate("Rebar_CommitFailed"));
        log.Info(LogFeatures.RebarShopDrawing,
            $"Rebar Image: finished {operation}. Succeeded: {succeeded}, existing PNGs reused: {reused}, skipped: {skipped}, failed: {failed}, cancelled: {cancelled}.");
        return ExecutorResult<IReadOnlyList<ImageRow>>.Success(result);
    });

    private static ImageRow Row(Document doc, Rebar rebar, ImageSettings settings, string folder)
    {
        long id = rebar.Id.ToLong();
        Element? host = doc.GetElement(rebar.GetHostId());
        var parameter = rebar.get_Parameter(BuiltInParameter.ALL_MODEL_IMAGE);
        bool assigned = parameter?.StorageType == StorageType.ElementId && parameter.AsElementId() != ElementId.InvalidElementId;
        var image = assigned ? doc.GetElement(parameter!.AsElementId()) as ImageType : null;
        string source = image?.Path ?? "";
        if (!string.IsNullOrWhiteSpace(source) && !Path.IsPathRooted(source) &&
            !doc.IsModelInCloud && Path.IsPathRooted(doc.PathName))
            source = Path.Combine(Path.GetDirectoryName(doc.PathName)!, source);
        string file = string.IsNullOrWhiteSpace(folder) ? "" : Path.Combine(folder, id + ".png");
        string status = assigned ? (File.Exists(source) ? Translate("Rebar_Assigned") : Translate("Rebar_MissingSource")) :
            Translate("Rebar_Unassigned");
        string parameters = string.Join(" | ", settings.Parameters.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(n => n.Trim()).Select(n => n + ": " + (rebar.LookupParameter(n)?.AsValueString() ??
                rebar.LookupParameter(n)?.AsString() ?? "")));
        return new ImageRow(id, host?.Name ?? "", host?.Category?.Name ?? "", assigned, source, file, parameters, status,
            FileStatus: File.Exists(file) ? Translate("Rebar_FileExists") : Translate("Rebar_MissingFile"), UniqueId: rebar.UniqueId);
    }

    private sealed class HostFilter(IReadOnlyList<long> categories) : ISelectionFilter
    {
        public bool AllowElement(Element e) => e.Category != null && categories.Contains(e.Category.Id.ToLong());
        public bool AllowReference(Reference reference, XYZ point) => false;
    }
}

