// Project: vtools-core
// Component: Revit shared parameters
// Purpose: Represents a shared parameter definition used when binding parameters in Revit.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System;

namespace VToolsV4.Core._Class
{
    public sealed class CustomParameter
    {
        public Guid Guid { get; set; } = Guid.NewGuid();
        public required string Name { get; set; }
        /// <summary>
        /// Gets the data type identifier for the object.<br/>
        /// ForgeTypeId
        /// </summary>
        public required string DataTypeForgeTypeIdText { get; set; }
        public required long[] CategorySetIds { get; set; }
        /// <summary>
        /// Gets the name of the group associated with this instance.<br/>
        /// ForgeTypeId
        /// </summary>
        public required string GroupForgeTypeIdText { get; set; }
        public bool UserModifiable { get; set; } = true;
        public bool Visible { get; set; } = true;
        public string Description { get; set; } = string.Empty;
    }
}
