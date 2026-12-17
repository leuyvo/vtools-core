// Project: vtools-core
// Component: Copy Parameter
// Purpose: Returns selected elements, available parameters, and their categories.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System.Collections.Generic;

namespace VToolsV4.CopyParameter.Models
{
    public sealed class CopyParameterSelectionResult
    {
        public IReadOnlyList<CopyParameterElementItem> Elements { get; init; } = [];
        public IReadOnlyList<CopyParameterDescriptor> Parameters { get; init; } = [];
        public IReadOnlyList<long> CategoryIds { get; init; } = [];
    }
}
