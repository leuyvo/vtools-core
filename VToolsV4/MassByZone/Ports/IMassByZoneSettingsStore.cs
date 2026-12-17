// Project: vtools-core
// Component: Mass By Zone
// Purpose: Defines how to load and save zone division preferences.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using VToolsV4.MassByZone.Models;

namespace VToolsV4.MassByZone.Ports
{
    public interface IMassByZoneSettingsStore
    {
        MassByZoneSettings Load();
        void Save(MassByZoneSettings settings);
    }
}
