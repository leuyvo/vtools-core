using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Structure;
using System;
using System.Collections.Generic;
using System.Linq;
using VToolsV4.RebarShopDrawing.Models;
using static VToolsV4.Core.LocalizationManager;

namespace VToolsV4.RebarShopDrawing.Infrastructure;

public sealed class RebarGeometryReader
{
    internal const double PlaneToleranceFeet = 1e-5;

    public RebarDrawing ReadImage(Rebar rebar) => ReadGeometry(rebar, dimensions: true, forImage: true);

    public RebarDrawing Read(Rebar rebar, bool dimensions = true) => ReadGeometry(rebar, dimensions, forImage: false);

    private static RebarDrawing ReadGeometry(Rebar rebar, bool dimensions, bool forImage)
    {
        long id = rebar.Id.ToLong();
        int[] positions = Enumerable.Range(0, rebar.NumberOfBarPositions).Where(rebar.DoesBarExistAtPosition).ToArray();
        if (positions.Length == 0) throw new InvalidOperationException(Translate("Rebar_NoGeometry", id));
        IList<Curve> full = Curves(rebar, positions[0], false);
        IList<Curve> main = Curves(rebar, positions[0], true);
        if (full.Count == 0 || main.Count == 0) throw new InvalidOperationException(Translate("Rebar_NoGeometry", id));
        bool freeForm = rebar.IsRebarFreeForm();
        var accessor = dimensions && freeForm ? rebar.GetFreeFormAccessor() : null;
        RebarShapeDefinition? definition = null;
        if (dimensions)
        {
            ElementId shapeId = accessor == null ? rebar.GetShapeId() : accessor.GetShapeIdAtIndex(positions[0]);
            if (accessor == null || positions.All(p => accessor.GetShapeIdAtIndex(p) == shapeId))
                definition = (rebar.Document.GetElement(shapeId) as RebarShape)?.GetRebarShapeDefinition();
        }
        if (forImage && !freeForm && definition is RebarShapeDefinitionByArc { Type: RebarShapeDefinitionByArcType.Spiral })
            return RebarImageProjection.Spiral(rebar, full);
        var drawable = full.SelectMany(SplitFullArc).ToList();
        // Long free-form chains often encode one curved body as dozens of short edges.
        bool singleSegmentFreeForm = forImage && freeForm && main.Count > 1 &&
            definition is RebarShapeDefinitionBySegments { NumberOfSegments: 1 };
        if (forImage && main.All(c => c is Arc))
            return RebarImageProjection.Curved(rebar, drawable, main.SelectMany(SplitFullArc).ToList(), positions);
        if (singleSegmentFreeForm && main.Count >= 6)
            return RebarImageProjection.Curved(rebar, drawable, main, positions);
        XYZ origin = drawable[0].GetEndPoint(0);
        Curve first = main[0];
        XYZ x = first.ComputeDerivatives(0, first.IsBound).BasisX.Normalize();
        XYZ normal = freeForm ? CurveNormal(drawable, origin, x) : rebar.GetShapeDrivenAccessor().Normal.Normalize();
        bool straightBody = forImage && !freeForm && main.Count == 1 && first is Line;
        bool OutsidePlane(XYZ point) => Math.Abs((point - origin).DotProduct(normal)) > PlaneToleranceFeet;
        if ((singleSegmentFreeForm || straightBody) && drawable.SelectMany(c => c.Tessellate()).Any(OutsidePlane))
        {
            if (singleSegmentFreeForm)
                return RebarImageProjection.Curved(rebar, drawable, main, positions);
            // Equal hook rotations can tilt the entire bar away from the shape's reference plane.
            normal = CurveNormal(drawable, origin, x);
        }
        XYZ y = normal.CrossProduct(x).Normalize();
        DrawingPoint Project(XYZ point)
        {
            if (OutsidePlane(point))
                throw new InvalidOperationException(Translate("Rebar_NoPlane", id));
            XYZ delta = point - origin;
            return new DrawingPoint(delta.DotProduct(x), delta.DotProduct(y));
        }
        DrawingCurve Convert(Curve curve)
        {
            if (curve is not Line && curve is not Arc)
                throw new InvalidOperationException(Translate("Rebar_NoGeometry", id));
            return new DrawingCurve(Project(curve.GetEndPoint(0)), Project(curve.GetEndPoint(1)),
                curve is Arc ? Project(curve.Evaluate(0.5, true)) : null,
                curve is Arc ? curve.Tessellate().Select(Project).ToList() : null);
        }
        var curves = drawable.Select(Convert).ToList();
        var labels = new List<DrawingDimension>();
        if (dimensions)
        {
            if (definition is RebarShapeDefinitionBySegments segments && (!freeForm || segments.NumberOfSegments == main.Count))
            {
                if (segments.NumberOfSegments != main.Count)
                    throw new InvalidOperationException(Translate("Rebar_NoDimension", id, 0));
                for (int i = 0; i < main.Count; i++)
                {
                    var constraints = segments.GetSegment(i).GetConstraints();
                    var candidates = constraints.Where(c => c is RebarShapeConstraintSegmentLength ||
                        c is RebarShapeConstraint180DegreeBendArcLength || c is RebarShapeConstraintArcLength).ToList();
                    var fixedDirection = constraints.OfType<RebarShapeConstraintFixedSegmentDir>().FirstOrDefault();
                    if (fixedDirection != null)
                    {
                        candidates.AddRange(constraints.OfType<RebarShapeConstraintProjectedSegmentLength>()
                            .Where(c => Math.Abs(c.Direction.U * fixedDirection.Direction.V -
                                c.Direction.V * fixedDirection.Direction.U) < 1e-8));
                    }
                    labels.Add(ReadDimension(rebar, Convert(main[i]), candidates, positions, i));
                }
            }
            else if (definition is RebarShapeDefinitionByArc arc && main.Count == 1)
            {
                var labelCurve = Convert(SplitFullArc(main[0]).First());
                var constraints = arc.GetConstraints().Where(c =>
                    c is RebarShapeConstraintArcLength || c is RebarShapeConstraintCircumference).ToList();
                if (constraints.Count > 0)
                    labels.Add(ReadDimension(rebar, labelCurve, constraints, positions, 0));
                else
                {
                    var arcLengths = positions.Select(p => Curves(rebar, p, true))
                        .Select(c => c.Count == 1 && c[0] is Arc circle ? ArcLength(circle) :
                            throw new InvalidOperationException(Translate("Rebar_NoDimension", id, 1))).ToList();
                    labels.Add(new DrawingDimension(labelCurve, arcLengths.Min(), arcLengths.Max()));
                }
            }
            else if (freeForm)
            {
                var all = positions.Select(p => Curves(rebar, p, true)).ToList();
                if (all.Any(c => c.Count != main.Count || c.Where((curve, i) => curve.GetType() != main[i].GetType()).Any()))
                {
                    if (singleSegmentFreeForm)
                        return RebarImageProjection.Curved(rebar, drawable, main, positions);
                    throw new InvalidOperationException(Translate("Rebar_NoDimension", id, 0));
                }
                for (int i = 0; i < main.Count; i++)
                {
                    var lengths = all.Select(c => c[i] is Arc circle ? ArcLength(circle) : c[i].Length).ToArray();
                    labels.Add(new DrawingDimension(Convert(SplitFullArc(main[i]).First()), lengths.Min(), lengths.Max()));
                }
            }
            else throw new InvalidOperationException(Translate("Rebar_NoDimension", id, 0));

            for (int end = 0; end < 2; end++)
            {
                int hookEnd = end;
                bool HasHook(int position) => (accessor == null ? rebar.GetHookTypeId(hookEnd) :
                    accessor.GetHookTypeIdAtIndex(position, hookEnd)) != ElementId.InvalidElementId;
                if (!HasHook(positions[0])) continue;
                if (positions.Any(p => !HasHook(p))) throw new InvalidOperationException(Translate("Rebar_NoDimension", id, hookEnd));
                var lengths = positions.Select(p => HookLength(rebar, p, hookEnd)).ToArray();
                labels.Add(new DrawingDimension(end == 0 ? curves[0] : curves[curves.Count - 1], lengths.Min(), lengths.Max()));
            }
        }
        if (!dimensions) return new RebarDrawing(id, curves, labels, 0, LengthRounding.None);
        var (segment, _) = ReadLengthRounding(rebar);
        return new RebarDrawing(id, curves, labels, segment.IncrementMm, segment.Method);
    }

    internal static (RebarLengthRounding Segment, RebarLengthRounding Bar) ReadLengthRounding(Rebar rebar,
        bool includeBarLength = false)
    {
        var project = ReinforcementSettings.GetReinforcementSettings(rebar.Document).GetRebarRoundingManager();
        if (!project.IsActiveOnElement) return default;

        var rounding = rebar.GetReinforcementRoundingManager();
        var units = rounding.GetLengthUnitTypeId();
        RebarLengthRounding Read(double increment, RoundingMethod method) => new(
            UnitUtils.Convert(increment, units, UnitTypeId.Millimeters),
            increment == 0 ? LengthRounding.None : method switch
            {
                RoundingMethod.Up => LengthRounding.Up,
                RoundingMethod.Down => LengthRounding.Down,
                _ => LengthRounding.Nearest
            });

        return (Read(rounding.ApplicableSegmentLengthRounding, rounding.ApplicableSegmentLengthRoundingMethod),
            includeBarLength ? Read(rounding.ApplicableTotalLengthRounding, rounding.ApplicableTotalLengthRoundingMethod) : default);
    }

    private static double ArcLength(Arc arc) => arc.IsBound ? arc.Length : 2 * Math.PI * arc.Radius;

    private static IEnumerable<Curve> SplitFullArc(Curve curve)
    {
        if (curve is Arc arc && !arc.IsBound)
        {
            XYZ a = arc.Evaluate(0, false);
            XYZ b = arc.Evaluate(Math.PI, false);
            yield return Arc.Create(a, b, arc.Evaluate(Math.PI / 2, false));
            yield return Arc.Create(b, a, arc.Evaluate(3 * Math.PI / 2, false));
        }
        else yield return curve;
    }

    private static IList<Curve> Curves(Rebar rebar, int position, bool main) =>
        rebar.GetCenterlineCurves(false, main, main, MultiplanarOption.IncludeOnlyPlanarCurves, position);

    private static XYZ CurveNormal(IList<Curve> curves, XYZ origin, XYZ x)
    {
        foreach (Curve curve in curves)
        {
            foreach (XYZ point in curve.Tessellate())
            {
                XYZ cross = x.CrossProduct(point - origin);
                if (cross.GetLength() > 1e-7) return cross.Normalize();
            }
        }
        return x.CrossProduct(Math.Abs(x.DotProduct(XYZ.BasisZ)) < 0.99 ? XYZ.BasisZ : XYZ.BasisY).Normalize();
    }

    private static DrawingDimension ReadDimension(Rebar rebar, DrawingCurve curve,
        IEnumerable<RebarShapeConstraint> constraints, int[] positions, int segment)
    {
        var candidates = new List<double[]>();
        foreach (ElementId parameterId in constraints.Select(c => c.GetParamId()).Distinct())
        {
            Parameter? parameter = rebar.Parameters.Cast<Parameter>().FirstOrDefault(p => p.Id == parameterId);
            if (parameter == null || parameter.StorageType != StorageType.Double ||
                (parameter.Definition.GetDataType() != SpecTypeId.Length &&
                    parameter.Definition.GetDataType() != SpecTypeId.ReinforcementLength)) continue;
            var values = new List<double>();
            foreach (int position in positions)
            {
                if (rebar.GetParameterValueAtIndex(parameterId, position) is DoubleParameterValue value && value.Value > 0)
                    values.Add(value.Value);
            }
            if (values.Count == positions.Length) candidates.Add(values.ToArray());
        }
        var selected = candidates.OrderByDescending(v => v[0]).FirstOrDefault();
        if (selected == null) throw new InvalidOperationException(Translate("Rebar_NoDimension", rebar.Id.ToLong(), segment + 1));
        return new DrawingDimension(curve, selected.Min(), selected.Max());
    }

    private static double HookLength(Rebar rebar, int position, int end)
    {
        // The public centerline API exposes the actual extension for each existing bar.
        var curves = Curves(rebar, position, false);
        if (curves.Count == 0) throw new InvalidOperationException(Translate("Rebar_NoGeometry", rebar.Id.ToLong()));
        Curve hook = end == 0 ? curves[0] : curves[curves.Count - 1];
        if (hook is not Line) throw new InvalidOperationException(Translate("Rebar_NoDimension", rebar.Id.ToLong(), end));
        return hook.Length;
    }
}


