// Project: vtools-core
// Component: Revit element utilities
// Purpose: Converts between Revit element identifiers and numeric IDs across API versions.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System;

namespace Autodesk.Revit.DB
{
    public static class RevitElementId
    {
        public static long ToLong(this ElementId elementId)
        {
            if (elementId is null)
                throw new ArgumentNullException(nameof(elementId));

#if REVIT_LEGACY_ELEMENTID
            return elementId.IntegerValue;
#else
            return elementId.Value;
#endif
        }

        public static ElementId Create(long value)
        {
#if REVIT_LEGACY_ELEMENTID
            if (value < int.MinValue || value > int.MaxValue)
                throw new ArgumentOutOfRangeException(nameof(value), value, "Legacy Revit ElementId must fit in Int32.");

            return new ElementId((int)value);
#else
            return new ElementId(value);
#endif
        }

        public static ElementId Create(int value)
        {
            return Create((long)value);
        }

        public static ElementId Create(BuiltInCategory category)
        {
            return new ElementId(category);
        }
    }
}
