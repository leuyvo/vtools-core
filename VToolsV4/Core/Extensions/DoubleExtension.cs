// Project: vtools-core
// Component: Numeric utilities
// Purpose: Compares floating-point values within a tolerance.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System;

namespace VToolsV4.Core.Extensions
{
    public static class DoubleExtension
    {
        public static bool IsAlmostEqualTo(this double value, double other, double tolerance = 1E-9)
        {
            return Math.Abs(value - other) <= tolerance;
        }
    }
}
