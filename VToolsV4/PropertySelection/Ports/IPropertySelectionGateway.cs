// Project: vtools-core
// Component: Property Selection
// Purpose: Defines selection scope, parameter value lookup, and application of matching element selections.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System.Collections.Generic;
using System.Threading.Tasks;
using VToolsV4.Core._Class;
using VToolsV4.PropertySelection.Models;

namespace VToolsV4.PropertySelection.Ports
{
    public interface IPropertySelectionGateway
    {
        bool HasActiveDocument();

        Task<ExecutorResult<PropertySelectionSnapshot>> LoadSnapshotAsync();

        Task<ExecutorResult<IReadOnlyList<PropertySelectionValue>>> LoadValuesAsync(string parameterKey);

        Task<ExecutorResult<int>> ApplySelectionAsync(IReadOnlyCollection<long> elementIds);

        Task<ExecutorResult<int>> ShowElementsAsync(IReadOnlyCollection<long> elementIds);
    }
}
