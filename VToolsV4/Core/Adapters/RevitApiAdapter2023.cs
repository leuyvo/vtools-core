// Project: vtools-core
// Component: Revit API compatibility
// Purpose: Provides the version-specific API adapter for Revit 2023.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

namespace VToolsV4.Core.Adapters
{
    /// <summary>
    /// Adapter implementation for Revit 2023 API.
    /// Inherits common functionality from base class.
    /// </summary>
    public class RevitApiAdapter2023 : RevitApiAdapterBase
    {
        public override string RevitVersion => "2023";
    }
}
