# SolidManager - Revit Geometry Utility Class

## Overview

`SolidManager` is a comprehensive utility class for working with Revit solid geometry. It provides a rich set of methods for extracting, analyzing, and manipulating solid geometry from Revit elements.

## Namespace

```csharp
VToolsV4.Core._Class
```

## Key Features

### 1. Solid Extraction
- Extract all solids from Revit elements
- Recursively process geometry instances and nested geometry
- Filter valid solids (volume > 0, has faces)

### 2. Geometric Analysis
- Calculate total volume of elements
- Calculate total surface area
- Calculate formwork area with intelligent face filtering
- Get bounding boxes

### 3. Boolean Operations
- Union multiple solids
- Intersect two solids
- Subtract solids (difference)
- Check if solids intersect

### 4. Geometry Manipulation
- Transform solids
- Clone solids
- Create bounding box solids
- Create box solids from corner points

### 5. Face Operations
- Get faces by type (e.g., planar faces)
- Calculate face normals
- Filter faces by orientation

## Usage Examples

### Extract Solids from an Element

```csharp
using VToolsV4.Core._Class;
using Autodesk.Revit.DB;

// Get solids from a wall
var solids = SolidManager.GetSolidsFromElement(wall);

// Get solids with custom options
var options = new Options
{
    DetailLevel = ViewDetailLevel.Fine,
    IncludeNonVisibleObjects = false
};
var solids = SolidManager.GetSolidsFromElement(floor, options);
```

### Calculate Volume and Area

```csharp
// Get total volume in cubic feet (Revit internal units)
double volumeInternal = SolidManager.GetTotalVolume(element);

// Convert to cubic meters
double volumeM3 = UnitUtils.ConvertFromInternalUnits(
    volumeInternal,
    UnitTypeId.CubicMeters);

// Get total surface area
double areaInternal = SolidManager.GetTotalSurfaceArea(element);
double areaM2 = UnitUtils.ConvertFromInternalUnits(
    areaInternal,
    UnitTypeId.SquareMeters);
```

### Calculate Formwork Area

```csharp
// Get formwork area for a wall (vertical faces only)
double formworkArea = SolidManager.GetFormworkArea(wall);

// For floor, include bottom face
double formworkArea = SolidManager.GetFormworkArea(
    floor,
    includeBottomFace: true,
    includeSideFaces: true);
```

### Boolean Operations

```csharp
// Union multiple solids
var solids = SolidManager.GetSolidsFromElement(element);
Solid unionSolid = SolidManager.UnionSolids(solids);

// Check intersection
Solid solid1 = SolidManager.GetSolidsFromElement(element1)[0];
Solid solid2 = SolidManager.GetSolidsFromElement(element2)[0];
bool intersects = SolidManager.DoSolidsIntersect(solid1, solid2);

// Get intersection geometry
Solid intersection = SolidManager.IntersectSolids(solid1, solid2);

// Subtract solids
Solid difference = SolidManager.SubtractSolids(solid1, solid2);
```

### Transform and Clone

```csharp
// Clone a solid
Solid clonedSolid = SolidManager.CloneSolid(originalSolid);

// Transform a solid
Transform transform = Transform.CreateTranslation(new XYZ(10, 0, 0));
Solid transformedSolid = SolidManager.TransformSolid(solid, transform);
```

### Work with Faces

```csharp
// Get all planar faces
var planarFaces = SolidManager.GetPlanarFaces(solid);

// Get faces by type
var faces = SolidManager.GetFacesByType(solid, typeof(CylindricalFace));

// Check if solid is valid
bool isValid = SolidManager.IsValidSolid(solid);
```

### Create Geometry

```csharp
// Create a bounding box solid
Solid bboxSolid = SolidManager.CreateBoundingBoxSolid(solid);

// Create a box from corner points
XYZ min = new XYZ(0, 0, 0);
XYZ max = new XYZ(10, 20, 30);
Solid box = SolidManager.CreateBoxSolid(min, max);
```

## Formwork Manager

See the [integration notes](../../SOLIDMANAGER_INTEGRATION.md) for the relationship between the geometry helper and the formwork workflow.

## Notes

- Measurements use Revit internal units: feet, square feet and cubic feet.
- Check for null results after Boolean operations on complex or invalid solids.
- Review the face orientation and category when calculating the formwork area.
