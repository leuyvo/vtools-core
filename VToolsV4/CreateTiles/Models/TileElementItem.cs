// Project: vtools-core
// Component: Create Tiles
// Purpose: Tracks a positioning tile, its host metadata, and the generated tile IDs.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System.Collections.Generic;
using VToolsV4.Core.ViewModels;

namespace VToolsV4.CreateTiles.Models
{
    public sealed class TileElementItem : ViewModelBase
    {
        private bool _isApplied = true;

        public long ElementId { get; init; }
        public long TypeId { get; init; }
        public string UniqueId { get; init; } = string.Empty;
        public string Name { get; init; } = string.Empty;
        public string Category { get; init; } = string.Empty;
        public string Host { get; init; } = string.Empty;
        public string Room { get; init; } = string.Empty;

        public bool IsApplied
        {
            get => _isApplied;
            set => SetProperty(ref _isApplied, value);
        }

        public IReadOnlyList<long> CreatedTileIds { get; set; } = [];
    }
}
