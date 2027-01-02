using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Data;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using VToolsV4.Core.ViewModels;
using VToolsV4.Core.Logging;
using VToolsV4.Core.Views;
using VToolsV4.RebarShopDrawing.Models;
using VToolsV4.RebarShopDrawing.Ports;

namespace VToolsV4.RebarShopDrawing.ViewModels;
public sealed class RebarImageViewModel : ViewModelBase
{
    private readonly IRebarImageGateway _gateway;
    private readonly IRebarShopDrawingSettingsStore _store;
    public ReportLogViewModel Report { get; } = new(LogManagerProvider.Current, LogFeatures.RebarShopDrawing);
    public ImageSettings Settings { get; }
    public Array Units => Enum.GetValues(typeof(DrawingUnit));
    public ObservableCollection<ImageRow> Rows { get; } = [];
    public System.ComponentModel.ICollectionView FilteredRows { get; }
    public IReadOnlyList<string> ParameterNames { get; private set; } = [];
    public IReadOnlyList<string> ParameterColumns { get; private set; }
    public int ParameterColumnCount => ParameterColumns.Count;
    public IReadOnlyList<HostCategory> Categories { get; private set; } = [];
    private string _folder = "";
    public string Folder { get => _folder; set { if (SetProperty(ref _folder, value)) RefreshPreview(); } }
    private string _search = "";
    public string Search { get => _search; set { if (SetProperty(ref _search, value)) FilteredRows.Refresh(); } }
    private bool _errorsOnly;
    public bool ErrorsOnly { get => _errorsOnly; set { if (SetProperty(ref _errorsOnly, value)) FilteredRows.Refresh(); } }
    private bool _ready;
    public bool Ready { get => _ready; private set => SetProperty(ref _ready, value); }
    private ImageRow? _selectedRow;
    public ImageRow? SelectedRow
    {
        get => _selectedRow;
        set { if (SetProperty(ref _selectedRow, value)) RefreshPreview(); }
    }
    private string _previewFile = "";
    public string PreviewName => Preview == null ? "" : Path.GetFileName(_previewFile);
    public BitmapImage? Preview { get; private set; }
    public bool EmphasizeApply { get; private set; }

    private void RefreshPreview()
    {
        string output = "";
        if (SelectedRow != null && !string.IsNullOrWhiteSpace(Folder))
        {
            // The folder field can temporarily contain an incomplete path while it is edited.
            try { output = ImageRow.GetOutputPath(Folder, SelectedRow.Id); }
            catch (ArgumentException) { }
            catch (NotSupportedException) { }
            catch (PathTooLongException) { }
        }

        bool hasOutput = File.Exists(output);
        _previewFile = hasOutput ? output : SelectedRow?.Source ?? "";
        Preview = ReadPreview(_previewFile);
        bool stale = SelectedRow?.CreateFailed == true &&
            string.Equals(output, SelectedRow.File, StringComparison.OrdinalIgnoreCase);
        EmphasizeApply = hasOutput && Preview != null && !stale;
        OnPropertyChanged(nameof(Preview));
        OnPropertyChanged(nameof(PreviewName));
        OnPropertyChanged(nameof(EmphasizeApply));
    }

    private static BitmapImage? ReadPreview(string path)
    {
        if (!File.Exists(path)) return null;
        try
        {
            using var stream = File.OpenRead(path);
            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.StreamSource = stream;
            bitmap.EndInit();
            bitmap.Freeze();
            return bitmap;
        }
        catch (IOException) { return null; }
        catch (UnauthorizedAccessException) { return null; }
        catch (NotSupportedException) { return null; }
        catch (FileFormatException) { return null; }
    }
    public RebarImageViewModel(IRebarImageGateway gateway, IRebarShopDrawingSettingsStore store)
    {
        _gateway = gateway;
        _store = store;
        Settings = store.Load<ImageSettings>();
        ParameterColumns = Settings.GetParameterColumns();
        FilteredRows = CollectionViewSource.GetDefaultView(Rows);
        FilteredRows.Filter = row => row is ImageRow item && (!ErrorsOnly || item.Error.Length > 0) &&
            (item.Id.ToString().Contains(Search) || item.Host.IndexOf(Search, StringComparison.CurrentCultureIgnoreCase) >= 0 ||
                item.Category.IndexOf(Search, StringComparison.CurrentCultureIgnoreCase) >= 0);
    }
    public bool IsRunning { get; private set; }
    public async Task InitializeAsync()
    {
        Categories = await _gateway.CategoriesAsync();
        OnPropertyChanged(nameof(Categories));
        Ready = true;
    }
    public async Task SelectAsync(RebarSelectionMode mode, IReadOnlyList<long> categories)
    {
        Ready = false;
        IsRunning = true;
        try
        {
            var selection = await _gateway.SelectAsync(mode, categories, Settings, Folder);
            if (selection == null)
            {
                Report.Info("Rebar Image: operation cancelled by user.");
                return;
            }

            Folder = selection.Folder;
            ErrorsOnly = false;
            ParameterNames = selection.ParameterNames;
            OnPropertyChanged(nameof(ParameterNames));
            ReplaceRows(selection.Rows);
        }
        finally { IsRunning = false; Ready = true; }
    }
    public async Task ApplyParameterColumnsAsync(IReadOnlyList<string> columns)
    {
        var names = columns.Where(name => !string.IsNullOrWhiteSpace(name)).Distinct(StringComparer.Ordinal).ToArray();
        if (names.SequenceEqual(ParameterColumns, StringComparer.Ordinal)) return;

        Ready = false;
        IsRunning = true;
        try
        {
            // Read the new snapshot before changing the configured columns so a failed read
            // leaves the table, its values and the previous column order intact.
            var refreshed = Rows.Count == 0 ? Array.Empty<ImageRow>()
                : await _gateway.ReadParameterValuesAsync(Rows.ToList(), names);
            Settings.ParameterColumns = names;
            Settings.Parameters = string.Join("; ", names);
            ParameterColumns = names;
            ReplaceRows(refreshed);
            OnPropertyChanged(nameof(ParameterColumns));
            OnPropertyChanged(nameof(ParameterColumnCount));
        }
        finally { IsRunning = false; Ready = true; }
    }

    public async Task RunAsync(ImageOperation operation)
    {
        var targets = ErrorsOnly ? FilteredRows.Cast<ImageRow>().ToList() : Rows.ToList();
        if (targets.Count == 0)
        {
            Report.Info($"Rebar Image: skipped {operation} because the list is empty.");
            return;
        }
        Ready = false;
        IsRunning = true;
        var progress = new ProgressViewModel { IsIndeterminate = false, CanCancel = true };
        var window = new ProgressView(progress);
        try
        {
            _store.Save(Settings);
            window.Show();
            var result = await _gateway.RunAsync(operation, targets, Settings, Folder, new ImageProgress(progress));
            if (!result.IsSuccess) throw new InvalidOperationException(result.ErrorMessage, result.Exception);
            var updates = result.Result.ToDictionary(row => row.Id);
            var merged = Rows.Select(row => updates.TryGetValue(row.Id, out var updated) ? updated : row).ToList();
            if (ErrorsOnly && !merged.Any(row => row.Error.Length > 0)) ErrorsOnly = false;
            ReplaceRows(merged);
        }
        finally { window.Close(); Report.Refresh(); IsRunning = false; Ready = true; }
    }
    private void ReplaceRows(IReadOnlyList<ImageRow> rows)
    {
        long? id = SelectedRow?.Id;
        Rows.Clear();
        foreach (ImageRow row in rows) Rows.Add(row);
        SelectedRow = FilteredRows.Cast<ImageRow>().FirstOrDefault(r => r.Id == id) ?? FilteredRows.Cast<ImageRow>().FirstOrDefault();
        RefreshPreview();
    }
    public void OpenFile()
    {
        if (File.Exists(_previewFile)) Process.Start(new ProcessStartInfo("mspaint.exe", "\"" + _previewFile + "\"") { UseShellExecute = true });
    }
    public void Save() => _store.Save(Settings);

    private sealed class ImageProgress(ProgressViewModel progress) : IRebarImageProgress
    {
        public bool IsCancelled => progress.IsCancelled;

        public void UpdateProgress(int value, string status) => progress.UpdateProgress(value, status);

        public void ProcessPendingCancellation()
        {
#if !REVIT_NETFRAMEWORK
            // Let the progress window process its cancellation command between transactions.
            Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.Background);
#endif
        }
    }
}

