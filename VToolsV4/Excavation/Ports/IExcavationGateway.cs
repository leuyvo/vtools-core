// Project: vtools-core
// Component: Excavation
// Purpose: Defines terrain and zone selection and excavation volume creation operations.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System.Collections.Generic;
using System.Threading.Tasks;
using VToolsV4.Core._Class;
using VToolsV4.Excavation.Models;

namespace VToolsV4.Excavation.Ports
{
    public interface IExcavationGateway
    {
        bool HasActiveDocument();
        string GetRevitVersion();
        double ConvertCubicFeetToCubicMeters(double cubicFeetVolume);

        Task<ExecutorResult<IReadOnlyList<ExcavationElementItem>>> PickToposAsync(IReadOnlyCollection<long> excludedIds);
        Task<ExecutorResult<IReadOnlyList<ExcavationElementItem>>> PickZonesAsync(IReadOnlyCollection<long> excludedIds);
        Task<ExecutorResult<IReadOnlyList<ExcavationElementItem>>> GetSelectedToposAsync(IReadOnlyCollection<long> excludedIds);
        Task<ExecutorResult<IReadOnlyList<ExcavationElementItem>>> GetSelectedZonesAsync(IReadOnlyCollection<long> excludedIds);
        Task<ExecutorResult<ExcavationResult>> CreateVolumesAsync(
            IReadOnlyList<ExcavationElementItem> topos,
            IReadOnlyList<ExcavationElementItem> zones,
            ExcavationSettings settings);
        Task ShowElementsAsync(IReadOnlyCollection<long> elementIds);
    }
}
