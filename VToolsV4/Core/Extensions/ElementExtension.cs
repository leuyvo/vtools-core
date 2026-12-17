// Project: vtools-core
// Component: Revit element utilities
// Purpose: Creates a bounding-box intersection filter for a Revit element.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using Autodesk.Revit.DB;
using System;
using System.Collections.Generic;

namespace VToolsV4.Core.Extensions
{
    public static class ElementExtensions
    {
        public static IEnumerable<Element> GetIntersectElementsByBoundingBox(
            this Element element,
            Document doc, View view,
            ICollection<ElementId>? filteredCatIds = null,
            Transform? bbTf = null, double bbTolerance = 0.0
        )
        {
            BoundingBoxIntersectsFilter filter = element.GetBoundingBoxIntersectsFilter(view, bbTf, bbTolerance);
            FilteredElementCollector collector = new FilteredElementCollector(doc, view.Id)
                .WhereElementIsNotElementType()
                .WherePasses(filter)
                .Excluding([element.Id])
                ;

            if (filteredCatIds is not null && filteredCatIds.Count > 0)
            {
                collector = collector.WherePasses(new ElementMulticategoryFilter(filteredCatIds));
            }

            return collector;
        }


        #region Filter
        public static BoundingBoxIntersectsFilter GetBoundingBoxIntersectsFilter(this Element element, View view, Transform? transform = null, double tolerance = 0.0)
        {
            BoundingBoxXYZ bbox = element.get_BoundingBox(view);
            XYZ min = bbox.Min;
            XYZ max = bbox.Max;
            if (transform != null && !transform.IsIdentity)
            {
                min = transform.OfPoint(min);
                max = transform.OfPoint(max);
            }

            Outline outline = new(min, max);
            return new BoundingBoxIntersectsFilter(outline, tolerance);
        }
        #endregion

        public static Solid? GetUnionSolid(this Element element, Options? options = null)
        {
            var solids = element.GetSolids(options);
            if (solids.Count == 0)
                return null;
            var unionSolid = solids[0];
            for (int i = 1; i < solids.Count; i++)
            {
                try
                {
                    unionSolid = BooleanOperationsUtils.ExecuteBooleanOperation(unionSolid, solids[i], BooleanOperationsType.Union);
                }
                catch (Exception)
                {
                    // Skip solids that cannot be unioned
                }
            }
            return unionSolid;
        }

        public static IReadOnlyList<Solid> GetSolids(this Element element, Options? options = null)
        {
            var solids = new List<Solid>();

            if (element == null)
                return solids;

            try
            {
                options ??= new Options
                {
                    DetailLevel = ViewDetailLevel.Medium,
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
    }
}
