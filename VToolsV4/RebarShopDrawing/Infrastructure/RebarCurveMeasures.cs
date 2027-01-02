using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Structure;
using System;
using System.Collections.Generic;
using System.Linq;
using VToolsV4.RebarShopDrawing.Models;
using static VToolsV4.Core.LocalizationManager;

namespace VToolsV4.RebarShopDrawing.Infrastructure;

internal static class RebarCurveMeasures
{
    private const double FitTolerance = 0.5 / 304.8;
    private const double PlaneTolerance = RebarGeometryReader.PlaneToleranceFeet;

    private sealed record Bar(double Length, double Chord, double? Rise, double[] Radii,
        double? Sweep = null, double? FittedRadius = null, double? ArcLength = null,
        int RepeatCount = 0, double? RepeatLength = null);

    public static IReadOnlyList<ImageMeasure> Read(Rebar rebar, int[] positions)
    {
        var bars = positions.Select(i => Measure(rebar, i)).ToList();
        var result = new List<ImageMeasure>();
        void Range(string symbol, Func<Bar, double> value, MeasureKind kind = MeasureKind.Length)
            => result.Add(new ImageMeasure(symbol, bars.Min(value), bars.Max(value), kind));

        if (bars.All(b => b.Sweep.HasValue))
        {
            Range("R", b => b.Radii[0]);
            Range("θ", b => b.Sweep!.Value * 180 / Math.PI, MeasureKind.Degrees);
            if (bars.Any(b => Math.Abs(b.Length - b.ArcLength!.Value) > PlaneTolerance))
                Range("s", b => b.ArcLength!.Value, MeasureKind.SegmentLength);
        }
        else if (bars.All(b => b.FittedRadius.HasValue))
            Range("R", b => b.FittedRadius!.Value, MeasureKind.ApproximateLength);
        else if (bars[0].Radii.Length is 2 or 3 && bars.All(b => b.Radii.Length == bars[0].Radii.Length))
        {
            for (int i = 0; i < bars[0].Radii.Length; i++)
                Range("R" + (i + 1), b => b.Radii[i]);
        }
        else if (bars.All(b => b.Radii.Length > 0))
        {
            // Local extrema are over body arcs only, never the fillets of the full chain.
            var radii = bars.SelectMany(b => b.Radii).ToArray();
            result.Add(new ImageMeasure("Rloc", radii.Min(), radii.Max()));
        }
        if (bars.All(b => b.Chord > PlaneTolerance))
        {
            Range("C", b => b.Chord);
            if (bars.All(b => b.Rise.HasValue) && bars.Any(b => b.Rise > PlaneTolerance))
                Range("f", b => b.Rise!.Value);
        }
        if (bars[0].RepeatCount > 1 && bars.All(b => b.RepeatCount == bars[0].RepeatCount))
            Range(bars[0].RepeatCount + "×", b => b.RepeatLength!.Value, MeasureKind.RepeatedLength);
        Range("L", b => b.Length, MeasureKind.BarLength);
        return result;
    }

    private static Bar Measure(Rebar rebar, int position)
    {
        var body = rebar.GetCenterlineCurves(false, true, true, MultiplanarOption.IncludeOnlyPlanarCurves, position);
        var full = rebar.GetCenterlineCurves(false, false, false, MultiplanarOption.IncludeAllMultiplanarCurves, position);
        double length = full.Sum(Length);
        if (body.Count == 0 || length <= 0)
            throw new InvalidOperationException(Translate("Rebar_NoDimension", rebar.Id.ToLong(), 0));
        var arcs = body.OfType<Arc>().ToArray();
        if (arcs.Length == body.Count && IsCircular(arcs))
        {
            double radius = arcs[0].Radius;
            double s = arcs.Sum(Length);
            double angle = s / radius;
            return new Bar(length, 2 * radius * Math.Abs(Math.Sin(angle / 2)),
                radius * (1 - Math.Cos(angle / 2)), new[] { radius }, angle, ArcLength: s);
        }

        XYZ start = body[0].GetEndPoint(0);
        XYZ chord = body[body.Count - 1].GetEndPoint(1) - start;
        double c = chord.GetLength();
        var bar = new Bar(length, c, null, arcs.Select(a => a.Radius).ToArray());
        if (c <= PlaneTolerance || arcs.Length != 0 || body.Any(curve => curve is not Line)) return bar;
        if (body.Count >= 3 && body.All(line => Math.Abs(line.Length - body[0].Length) < 1e-8))
            bar = bar with { RepeatCount = body.Count, RepeatLength = body[0].Length };

        // Coordinates relative to the chord. Use actual vertices, not image pixels.
        XYZ x = chord.Normalize();
        var vertices = body.Select(line => line.GetEndPoint(1) - start).ToList();
        XYZ offset = vertices.Select(v => v - x * v.DotProduct(x)).OrderByDescending(v => v.GetLength()).First();
        double rise = offset.GetLength();
        if (rise <= PlaneTolerance) return bar;
        XYZ y = offset.Normalize();
        XYZ normal = x.CrossProduct(y);
        var points = new List<DrawingPoint>();
        double previous = 0;
        foreach (var v in vertices)
        {
            double u = v.DotProduct(x);
            double h = v.DotProduct(y);
            if (Math.Abs(v.DotProduct(normal)) > PlaneTolerance || h < -PlaneTolerance || u < previous - PlaneTolerance)
                return bar;
            previous = u;
            points.Add(new DrawingPoint(u - c / 2, h));
        }
        return bar with { Rise = rise, FittedRadius = FitRadius(points, c, rise) };
    }

    private static double Length(Curve c) => c is Arc arc && !arc.IsBound ? 2 * Math.PI * arc.Radius : c.Length;

    private static bool IsCircular(Arc[] arcs)
    {
        var first = arcs[0];
        if (arcs.Length == 1) return true;
        if (arcs.Any(a => !a.IsBound)) return false;
        for (int i = 1; i < arcs.Length; i++)
        {
            var arc = arcs[i];
            if (arc.Center.DistanceTo(first.Center) > PlaneTolerance ||
                Math.Abs(arc.Radius - first.Radius) > PlaneTolerance ||
                !arc.Normal.IsAlmostEqualTo(first.Normal) ||
                arc.GetEndPoint(0).DistanceTo(arcs[i - 1].GetEndPoint(1)) > PlaneTolerance)
                return false;
        }
        return arcs.Sum(Length) <= 2 * Math.PI * first.Radius + PlaneTolerance;
    }

    private static double? FitRadius(List<DrawingPoint> points, double chord, double rise)
    {
        // Least squares with the center constrained to the perpendicular bisector.
        // x² + y² - (C/2)² = 2 k y, where (0,k) is the center.
        if (points.Count < 4 || rise < 10 * FitTolerance) return null;
        double halfSquared = chord * chord / 4;
        double k = points.Sum(p => p.Y * (p.X * p.X + p.Y * p.Y - halfSquared)) /
            (2 * points.Sum(p => p.Y * p.Y));
        if (k > PlaneTolerance) return null;
        double radius = Math.Sqrt(halfSquared + k * k);
        double tolerance = Math.Min(FitTolerance, 0.01 * rise);
        foreach (var p in points)
        {
            double dy = p.Y - k;
            if (Math.Abs(Math.Sqrt(p.X * p.X + dy * dy) - radius) > tolerance) return null;
        }
        return radius;
    }
}
