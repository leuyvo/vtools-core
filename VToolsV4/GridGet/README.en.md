# Grid Get

[Tiếng Việt](README.md)

Locate elements relative to grid lines and write a location description to the `LUV.Grid_Location` shared parameter.

In Revit, go to **VTools Core → Grid → Grid Get**.

## Usage

Check the grid lines in the list, use the current element selection, and set the distance threshold before running the command.

## Results

The command groups straight grid lines into two sets by direction and measures distances in the XY plane. From the report, you can locate an element in the model to check the result.

[View the implementation](Infrastructure/RevitGridGetGateway.cs).
