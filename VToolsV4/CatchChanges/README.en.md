# Catch Changes

[Tiếng Việt](README.md)

Compare two states of a Revit model to identify added, deleted, or modified elements.

In Revit, go to **VTools Core → Changes → Catch Changes**.

## Usage

Save a model snapshot as a baseline. When you want to check for changes, open the model you want to compare and load the snapshot. The command matches elements by `UniqueId` and compares the saved data with the current data.

## Results

You can review the list of changes, create a 3D view colored by change type, and export an Excel report. Change detection covers the elements and data captured in the snapshot.

[View the implementation](Infrastructure/RevitCatchChangesGateway.cs).
