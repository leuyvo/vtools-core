// Project: vtools-core
// Component: Create Tiles
// Purpose: Tracks a room or floor, its assigned tile type, and positioning tile placement status.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using VToolsV4.Core.ViewModels;

namespace VToolsV4.CreateTiles.Models
{
    public sealed class RoomFloorItem : ViewModelBase
    {
        private bool _placeTile = true;
        private bool _addToProcess;
        private bool _placed;
        private long _createdTileId;
        private string _message = string.Empty;

        public long ElementId { get; init; }
        public string UniqueId { get; init; } = string.Empty;
        public string Name { get; init; } = string.Empty;
        public string Category { get; init; } = string.Empty;
        public long TileTypeId { get; init; }
        public string TileTypeName { get; init; } = string.Empty;
        public long? ExistingStarterTileId { get; init; }
        public long? StarterTileId => CreatedTileId > 0 ? CreatedTileId : ExistingStarterTileId;

        public bool PlaceTile
        {
            get => _placeTile;
            set => SetProperty(ref _placeTile, value);
        }

        public bool AddToProcess
        {
            get => _addToProcess;
            set => SetProperty(ref _addToProcess, value);
        }

        public bool Placed
        {
            get => _placed;
            set => SetProperty(ref _placed, value);
        }

        public long CreatedTileId
        {
            get => _createdTileId;
            set
            {
                if (SetProperty(ref _createdTileId, value))
                {
                    OnPropertyChanged(nameof(StarterTileId));
                }
            }
        }

        public string Message
        {
            get => _message;
            set => SetProperty(ref _message, value);
        }
    }
}
