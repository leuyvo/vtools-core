// Project: vtools-core
// Component: Section for Beam
// Purpose: Summarizes processed beams, created views, and report entries.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System.Collections.Generic;

namespace VToolsV4.BeamViewSection.Models
{
    public sealed class BeamViewSectionRunResult
    {
        public int TotalBeams { get; set; }
        public int ProcessedBeams { get; set; }
        public int CreatedViews { get; set; }
        public List<BeamViewSectionReportItem> Reports { get; set; } = [];
    }
}
