# Revit API adapters

[Tiếng Việt](README.md)

The [IRevitApiAdapter](IRevitApiAdapter.cs) interface defines common operations such as reading document information and parameters, measuring areas, and binding shared parameters. [RevitApiAdapterBase](RevitApiAdapterBase.cs) implements the shared logic. [RevitApiAdapterFactory](RevitApiAdapterFactory.cs) selects the adapter for the running Revit version. Gateways obtain the adapter through `IRevitContext.Api`.

This example reads the document title from a modeless window.

```csharp
string title = await context.Executor.RunAsync(app =>
{
    var document = app.ActiveUIDocument?.Document;
    if (document is null)
    {
        return string.Empty;
    }

    var info = context.Api.GetDocumentInfo(document);
    return info.TryGetValue("Title", out var value) ? value : string.Empty;
});
```

Handle differences between API versions in adapters, compatibility classes, or conditional compilation blocks. When adding a Revit version, update the adapter selection logic, the solution configurations, and the conditions that select the .NET target and Revit API libraries in the [project file](../../VToolsV4.csproj).

[Tool1](../../Tool1/README.en.md) shows how to use the adapter in a sample command.
