#!/bin/bash
# Build script for VTools Core - multi-version support from a single project.

set -e

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
cd "$SCRIPT_DIR"

VERSIONS=(2022 2023 2024 2025 2026 2027)

echo "========================================"
echo "Building VTools Core for Revit versions: ${VERSIONS[*]}"
echo "========================================"
echo ""

for VERSION in "${VERSIONS[@]}"; do
    echo "Building for Revit ${VERSION}..."
    dotnet build VToolsV4.csproj --configuration Release --no-incremental -p:RevitVersion="${VERSION}"

    echo "Revit ${VERSION} build completed successfully."
    echo "Output: bin/${VERSION}/Release/"
    echo "  - VToolsCore_${VERSION}.addin"
    echo "  - VTools Core/ (DLL and dependencies)"
    echo ""
done

echo "========================================"
echo "Build completed for all versions."
echo "========================================"
echo ""
echo "Installation:"
for VERSION in "${VERSIONS[@]}"; do
    echo "  Revit ${VERSION}: copy bin/${VERSION}/Release/* to \"%APPDATA%/Autodesk/Revit/Addins/${VERSION}/\""
done
