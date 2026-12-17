// Project: vtools-core
// Component: Excavation
// Purpose: Defines how to load and save excavation and backfill preferences.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using VToolsV4.Excavation.Models;

namespace VToolsV4.Excavation.Ports
{
    public interface IExcavationSettingsStore
    {
        ExcavationSettings Load();
        void Save(ExcavationSettings settings);
    }
}
