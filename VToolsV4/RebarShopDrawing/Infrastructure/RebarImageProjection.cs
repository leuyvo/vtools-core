using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Structure;
using System;
using System.Collections.Generic;
using System.Linq;
using VToolsV4.RebarShopDrawing.Models;
using static VToolsV4.Core.LocalizationManager;

namespace VToolsV4.RebarShopDrawing.Infrastructure;

internal static class RebarImageProjection
{
    public static RebarDrawing Spiral(Rebar rebar, IList<Curve> curves)
    {
        var accessor = rebar.GetShapeDrivenAccessor();
        XYZ axis = accessor.Normal.Normalize();
        // Revit can return a chain of Hermite splines. In the transverse plane
        // a cylindrical spiral traces one circle, including the finishing turns.
        XYZ origin = curves[0].GetEndPoint(0);
        var points = curves.SelectMany(c => c.Tessellate()).Select(p => p - origin)
            .Select(v => v - axis * v.DotProduct(axis)).ToList();
        XYZ chord = points.OrderByDescending(p => p.GetLength()).First();
        XYZ side = axis.CrossProduct(chord).Normalize();
        XYZ third = points.OrderByDescending(p => Math.Abs(p.DotProduct(side))).First();
        if (Math.Abs(third.DotProduct(side)) < rebar.Document.Application.ShortCurveTolerance)
            throw new InvalidOperationException(Translate("Rebar_NoGeometry", rebar.Id.ToLong()));
        using var circle = Arc.Create(XYZ.Zero, chord, third);
        const double radialToleranceFeet = 0.5 / 304.8;
        if (points.Any(p => Math.Abs(p.DistanceTo(circle.Center) - circle.Radius) > radialToleranceFeet))
            throw new InvalidOperationException(Translate("Rebar_NoGeometry", rebar.Id.ToLong()));
        double diameter = 2 * circle.Radius;
        double pitch = accessor.Pitch;
        double height = accessor.Height;
        // Tilt the view just enough to separate the front and back of each turn.
        double tilt = Math.Min(0.35, pitch / diameter);
        XYZ x = side;
        XYZ y = (axis + tilt * chord.Normalize()).Normalize();
        return Project(rebar, curves, x, y, new[]
        {
            new ImageMeasure("D", diameter, diameter),
            new ImageMeasure("H", height, height),
            new ImageMeasure("P", pitch, pitch)
        });
    }

    public static RebarDrawing Curved(Rebar rebar, IList<Curve> curves, IList<Curve> main, int[] positions)
    {
        if (curves.Any(c => c is not Line && c is not Arc))
            throw new InvalidOperationException(Translate("Rebar_NoGeometry", rebar.Id.ToLong()));

        var points = main.SelectMany(c => c.Tessellate()).ToList();
        XYZ origin = points[0];
        XYZ chord = points[points.Count - 1] - origin;
        XYZ farthest = points.OrderByDescending(p => p.DistanceTo(origin)).First();
        // Looking along the legs of a U can hide rotated hooks. Tilt about a long leg instead.
        var leg = main.OfType<Line>().OrderByDescending(line => line.Length).FirstOrDefault();
        if (leg != null && leg.Length > chord.GetLength())
        {
            origin = leg.GetEndPoint(0);
            chord = leg.Direction;
        }
        else if (chord.GetLength() < 0.1 * farthest.DistanceTo(origin))
        {
            origin = farthest;
            chord = points.OrderByDescending(p => p.DistanceTo(origin)).First() - origin;
        }
        XYZ x = chord.Normalize();
        if (x.IsZeroLength()) throw new InvalidOperationException(Translate("Rebar_NoGeometry", rebar.Id.ToLong()));
        XYZ y = points.Select(p => p - origin).Select(v => v - x * v.DotProduct(x))
            .OrderByDescending(v => v.GetLength()).First().Normalize();
        if (y.IsZeroLength())
        {
            y = curves.SelectMany(c => c.Tessellate()).Select(p => p - origin)
                .Select(v => v - x * v.DotProduct(x)).OrderByDescending(v => v.GetLength()).First().Normalize();
            if (y.IsZeroLength())
                y = x.CrossProduct(Math.Abs(x.Z) < 0.9 ? XYZ.BasisZ : XYZ.BasisY).Normalize();
        }
        XYZ z = x.CrossProduct(y);
        bool spatial = curves.SelectMany(c => c.Tessellate()).Any(p =>
            Math.Abs((p - origin).DotProduct(z)) > RebarGeometryReader.PlaneToleranceFeet);
        if (spatial) y = (y + z).Normalize();
        var measures = RebarCurveMeasures.Read(rebar, positions);
        var (segment, bar) = RebarGeometryReader.ReadLengthRounding(rebar, includeBarLength: true);
        return Project(rebar, curves, x, y, measures) with
        {
            IsSpatial = spatial, IncrementMm = segment.IncrementMm, Rounding = segment.Method, BarLengthRounding = bar
        };
    }

    private static RebarDrawing Project(Rebar rebar, IList<Curve> curves, XYZ x, XYZ y,
        IReadOnlyList<ImageMeasure> measures)
    {
        XYZ origin = curves[0].GetEndPoint(0);
        DrawingPoint Map(XYZ point)
        {
            XYZ delta = point - origin;
            return new DrawingPoint(delta.DotProduct(x), delta.DotProduct(y));
        }

        var projected = new List<DrawingCurve>();
        foreach (var curve in curves)
        {
            projected.Add(new DrawingCurve(Map(curve.GetEndPoint(0)), Map(curve.GetEndPoint(1)),
                curve is Line ? null : Map(curve.Evaluate(0.5, true)),
                curve is Line ? null : curve.Tessellate().Select(Map).ToList()));
        }
        return new RebarDrawing(rebar.Id.ToLong(), projected, Array.Empty<DrawingDimension>(), 0, LengthRounding.None)
        {
            Measures = measures
        };
    }
}
