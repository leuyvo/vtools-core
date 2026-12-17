// Project: vtools-core
// Component: Property Selection
// Purpose: Tracks a selectable parameter and its lazily loaded value groups.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System.Collections.Generic;
using System.Collections.ObjectModel;
using VToolsV4.Core.ViewModels;

namespace VToolsV4.PropertySelection.Models
{
    public sealed class PropertySelectionParameter : ViewModelBase
    {
        private bool isValuesLoaded;
        private bool isLoadingValues;

        public PropertySelectionParameter(
            string key,
            long id,
            string name,
            string storageType,
            bool isCategory = false
        )
        {
            Key = key;
            Id = id;
            Name = name;
            StorageType = storageType;
            IsCategory = isCategory;
            Values.Add(PropertySelectionValue.Placeholder());
        }

        public string Key { get; }
        public long Id { get; }
        public string Name { get; }
        public string StorageType { get; }
        public bool IsCategory { get; }
        public ObservableCollection<PropertySelectionValue> Values { get; } = [];

        public bool IsValuesLoaded
        {
            get => isValuesLoaded;
            private set
            {
                if (SetProperty(ref isValuesLoaded, value))
                {
                    OnPropertyChanged(nameof(LoadedValueCountText));
                }
            }
        }

        public bool IsLoadingValues
        {
            get => isLoadingValues;
            set => SetProperty(ref isLoadingValues, value);
        }

        public string LoadedValueCountText => IsValuesLoaded
            ? $" [{Values.Count}]"
            : string.Empty;

        public void ReplaceValues(IReadOnlyList<PropertySelectionValue> values)
        {
            Values.Clear();
            foreach (PropertySelectionValue value in values)
            {
                Values.Add(value);
            }

            IsValuesLoaded = true;
            IsLoadingValues = false;
            OnPropertyChanged(nameof(LoadedValueCountText));
        }
    }
}
