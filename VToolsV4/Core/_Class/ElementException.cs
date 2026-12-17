// Project: vtools-core
// Component: Revit element utilities
// Purpose: Defines an exception type for element-related failures.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System;

namespace VToolsV4.Core._Class
{
    public sealed class ElementException(string message) : Exception(message)
    {
    }
}
