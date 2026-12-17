# Modelling Formwork

[Tiếng Việt](README.md)

Model formwork from the faces of structural elements in a linked Revit model.

On the **VTools Core** tab, select **Modelling Formwork** in the **Formwork** or **Cốp pha** panel, depending on the display language.

## Usage

Select elements in the linked model. Set the formwork thickness, choose how to split formwork panels, and specify the parameters to copy to the resulting elements.

## Results

The command creates `DirectShape` elements in the current model at the positions of the elements in the linked model. You can review areas and processing errors in the report and export it as needed.

[View the implementation](Infrastructure/RevitModellingFormworkGateway.cs).
