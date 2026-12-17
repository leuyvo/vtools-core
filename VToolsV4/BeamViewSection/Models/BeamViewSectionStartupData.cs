// Project: vtools-core
// Component: Section for Beam
// Purpose: Provides available view types, templates, dimension types, and beam parameters.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System.Collections.Generic;

namespace VToolsV4.BeamViewSection.Models
{
    public sealed class BeamViewSectionStartupData
    {
        public IReadOnlyList<NamedElementOption> ViewFamilyTypes { get; init; } = [];
        public IReadOnlyList<NamedElementOption> ViewTemplates { get; init; } = [];
        public IReadOnlyList<NamedElementOption> DimensionTypes { get; init; } = [];
        public IReadOnlyList<string> BeamParameterNames { get; init; } = [];
    }
}
