// Project: vtools-core
// Component: Revit API compatibility
// Purpose: Provides the version-specific API adapter for Revit 2027.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

namespace VToolsV4.Core.Adapters
{
    /// <summary>
    /// Adapter implementation for Revit 2027 API.
    /// Inherits common functionality from base class.
    /// Override methods here if Revit 2027 has specific API differences.
    /// </summary>
    public class RevitApiAdapter2027 : RevitApiAdapterBase
    {
        public override string RevitVersion => "2027";
    }
}
