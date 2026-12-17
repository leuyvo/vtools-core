// Project: vtools-core
// Component: Export to Excel
// Purpose: Tracks a Revit schedule and whether it is selected for export.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace VToolsV4.ExportToExcel.Models
{
    public sealed class ScheduleExportItem(long scheduleId, string name) : INotifyPropertyChanged
    {
        private bool isSelected;

        public event PropertyChangedEventHandler? PropertyChanged;

        public long ScheduleId { get; } = scheduleId;
        public string Name { get; } = name;

        public bool IsSelected
        {
            get => isSelected;
            set => SetProperty(ref isSelected, value);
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
