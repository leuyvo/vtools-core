// Project: vtools-core
// Component: Property Selection
// Purpose: Represents a grouped parameter value and the IDs of its matching elements.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System.Collections.Generic;
using System.Linq;
using VToolsV4.Core.ViewModels;

namespace VToolsV4.PropertySelection.Models
{
    public sealed class PropertySelectionValue : ViewModelBase
    {
        private bool isSelected;
        private int? scopedElementCount;

        public PropertySelectionValue(
            string value,
            IReadOnlyList<long> elementIds,
            bool isEnabled = true
        )
        {
            Value = value;
            ElementIds = elementIds;
            IsEnabled = isEnabled;
        }

        public string Value { get; }
        public IReadOnlyList<long> ElementIds { get; }
        public bool IsEnabled { get; }
        public int ElementCount => scopedElementCount ?? ElementIds.Count;

        public void SetCategoryScope(ISet<long>? categoryIds)
        {
            scopedElementCount = categoryIds is null ? null : ElementIds.Count(categoryIds.Contains);
            OnPropertyChanged(nameof(ElementCount));
        }

        public bool IsSelected
        {
            get => isSelected;
            set => SetProperty(ref isSelected, value);
        }

        public override string ToString() => Value;
    }
}
