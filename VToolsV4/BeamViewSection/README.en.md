# Section for Beam

[Tiếng Việt](README.md)

Create longitudinal sections (Vertical Section) or cross sections (Horizontal Section) for structural beams in batches for drawing production.

In Revit, go to **VTools Core → Beam → Section for Beam**.

## Usage

Select the beams to process. Choose the view type, view template, section extents, naming rules, and dimensioning options.

## Results

The command creates Section or Detail views according to your settings. Dimensioning depends on the geometry references the beam family exposes to Revit.

[View the implementation](Infrastructure/RevitBeamViewSectionGateway.cs).
