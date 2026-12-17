// Project: vtools-core
// Component: Wall Finishing By Room
// Purpose: Tracks a room's identity, boundary counts, and finish wall processing status.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com
using static VToolsV4.Core.LocalizationManager;

namespace VToolsV4.WallFinishingByRoom.Models
{
    public sealed class WallFinishingRoomItem
    {
        public WallFinishingRoomItem(
            long elementId,
            string uniqueId,
            string name,
            string number,
            string levelName,
            double areaSquareMeters,
            int validWallCount,
            int totalWallCount,
            int issueCount,
            string statusMessage,
            int createdWallCount = 0,
            bool isProcessed = false)
        {
            ElementId = elementId;
            UniqueId = uniqueId;
            Name = name;
            Number = number;
            LevelName = levelName;
            AreaSquareMeters = areaSquareMeters;
            ValidWallCount = validWallCount;
            TotalWallCount = totalWallCount;
            IssueCount = issueCount;
            StatusMessage = statusMessage;
            CreatedWallCount = createdWallCount;
            IsProcessed = isProcessed;
        }

        public long ElementId { get; }
        public string UniqueId { get; }
        public string Name { get; }
        public string Number { get; }
        public string LevelName { get; }
        public double AreaSquareMeters { get; }
        public int ValidWallCount { get; }
        public int TotalWallCount { get; }
        public int IssueCount { get; }
        public int CreatedWallCount { get; }
        public bool IsProcessed { get; }
        public string StatusMessage { get; }
        public bool HasIssue => IssueCount > 0 || ValidWallCount == 0 || (IsProcessed && CreatedWallCount < ValidWallCount);
        public string WallCountDisplay => IsProcessed
            ? $"{CreatedWallCount} ({ValidWallCount}/{TotalWallCount})"
            : $"{ValidWallCount}/{TotalWallCount}";
        public string StatusDisplay => HasIssue ? Translate("WallFinishing_RoomIssue") : IsProcessed ? Translate("Common_Completed") : Translate("WallFinishing_RoomReady");
    }
}
