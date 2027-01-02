// Project: vtools-core
// Component: Shaded On Plane
// Purpose: Provides available projection levels and the default level ID.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System.Collections.Generic;

namespace VToolsV4.ShadedOnPlane.Models
{
    public sealed class ShadedOnPlaneStartupData
    {
        public IReadOnlyList<NamedElementOption> Levels { get; set; } = [];
        public long DefaultLevelId { get; set; }
        public string ViewName { get; init; } = string.Empty;
        public ShadedOnPlaneSunContext? SunContext { get; init; }
    }

    public sealed record ShadedOnPlaneSunContext(string ViewUniqueId, double Altitude, double Azimuth);
}
