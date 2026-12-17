// Project: vtools-core
// Component: Offset Wall
// Purpose: Stores structural lookup, calculation mode, profile editing, and wall offset options.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

namespace VToolsV4.OffsetWall.Models
{
    public sealed class OffsetWallSettings
    {
        public const int CurrentSettingsVersion = 3;

        public int SettingsVersion { get; set; } = CurrentSettingsVersion;
        public bool IntersectionDeepChecking { get; set; }
        public bool EditWallProfile { get; set; }
        public bool AutoDisjoinWallJoins { get; set; }
        public bool SkipModifiedTopOffsetWalls { get; set; }
        public bool StructureInThisModel { get; set; } = true;
        public bool StructureInLinkedModels { get; set; }
        public OffsetWallCalculationMode CalculationMode { get; set; } = OffsetWallCalculationMode.Smart;
        public OffsetWallApplyMode ApplyMode { get; set; } = OffsetWallApplyMode.SetExact;
        public double BaseOffsetMillimeters { get; set; }
        public double TopOffsetAdditionMillimeters { get; set; }

        public OffsetWallSettings Clone()
        {
            return new OffsetWallSettings
            {
                SettingsVersion = SettingsVersion,
                IntersectionDeepChecking = IntersectionDeepChecking,
                EditWallProfile = EditWallProfile,
                AutoDisjoinWallJoins = AutoDisjoinWallJoins,
                SkipModifiedTopOffsetWalls = SkipModifiedTopOffsetWalls,
                StructureInThisModel = StructureInThisModel,
                StructureInLinkedModels = StructureInLinkedModels,
                CalculationMode = CalculationMode,
                ApplyMode = ApplyMode,
                BaseOffsetMillimeters = BaseOffsetMillimeters,
                TopOffsetAdditionMillimeters = TopOffsetAdditionMillimeters
            };
        }
    }
}
