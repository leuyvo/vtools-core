// Project: vtools-core
// Component: Revit selection
// Purpose: Stores a picked element ID and its stable reference representation.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

namespace VToolsV4.Core._Class
{
    public record PickedElement(long ElementId, string StableRepresentation);
}
