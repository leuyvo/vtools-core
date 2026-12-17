// Project: vtools-core
// Component: Wall Finishing By Room
// Purpose: Defines room selection, finish wall option lookup, and wall generation operations.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System.Collections.Generic;
using System.Threading.Tasks;
using VToolsV4.Core._Class;
using VToolsV4.WallFinishingByRoom.Models;

namespace VToolsV4.WallFinishingByRoom.Ports
{
    public interface IWallFinishingByRoomGateway
    {
        bool HasActiveDocument();

        string GetRevitVersion();

        Task<ExecutorResult<WallFinishingStartupData>> LoadStartupDataAsync();

        Task<ExecutorResult<IReadOnlyList<WallFinishingRoomItem>>> PickRoomsAsync(IReadOnlyCollection<long> existingRoomIds);

        Task<ExecutorResult<IReadOnlyList<WallFinishingRoomItem>>> GetSelectedRoomsAsync(IReadOnlyCollection<long> existingRoomIds);

        Task<ExecutorResult<WallFinishingRunResult>> RunAsync(
            IReadOnlyList<WallFinishingRoomItem> rooms,
            WallFinishingSettings settings);

        Task ShowElementsAsync(IReadOnlyCollection<long> elementIds);
    }
}
