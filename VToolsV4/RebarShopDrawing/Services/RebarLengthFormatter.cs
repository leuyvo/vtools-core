using System;
using System.Globalization;
using VToolsV4.RebarShopDrawing.Models;

namespace VToolsV4.RebarShopDrawing.Services;

public static class RebarLengthFormatter
{
    public static string Format(DrawingDimension dimension, RebarDrawing drawing, DrawingUnit unit) =>
        FormatRange(dimension.MinFeet, dimension.MaxFeet, drawing, unit);

    public static string FormatRange(double minFeet, double maxFeet, RebarDrawing drawing, DrawingUnit unit)
    {
        var rounding = new RebarLengthRounding(drawing.IncrementMm, drawing.Rounding);
        string min = FormatValue(minFeet, rounding, unit);
        string max = FormatValue(maxFeet, rounding, unit);
        return min == max ? min : min + "–" + max;
    }

    internal static string FormatMeasureValue(double feet, MeasureKind kind, RebarDrawing drawing, DrawingUnit unit) =>
        FormatValue(feet, kind switch
        {
            MeasureKind.SegmentLength or MeasureKind.RepeatedLength => new(drawing.IncrementMm, drawing.Rounding),
            MeasureKind.BarLength => drawing.BarLengthRounding,
            _ => default
        }, unit);

    private static string FormatValue(double feet, RebarLengthRounding rounding, DrawingUnit unit)
    {
        double mm = feet * 304.8;
        double increment = rounding.IncrementMm;
        if (increment > 0 && rounding.Method != LengthRounding.None)
        {
            double steps = mm / increment;
            mm = increment * (rounding.Method switch
            {
                LengthRounding.Up => Math.Ceiling(steps - 1e-9),
                LengthRounding.Down => Math.Floor(steps + 1e-9),
                _ => Math.Floor(steps + 0.5 + 1e-9)
            });
        }
        double value = unit switch { DrawingUnit.cm => mm / 10, DrawingUnit.m => mm / 1000,
            DrawingUnit.inch => mm / 25.4, DrawingUnit.feet => mm / 304.8, _ => mm };
        string format = unit switch { DrawingUnit.cm => "0.#", DrawingUnit.inch => "0.##",
            DrawingUnit.m or DrawingUnit.feet => "0.###", _ => "0" };
        return value.ToString(format, CultureInfo.CurrentCulture);
    }
}

