[CmdletBinding()]
param(
    [Parameter(Mandatory)]
    [string] $IsccPath
)

$ErrorActionPreference = 'Stop'

$compiler = (Get-Item -LiteralPath $IsccPath).FullName
$project = Join-Path $PSScriptRoot '..\VToolsV4\VToolsV4.csproj'
$installer = Join-Path $PSScriptRoot 'VToolsCore.iss'
$version = dotnet msbuild $project -nologo -getProperty:Version
if ($LASTEXITCODE -ne 0 -or $version -notmatch '^\d+\.\d+\.\d+([.-][0-9A-Za-z.-]+)?$') {
    throw 'Could not read a valid installer version from the project.'
}

$tempRoot = [IO.Path]::GetFullPath([IO.Path]::GetTempPath())
$staging = New-Item -ItemType Directory -Path (Join-Path $tempRoot "VToolsCore-$([Guid]::NewGuid())")
try {
    $packages = New-Item -ItemType Directory -Path (Join-Path $staging.FullName 'packages')
    foreach ($year in 2022..2027) {
        $payload = Join-Path $staging.FullName $year
        $addinFiles = Join-Path $payload 'VTools Core'
        Write-Host "Building VTools Core $version for Revit $year"
        # Use the project's pinned NuGet API for this year instead of a locally installed Revit update.
        dotnet build $project -c "Release$year" --no-incremental --nologo -o $addinFiles "-p:RevitApiPath$year="
        if ($LASTEXITCODE -ne 0) {
            throw "The Revit $year build failed."
        }

        $manifest = [xml](Get-Content -LiteralPath (Join-Path $payload "VToolsCore_$year.addin") -Raw)
        if ($manifest.RevitAddIns.AddIn.Assembly -ne 'VTools Core\VToolsCore.dll') {
            throw "The Revit $year manifest does not point to the packaged add-in."
        }

        $requiredFiles = @('VToolsCore.dll', 'vi\VToolsCore.resources.dll', 'LICENSE', 'NOTICE', 'THIRD-PARTY-NOTICES.txt')
        foreach ($file in $requiredFiles) {
            if (-not (Test-Path -LiteralPath (Join-Path $addinFiles $file) -PathType Leaf)) {
                throw "The Revit $year build is missing $file."
            }
        }
        $autodeskAssemblies = Get-ChildItem -LiteralPath $addinFiles -Recurse -File |
            Where-Object { $_.Name -match '^(RevitAPI.*|AdWindows|UIFramework)\.dll$' }
        if ($autodeskAssemblies) {
            throw "The Revit $year build contains Autodesk API binaries."
        }

        & $compiler /Qp "/DRevitYear=$year" "/DAppVersion=$version" "/DPayloadDir=$payload" "/O$($packages.FullName)" $installer
        if ($LASTEXITCODE -ne 0) {
            throw "Installer compilation for Revit $year failed."
        }
    }

    $checksums = foreach ($year in 2022..2027) {
        $name = "VToolsCore-$version-Revit$year-Setup.exe"
        $hash = Get-FileHash -LiteralPath (Join-Path $packages.FullName $name) -Algorithm SHA256
        "$($hash.Hash.ToLowerInvariant())  $name"
    }
    Set-Content -LiteralPath (Join-Path $packages.FullName 'SHA256SUMS.txt') -Value $checksums -Encoding ASCII

    $output = New-Item -ItemType Directory -Force -Path (Join-Path $PSScriptRoot "..\artifacts\installers\$version")
    Get-ChildItem -LiteralPath $packages.FullName -File | Copy-Item -Destination $output.FullName -Force
    Write-Host "Installers are ready in $($output.FullName)"
}
finally {
    if ([IO.Path]::GetDirectoryName($staging.FullName) -eq $tempRoot.TrimEnd('\') -and $staging.Name -like 'VToolsCore-*') {
        Remove-Item -LiteralPath $staging.FullName -Recurse
    }
}
