// Project: vtools-core
// Component: Modelling Formwork
// Purpose: Defines linked element selection, parameter lookup, and formwork generation operations.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System.Collections.Generic;
using System.Threading.Tasks;
using VToolsV4.Core._Class;
using VToolsV4.ModellingFormwork.Models;

namespace VToolsV4.ModellingFormwork.Ports
{
    public interface IModellingFormworkGateway
    {
        bool HasActiveDocument();

        string GetRevitVersion();

        Task<ExecutorResult<IReadOnlyList<ModellingFormworkElementItem>>> PickLinkedElementsAsync(
            IReadOnlyCollection<string> excludedKeys);

        Task<ExecutorResult<IReadOnlyList<ModellingFormworkParameterItem>>> LoadParametersAsync(
            IReadOnlyList<ModellingFormworkElementItem> elements);

        Task<ExecutorResult<ModellingFormworkRunResult>> GenerateAsync(
            IReadOnlyList<ModellingFormworkElementItem> elements,
            IReadOnlyList<ModellingFormworkParameterItem> parameters,
            ModellingFormworkOptions options);

        Task ShowReportItemAsync(ModellingFormworkReportItem reportItem);
    }
}
