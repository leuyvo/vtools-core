// Project: vtools-core
// Component: Formwork Manager
// Purpose: Defines model selection, formwork analysis, and shared parameter operations.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System.Collections.Generic;
using System.Threading.Tasks;
using VToolsV4.Core._Class;
using VToolsV4.FormworkManager.Models;

namespace VToolsV4.FormworkManager.Application.Ports
{
    /// <summary>
    /// Transitional application port for FormworkManager.
    /// Split this into smaller ports as use cases move out of the ViewModel.
    /// </summary>
    public interface IFormworkGateway
    {
        bool HasActiveDocument();

        string GetRevitVersion();

        double ConvertSquareFeetToSquareMeters(double feetArea);

        double ConvertCubicFeetToCubicMeters(double cubicFeetVolume);

        Task<IReadOnlyList<long>> GetSelectedElementIdsAsync();

        Task<ExecutorResult<IReadOnlyList<FormworkItem>>> AnalyzeItemMetadata(IReadOnlyList<long> elementIds);

        Task<ExecutorResult<FormworkAnalysisBatchResult>> AnalyzeSelection(
            List<FormworkItem>? floors = null,
            List<FormworkItem>? beams = null,
            List<FormworkItem>? columns = null,
            List<FormworkItem>? walls = null,
            List<FormworkItem>? foundations = null,
            long materialId = 0,
            long nameBuiltinParameterId = 0,
            string nameSharedParameterGuid = ""
        );

        Task<ExecutorResult<int>> ApplyParametersAsync(List<FormworkItem> items);

        Task<ExecutorResult<IReadOnlyList<ParameterInfo>>> GetAvailableParametersAsync(string uniqueIdElementProxy);

        Task<ExecutorResult<IReadOnlyDictionary<string, string>>> GetElementNamesFromParameterAsync(
            IReadOnlyList<string> uniqueIds,
            long parameterId,
            string sharedParameterGuid,
            string parameterName
        );

        Task<ExecutorResult<IReadOnlyList<MaterialInfo>>> GetAvailableMaterialsAsync();

        Task HighlightElementAsync(long elementId);
    }
}
