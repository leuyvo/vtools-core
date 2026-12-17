// Project: vtools-core
// Component: Excavation
// Purpose: Stores which volume types to create and their display colors.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

namespace VToolsV4.Excavation.Models
{
    public sealed class ExcavationSettings
    {
        public bool CreateExcavationVolume { get; set; } = true;
        public bool CreateBackfillVolume { get; set; }
        public string ExcavationColor { get; set; } = "#FF0000FF";
        public string BackfillColor { get; set; } = "#FFFF0000";

        public ExcavationSettings Clone()
        {
            return new ExcavationSettings
            {
                CreateExcavationVolume = CreateExcavationVolume,
                CreateBackfillVolume = CreateBackfillVolume,
                ExcavationColor = ExcavationColor,
                BackfillColor = BackfillColor
            };
        }
    }
}
