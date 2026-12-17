# VTools Core

[Tiếng Việt](README.md)

VTools Core is an open-source toolkit for **Autodesk Revit 2022–2027** that supports modeling, quantity takeoff, and BIM data processing.

## Download and install

1. Open [GitHub Releases](https://github.com/leuyvo/vtools-core/releases) and choose the release you want to install. Under **Assets**, download `VToolsCore-<version>-Revit<year>-Setup.exe` for your Revit year. For example, for Revit 2025 and VTools Core 4.0.0, choose `VToolsCore-4.0.0-Revit2025-Setup.exe`.
2. Close Revit, run the downloaded `Setup.exe`, and complete the installation. The installer runs for the current Windows account without administrator privileges, source code, or the .NET SDK.
3. Reopen Revit, open a model, and select the **VTools Core** tab on the ribbon.

If you use multiple Revit versions on the same computer, run the corresponding installer for each version. To update, close Revit and run the new installer for the same year. To uninstall, close Revit and find **VTools Core for Revit <year> <version>** under **Settings → Apps → Installed apps** in Windows.

### Build and install manually

On Windows with .NET SDK 10 or later, run the following command from the repository root. The example targets Revit 2025.

```powershell
dotnet build .\VToolsCore.sln -c Release2025 --no-incremental
```

1. Use the `Release<year>` configuration for your Revit version, from `Release2022` to `Release2027`.
2. Close Revit. From `VToolsV4\bin\<year>\Release\`, copy the `VToolsCore_<year>.addin` file and the entire `VTools Core` folder into `%APPDATA%\Autodesk\Revit\Addins\<year>\`. For example, for Revit 2027, use `%APPDATA%\Autodesk\Revit\Addins\2027\`. [Autodesk add-in registration documentation](https://help.autodesk.com/cloudhelp/2027/ENU/Revit-API/files/Revit_API_Developers_Guide/Introduction/Getting_Started/Using_the_Autodesk_Revit_API/Revit_API_Revit_API_Developers_Guide_Introduction_Getting_Started_Using_the_Autodesk_Revit_API_Registration_of_add_ins_html.html)
3. Start Revit, open a model, and find the **VTools Core** tab on the ribbon.

## Add-in tools

| Ribbon panel | Tool | What it does |
| --- | --- | --- |
| Parameters | [Copy Parameter](VToolsV4/CopyParameter/README.en.md) | Copies values between parameters. |
| Selection | [Property Selection](VToolsV4/PropertySelection/README.en.md) | Finds and selects elements by category and parameter value. |
| Grid | [Grid Get](VToolsV4/GridGet/README.en.md) | Locates elements relative to grid lines. |
| Wall | [Offset Wall](VToolsV4/OffsetWall/README.en.md) | Adjusts wall tops to intersecting structural floors or beams. |
| Wall | [Wall Finishing By Room](VToolsV4/WallFinishingByRoom/README.en.md) | Creates finish walls along room boundaries. |
| Beam | [Section for Beam](VToolsV4/BeamViewSection/README.en.md) | Creates beam sections in batches. |
| Formwork | [Calculate Formwork](VToolsV4/FormworkManager/README.en.md) | Calculates formwork area. |
| Formwork | [Modelling Formwork](VToolsV4/ModellingFormwork/README.en.md) | Models formwork from a linked structural model. |
| Tiles | [Create Tiles](VToolsV4/CreateTiles/README.en.md) | Lays out floor or wall tiles. |
| Excavation | [Excavation](VToolsV4/Excavation/README.en.md) | Models earthwork solids and calculates cut and fill volumes. |
| Changes | [Catch Changes](VToolsV4/CatchChanges/README.en.md) | Detects changes between two model states. |
| Export | [Export to Excel](VToolsV4/ExportToExcel/README.en.md) | Exports schedules or element data to Excel. |
| Mass | [Mass By Zone](VToolsV4/MassByZone/README.en.md) | Supports quantity takeoff by zone. |
| Shading | [Shaded On Plane](VToolsV4/ShadedOnPlane/README.en.md) | Calculates shadow area on a horizontal plane. |
| Settings | [Language](docs/LanguageSwitcher/README.en.md) | Switches localized interface labels between English and Vietnamese. |
| Tools (Debug) | [Tool 1](VToolsV4/Tool1/README.en.md) | Provides a sample command for developers. |

## Origins and milestones

VTools Core grew out of Revit tools I wrote to automate modeling and quantity takeoff. I started with a macro that adjusted wall tops under beams, then wrote a tool to calculate formwork area. [How the project started](https://leuyvo.com/tan-man-ve-doan-duong-cong-viec-da-qua/)

- **2017.** Le Uy Vo Revit Tools debuted with tools for adjusting walls under beams, calculating formwork area, and exporting schedules to Excel. [Le Uy Vo Revit Tools announcement](https://leuyvo.com/moi-su-dung-le-uy-vo-revit-tools/)
- **2018.** LUV Revit Tools v2 introduced a Vietnamese interface and installation through LUV Manager. [Version 2 announcement](https://leuyvo.com/moi-su-dung-luv-revit-tools-version-2/)
- **2021.** The toolkit was renamed VTools. Version 3.1 was announced on Beyond The Model with tools for calculating shadows, modeling formwork, and creating finish walls from rooms. [VTools v3.1 announcement](https://btm.leuyitc.com/thread/47/vtools-v31---free-tools-for-revit-luv-revit-tools-v31/)
- **2026.** VTools v4 was announced on July 12 with support for Revit 2022–2027. [VTools v4 announcement](https://leuyvo.com/moi-su-dung-vtools-v4-free-addins-for-revit-2022-2023-2024-2025-2026-2027/)

## Author

I'm **Lê Uy Võ**, the creator of VTools Core. I previously worked as a civil engineer and now focus on system design and software architecture. [Personal website](https://leuyvo.com/about/)

- Email [leuyvo@gmail.com](mailto:leuyvo@gmail.com)
- Website [https://leuyvo.com](https://leuyvo.com)

## Contributing

See the [contribution guide](CONTRIBUTING.en.md) to share feedback, request a feature, report a bug, or contribute code.

## Developer documentation

- [VTools Core architecture](VToolsV4/ARCHITECTURE.en.md)
- [Organizing modules and migrating features to VTools Core](VToolsV4/FEATURE_MIGRATION_PROMPT.en.md)
- [Shared infrastructure](VToolsV4/Core/README.en.md)
- [Revit API adapters](VToolsV4/Core/Adapters/README.en.md)
- [Displaying progress](VToolsV4/Core/Views/PROGRESS_USAGE.en.md)
- [Geometry processing with SolidManager](VToolsV4/Core/_Class/README.md)
- [SolidManager integration in Formwork Manager](VToolsV4/SOLIDMANAGER_INTEGRATION.en.md)

## License

VTools Core uses the **Apache License 2.0**. When packaging a release, keep `LICENSE`, `NOTICE`, and `THIRD-PARTY-NOTICES.txt` in the `VTools Core` folder alongside the DLLs. [License](LICENSE) · [Project notice](NOTICE) · [Third-party notices](THIRD-PARTY-NOTICES.txt)

### Attribution when reusing code

When distributing code or derivative works, retain the notices and a copy of the license in accordance with section 4 of the [Apache License 2.0](LICENSE).

If you integrate VTools Core code into other software, you can identify the feature and credit its source under **About → Third-Party Components** or in the help for that feature. [VTools Core project](https://github.com/leuyvo/vtools-core)

> The Export to Excel feature uses code from VTools Core by Lê Uy Võ (Apache-2.0).
