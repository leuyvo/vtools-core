// Project: vtools-core
// Component: Modelling Formwork
// Purpose: Tracks a selectable source parameter for transfer to generated formwork.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System;
using VToolsV4.Core.ViewModels;

namespace VToolsV4.ModellingFormwork.Models
{
    public sealed class ModellingFormworkParameterItem : ViewModelBase
    {
        private bool _isSelected;

        public long Id { get; init; }
        public Guid Guid { get; init; } = Guid.Empty;
        public required string Name { get; init; }

        public bool IsSelected
        {
            get => _isSelected;
            set => SetProperty(ref _isSelected, value);
        }
    }
}
