// Project: vtools-core
// Component: Offset Wall
// Purpose: Defines wall selection, linked model lookup, and wall offset update operations.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System.Collections.Generic;
using System.Threading.Tasks;
using VToolsV4.Core._Class;
using VToolsV4.OffsetWall.Models;

namespace VToolsV4.OffsetWall.Ports
{
    public interface IOffsetWallGateway
    {
        bool HasActiveDocument();

        string GetRevitVersion();

        Task<ExecutorResult<IReadOnlyList<OffsetWallLinkItem>>> LoadLinkedModelsAsync();

        Task<ExecutorResult<IReadOnlyList<OffsetWallElementItem>>> PickWallsAsync(IReadOnlyCollection<long> existingWallIds);

        Task<ExecutorResult<IReadOnlyList<OffsetWallElementItem>>> GetSelectedWallsAsync(IReadOnlyCollection<long> existingWallIds);

        Task<ExecutorResult<OffsetWallRunResult>> RunOffsetAsync(
            IReadOnlyList<OffsetWallElementItem> walls,
            OffsetWallSettings settings,
            IReadOnlyCollection<long> selectedLinkInstanceIds);

        Task ShowElementsAsync(IReadOnlyCollection<long> elementIds);
    }
}
