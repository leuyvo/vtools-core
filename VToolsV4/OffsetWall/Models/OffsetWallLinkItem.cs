// Project: vtools-core
// Component: Offset Wall
// Purpose: Identifies a linked model and tracks whether it is selected for structural lookup.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using VToolsV4.Core.ViewModels;

namespace VToolsV4.OffsetWall.Models
{
    public sealed class OffsetWallLinkItem : ViewModelBase
    {
        private bool _isSelected;

        public OffsetWallLinkItem(long linkInstanceId, string name, bool isSelected = false)
        {
            LinkInstanceId = linkInstanceId;
            Name = name;
            _isSelected = isSelected;
        }

        public long LinkInstanceId { get; }
        public string Name { get; }

        public bool IsSelected
        {
            get => _isSelected;
            set => SetProperty(ref _isSelected, value);
        }
    }
}
