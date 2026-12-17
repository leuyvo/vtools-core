// Project: vtools-core
// Component: Section for Beam
// Purpose: Stores saved section profiles and the last selected profile.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System.Collections.Generic;

namespace VToolsV4.BeamViewSection.Models
{
    public sealed class BeamViewSectionSettings
    {
        public string LastSelectedProfileName { get; set; } = string.Empty;
        public List<BeamViewSectionProfile> Profiles { get; set; } = [];
    }
}
