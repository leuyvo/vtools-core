using System.Collections.Generic;
using System.Linq;
using VToolsV4.RebarShopDrawing.Models;

namespace VToolsV4.RebarShopDrawing.Services;

internal static class RebarShapeValidator
{
    public static bool IsValid(ShapeSettings settings, ShapeOptions options) =>
        FindType(options.Lines, settings.LineStyleId, settings.LineStyle) != null &&
        (!settings.AutoDimension || FindType(options.Texts, settings.TextTypeId, settings.TextType) != null) &&
        (!settings.AutoTag || FindType(options.Tags, settings.TagTypeId, settings.TagType) != null) &&
        (!settings.AutoDimension || settings.Distance >= 0 && !double.IsInfinity(settings.Distance));

    public static NamedOption? FindType(IReadOnlyList<NamedOption> options, long id, string name) =>
        options.FirstOrDefault(x => x.Id == id && x.Name == name) ?? options.FirstOrDefault(x => x.Name == name);
}
