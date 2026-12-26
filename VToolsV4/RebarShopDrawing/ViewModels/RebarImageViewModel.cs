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
    public IReadOnlyList<HostCategory> Categories { get; private set; } = [];
    private string _folder = "";
    public string Folder { get => _folder; set { if (SetProperty(ref _folder, value)) OnPropertyChanged(nameof(Preview)); } }
    private string _search = "";
    public string Search { get => _search; set { if (SetProperty(ref _search, value)) FilteredRows.Refresh(); } }
    private bool _ready;
    public bool Ready { get => _ready; private set => SetProperty(ref _ready, value); }
    private ImageRow? _selectedRow;
    public ImageRow? SelectedRow
    {
        get => _selectedRow;
        set { if (SetProperty(ref _selectedRow, value)) OnPropertyChanged(nameof(Preview)); }
    }
    private string PreviewFile => SelectedRow == null ? "" : File.Exists(Path.Combine(Folder, SelectedRow.Id + ".png"))
        ? Path.Combine(Folder, SelectedRow.Id + ".png") : SelectedRow.Source;
    public BitmapImage? Preview
    {
        get
        {
            if (!File.Exists(PreviewFile)) return null;
            try
            {
                using var stream = File.OpenRead(PreviewFile);
                var bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.StreamSource = stream;
                bitmap.EndInit();
                bitmap.Freeze();
                return bitmap;
            }
            catch (IOException) { return null; }
            catch (NotSupportedException) { return null; }
            catch (FileFormatException) { return null; }
        }
    }
    public RebarImageViewModel(IRebarImageGateway gateway, IRebarShopDrawingSettingsStore store)
    {
        _gateway = gateway;
        _store = store;
        Settings = store.Load<ImageSettings>();
        FilteredRows = CollectionViewSource.GetDefaultView(Rows);
        FilteredRows.Filter = row => row is ImageRow item &&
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
            ParameterNames = selection.ParameterNames;
            OnPropertyChanged(nameof(ParameterNames));
            ReplaceRows(selection.Rows);
        }
        finally { IsRunning = false; Ready = true; }
    }
    public async Task AddParameterAsync(string? name)
    {
        if (string.IsNullOrEmpty(name)) return;
        var names = Settings.Parameters.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries).Select(n => n.Trim()).ToList();
        if (!names.Contains(name)) names.Add(name);
        Settings.Parameters = string.Join("; ", names);
        OnPropertyChanged(nameof(Settings));
        await RefreshAsync();
    }

    public async Task RefreshAsync()
    {
        if (Rows.Count == 0) return;
        Ready = false;
        IsRunning = true;
        try { ReplaceRows(await _gateway.RefreshAsync(Rows.ToList(), Settings, Folder)); }
        finally { IsRunning = false; Ready = true; }
    }

    public async Task RunAsync(ImageOperation operation)
    {
        if (Rows.Count == 0)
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
            var result = await _gateway.RunAsync(operation, Rows.ToList(), Settings, Folder, new ImageProgress(progress));
            if (!result.IsSuccess) throw new InvalidOperationException(result.ErrorMessage, result.Exception);
            ReplaceRows(result.Result);
        }
        finally { window.Close(); Report.Refresh(); IsRunning = false; Ready = true; }
    }
    private void ReplaceRows(IReadOnlyList<ImageRow> rows)
    {
        long? id = SelectedRow?.Id;
        Rows.Clear();
        foreach (ImageRow row in rows) Rows.Add(row);
        SelectedRow = Rows.FirstOrDefault(r => r.Id == id) ?? Rows.FirstOrDefault();
        OnPropertyChanged(nameof(Preview));
    }
    public void OpenFile()
    {
        if (File.Exists(PreviewFile)) Process.Start(new ProcessStartInfo("mspaint.exe", "\"" + PreviewFile + "\"") { UseShellExecute = true });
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

