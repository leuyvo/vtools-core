// Project: vtools-core
// Component: Create Tiles
// Purpose: Defines how to load and save tile placement preferences.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using VToolsV4.CreateTiles.Models;

namespace VToolsV4.CreateTiles.Ports
{
    public interface ICreateTilesSettingsStore
    {
        TileSettings Load();
        void Save(TileSettings settings);
    }
}
