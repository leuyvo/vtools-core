// Project: vtools-core
// Component: Excavation
// Purpose: Summarizes processed terrain and zones, created solids, calculated volumes, and report entries.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System.Collections.Generic;

namespace VToolsV4.Excavation.Models
{
    public sealed class ExcavationResult
    {
        public int ProcessedTopos { get; set; }
        public int ProcessedZones { get; set; }
        public int ProcessedParts { get; set; }
        public int MissingParts { get; set; }
        public int CreatedVolumes { get; set; }
        public double ExcavationVolumeInternal { get; set; }
        public double BackfillVolumeInternal { get; set; }
        public List<ExcavationReportItem> Reports { get; } = [];
    }
}
