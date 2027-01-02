// Project: vtools-core
// Component: Shaded On Plane
// Purpose: Defines projection level lookup, element selection, and shade generation operations.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System.Collections.Generic;
using System.Threading.Tasks;
using VToolsV4.Core._Class;
using VToolsV4.ShadedOnPlane.Models;

namespace VToolsV4.ShadedOnPlane.Ports
{
    public interface IShadedOnPlaneGateway
    {
        bool HasActiveDocument();

        string GetRevitVersion();

        Task<ExecutorResult<ShadedOnPlaneStartupData>> LoadStartupDataAsync();

        Task<ExecutorResult<IReadOnlyList<ShadedOnPlaneElementItem>>> PickElementsAsync();

        Task<ExecutorResult<IReadOnlyList<ShadedOnPlaneElementItem>>> PickLinkedElementsAsync();

        Task<ExecutorResult<IReadOnlyList<ShadedOnPlaneElementItem>>> GetSelectedElementsAsync();

        Task<ExecutorResult<ShadedOnPlaneRunResult>> GenerateAsync(
            IReadOnlyList<ShadedOnPlaneElementItem> modelElements,
            IReadOnlyList<ShadedOnPlaneElementItem> linkedElements,
            long levelId,
            ShadedOnPlaneSunContext sunContext);

        Task ShowElementsAsync(IReadOnlyCollection<long> elementIds);
    }
}
