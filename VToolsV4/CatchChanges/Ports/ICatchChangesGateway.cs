// Project: vtools-core
// Component: Catch Changes
// Purpose: Defines Revit operations for snapshot capture, comparison, and navigation to model changes.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using VToolsV4.CatchChanges.Models;
using VToolsV4.Core._Class;

namespace VToolsV4.CatchChanges.Ports
{
    public interface ICatchChangesGateway
    {
        bool HasActiveDocument();
        string GetRevitVersion();
        string GetDefaultSnapshotName();

        Task<ExecutorResult<SnapshotCaptureResult>> CaptureSnapshotAsync(
            string snapshotName,
            IProgress<string>? progress = null
        );

        Task<ExecutorResult<SnapshotComparisonResult>> CompareSnapshotAsync(
            SnapshotFile baseline,
            bool createColoredView,
            IProgress<string>? progress = null
        );

        Task ShowElementsAsync(IReadOnlyCollection<long> elementIds);
        Task ZoomToBoxAsync(Point3d minPoint, Point3d maxPoint);
    }
}
