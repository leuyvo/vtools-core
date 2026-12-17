// Project: vtools-core
// Component: Modelling Formwork
// Purpose: Stores formwork thickness, face exclusions, separation, and parameter copy options.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

namespace VToolsV4.ModellingFormwork.Models
{
    public sealed class ModellingFormworkOptions
    {
        public double FormworkThicknessMillimeters { get; init; } = 20;
        public bool CopyAllParameters { get; init; }
        public bool IgnoreBeamBottomFormwork { get; init; }
        public bool IgnoreSlabBottomFormwork { get; init; }
        public bool SeparateColumnFormwork { get; init; }
        public double DistanceFromBottomOfBeamToSeparatePlaneMillimeters { get; init; } = 100;
        public bool SeparateSidesAndBottom { get; init; }

        public double FormworkThicknessFeet => MillimetersToFeet(FormworkThicknessMillimeters <= 0 ? 20 : FormworkThicknessMillimeters);

        public double DistanceFromBottomOfBeamToSeparatePlaneFeet =>
            MillimetersToFeet(DistanceFromBottomOfBeamToSeparatePlaneMillimeters <= 0
                ? 100
                : DistanceFromBottomOfBeamToSeparatePlaneMillimeters);

        private static double MillimetersToFeet(double value)
        {
            return value / 304.8;
        }
    }
}
