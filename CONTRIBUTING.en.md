# Contributing to VTools Core

[Tiếng Việt](CONTRIBUTING.md)

## Share feedback, request a feature, or report a bug through GitHub Issues

1. Sign in to GitHub with an account that has access to the repository, then open [VTools Core Issues](https://github.com/leuyvo/vtools-core/issues).
2. Search for an issue on the same topic. If one exists, add your details in a comment there.
3. Otherwise, select **New issue**, enter a short title, write a description using the guidance below, and select **Submit new issue**.

- For **feedback or feature requests**, describe the relevant tool if there is one, the task you are doing in Revit, the difficulty you are facing, and the result you want.
- For **bug reports**, include the Revit and VTools Core versions, the tool name, the steps to reproduce, and the actual and expected results.
- If you need to attach a model, snapshot, or log, use sample data or remove personal information, project data, and confidential content before attaching it.

## Submitting changes

- In your pull request, describe the purpose of the change, the relevant Revit versions, and what you checked.
- For third-party code, icons, or assets, identify the source and license and retain the required copyright and license notices. When changing components included in a release, update the [third-party notices](THIRD-PARTY-NOTICES.txt) to reflect the versions actually packaged.
- By submitting a contribution for inclusion in the project, you confirm that you have the right to submit it and license it under section 5 of the [Apache License 2.0](LICENSE). If the contribution belongs to a company, client, or another party, confirm that you have the right to contribute it under this license before submitting it.

For questions about usage rights for project content, contact Lê Uy Võ through his [personal website](https://leuyvo.com/about/).

## Building the Windows installers

On Windows, use .NET SDK 10 or later and Inno Setup 7. Run the following command from the repository root. Replace the `ISCC.exe` path with the path on your machine. [Download Inno Setup](https://jrsoftware.org/inno-setup/downloads)

```powershell
.\installer\Build-Installers.ps1 -IsccPath 'C:\Program Files\Inno Setup 7\ISCC.exe'
```

The script creates six installers for Revit 2022–2027 and a `SHA256SUMS.txt` file in `artifacts\installers\<version>\`. When publishing to GitHub, attach these files under **Assets** for the corresponding release.
