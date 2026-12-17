// Project: vtools-core
// Component: Wall Finishing By Room
// Purpose: Defines how to load and save room finish wall preferences.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using VToolsV4.WallFinishingByRoom.Models;

namespace VToolsV4.WallFinishingByRoom.Ports
{
    public interface IWallFinishingSettingsStore
    {
        WallFinishingSettings Load();

        void Save(WallFinishingSettings settings);
    }
}
