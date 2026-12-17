# Offset Wall

[Tiếng Việt](README.md)

Adjust wall tops to intersecting structural floors or beams to coordinate architectural and structural models.

In Revit, go to **VTools Core → Wall → Offset Wall**.

## Usage

Select the walls to process and specify where to look for reference elements in the view or a linked Revit model. Choose the processing mode and enter an additional offset if needed.

## Results

The command updates the wall’s Top Offset and may modify its profile, depending on the mode. The report lists cases where the command could not find an intersection or Revit could not update the wall.

[View the implementation](Infrastructure/RevitOffsetWallGateway.cs).
