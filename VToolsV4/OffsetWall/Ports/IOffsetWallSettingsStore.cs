// Project: vtools-core
// Component: Offset Wall
// Purpose: Defines how to load and save wall offset preferences.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using VToolsV4.OffsetWall.Models;

namespace VToolsV4.OffsetWall.Ports
{
    public interface IOffsetWallSettingsStore
    {
        OffsetWallSettings Load();
        void Save(OffsetWallSettings settings);
    }
}
