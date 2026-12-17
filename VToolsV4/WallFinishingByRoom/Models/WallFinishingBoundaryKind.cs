// Project: vtools-core
// Component: Wall Finishing By Room
// Purpose: Classifies room boundaries as structural, architectural, separator, or undefined.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

namespace VToolsV4.WallFinishingByRoom.Models
{
    public enum WallFinishingBoundaryKind
    {
        Undefined = -1,
        Structural = 10,
        Architectural = 20,
        Separator = 30
    }
}
