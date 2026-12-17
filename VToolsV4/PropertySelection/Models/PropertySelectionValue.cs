// Project: vtools-core
// Component: Property Selection
// Purpose: Represents a grouped parameter value and the IDs of its matching elements.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System.Collections.Generic;
using VToolsV4.Core.ViewModels;

namespace VToolsV4.PropertySelection.Models
{
    public sealed class PropertySelectionValue : ViewModelBase
    {
        private bool isSelected;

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
        public int ElementCount => ElementIds.Count;

        public bool IsSelected
        {
            get => isSelected;
            set => SetProperty(ref isSelected, value);
        }

        public static PropertySelectionValue Placeholder()
        {
            return new PropertySelectionValue("---", [], false);
        }
    }
}
