// Project: vtools-core
// Component: Revit solid geometry
// Purpose: Extracts and transforms solids and computes geometry intersections, volumes, and areas.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System;
using System.Collections.Generic;
using System.Linq;
using Autodesk.Revit.DB;

namespace VToolsV4.Core._Class
{
    /// <summary>
    /// Utility class for managing and manipulating Revit solid geometry.
    /// Provides methods for extracting, analyzing, and performing operations on solids.
    /// </summary>
    public class SolidManager
    {
        /// <summary>
        /// Geometric tolerance for comparing dimensions, volumes, and validating geometry.
        /// </summary>
        private const double GEOMETRIC_TOLERANCE = 1e-9;

        /// <summary>
        /// Extracts all solids from a Revit element's geometry.
        /// </summary>
        /// <param name="element">The element to extract solids from</param>
        /// <param name="options">Geometry options for extraction (optional)</param>
        /// <returns>List of solids found in the element</returns>
        public static List<Solid> GetSolidsFromElement(Element? element, Options? options = null)
        {
            var solids = new List<Solid>();

            if (element == null)
                return solids;

            try
            {
                options ??= new Options
                {
                    DetailLevel = ViewDetailLevel.Fine,
                    IncludeNonVisibleObjects = false
                };

                var geometryElement = element.get_Geometry(options);
                if (geometryElement == null)
                    return solids;

                solids.AddRange(ExtractSolidsFromGeometryElement(geometryElement));
            }
            catch (Exception)
            {
                // Return empty list if extraction fails
            }

            return solids;
        }

        /// <summary>
        /// Recursively extracts solids from a geometry element.
        /// </summary>
        private static List<Solid> ExtractSolidsFromGeometryElement(GeometryElement geometryElement)
        {
            var solids = new List<Solid>();

            foreach (var geometryObject in geometryElement)
            {
                if (geometryObject is Solid solid)
                {
                    if (solid.Volume > 0 && solid.Faces.Size > 0)
                    {
                        solids.Add(solid);
                    }
                }
                else if (geometryObject is GeometryInstance geometryInstance)
                {
                    var instanceGeometry = geometryInstance.GetInstanceGeometry();
                    if (instanceGeometry != null)
                    {
                        solids.AddRange(ExtractSolidsFromGeometryElement(instanceGeometry));
                    }
                }
                else if (geometryObject is GeometryElement nestedGeometry)
                {
                    solids.AddRange(ExtractSolidsFromGeometryElement(nestedGeometry));
                }
            }

            return solids;
        }

        /// <summary>
        /// Calculates the total volume of all solids in an element.
        /// </summary>
        /// <param name="element">The element to calculate volume for</param>
        /// <returns>Total volume in cubic feet (Revit internal units)</returns>
        public static double GetTotalVolume(Element element)
        {
            var solids = GetSolidsFromElement(element);
            return solids.Sum(solid => solid.Volume);
        }

        /// <summary>
        /// Calculates the total surface area of all solids in an element.
        /// </summary>
        /// <param name="element">The element to calculate surface area for</param>
        /// <returns>Total surface area in square feet (Revit internal units)</returns>
        public static double GetTotalSurfaceArea(Element element)
        {
            var solids = GetSolidsFromElement(element);
            double totalArea = 0;

            foreach (var solid in solids)
            {
                foreach (Face face in solid.Faces)
                {
                    totalArea += face.Area;
                }
            }

            return totalArea;
        }

        /// <summary>
        /// Gets the formwork area for an element (vertical faces for walls, horizontal for floors).
        /// </summary>
        /// <param name="element">The element to calculate formwork area for</param>
        /// <param name="includeBottomFace">Whether to include bottom faces (for floors/slabs)</param>
        /// <param name="includeSideFaces">Whether to include side faces (for walls)</param>
        /// <returns>Formwork area in square feet (Revit internal units)</returns>
        public static double GetFormworkArea(Element element, bool includeBottomFace = true, bool includeSideFaces = true)
        {
            var solids = GetSolidsFromElement(element);
            double formworkArea = 0;

            foreach (var solid in solids)
            {
                foreach (Face face in solid.Faces)
                {
                    var normal = GetFaceNormal(face);
                    if (normal == null)
                        continue;

                    // Check if face is horizontal (pointing up or down)
                    bool isHorizontal = Math.Abs(normal.Z) > 0.9;
                    bool isPointingDown = isHorizontal && normal.Z < 0;

                    // For floors, include top face and optionally bottom
                    if (element is Floor)
                    {
                        if (isHorizontal)
                        {
                            if (includeBottomFace || !isPointingDown)
                            {
                                formworkArea += face.Area;
                            }
                        }
                    }
                    // For walls, include vertical faces
                    else if (element is Wall)
                    {
                        if (!isHorizontal && includeSideFaces)
                        {
                            formworkArea += face.Area;
                        }
                    }
                    // For other elements, include all faces
                    else
                    {
                        formworkArea += face.Area;
                    }
                }
            }

            return formworkArea;
        }

        /// <summary>
        /// Gets the average normal vector of a face.
        /// </summary>
        private static XYZ? GetFaceNormal(Face face)
        {
            try
            {
                if (face is PlanarFace planarFace)
                {
                    return planarFace.FaceNormal;
                }

                // For non-planar faces, compute average normal
                var mesh = face.Triangulate();
                if (mesh.NumTriangles == 0)
                    return null;

                XYZ sumNormal = XYZ.Zero;
                for (int i = 0; i < mesh.NumTriangles; i++)
                {
                    var triangle = mesh.get_Triangle(i);
                    var v1 = triangle.get_Vertex(1) - triangle.get_Vertex(0);
                    var v2 = triangle.get_Vertex(2) - triangle.get_Vertex(0);
                    var crossProduct = v1.CrossProduct(v2);
                    
                    // Skip degenerate triangles (zero cross product)
                    if (crossProduct.GetLength() > GEOMETRIC_TOLERANCE)
                    {
                        var normal = crossProduct.Normalize();
                        sumNormal = sumNormal.Add(normal);
                    }
                }

                // Return normalized sum if we have accumulated normals
                if (sumNormal.GetLength() > GEOMETRIC_TOLERANCE)
                {
                    return sumNormal.Normalize();
                }
                
                return null;
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// Performs a Boolean union operation on a list of solids.
        /// </summary>
        /// <param name="solids">List of solids to union</param>
        /// <returns>The resulting union solid, or null if operation fails</returns>
        public static Solid? UnionSolids(List<Solid>? solids)
        {
            if (solids == null || solids.Count == 0)
                return null;

            if (solids.Count == 1)
                return solids[0];

            try
            {
                Solid result = solids[0];
                for (int i = 1; i < solids.Count; i++)
                {
                    if (solids[i] != null && solids[i].Volume > 0)
                    {
                        result = BooleanOperationsUtils.ExecuteBooleanOperation(
                            result, solids[i], BooleanOperationsType.Union);
                    }
                }
                return result;
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// Performs a Boolean intersection operation between two solids.
        /// </summary>
        /// <param name="solid1">First solid</param>
        /// <param name="solid2">Second solid</param>
        /// <returns>The resulting intersection solid, or null if no intersection or operation fails</returns>
        public static Solid? IntersectSolids(Solid? solid1, Solid? solid2)
        {
            if (solid1 == null || solid2 == null)
                return null;

            try
            {
                return BooleanOperationsUtils.ExecuteBooleanOperation(
                    solid1, solid2, BooleanOperationsType.Intersect);
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// Performs a Boolean difference operation (solid1 - solid2).
        /// </summary>
        /// <param name="solid1">The solid to subtract from</param>
        /// <param name="solid2">The solid to subtract</param>
        /// <returns>The resulting difference solid, or null if operation fails</returns>
        public static Solid? SubtractSolids(Solid? solid1, Solid? solid2)
        {
            if (solid1 == null || solid2 == null)
                return null;

            try
            {
                return BooleanOperationsUtils.ExecuteBooleanOperation(
                    solid1, solid2, BooleanOperationsType.Difference);
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// Checks if two solids intersect.
        /// </summary>
        /// <param name="solid1">First solid</param>
        /// <param name="solid2">Second solid</param>
        /// <returns>True if solids intersect, false otherwise</returns>
        public static bool DoSolidsIntersect(Solid solid1, Solid solid2)
        {
            var intersection = IntersectSolids(solid1, solid2);
            return intersection != null && intersection.Volume > GEOMETRIC_TOLERANCE;
        }

        /// <summary>
        /// Gets the bounding box of a solid.
        /// </summary>
        /// <param name="solid">The solid to get bounding box for</param>
        /// <returns>BoundingBoxXYZ of the solid</returns>
        public static BoundingBoxXYZ? GetBoundingBox(Solid? solid)
        {
            if (solid == null)
                return null;

            try
            {
                return solid.GetBoundingBox();
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// Creates a bounding box solid from a solid.
        /// </summary>
        /// <param name="solid">The solid to create bounding box for</param>
        /// <returns>Solid representing the bounding box</returns>
        public static Solid? CreateBoundingBoxSolid(Solid? solid)
        {
            if (solid == null)
                return null;

            try
            {
                var bbox = GetBoundingBox(solid);
                if (bbox == null)
                    return null;

                return CreateBoxSolid(bbox.Min, bbox.Max);
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// Creates a box solid from two corner points.
        /// </summary>
        /// <param name="min">Minimum corner point</param>
        /// <param name="max">Maximum corner point</param>
        /// <returns>Box solid</returns>
        public static Solid? CreateBoxSolid(XYZ min, XYZ max)
        {
            try
            {
                // Create profile curves
                var curves = new List<Curve>
                {
                    Line.CreateBound(min, new XYZ(max.X, min.Y, min.Z)),
                    Line.CreateBound(new XYZ(max.X, min.Y, min.Z), new XYZ(max.X, max.Y, min.Z)),
                    Line.CreateBound(new XYZ(max.X, max.Y, min.Z), new XYZ(min.X, max.Y, min.Z)),
                    Line.CreateBound(new XYZ(min.X, max.Y, min.Z), min)
                };

                var curveLoop = CurveLoop.Create(curves);
                var height = max.Z - min.Z;

                return GeometryCreationUtilities.CreateExtrusionGeometry(
                    new List<CurveLoop> { curveLoop },
                    XYZ.BasisZ,
                    height);
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// Transforms a solid by a given transform.
        /// </summary>
        /// <param name="solid">The solid to transform</param>
        /// <param name="transform">The transformation to apply</param>
        /// <returns>Transformed solid</returns>
        public static Solid? TransformSolid(Solid? solid, Transform? transform)
        {
            if (solid == null || transform == null)
                return null;

            try
            {
                return SolidUtils.CreateTransformed(solid, transform);
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// Clones a solid.
        /// </summary>
        /// <param name="solid">The solid to clone</param>
        /// <returns>Cloned solid</returns>
        public static Solid? CloneSolid(Solid? solid)
        {
            if (solid == null)
                return null;

            // Clone by transforming with identity transform
            return TransformSolid(solid, Transform.Identity);
        }

        /// <summary>
        /// Gets all faces of a specific type (e.g., planar, cylindrical) from a solid.
        /// </summary>
        /// <param name="solid">The solid to extract faces from</param>
        /// <param name="faceType">Type of face to filter (null for all faces)</param>
        /// <returns>List of faces matching the criteria</returns>
        public static List<Face> GetFacesByType(Solid? solid, Type? faceType = null)
        {
            var faces = new List<Face>();

            if (solid == null)
                return faces;

            foreach (Face face in solid.Faces)
            {
                if (faceType == null || face.GetType() == faceType)
                {
                    faces.Add(face);
                }
            }

            return faces;
        }

        /// <summary>
        /// Gets planar faces from a solid.
        /// </summary>
        public static List<PlanarFace> GetPlanarFaces(Solid solid)
        {
            return GetFacesByType(solid, typeof(PlanarFace)).Cast<PlanarFace>().ToList();
        }

        /// <summary>
        /// Checks if a solid is valid (has volume and faces).
        /// </summary>
        public static bool IsValidSolid(Solid solid)
        {
            return solid != null && solid.Volume > GEOMETRIC_TOLERANCE && solid.Faces.Size > 0;
        }
    }
}
