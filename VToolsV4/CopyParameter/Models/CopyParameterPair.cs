// Project: vtools-core
// Component: Copy Parameter
// Purpose: Holds the source and destination parameters and tracks whether the pair is applied.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace VToolsV4.CopyParameter.Models
{
    public sealed class CopyParameterPair(
        CopyParameterDescriptor sourceParameter,
        CopyParameterDescriptor destinationParameter
    ) : INotifyPropertyChanged
    {
        private bool isApplied = true;
        private (int Writable, int Total)? targetCheck;

        public event PropertyChangedEventHandler? PropertyChanged;

        public CopyParameterDescriptor SourceParameter { get; } = sourceParameter;
        public CopyParameterDescriptor DestinationParameter { get; } = destinationParameter;
        public string Type => IsSameStorageType
            ? SourceParameter.DisplayStorageType
            : $"{SourceParameter.DisplayStorageType} → {DestinationParameter.DisplayStorageType}";
        public bool IsSameStorageType => SourceParameter.StorageType == DestinationParameter.StorageType;

        internal (int Writable, int Total)? TargetCheck
        {
            get => targetCheck;
            set
            {
                if (SetProperty(ref targetCheck, value))
                {
                    OnPropertyChanged(nameof(WritableTargets));
                    OnPropertyChanged(nameof(HasTargetCheck));
                    OnPropertyChanged(nameof(ElementCountDisplay));
                }
            }
        }

        public bool HasTargetCheck => TargetCheck.HasValue;
        public string? WritableTargets => TargetCheck is { } check ? $"{check.Writable}/{check.Total}" : null;
        public string? ElementCountDisplay => TargetCheck is { } check && check.Writable == check.Total
            ? check.Total.ToString()
            : WritableTargets;

        public bool IsApplied
        {
            get => isApplied;
            set => SetProperty(ref isApplied, value);
        }

        private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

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
