// Project: vtools-core
// Component: Section for Beam
// Purpose: Defines beam selection, view option lookup, and section creation operations.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System.Collections.Generic;
using System.Threading.Tasks;
using VToolsV4.BeamViewSection.Models;
using VToolsV4.Core._Class;

namespace VToolsV4.BeamViewSection.Ports
{
    public interface IBeamViewSectionGateway
    {
        bool HasActiveDocument();

        string GetRevitVersion();

        Task<ExecutorResult<BeamViewSectionStartupData>> GetStartupDataAsync();

        Task<ExecutorResult<IReadOnlyList<BeamElementItem>>> GetSelectedBeamsAsync();

        Task<ExecutorResult<IReadOnlyList<BeamElementItem>>> PickBeamsAsync(
            IReadOnlyList<long> currentSelectionIds
        );

        Task<ExecutorResult<IReadOnlyList<BeamSectionNamePreview>>> PreviewSectionNamesAsync(
            IReadOnlyList<BeamElementItem> beams,
            BeamViewSectionProfile profile);

        Task<ExecutorResult<BeamViewSectionRunResult>> CreateSectionsAsync(
            IReadOnlyList<BeamElementItem> beams,
            BeamViewSectionProfile profile
        );

        Task ShowElementsAsync(IReadOnlyList<long> elementIds);
    }
}
