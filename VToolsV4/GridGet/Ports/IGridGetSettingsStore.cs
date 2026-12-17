// Project: vtools-core
// Component: Grid Get
// Purpose: Defines how to load and save grid location preferences.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using VToolsV4.GridGet.Models;

namespace VToolsV4.GridGet.Ports
{
    public interface IGridGetSettingsStore
    {
        GridGetSettings Load();
        void Save(GridGetSettings settings);
    }
}
