// Project: vtools-core
// Component: Copy Parameter
// Purpose: Summarizes copied values and counts missing, read-only, and failed parameter operations.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com
using static VToolsV4.Core.LocalizationManager;

namespace VToolsV4.CopyParameter.Models
{
    public sealed class CopyParameterRunResult
    {
        public int TotalElements { get; init; }
        public int TotalParameterPairs { get; init; }
        public int ProcessedElements { get; init; }
        public int CopiedParameters { get; init; }
        public int MissingSourceParameters { get; init; }
        public int MissingDestinationParameters { get; init; }
        public int ReadOnlyDestinationParameters { get; init; }
        public int FailedCopies { get; init; }
        public bool WasCanceled { get; init; }

        public string Summary
        {
            get
            {
                string prefix = WasCanceled ? Translate("Common_CanceledPrefix") : string.Empty;
                return Translate("CopyParameter_Summary", prefix, CopiedParameters, ProcessedElements, TotalElements);
            }
        }
    }
}
