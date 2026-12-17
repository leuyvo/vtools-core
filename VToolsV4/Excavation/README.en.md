# Excavation

[Tiếng Việt](README.md)

Calculate cut or fill volumes and model the corresponding solids based on the terrain surface and the work limits.

In Revit, go to **VTools Core → Excavation → Excavation**.

## Usage

Select terrain or an element with a suitable top face as the source. Select the solids that define the work limits, the type of solid to create, and the calculation options.

## Results

The command creates a `DirectShape` from the intersection of a work-limit solid and a solid interpolated from the terrain surface. The report displays cut or fill volumes and lets you locate the resulting solids in the model.

[View the implementation](Infrastructure/RevitExcavationGateway.cs).
