using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using VToolsV4.Core.ViewModels;

namespace VToolsV4.RebarShopDrawing.Models;

public enum DrawingUnit { mm, cm, m, inch, feet }
public enum LengthRounding { None, Nearest, Up, Down }
internal readonly record struct RebarLengthRounding(double IncrementMm, LengthRounding Method);
public record DrawingPoint(double X, double Y);
public record DrawingCurve(DrawingPoint Start, DrawingPoint End, DrawingPoint? Middle, IReadOnlyList<DrawingPoint>? Samples = null);
public record DrawingDimension(DrawingCurve Curve, double MinFeet, double MaxFeet);
public enum MeasureKind { Length, Degrees, ApproximateLength, RepeatedLength, SegmentLength, BarLength }
public record ImageMeasure(string Symbol, double Min, double Max, MeasureKind Kind = MeasureKind.Length);
public record RebarDrawing(long RebarId, IReadOnlyList<DrawingCurve> Curves,
    IReadOnlyList<DrawingDimension> Dimensions, double IncrementMm, LengthRounding Rounding)
{
    public IReadOnlyList<ImageMeasure> Measures { get; init; } = System.Array.Empty<ImageMeasure>();
    public bool IsSpatial { get; init; }
    internal RebarLengthRounding BarLengthRounding { get; init; }
}
public record NamedOption(long Id, string Name);
public record ShapeOptions(IReadOnlyList<NamedOption> Lines, IReadOnlyList<NamedOption> Texts, IReadOnlyList<NamedOption> Tags);
public sealed class ShapeSettings
{
    public string LineStyle { get; set; } = "";
    public long LineStyleId { get; set; } = -1;
    public string TextType { get; set; } = "";
    public long TextTypeId { get; set; } = -1;
    public string TagType { get; set; } = "";
    public long TagTypeId { get; set; } = -1;
    public bool AutoDimension { get; set; } = true;
    public bool AutoTag { get; set; } = true;
    public bool Group { get; set; } = true;
    public bool Replace { get; set; }
    public bool OneClick { get; set; }
    public double Distance { get; set; } = 1;
    public DrawingUnit Unit { get; set; }
}
public sealed class ImageSettings : ViewModelBase
{
    private DrawingUnit _unit;
    private int _width = 200;
    private int _height = 200;
    private int _fontSize = 14;
    private int _thickness = 1;

    public DrawingUnit Unit { get => _unit; set => SetProperty(ref _unit, value); }
    public int Width { get => _width; set => SetProperty(ref _width, value); }
    public int Height { get => _height; set => SetProperty(ref _height, value); }
    public int FontSize { get => _fontSize; set => SetProperty(ref _fontSize, value); }
    public int Thickness { get => _thickness; set => SetProperty(ref _thickness, value); }
    public bool SkipAssigned { get; set; }
    public bool Overwrite { get; set; }
    // Keep reading the semicolon-separated setting from older installations.
    public string Parameters { get; set; } = "";
    public string[]? ParameterColumns { get; set; }

    internal string[] GetParameterColumns() =>
        (ParameterColumns ?? (Parameters ?? "").Split(';').Select(name => name.Trim()).ToArray())
        .Where(name => !string.IsNullOrWhiteSpace(name)).Distinct(StringComparer.Ordinal).ToArray();
}
public enum RebarSelectionMode { Rebar, Host, Category }
public enum ImageOperation { Create, Apply, Reload }
public record HostCategory(long Id, string Name);
public record ImageRow(long Id, string Host, string Category, bool Assigned, string Source, string File,
    IReadOnlyList<string?> ParameterValues, string Status, string Error = "", string FileStatus = "", string UniqueId = "",
    bool CreateFailed = false)
{
    public bool PngExists { get; init; }

    internal static string GetOutputPath(string folder, long id) =>
        string.IsNullOrWhiteSpace(folder) ? "" : Path.GetFullPath(Path.Combine(folder, id + ".png"));
}
public record ImageSelection(string Folder, IReadOnlyList<ImageRow> Rows, IReadOnlyList<string> ParameterNames);

