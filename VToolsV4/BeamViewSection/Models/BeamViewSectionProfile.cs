// Project: vtools-core
// Component: Section for Beam
// Purpose: Defines section view, naming, crop, template, and dimension options for a saved profile.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using VToolsV4.Core.ViewModels;

namespace VToolsV4.BeamViewSection.Models
{
    public sealed class BeamViewSectionProfile : ViewModelBase
    {
        private string _profileName = "Default";
        private bool _createVerticalSection = true;
        private string _verticalViewSectionName = string.Empty;
        private bool _applyVerticalTemplate;
        private string _verticalViewTemplateName = string.Empty;
        private string _verticalViewNamePattern = "BVS_{Mark}_V";
        private double _verticalTopOffsetMm = 200;
        private double _verticalLeftOffsetMm = 200;
        private double _verticalRightOffsetMm = 200;
        private double _verticalBottomOffsetMm = 200;
        private double _verticalFarClipOffsetMm = 200;
        private bool _createVerticalDimension;
        private string _verticalDimensionTypeName = string.Empty;

        private bool _createHorizontalSection;
        private string _horizontalViewSectionName = string.Empty;
        private bool _applyHorizontalTemplate;
        private string _horizontalViewTemplateName = string.Empty;
        private string _horizontalViewNamePattern = "BVS_{Mark}_H";
        private double _horizontalTopOffsetMm = 200;
        private double _horizontalLeftOffsetMm = 200;
        private double _horizontalRightOffsetMm = 200;
        private double _horizontalBottomOffsetMm = 200;
        private double _horizontalFarClipOffsetMm = 200;
        private bool _createHorizontalDimension;
        private string _horizontalDimensionTypeName = string.Empty;

        public string ProfileName
        {
            get => _profileName;
            set => SetProperty(ref _profileName, value);
        }

        public bool CreateVerticalSection
        {
            get => _createVerticalSection;
            set => SetProperty(ref _createVerticalSection, value);
        }

        public string VerticalViewSectionName
        {
            get => _verticalViewSectionName;
            set => SetProperty(ref _verticalViewSectionName, value);
        }

        public bool ApplyVerticalTemplate
        {
            get => _applyVerticalTemplate;
            set => SetProperty(ref _applyVerticalTemplate, value);
        }

        public string VerticalViewTemplateName
        {
            get => _verticalViewTemplateName;
            set => SetProperty(ref _verticalViewTemplateName, value);
        }

        public string VerticalViewNamePattern
        {
            get => _verticalViewNamePattern;
            set => SetProperty(ref _verticalViewNamePattern, value);
        }

        public double VerticalTopOffsetMm
        {
            get => _verticalTopOffsetMm;
            set => SetProperty(ref _verticalTopOffsetMm, value);
        }

        public double VerticalLeftOffsetMm
        {
            get => _verticalLeftOffsetMm;
            set => SetProperty(ref _verticalLeftOffsetMm, value);
        }

        public double VerticalRightOffsetMm
        {
            get => _verticalRightOffsetMm;
            set => SetProperty(ref _verticalRightOffsetMm, value);
        }

        public double VerticalBottomOffsetMm
        {
            get => _verticalBottomOffsetMm;
            set => SetProperty(ref _verticalBottomOffsetMm, value);
        }

        public double VerticalFarClipOffsetMm
        {
            get => _verticalFarClipOffsetMm;
            set => SetProperty(ref _verticalFarClipOffsetMm, value);
        }

        public bool CreateVerticalDimension
        {
            get => _createVerticalDimension;
            set => SetProperty(ref _createVerticalDimension, value);
        }

        public string VerticalDimensionTypeName
        {
            get => _verticalDimensionTypeName;
            set => SetProperty(ref _verticalDimensionTypeName, value);
        }

        public bool CreateHorizontalSection
        {
            get => _createHorizontalSection;
            set => SetProperty(ref _createHorizontalSection, value);
        }

        public string HorizontalViewSectionName
        {
            get => _horizontalViewSectionName;
            set => SetProperty(ref _horizontalViewSectionName, value);
        }

        public bool ApplyHorizontalTemplate
        {
            get => _applyHorizontalTemplate;
            set => SetProperty(ref _applyHorizontalTemplate, value);
        }

        public string HorizontalViewTemplateName
        {
            get => _horizontalViewTemplateName;
            set => SetProperty(ref _horizontalViewTemplateName, value);
        }

        public string HorizontalViewNamePattern
        {
            get => _horizontalViewNamePattern;
            set => SetProperty(ref _horizontalViewNamePattern, value);
        }

        public double HorizontalTopOffsetMm
        {
            get => _horizontalTopOffsetMm;
            set => SetProperty(ref _horizontalTopOffsetMm, value);
        }

        public double HorizontalLeftOffsetMm
        {
            get => _horizontalLeftOffsetMm;
            set => SetProperty(ref _horizontalLeftOffsetMm, value);
        }

        public double HorizontalRightOffsetMm
        {
            get => _horizontalRightOffsetMm;
            set => SetProperty(ref _horizontalRightOffsetMm, value);
        }

        public double HorizontalBottomOffsetMm
        {
            get => _horizontalBottomOffsetMm;
            set => SetProperty(ref _horizontalBottomOffsetMm, value);
        }

        public double HorizontalFarClipOffsetMm
        {
            get => _horizontalFarClipOffsetMm;
            set => SetProperty(ref _horizontalFarClipOffsetMm, value);
        }

        public bool CreateHorizontalDimension
        {
            get => _createHorizontalDimension;
            set => SetProperty(ref _createHorizontalDimension, value);
        }

        public string HorizontalDimensionTypeName
        {
            get => _horizontalDimensionTypeName;
            set => SetProperty(ref _horizontalDimensionTypeName, value);
        }

        public BeamViewSectionProfile Clone()
        {
            return new BeamViewSectionProfile
            {
                ProfileName = ProfileName,
                CreateVerticalSection = CreateVerticalSection,
                VerticalViewSectionName = VerticalViewSectionName,
                ApplyVerticalTemplate = ApplyVerticalTemplate,
                VerticalViewTemplateName = VerticalViewTemplateName,
                VerticalViewNamePattern = VerticalViewNamePattern,
                VerticalTopOffsetMm = VerticalTopOffsetMm,
                VerticalLeftOffsetMm = VerticalLeftOffsetMm,
                VerticalRightOffsetMm = VerticalRightOffsetMm,
                VerticalBottomOffsetMm = VerticalBottomOffsetMm,
                VerticalFarClipOffsetMm = VerticalFarClipOffsetMm,
                CreateVerticalDimension = CreateVerticalDimension,
                VerticalDimensionTypeName = VerticalDimensionTypeName,
                CreateHorizontalSection = CreateHorizontalSection,
                HorizontalViewSectionName = HorizontalViewSectionName,
                ApplyHorizontalTemplate = ApplyHorizontalTemplate,
                HorizontalViewTemplateName = HorizontalViewTemplateName,
                HorizontalViewNamePattern = HorizontalViewNamePattern,
                HorizontalTopOffsetMm = HorizontalTopOffsetMm,
                HorizontalLeftOffsetMm = HorizontalLeftOffsetMm,
                HorizontalRightOffsetMm = HorizontalRightOffsetMm,
                HorizontalBottomOffsetMm = HorizontalBottomOffsetMm,
                HorizontalFarClipOffsetMm = HorizontalFarClipOffsetMm,
                CreateHorizontalDimension = CreateHorizontalDimension,
                HorizontalDimensionTypeName = HorizontalDimensionTypeName
            };
        }
    }
}
