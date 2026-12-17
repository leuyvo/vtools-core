# Shaded On Plane

[Tiếng Việt](README.md)

Project element shadows onto a horizontal plane to see their extent and measure their area.

In Revit, go to **VTools Core → Shading → Shaded On Plane**.

## Usage

Open a 3D view with the sun position set. Choose a Level as the projection plane, then select elements in the current model or a linked Revit model.

## Results

The command creates a `DirectShape` that represents the shadow area based on the view’s sun position and writes the area to the `LUV.Shading_Area` parameter.

[View the implementation](Infrastructure/RevitShadedOnPlaneGateway.cs).
