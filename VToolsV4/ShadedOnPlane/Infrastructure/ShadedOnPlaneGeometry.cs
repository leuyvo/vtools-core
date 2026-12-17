// Project: vtools-core
// Component: Shaded On Plane
// Purpose: Builds and joins projected shade solids and measures their top-face area.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using Autodesk.Revit.DB;
using System;
using System.Collections.Generic;
using System.Linq;
using VToolsV4.Core.Extensions;
using static VToolsV4.Core.LocalizationManager;

namespace VToolsV4.ShadedOnPlane.Infrastructure
{
    internal static class ShadedOnPlaneGeometry
    {
        private const double Tolerance = 1e-9;

        public static Solid? CreateShadingSolid(
            Solid sourceSolid,
            Plane plane,
            XYZ projectDirection,
            double shadingThickness,
            out int warningCount)
        {
            warningCount = 0;

            Solid clippedSolid;
            try
            {
                clippedSolid = BooleanOperationsUtils.CutWithHalfSpace(sourceSolid, plane);
            }
            catch
            {
                return null;
            }

            if (clippedSolid is null || clippedSolid.Volume < Tolerance)
            {
                return null;
            }

            IList<Solid> separatedSolids = SolidUtils.SplitVolumes(clippedSolid);
            if (separatedSolids is null || separatedSolids.Count <= 1)
            {
                separatedSolids = [clippedSolid];
            }

            List<Solid> allShadingSolids = [];
            foreach (Solid solid in separatedSolids)
            {
                List<Solid> projectionSolids = [];
                foreach (Face face in solid.Faces)
                {
                    if (!TryCreateFaceProjectionSolid(
                            face,
                            plane,
                            projectDirection,
                            shadingThickness,
                            out Solid? projectionSolid,
                            out int faceWarnings))
                    {
                        warningCount += Math.Max(1, faceWarnings);
                        continue;
                    }

                    warningCount += faceWarnings;
                    projectionSolids.Add(projectionSolid!);
                }

                if (projectionSolids.Count == 0)
                {
                    continue;
                }

                Solid? shadingSolid = JoinAllSolids(projectionSolids, out int joinWarnings);
                warningCount += joinWarnings;
                if (shadingSolid is null)
                {
                    warningCount++;
                    continue;
                }

                allShadingSolids.Add(shadingSolid);
            }

            if (allShadingSolids.Count == 0)
            {
                return null;
            }

            Solid? result = JoinAllSolids(allShadingSolids, out int finalJoinWarnings);
            warningCount += finalJoinWarnings;
            return result;
        }

        public static Solid? JoinSolids(Solid? first, Solid? second)
        {
            if (first is null)
            {
                return second;
            }

            if (second is null)
            {
                return first;
            }

            try
            {
                return BooleanOperationsUtils.ExecuteBooleanOperation(first, second, BooleanOperationsType.Union);
            }
            catch
            {
                try
                {
                    return BooleanOperationsUtils.ExecuteBooleanOperation(second, first, BooleanOperationsType.Union);
                }
                catch
                {
                    return null;
                }
            }
        }

        public static double CalculateTopFaceArea(Solid solid)
        {
            double area = 0;
            foreach (Face face in solid.Faces)
            {
                if (face is PlanarFace planarFace && planarFace.FaceNormal.DotProduct(XYZ.BasisZ) > Tolerance)
                {
                    area += face.Area;
                }
            }

            return area;
        }

        private static bool TryCreateFaceProjectionSolid(
            Face face,
            Plane plane,
            XYZ projectDirection,
            double shadingThickness,
            out Solid? projectionSolid,
            out int warningCount)
        {
            projectionSolid = null;
            warningCount = 0;

            IList<CurveLoop> faceCurveLoops;
            try
            {
                faceCurveLoops = face.GetEdgesAsCurveLoops();
            }
            catch
            {
                warningCount++;
                return false;
            }

            if (faceCurveLoops.Count == 0)
            {
                warningCount++;
                return false;
            }

            CurveLoop outerLoop = faceCurveLoops.Count > 1
                ? faceCurveLoops.Aggregate((a, b) => a.GetExactLength() > b.GetExactLength() ? a : b)
                : faceCurveLoops[0];

            List<CurveLoop> innerLoops = [];
            bool skippedOuterLoop = false;
            foreach (CurveLoop loop in faceCurveLoops)
            {
                if (!skippedOuterLoop && loop.GetExactLength().IsAlmostEqualTo(outerLoop.GetExactLength()))
                {
                    skippedOuterLoop = true;
                    continue;
                }

                innerLoops.Add(loop);
            }

            Solid? outerSolid = CreateExtrusionFromProjectedLoop(outerLoop, plane, projectDirection, shadingThickness);
            if (outerSolid is null)
            {
                warningCount++;
                return false;
            }

            foreach (CurveLoop innerLoop in innerLoops)
            {
                Solid? innerSolid = CreateExtrusionFromProjectedLoop(innerLoop, plane, projectDirection, shadingThickness);
                if (innerSolid is null)
                {
                    warningCount++;
                    continue;
                }

                try
                {
                    BooleanOperationsUtils.ExecuteBooleanOperationModifyingOriginalSolid(
                        outerSolid,
                        innerSolid,
                        BooleanOperationsType.Difference);
                }
                catch
                {
                    warningCount++;
                }
            }

            projectionSolid = outerSolid;
            return true;
        }

        private static Solid? CreateExtrusionFromProjectedLoop(
            CurveLoop loop,
            Plane plane,
            XYZ projectDirection,
            double shadingThickness)
        {
            List<XYZ> projectedPoints = [];
            foreach (Curve curve in loop)
            {
                foreach (XYZ point in curve.Tessellate())
                {
                    projectedPoints.Add(ProjectPointToPlane(plane, projectDirection, point));
                }
            }

            CurveLoop projectedLoop = MakeCurveLoopFromOrderedPoints(projectedPoints);
            if (projectedLoop.IsOpen())
            {
                return null;
            }

            try
            {
                return GeometryCreationUtilities.CreateExtrusionGeometry(
                    [projectedLoop],
                    plane.Normal,
                    shadingThickness);
            }
            catch
            {
                return null;
            }
        }

        private static Solid? JoinAllSolids(IList<Solid> solids, out int warningCount)
        {
            warningCount = 0;
            if (solids.Count == 0)
            {
                return null;
            }

            Solid? result = null;
            foreach (Solid solid in solids)
            {
                Solid? joined = JoinSolids(result, solid);
                if (joined is null)
                {
                    warningCount++;
                    continue;
                }

                result = joined;
            }

            return result;
        }

        private static CurveLoop MakeCurveLoopFromOrderedPoints(IList<XYZ> points)
        {
            CurveLoop result = new();
            if (points.Count == 0)
            {
                return result;
            }

            XYZ firstPoint = points[0];
            XYZ startPoint = points[0];

            for (int i = 1; i < points.Count; i++)
            {
                XYZ point = points[i];
                if (startPoint.IsAlmostEqualTo(point))
                {
                    continue;
                }

                TryAppendLine(result, startPoint, point);
                startPoint = point;
            }

            if (!startPoint.IsAlmostEqualTo(firstPoint))
            {
                TryAppendLine(result, startPoint, firstPoint);
            }

            return result;
        }

        private static void TryAppendLine(CurveLoop curveLoop, XYZ startPoint, XYZ endPoint)
        {
            try
            {
                curveLoop.Append(Line.CreateBound(startPoint, endPoint));
            }
            catch
            {
                // Revit rejects very short line segments; skipping them matches the legacy tool behavior.
            }
        }

        private static XYZ ProjectPointToPlane(Plane plane, XYZ lineDirection, XYZ pointOnLine)
        {
            XYZ planeNormal = plane.Normal;
            XYZ pointOnPlane = plane.Origin;
            double denominator = planeNormal.DotProduct(lineDirection);
            if (Math.Abs(denominator) < Tolerance)
            {
                throw new InvalidOperationException(Translate("ShadedOnPlane_ParallelProjection"));
            }

            double t = (planeNormal.DotProduct(pointOnPlane) - planeNormal.DotProduct(pointOnLine)) / denominator;
            return pointOnLine + (lineDirection * t);
        }
    }
}
