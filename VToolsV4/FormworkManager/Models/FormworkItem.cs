// Project: vtools-core
// Component: Formwork Manager
// Purpose: Tracks a structural element and its calculated formwork metrics.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace VToolsV4.FormworkManager.Models
{
    /// <summary>
    /// Represents a formwork entry built from a Revit element.
    /// </summary>
    public sealed class FormworkItem(
        string uniqueId,
        long elementId,
        string elementName,
        long categoryId,
        string categoryName
    ) : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;

        public string UniqueId { get; } = uniqueId;
        public long ElementId { get; } = elementId;
        public long CategoryId { get; } = categoryId;
        public string Category { get; } = categoryName;
        public string OriginalName { get; } = elementName;

        private string _name = elementName;
        public string Name
        {
            get => _name;
            private set => SetProperty(ref _name, value);
        }

        private FormworkItemUpdate? formworkItemUpdate;
        public FormworkItemUpdate? FormworkItemUpdate
        {
            get => formworkItemUpdate;
            set
            {
                if (SetProperty(ref formworkItemUpdate, value))
                {
                    OnPropertyChanged(nameof(OriginalFormworkAreaDisplay));
                    OnPropertyChanged(nameof(IntersectionAreaDisplay));
                    OnPropertyChanged(nameof(FormworkAreaDisplay));
                }
            }
        }

        public void SetNameFromParameterValue(string? parameterValue)
        {
            Name = parameterValue is null || string.IsNullOrWhiteSpace(parameterValue)
                ? OriginalName
                : parameterValue.Trim();
        }

        public void ResetName()
        {
            Name = OriginalName;
        }


        private double IntersectionAreaSquareMeters_;
        public double IntersectionAreaSquareMeters
        {
            get => IntersectionAreaSquareMeters_;
            set
            {
                if (SetProperty(ref IntersectionAreaSquareMeters_, value))
                {
                    OnPropertyChanged(nameof(IntersectionAreaDisplay));
                }
            }
        }
        public double? IntersectionAreaDisplay => FormworkItemUpdate is null ? null : IntersectionAreaSquareMeters;

        private double OriginalFormworkAreaSquareMeters_ = 0;
        public double OriginalFormworkAreaSquareMeters
        {
            get => OriginalFormworkAreaSquareMeters_;
            set
            {
                if (SetProperty(ref OriginalFormworkAreaSquareMeters_, value))
                {
                    OnPropertyChanged(nameof(OriginalFormworkAreaDisplay));
                }
            }
        }
        public double? OriginalFormworkAreaDisplay => FormworkItemUpdate is null ? null : OriginalFormworkAreaSquareMeters;

        private double FormworkAreaSquareMeters_ = 0;
        public double FormworkAreaSquareMeters
        {
            get => FormworkAreaSquareMeters_;
            set
            {
                if (SetProperty(ref FormworkAreaSquareMeters_, value))
                {
                    OnPropertyChanged(nameof(FormworkAreaDisplay)); 
                    OnPropertyChanged(nameof(VolumeFormworkAreaRatioDisplay));
                }
            }
        }
        public double? FormworkAreaDisplay => FormworkItemUpdate is null ? null : FormworkAreaSquareMeters;

        private double VolumeCubicMeters_ = 0;
        public double VolumeCubicMeters
        {
            get => VolumeCubicMeters_;
            set
            {
                if (SetProperty(ref VolumeCubicMeters_, value))
                {
                    OnPropertyChanged(nameof(VolumeDisplay));
                    OnPropertyChanged(nameof(VolumeFormworkAreaRatioDisplay));
                }
            }
        }


        public string VolumeDisplay => VolumeCubicMeters > 0
            ? $"{VolumeCubicMeters:F3} m³"
            : "N/A";

        public string VolumeFormworkAreaRatioDisplay
        {
            get
            {
                if (FormworkAreaSquareMeters_ <= 0)
                {
                    return "N/A";
                }

                return $"{VolumeCubicMeters_/FormworkAreaSquareMeters_:F3}";
            }
        }

        public List<string> ErrorMessages { get; } = [];
        public bool HasErrors => ErrorMessages.Count > 0;
        public int ErrorCount => ErrorMessages.Count;

        public static IEqualityComparer<FormworkItem> UniqueIdComparer { get; } = new UniqueIdEqualityComparer();

        private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));

        private bool SetProperty<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
        {
            if (Equals(field, value)) return false;
            field = value;
            OnPropertyChanged(propertyName);
            return true;
        }

        private sealed class UniqueIdEqualityComparer : IEqualityComparer<FormworkItem>
        {
            public bool Equals(FormworkItem? x, FormworkItem? y)
                => string.Equals(x?.UniqueId, y?.UniqueId, StringComparison.Ordinal);

            public int GetHashCode(FormworkItem obj)
                => StringComparer.Ordinal.GetHashCode(obj.UniqueId ?? string.Empty);
        }
    }
}
