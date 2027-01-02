// Project: vtools-core
// Component: Export to Excel
// Purpose: Tracks a parameter's metadata, selection state, and export column order.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace VToolsV4.ExportToExcel.Models
{
    public sealed class ParameterExportItem(
        long parameterId,
        Guid guid,
        string name,
        string storageType
    ) : INotifyPropertyChanged
    {
        private bool isSelected;
        private int order = -1;
        private string columnLetter = string.Empty;

        public event PropertyChangedEventHandler? PropertyChanged;

        public long ParameterId { get; } = parameterId;
        public Guid Guid { get; } = guid;
        public string Name { get; } = name;
        public string StorageType { get; } = storageType;
        public string SampleValue { get; internal set; } = string.Empty;

        public string ColumnLetter
        {
            get => columnLetter;
            internal set => SetProperty(ref columnLetter, value);
        }
        public string Key => Guid != Guid.Empty
            ? $"guid:{Guid:D}"
            : $"id:{ParameterId}:{Name}";

        public bool IsSelected
        {
            get => isSelected;
            set => SetProperty(ref isSelected, value);
        }

        public int Order
        {
            get => order;
            set => SetProperty(ref order, value);
        }

        private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));

        private bool SetProperty<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
        {
            if (Equals(field, value))
            {
                return false;
            }

            field = value;
            OnPropertyChanged(propertyName);
            return true;
        }
    }
}
