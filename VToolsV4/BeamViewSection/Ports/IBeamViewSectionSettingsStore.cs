// Project: vtools-core
// Component: Section for Beam
// Purpose: Defines how to load and save beam section profiles.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using VToolsV4.BeamViewSection.Models;

namespace VToolsV4.BeamViewSection.Ports
{
    public interface IBeamViewSectionSettingsStore
    {
        BeamViewSectionSettings Load();

        void Save(BeamViewSectionSettings settings);
    }
}
