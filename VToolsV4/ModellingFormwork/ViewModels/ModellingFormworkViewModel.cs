// Project: vtools-core
// Component: Modelling Formwork
// Purpose: Coordinates linked element selection, generation options, and formwork reports in the tool window.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using VToolsV4.Core._Class;
using VToolsV4.Core.ViewModels;
using VToolsV4.Core.Views;
using VToolsV4.ModellingFormwork.Models;
using VToolsV4.ModellingFormwork.Ports;
using static VToolsV4.Core.LocalizationManager;

namespace VToolsV4.ModellingFormwork.ViewModels
{
    public sealed class ModellingFormworkViewModel : ViewModelBase
    {
        private readonly IModellingFormworkGateway _gateway;
        private bool _isBusy;
        private string _statusMessage = Translate("Common_Ready");
        private ModellingFormworkReportItem? _selectedReport;
        private double _totalAreaSquareMeters;
        private int _createdFormwork;
        private int _processedElements;
        private double _formworkThicknessMillimeters = 20;
        private bool _copyAllParameters;
        private bool _ignoreBeamBottomFormwork;
        private bool _ignoreSlabBottomFormwork;
        private bool _separateColumnFormwork;
        private double _distanceFromBottomOfBeamToSeparatePlaneMillimeters = 100;
        private bool _separateSidesAndBottom;

        public ModellingFormworkViewModel(IModellingFormworkGateway gateway)
        {
            _gateway = gateway ?? throw new ArgumentNullException(nameof(gateway));

            Elements = [];
            Parameters = [];
            Reports = [];

            PickElementsCommand = new RelayCommand(async parameter => await RevitSelectionWindow.RunAsync(parameter, PickElementsAsync), _ => CanUseRevit());
            ClearElementsCommand = new RelayCommand(_ => ClearElements(), _ => !_isBusy && Elements.Count > 0);
            RunCommand = new RelayCommand(async _ => await RunAsync(), _ => !_isBusy && Elements.Count > 0 && _gateway.HasActiveDocument());
            ShowReportElementCommand = new RelayCommand(async _ => await ShowSelectedReportAsync(), _ => !_isBusy && SelectedReport is not null);
            ExportReportCommand = new RelayCommand(_ => ExportReport(), _ => Reports.Count > 0);
            CloseCommand = new RelayCommand(OnClose);
        }

        public ObservableCollection<ModellingFormworkElementItem> Elements { get; }
        public ObservableCollection<ModellingFormworkParameterItem> Parameters { get; }
        public ObservableCollection<ModellingFormworkReportItem> Reports { get; }

        public ICommand PickElementsCommand { get; }
        public ICommand ClearElementsCommand { get; }
        public ICommand RunCommand { get; }
        public ICommand ShowReportElementCommand { get; }
        public ICommand ExportReportCommand { get; }
        public ICommand CloseCommand { get; }

        public int ElementCount => Elements.Count;
        public int ParameterCount => Parameters.Count;
        public int ReportCount => Reports.Count;

        private ModellingFormworkElementItem? _selectedSource;
        public ModellingFormworkElementItem? SelectedSource
        {
            get => _selectedSource;
            set => SetProperty(ref _selectedSource, value);
        }

        public int CreatedFormwork
        {
            get => _createdFormwork;
            private set => SetProperty(ref _createdFormwork, value);
        }

        public int ProcessedElements
        {
            get => _processedElements;
            private set => SetProperty(ref _processedElements, value);
        }

        public double TotalAreaSquareMeters
        {
            get => _totalAreaSquareMeters;
            private set => SetProperty(ref _totalAreaSquareMeters, value);
        }

        public double FormworkThicknessMillimeters
        {
            get => _formworkThicknessMillimeters;
            set => SetProperty(ref _formworkThicknessMillimeters, value);
        }

        public bool CopyAllParameters
        {
            get => _copyAllParameters;
            set
            {
                if (SetProperty(ref _copyAllParameters, value))
                {
                    foreach (ModellingFormworkParameterItem parameter in Parameters)
                    {
                        parameter.IsSelected = value;
                    }
                }
            }
        }

        public bool IgnoreBeamBottomFormwork
        {
            get => _ignoreBeamBottomFormwork;
            set => SetProperty(ref _ignoreBeamBottomFormwork, value);
        }

        public bool IgnoreSlabBottomFormwork
        {
            get => _ignoreSlabBottomFormwork;
            set => SetProperty(ref _ignoreSlabBottomFormwork, value);
        }

        public bool SeparateColumnFormwork
        {
            get => _separateColumnFormwork;
            set => SetProperty(ref _separateColumnFormwork, value);
        }

        public double DistanceFromBottomOfBeamToSeparatePlaneMillimeters
        {
            get => _distanceFromBottomOfBeamToSeparatePlaneMillimeters;
            set => SetProperty(ref _distanceFromBottomOfBeamToSeparatePlaneMillimeters, value);
        }

        public bool SeparateSidesAndBottom
        {
            get => _separateSidesAndBottom;
            set
            {
                if (!SetProperty(ref _separateSidesAndBottom, value))
                {
                    return;
                }

                if (value)
                {
                    IgnoreBeamBottomFormwork = false;
                    IgnoreSlabBottomFormwork = false;
                }

                OnPropertyChanged(nameof(CanIgnoreBottomFaces));
            }
        }

        public bool CanIgnoreBottomFaces => !SeparateSidesAndBottom;

        public string StatusMessage
        {
            get => _statusMessage;
            private set => SetProperty(ref _statusMessage, value);
        }

        public bool IsBusy
        {
            get => _isBusy;
            private set
            {
                if (SetProperty(ref _isBusy, value))
                {
                    CommandManager.InvalidateRequerySuggested();
                }
            }
        }

        public ModellingFormworkReportItem? SelectedReport
        {
            get => _selectedReport;
            set
            {
                if (SetProperty(ref _selectedReport, value))
                {
                    CommandManager.InvalidateRequerySuggested();
                }
            }
        }

        private bool CanUseRevit()
        {
            return !_isBusy && _gateway.HasActiveDocument();
        }

        private async Task PickElementsAsync()
        {
            try
            {
                IsBusy = true;
                StatusMessage = Translate("ModellingFormwork_Picking");

                HashSet<string> existingKeys = new(
                    Elements.Select(x => x.Key),
                    StringComparer.Ordinal);

                ExecutorResult<IReadOnlyList<ModellingFormworkElementItem>> result =
                    await _gateway.PickLinkedElementsAsync(existingKeys);

                if (!result.IsSuccess)
                {
                    StatusMessage = result.ErrorMessage ?? result.Exception?.Message ?? Translate("ModellingFormwork_PickFailed");
                    return;
                }

                foreach (ModellingFormworkElementItem item in result.Result)
                {
                    Elements.Add(item);
                }

                SelectedSource ??= Elements.FirstOrDefault();

                OnPropertyChanged(nameof(ElementCount));
                await ReloadParametersAsync();
                StatusMessage = Elements.Count == 0
                    ? Translate("ModellingFormwork_NoSupportedSelection")
                    : Translate("ModellingFormwork_Selected", Elements.Count);
            }
            catch (Exception ex)
            {
                StatusMessage = ex.Message;
            }
            finally
            {
                IsBusy = false;
                CommandManager.InvalidateRequerySuggested();
            }
        }

        private async Task ReloadParametersAsync()
        {
            Parameters.Clear();
            if (Elements.Count == 0)
            {
                OnPropertyChanged(nameof(ParameterCount));
                return;
            }

            ExecutorResult<IReadOnlyList<ModellingFormworkParameterItem>> result =
                await _gateway.LoadParametersAsync(Elements.ToList());

            if (!result.IsSuccess)
            {
                StatusMessage = result.ErrorMessage ?? result.Exception?.Message ?? Translate("ModellingFormwork_SourceLoadFailed");
                OnPropertyChanged(nameof(ParameterCount));
                return;
            }

            foreach (ModellingFormworkParameterItem parameter in result.Result)
            {
                if (CopyAllParameters)
                {
                    parameter.IsSelected = true;
                }

                Parameters.Add(parameter);
            }

            OnPropertyChanged(nameof(ParameterCount));
        }

        private async Task RunAsync()
        {
            try
            {
                IsBusy = true;
                StatusMessage = Translate("ModellingFormwork_Creating");
                Reports.Clear();
                SelectedReport = null;

                List<ModellingFormworkElementItem> sourceElements = Elements.ToList();
                ExecutorResult<ModellingFormworkRunResult> result =
                    await _gateway.GenerateAsync(sourceElements, Parameters.ToList(), CreateOptions());

                if (!result.IsSuccess)
                {
                    StatusMessage = result.ErrorMessage ?? result.Exception?.Message ?? Translate("ModellingFormwork_RunFailed");
                    return;
                }

                ModellingFormworkRunResult runResult = result.Result;
                CreatedFormwork = runResult.CreatedFormwork;
                ProcessedElements = runResult.ProcessedElements;
                TotalAreaSquareMeters = runResult.TotalAreaSquareMeters;

                var sourceByLink = sourceElements.ToLookup(element => element.LinkInstanceId);
                foreach (ModellingFormworkReportItem report in runResult.Reports)
                {
                    report.SourceDocument = sourceByLink[report.LinkInstanceId].FirstOrDefault()?.SourceDocument ?? string.Empty;
                    Reports.Add(report);
                }

                SelectedReport = Reports.FirstOrDefault();
                OnPropertyChanged(nameof(ReportCount));
                StatusMessage = runResult.StatusMessage;
            }
            catch (Exception ex)
            {
                StatusMessage = ex.Message;
            }
            finally
            {
                IsBusy = false;
                CommandManager.InvalidateRequerySuggested();
            }
        }

        private async Task ShowSelectedReportAsync()
        {
            if (SelectedReport is null)
            {
                return;
            }

            try
            {
                await _gateway.ShowReportItemAsync(SelectedReport);
                StatusMessage = Translate("ModellingFormwork_ShowingElement", SelectedReport.DisplayElementId);
            }
            catch (Exception ex)
            {
                StatusMessage = ex.Message;
            }
        }

        private void ClearElements()
        {
            Elements.Clear();
            Parameters.Clear();
            Reports.Clear();
            SelectedReport = null;
            CreatedFormwork = 0;
            ProcessedElements = 0;
            TotalAreaSquareMeters = 0;
            StatusMessage = Translate("Common_Cleared");
            OnPropertyChanged(nameof(ElementCount));
            OnPropertyChanged(nameof(ParameterCount));
            OnPropertyChanged(nameof(ReportCount));
            CommandManager.InvalidateRequerySuggested();
        }

        private void ExportReport()
        {
            if (Reports.Count == 0)
            {
                return;
            }

            SaveFileDialog dialog = new()
            {
                Filter = Translate("FileFilter_Csv"),
                FileName = $"LUV_MOF_Report_{DateTime.Now:yyyyMMdd-HHmmss}.csv",
                RestoreDirectory = true
            };

            if (dialog.ShowDialog() != true)
            {
                return;
            }

            List<string> lines =
            [
                "ElementId,Code,ReportType,ReportLevel,Category,Message"
            ];

            foreach (ModellingFormworkReportItem report in Reports)
            {
                lines.Add(string.Join(
                    ",",
                    Csv(report.DisplayElementId),
                    Csv(report.ErrorCode),
                    Csv(report.ReportTypeCode),
                    Csv(report.ReportLevelCode),
                    Csv(report.Category),
                    Csv(report.Message)));
            }

            File.WriteAllLines(dialog.FileName, lines, Encoding.UTF8);
            StatusMessage = Translate("Common_ReportExported", dialog.FileName);
        }

        private static string Csv(string value)
        {
            value ??= string.Empty;
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }

        private ModellingFormworkOptions CreateOptions()
        {
            return new ModellingFormworkOptions
            {
                FormworkThicknessMillimeters = Math.Max(1, FormworkThicknessMillimeters),
                CopyAllParameters = CopyAllParameters,
                IgnoreBeamBottomFormwork = !SeparateSidesAndBottom && IgnoreBeamBottomFormwork,
                IgnoreSlabBottomFormwork = !SeparateSidesAndBottom && IgnoreSlabBottomFormwork,
                SeparateColumnFormwork = SeparateColumnFormwork,
                DistanceFromBottomOfBeamToSeparatePlaneMillimeters =
                    Math.Max(1, DistanceFromBottomOfBeamToSeparatePlaneMillimeters),
                SeparateSidesAndBottom = SeparateSidesAndBottom
            };
        }

        private static void OnClose(object? parameter)
        {
            if (parameter is Window window)
            {
                window.Close();
            }
        }
    }
}
