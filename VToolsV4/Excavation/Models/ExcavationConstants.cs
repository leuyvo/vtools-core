// Project: vtools-core
// Component: Excavation
// Purpose: Defines excavation geometry tolerances, volume limits, and Revit parameter identifiers.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System;

namespace VToolsV4.Excavation.Models
{
    public static class ExcavationConstants
    {
        public const string ToolName = "Excavation";
        public const string DisplayName = "Excavation";
        public const string WindowTitle = "Excavation / Backfill Volume";
        public const string DirectShapeApplicationId = "LUVR_v3_Excavation";
        public const string SharedParameterGroupName = "LUV_Excavation";
        public const string VolumeParameterName = "LUV.ExFiVolume";
        public const string VolumeParameterDescription = "Excavation/Backfill Volume.";
        public const double SolidTolerance = 1e-9;
        public const double MinimumVolume = 1e-3;
        public const double MinimumZoneThicknessMillimeters = 100.0;
        public static readonly Guid VolumeParameterGuid = Guid.Parse("1a5a8f1f-a316-4fd7-9a01-4ebd6c777650");
    }
}
