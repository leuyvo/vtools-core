// Project: vtools-core
// Component: Copy Parameter
// Purpose: Defines element selection and parameter value copying operations.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System.Collections.Generic;
using System.Threading.Tasks;
using VToolsV4.Core._Class;
using VToolsV4.CopyParameter.Models;

namespace VToolsV4.CopyParameter.Ports
{
    public interface ICopyParameterGateway
    {
        bool HasActiveDocument();

        string GetRevitVersion();

        Task<ExecutorResult<CopyParameterSelectionResult>> GetCurrentSelectedElementsAsync(
            IReadOnlyCollection<string> existingUniqueIds,
            IReadOnlyCollection<long> knownCategoryIds
        );

        Task<ExecutorResult<CopyParameterSelectionResult>> PickElementsAsync(
            IReadOnlyCollection<string> existingUniqueIds,
            IReadOnlyCollection<long> knownCategoryIds,
            IReadOnlyCollection<long> currentElementIds
        );

        Task<ExecutorResult<IReadOnlyDictionary<CopyParameterPair, int>>> CheckWritableTargetsAsync(
            IReadOnlyList<string> elementUniqueIds,
            IReadOnlyList<CopyParameterPair> parameterPairs
        );

        Task<ExecutorResult<CopyParameterRunResult>> CopyParametersAsync(
            IReadOnlyList<string> elementUniqueIds,
            IReadOnlyList<CopyParameterPair> parameterPairs
        );
    }
}
