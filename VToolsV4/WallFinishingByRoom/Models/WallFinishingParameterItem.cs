// Project: vtools-core
// Component: Wall Finishing By Room
// Purpose: Describes a room or finish wall parameter and its storage and unit metadata.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

namespace VToolsV4.WallFinishingByRoom.Models
{
    public sealed class WallFinishingParameterItem
    {
        public WallFinishingParameterItem(long id, string name, string storageType, string unitTypeId, bool isReadOnly)
        {
            Id = id;
            Name = name;
            StorageType = storageType;
            UnitTypeId = unitTypeId;
            IsReadOnly = isReadOnly;
        }

        public long Id { get; }
        public string Name { get; }
        public string StorageType { get; }
        public string UnitTypeId { get; }
        public bool IsReadOnly { get; }

        public bool IsCompatibleWith(WallFinishingParameterItem? other)
        {
            if (other is null || IsReadOnly)
            {
                return false;
            }

            if (StorageType != other.StorageType)
            {
                return false;
            }

            return StorageType != "Double" || UnitTypeId == other.UnitTypeId;
        }
    }
}
