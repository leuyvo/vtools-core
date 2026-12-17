# SolidManager in Formwork Manager

[Tiếng Việt](SOLIDMANAGER_INTEGRATION.md)

[SolidManager](Core/_Class/README.md) extracts solids (`Solid`) from Revit elements, including solids inside nested `GeometryInstance` objects. It also provides operations on faces and Boolean operations. Measurements use Revit's internal units. Use `UnitUtils` to convert measurements to square or cubic meters before displaying results.

[FormworkRevitGateway](FormworkManager/Infrastructure/FormworkRevitGateway.cs) handles the workflow from analyzing elements to writing parameters. The gateway identifies faces that require formwork, finds elements that may be in contact, and calculates area by element group. Before writing parameters, review the analysis report for invalid solids or Boolean operations that Revit could not complete.

See the [Formwork Manager guide](FormworkManager/README.en.md) for the command's inputs and results.
