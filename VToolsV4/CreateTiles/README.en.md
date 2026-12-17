# Create Tiles

[Tiếng Việt](README.md)

Lay out floor or wall tiles in Revit. The command determines which tiles are full or cut based on the reference tile and the shape of the area to cover.

In Revit, go to **VTools Core → Tiles → Create Tiles**.

## Usage

Load a **Generic Model** family with the type parameters `Width`, `Height`, `Thickness`, and `Joint Width`. Select the family and tile type to place a reference tile by room or floor. Then select the reference tiles and run the tile creation command.

## Results

The command creates a `DirectShape` for each tile, records its area, dimensions, and whether it is full or cut, and displays a report.

To use **Load Sample** (**Nạp mẫu** in Vietnamese), place a `Tile_Sample.rfa` file compatible with the running Revit version in `%APPDATA%\Autodesk\Revit\Addins\<year>\VTools Core\Content\CreateTiles\`. You can also select a compatible family already loaded in the model.

[View the implementation](Infrastructure/RevitCreateTilesGateway.cs).
