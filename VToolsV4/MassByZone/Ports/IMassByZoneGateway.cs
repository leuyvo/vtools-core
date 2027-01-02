// Project: vtools-core
// Component: Mass By Zone
// Purpose: Defines zone, link, and parameter selection and linked geometry division operations.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System.Collections.Generic;
using System.Threading.Tasks;
using VToolsV4.Core._Class;
using VToolsV4.MassByZone.Models;

namespace VToolsV4.MassByZone.Ports
{
    /// <summary>
    /// Application port for Mass By Zone operations.
    /// All Revit API calls are behind this interface.
    /// </summary>
    public interface IMassByZoneGateway
    {
        bool HasActiveDocument();
        string GetRevitVersion();

        /// <summary>Get all Revit link instances in the active document.</summary>
        Task<ExecutorResult<IReadOnlyList<RevitLinkInfo>>> GetRevitLinkInfosAsync();

        /// <summary>Get all model categories in the active document.</summary>
        Task<ExecutorResult<IReadOnlyList<CategoryInfo>>> GetCategoryInfosAsync();

        /// <summary>Let user pick mass elements (OST_Mass) from the host model.</summary>
        Task<ExecutorResult<IReadOnlyList<ZoneInfo>>> PickMassZonesAsync();

        /// <summary>Let user pick elements from a Revit link instance.</summary>
        Task<ExecutorResult<IReadOnlyList<PickedLinkedElement>>> PickLinkedElementsAsync(long linkInstanceId);

        /// <summary>Get available parameters from a mass element for copying.</summary>
        Task<ExecutorResult<IReadOnlyList<MassByZoneParameterInfo>>> GetMassParametersAsync(long massElementId);

        /// <summary>Get available parameters from elements in linked files for copying.</summary>
        Task<ExecutorResult<IReadOnlyList<MassByZoneParameterInfo>>> GetElementParametersAsync(
            IReadOnlyList<long> linkInstanceIds,
            IReadOnlyList<LinkedElementKey> pickedLinkedElements);

        /// <summary>
        /// Execute the divide-by-zone operation.
        /// Returns a DivisionResult with progress and report entries.
        /// </summary>
        Task<ExecutorResult<DivisionResult>> ExecuteDivisionAsync(
            IReadOnlyList<ZoneInfo> zones,
            IReadOnlyList<RevitLinkInfo> selectedLinks,
            IReadOnlyList<CategoryInfo> selectedCategories,
            IReadOnlyList<MassByZoneParameterInfo> zoneParametersToCopy,
            IReadOnlyList<MassByZoneParameterInfo> elementParametersToCopy,
            IReadOnlyList<LinkedElementKey> pickedLinkedElements,
            MassByZoneSettings settings,
            System.IProgress<int>? progress = null,
            System.Threading.CancellationToken cancellationToken = default);
    }
}
