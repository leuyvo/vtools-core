// Project: vtools-core
// Component: Create Tiles
// Purpose: Defines tile family lookup, host selection, and tile placement and generation operations.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System.Collections.Generic;
using System.Threading.Tasks;
using VToolsV4.Core._Class;
using VToolsV4.CreateTiles.Models;

namespace VToolsV4.CreateTiles.Ports
{
    public interface ICreateTilesGateway
    {
        bool HasActiveDocument();
        string GetRevitVersion();

        Task<ExecutorResult<IReadOnlyList<TileElementItem>>> PickPositioningTilesAsync(IReadOnlyCollection<long> excludedIds);
        Task<ExecutorResult<IReadOnlyList<TileElementItem>>> GetSelectedPositioningTilesAsync(IReadOnlyCollection<long> excludedIds);
        Task<ExecutorResult<IReadOnlyList<TileElementItem>>> GetPositioningTilesByTypeAsync(IReadOnlyCollection<long> typeIds, IReadOnlyCollection<long> excludedIds);
        Task<ExecutorResult<TileFamilyCatalog>> GetTileFamilyCatalogAsync();
        Task<ExecutorResult<IReadOnlyList<RoomFloorItem>>> PickRoomFloorElementsAsync(long tileTypeId, IReadOnlyCollection<long> excludedIds);
        Task<ExecutorResult<PlaceOriginTilesResult>> PlaceOriginTilesAsync(IReadOnlyList<RoomFloorItem> items);
        Task<ExecutorResult<CreateTilesResult>> CreateTilesAsync(IReadOnlyList<TileElementItem> items, TileSettings settings);
        Task<ExecutorResult<string>> LoadSampleTileAsync();
        Task ShowElementsAsync(IReadOnlyCollection<long> elementIds);
    }
}
