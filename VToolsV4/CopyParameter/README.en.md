# Copy Parameter

[Tiếng Việt](README.md)

Copy values in bulk from source parameters to target parameters on selected Revit elements. Use this tool to synchronize data before creating a schedule or exporting a report.

In Revit, go to **VTools Core → Parameters → Copy Parameter**.

## Usage

Use the current selection or select elements directly in the model. Specify one or more pairs of source and target parameters, then run the command.

## Results

The command writes values to the target parameters and displays the results. Target parameters must be writable and compatible with the source in storage type and, where applicable, units or quantity type.

[View the implementation](Infrastructure/RevitCopyParameterGateway.cs).
