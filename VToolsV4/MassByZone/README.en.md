# Mass By Zone

[Tiếng Việt](README.md)

Split element geometry from linked Revit models by Mass zones for quantity takeoff by area.

In Revit, go to **VTools Core → Mass → Mass By Zone**.

## Usage

Select Mass solids to define the zone boundaries, choose one or more linked Revit models, and select the elements to split.

## Results

The command creates a `DirectShape` for each intersection between an element and a Mass zone and records the zone name, area, and volume. When reconciling quantities, check the calculations for vertical elements and overlapping zones.

[View the implementation](Infrastructure/MassByZoneRevitGateway.cs).
