// Project: vtools-core
// Component: Catch Changes
// Purpose: Defines snapshot file naming, loading, and saving operations.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System.Threading.Tasks;
using VToolsV4.CatchChanges.Models;

namespace VToolsV4.CatchChanges.Ports
{
    public interface ICatchChangesSnapshotStore
    {
        string BuildDefaultSnapshotPath(string revitVersion, string snapshotName);
        Task SaveAsync(SnapshotFile snapshot, string filePath);
        Task<SnapshotFile> LoadAsync(string filePath);
    }
}
