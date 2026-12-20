using System;
using System.Linq;
using System.Threading.Tasks;
using VToolsV4.Core.ViewModels;
using VToolsV4.Core.Logging;
using VToolsV4.RebarShopDrawing.Models;
using VToolsV4.RebarShopDrawing.Ports;
using VToolsV4.RebarShopDrawing.Services;

namespace VToolsV4.RebarShopDrawing.ViewModels;
public sealed class RebarShapeViewModel(IRebarShapeGateway gateway, RebarShopDrawingSettingsStore store) : ViewModelBase
{
    public ReportLogViewModel Report { get; } = new(LogManagerProvider.Current, "RebarShopDrawing");
    public ShapeSettings Settings { get; } = store.Load<ShapeSettings>();
    public Array Units => Enum.GetValues(typeof(DrawingUnit));
    public ShapeOptions Options { get; private set; } = new([], [], []);
    private bool _ready;
    public bool Ready { get => _ready; private set => SetProperty(ref _ready, value); }
    public bool IsRunning { get; private set; }
    public async Task InitializeAsync()
    {
        Ready = false;
        Options = await gateway.LoadAsync();
        if (!Options.Lines.Any(o => o.Name == Settings.LineStyle)) Settings.LineStyle = Options.Lines.FirstOrDefault()?.Name ?? "";
        if (!Options.Texts.Any(o => o.Name == Settings.TextType)) Settings.TextType = Options.Texts.FirstOrDefault()?.Name ?? "";
        if (!Options.Tags.Any(o => o.Name == Settings.TagType)) Settings.TagType = Options.Tags.FirstOrDefault()?.Name ?? "";
        OnPropertyChanged(nameof(Options));
        OnPropertyChanged(nameof(Settings));
        Ready = true;
    }
    public void Save()
    {
        Settings.LineStyleId = Options.Lines.FirstOrDefault(x => x.Name == Settings.LineStyle)?.Id ?? -1;
        Settings.TextTypeId = Options.Texts.FirstOrDefault(x => x.Name == Settings.TextType)?.Id ?? -1;
        Settings.TagTypeId = Options.Tags.FirstOrDefault(x => x.Name == Settings.TagType)?.Id ?? -1;
        store.Save(Settings);
    }
    public async Task PlaceAsync()
    {
        Ready = false;
        IsRunning = true;
        try
        {
            Save();
            var result = await gateway.PlaceAsync(Settings);
            if (!result.IsSuccess) throw new InvalidOperationException(result.ErrorMessage, result.Exception);
        }
        finally { Report.Refresh(); IsRunning = false; Ready = true; }
    }
}

