using System.Collections.Generic;

namespace VToolsV4.RebarShopDrawing.Models;

public enum DrawingUnit { mm, cm, m, inch, feet }
public enum LengthRounding { None, Nearest, Up, Down }
public record DrawingPoint(double X, double Y);
public record DrawingCurve(DrawingPoint Start, DrawingPoint End, DrawingPoint? Middle, IReadOnlyList<DrawingPoint>? Samples = null);
public record DrawingDimension(DrawingCurve Curve, double MinFeet, double MaxFeet);
public record ImageMeasure(string Symbol, double MinFeet, double MaxFeet);
public record RebarDrawing(long RebarId, IReadOnlyList<DrawingCurve> Curves,
    IReadOnlyList<DrawingDimension> Dimensions, double IncrementMm, LengthRounding Rounding)
{
    public IReadOnlyList<ImageMeasure> Measures { get; init; } = System.Array.Empty<ImageMeasure>();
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
public sealed class ImageSettings
{
    public DrawingUnit Unit { get; set; }
    public int Width { get; set; } = 200;
    public int Height { get; set; } = 200;
    public int FontSize { get; set; } = 14;
    public int Thickness { get; set; } = 1;
    public bool SkipAssigned { get; set; }
    public bool Overwrite { get; set; }
    public string Parameters { get; set; } = "";
}
public enum RebarSelectionMode { Rebar, Host, Category }
public enum ImageOperation { Create, Apply, Reload }
public record HostCategory(long Id, string Name);
public record ImageRow(long Id, string Host, string Category, bool Assigned, string Source, string File,
    string Parameters, string Status, string Error = "", string FileStatus = "", string UniqueId = "");
public record ImageSelection(string Folder, IReadOnlyList<ImageRow> Rows, IReadOnlyList<string> ParameterNames);

