# Wall Finishing By Room

[Tiếng Việt](README.md)

Create finish walls along Room boundaries in a Revit model.

In Revit, go to **VTools Core → Wall → Wall Finishing By Room**.

## Usage

Select the rooms and finish wall type. Set the height, wall join behavior, and parameter pairs for copying values from rooms to walls.

## Results

The command creates finish wall segments and displays a report. The location and number of segments depend on the shape of the room boundaries.

[View the implementation](Infrastructure/RevitWallFinishingByRoomGateway.cs).
