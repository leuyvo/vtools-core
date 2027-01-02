// Project: vtools-core
// Component: Section for Beam
// Purpose: Coordinates beam selection, section profiles, and view generation in the tool window.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using VToolsV4.BeamViewSection.Models;
using VToolsV4.BeamViewSection.Ports;
using VToolsV4.Core._Class;
using VToolsV4.Core.Logging;
using VToolsV4.Core.ViewModels;
using VToolsV4.Core.Views;
using static VToolsV4.Core.LocalizationManager;

namespace VToolsV4.BeamViewSection.ViewModels
{
    public sealed class BeamViewSectionViewModel : ViewModelBase
    {
        private readonly IBeamViewSectionGateway _gateway;
        private readonly IBeamViewSectionSettingsStore _settingsStore;
        private BeamViewSectionSettings _settings;
        private BeamViewSectionProfile? _selectedProfile;
        private BeamElementItem? _selectedBeam;
        private BeamViewSectionReportItem? _selectedReportItem;
        private string? _selectedParameterName;
        private string _newProfileName = string.Empty;
        private string _statusMessage = Translate("BeamViewSection_InitialStatus");
        private bool _isBusy;
        private int _createdViewCount;
        private int _namePreviewRevision;

        public BeamViewSectionViewModel(
            IBeamViewSectionGateway gateway,
            IBeamViewSectionSettingsStore settingsStore
        )
        {
            _gateway = gateway ?? throw new ArgumentNullException(nameof(gateway));
            _settingsStore = settingsStore ?? throw new ArgumentNullException(nameof(settingsStore));
            _settings = _settingsStore.Load();

            Profiles = [];
            ViewFamilyTypes = [];
            ViewTemplates = [];
            DimensionTypes = [];
            BeamParameterNames = [];
            SelectedBeams = [];
            SectionNames = [];
            SelectedBeams.CollectionChanged += (_, _) => InvalidateNamePreview();
            Reports = [];
            Report = new ReportLogViewModel(
                LogManagerProvider.GetForVersion(_gateway.GetRevitVersion()),
                BeamViewSectionConstants.ToolName
            );

            LoadProfilesFromSettings();

            InitializeCommand = new RelayCommand(async _ => await InitializeAsync(), _ => !_isBusy);
            PickBeamsCommand = new RelayCommand(async parameter => await PickBeamsAsync(parameter), _ => CanUseDocument());
            GetSelectedBeamsCommand = new RelayCommand(async _ => await GetSelectedBeamsAsync(), _ => CanUseDocument());
            ClearBeamsCommand = new RelayCommand(_ => ClearBeams(), _ => !_isBusy && SelectedBeams.Count > 0);
            RunCommand = new RelayCommand(async _ => await RunAsync(), _ => CanRun());
            PreviewNamesCommand = new RelayCommand(async _ => await PreviewNamesAsync(), _ => CanRun());
            SaveProfileCommand = new RelayCommand(_ => SaveSettings(), _ => SelectedProfile is not null);
            NewProfileCommand = new RelayCommand(_ => CreateProfile(), _ => !string.IsNullOrWhiteSpace(NewProfileName));
            DeleteProfileCommand = new RelayCommand(_ => DeleteProfile(), _ => SelectedProfile is not null && Profiles.Count > 0);
            ShowSelectedReportCommand = new RelayCommand(async _ => await ShowSelectedReportAsync(), _ => SelectedReportItem is not null);
            InsertVerticalParameterCommand = new RelayCommand(_ => InsertParameterToken(isVertical: true), _ => CanInsertParameterToken());
            InsertHorizontalParameterCommand = new RelayCommand(_ => InsertParameterToken(isVertical: false), _ => CanInsertParameterToken());
            CloseCommand = new RelayCommand(parameter =>
            {
                SaveSettings();
                (parameter as Window)?.Close();
            });
        }

        public ObservableCollection<BeamViewSectionProfile> Profiles { get; }
        public ObservableCollection<NamedElementOption> ViewFamilyTypes { get; }
        public ObservableCollection<NamedElementOption> ViewTemplates { get; }
        public ObservableCollection<NamedElementOption> DimensionTypes { get; }
        public ObservableCollection<string> BeamParameterNames { get; }
        public ObservableCollection<BeamElementItem> SelectedBeams { get; }
        public ObservableCollection<BeamSectionNamePreview> SectionNames { get; }
        public ObservableCollection<BeamViewSectionReportItem> Reports { get; }
        public ReportLogViewModel Report { get; }

        public BeamViewSectionProfile? SelectedProfile
        {
            get => _selectedProfile;
            set
            {
                if (ReferenceEquals(_selectedProfile, value))
                {
                    return;
                }

                if (_selectedProfile is not null)
                {
                    _selectedProfile.PropertyChanged -= OnSelectedProfilePropertyChanged;
                }

                _selectedProfile = value;
                InvalidateNamePreview();
                OnPropertyChanged();

                if (_selectedProfile is not null)
                {
                    _selectedProfile.PropertyChanged += OnSelectedProfilePropertyChanged;
                }

                CommandManager.InvalidateRequerySuggested();
            }
        }

        private void OnSelectedProfilePropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            InvalidateNamePreview();
            CommandManager.InvalidateRequerySuggested();
        }

        private void InvalidateNamePreview()
        {
            _namePreviewRevision++;
            if (SectionNames.Count > 0)
            {
                SectionNames.Clear();
            }
        }

        public BeamElementItem? SelectedBeam
        {
            get => _selectedBeam;
            set => SetProperty(ref _selectedBeam, value);
        }

        public BeamViewSectionReportItem? SelectedReportItem
        {
            get => _selectedReportItem;
            set
            {
                if (SetProperty(ref _selectedReportItem, value))
                {
                    CommandManager.InvalidateRequerySuggested();
                }
            }
        }

        public string? SelectedParameterName
        {
            get => _selectedParameterName;
            set
            {
                if (SetProperty(ref _selectedParameterName, value))
                {
                    CommandManager.InvalidateRequerySuggested();
                }
            }
        }

        public string NewProfileName
        {
            get => _newProfileName;
            set
            {
                if (SetProperty(ref _newProfileName, value))
                {
                    CommandManager.InvalidateRequerySuggested();
                }
            }
        }

        public string StatusMessage
        {
            get => _statusMessage;
            set => SetProperty(ref _statusMessage, value);
        }

        public bool IsBusy
        {
            get => _isBusy;
            set
            {
                if (SetProperty(ref _isBusy, value))
                {
                    CommandManager.InvalidateRequerySuggested();
                }
            }
        }

        public int SelectedBeamCount => SelectedBeams.Count;
        public int ReportCount => Reports.Count;

        public int CreatedViewCount
        {
            get => _createdViewCount;
            set => SetProperty(ref _createdViewCount, value);
        }

        public ICommand InitializeCommand { get; }
        public ICommand PickBeamsCommand { get; }
        public ICommand GetSelectedBeamsCommand { get; }
        public ICommand ClearBeamsCommand { get; }
        public ICommand RunCommand { get; }
        public ICommand PreviewNamesCommand { get; }
        public ICommand SaveProfileCommand { get; }
        public ICommand NewProfileCommand { get; }
        public ICommand DeleteProfileCommand { get; }
        public ICommand ShowSelectedReportCommand { get; }
        public ICommand InsertVerticalParameterCommand { get; }
        public ICommand InsertHorizontalParameterCommand { get; }
        public ICommand CloseCommand { get; }

        public async Task InitializeAsync()
        {
            try
            {
                IsBusy = true;
                ExecutorResult<BeamViewSectionStartupData> result = await _gateway.GetStartupDataAsync();
                if (!result.IsSuccess)
                {
                    throw new InvalidOperationException(result.ErrorMessage ?? Translate("Common_ProjectLoadFailed"));
                }

                ReplaceCollection(ViewFamilyTypes, result.Result.ViewFamilyTypes);
                ReplaceCollection(ViewTemplates, result.Result.ViewTemplates);
                ReplaceCollection(DimensionTypes, result.Result.DimensionTypes);
                ReplaceCollection(BeamParameterNames, result.Result.BeamParameterNames);

                ApplyProjectDefaultsToProfiles();
                StatusMessage = Translate("Common_ProjectLoaded");
                Report.Info(StatusMessage);
            }
            catch (Exception ex)
            {
                StatusMessage = Translate("Common_ErrorDetail", ex.Message);
                Report.Error(StatusMessage, ex);
            }
            finally
            {
                IsBusy = false;
            }
        }

        public void SaveSettings()
        {
            try
            {
                _settings.LastSelectedProfileName = SelectedProfile?.ProfileName ?? string.Empty;
                _settings.Profiles = Profiles.Select(x => x.Clone()).ToList();
                _settingsStore.Save(_settings);
                StatusMessage = Translate("Common_SettingsSaved");
                Report.Info(StatusMessage);
            }
            catch (Exception ex)
            {
                StatusMessage = Translate("Common_ErrorDetail", ex.Message);
                Report.Error(StatusMessage, ex);
            }
        }

        private async Task PickBeamsAsync(object? parameter)
        {
            await RevitSelectionWindow.RunAsync(parameter, async () =>
            {
                try
                {
                    IsBusy = true;
                    IReadOnlyList<long> currentIds = SelectedBeams.Select(x => x.ElementId).ToList();
                    ExecutorResult<IReadOnlyList<BeamElementItem>> result = await _gateway.PickBeamsAsync(currentIds);
                    if (!result.IsSuccess)
                    {
                        throw new InvalidOperationException(result.ErrorMessage ?? Translate("BeamViewSection_PickFailed"));
                    }

                    ReplaceBeamSelection(result.Result);
                }
                catch (Exception ex)
                {
                    StatusMessage = Translate("Common_ErrorDetail", ex.Message);
                    Report.Error(StatusMessage, ex);
                }
                finally
                {
                    IsBusy = false;
                }
            });
        }

        private async Task GetSelectedBeamsAsync()
        {
            try
            {
                IsBusy = true;
                ExecutorResult<IReadOnlyList<BeamElementItem>> result = await _gateway.GetSelectedBeamsAsync();
                if (!result.IsSuccess)
                {
                    throw new InvalidOperationException(result.ErrorMessage ?? Translate("Common_SelectionReadFailed"));
                }

                MergeBeamSelection(result.Result);
            }
            catch (Exception ex)
            {
                StatusMessage = Translate("Common_ErrorDetail", ex.Message);
                Report.Error(StatusMessage, ex);
            }
            finally
            {
                IsBusy = false;
            }
        }

        private async Task PreviewNamesAsync()
        {
            if (SelectedProfile is null)
            {
                return;
            }

            InvalidateNamePreview();
            int revision = _namePreviewRevision;
            try
            {
                IsBusy = true;
                var result = await _gateway.PreviewSectionNamesAsync(SelectedBeams.ToList(), SelectedProfile.Clone());
                if (!result.IsSuccess)
                {
                    throw result.Exception ?? new InvalidOperationException(result.ErrorMessage);
                }

                if (revision == _namePreviewRevision)
                {
                    ReplaceCollection(SectionNames, result.Result);
                }
            }
            catch (Exception ex)
            {
                StatusMessage = Translate("Common_ErrorDetail", ex.Message);
                Report.Error(StatusMessage, ex);
            }
            finally
            {
                IsBusy = false;
            }
        }

        private async Task RunAsync()
        {
            if (SelectedProfile is null)
            {
                return;
            }

            try
            {
                IsBusy = true;
                Reports.Clear();
                CreatedViewCount = 0;
                ExecutorResult<BeamViewSectionRunResult> result = await _gateway.CreateSectionsAsync(
                    SelectedBeams.ToList(),
                    SelectedProfile.Clone()
                );

                if (!result.IsSuccess)
                {
                    throw result.Exception ?? new InvalidOperationException(result.ErrorMessage ?? Translate("BeamViewSection_RunFailed"));
                }

                CreatedViewCount = result.Result.CreatedViews;
                InvalidateNamePreview();
                foreach (BeamViewSectionReportItem report in result.Result.Reports)
                {
                    Reports.Add(report);
                }

                OnPropertyChanged(nameof(ReportCount));
                StatusMessage = Translate("BeamViewSection_RunSummary", result.Result.ProcessedBeams, result.Result.TotalBeams, result.Result.CreatedViews, result.Result.Reports.Count);
                Report.Info(StatusMessage);
                SaveSettings();
            }
            catch (Exception ex)
            {
                StatusMessage = Translate("Common_ErrorDetail", ex.Message);
                Report.Error(StatusMessage, ex);
            }
            finally
            {
                IsBusy = false;
                CommandManager.InvalidateRequerySuggested();
            }
        }

        private void ReplaceBeamSelection(IReadOnlyList<BeamElementItem> beams)
        {
            SelectedBeams.Clear();
            foreach (BeamElementItem beam in beams.OrderBy(x => x.ElementId))
            {
                SelectedBeams.Add(beam);
            }

            OnPropertyChanged(nameof(SelectedBeamCount));
            StatusMessage = SelectedBeams.Count == 0
                ? Translate("BeamViewSection_NoValidSelection")
                : Translate("BeamViewSection_SelectedBeams", SelectedBeams.Count);
            Report.Info(StatusMessage);
            CommandManager.InvalidateRequerySuggested();
        }

        private void MergeBeamSelection(IReadOnlyList<BeamElementItem> beams)
        {
            HashSet<long> existingIds = SelectedBeams.Select(x => x.ElementId).ToHashSet();
            int added = 0;

            foreach (BeamElementItem beam in beams.OrderBy(x => x.ElementId))
            {
                if (!existingIds.Add(beam.ElementId))
                {
                    continue;
                }

                SelectedBeams.Add(beam);
                added++;
            }

            OnPropertyChanged(nameof(SelectedBeamCount));
            StatusMessage = added == 0
                ? Translate("BeamViewSection_NoNewSelection")
                : Translate("BeamViewSection_AddedBeams", added);
            Report.Info(StatusMessage);
            CommandManager.InvalidateRequerySuggested();
        }

        private void ClearBeams()
        {
            SelectedBeams.Clear();
            SelectedBeam = null;
            OnPropertyChanged(nameof(SelectedBeamCount));
            StatusMessage = Translate("BeamViewSection_ClearedBeams");
            Report.Info(StatusMessage);
            CommandManager.InvalidateRequerySuggested();
        }

        private async Task ShowSelectedReportAsync()
        {
            if (SelectedReportItem is null)
            {
                return;
            }

            await _gateway.ShowElementsAsync([SelectedReportItem.BeamElementId]);
        }

        private void CreateProfile()
        {
            string name = NewProfileName.Trim();
            if (string.IsNullOrWhiteSpace(name))
            {
                return;
            }

            BeamViewSectionProfile profile = (SelectedProfile ?? CreateDefaultProfile()).Clone();
            profile.ProfileName = name;
            Profiles.Add(profile);
            SelectedProfile = profile;
            NewProfileName = string.Empty;
            ApplyProjectDefaults(profile);
            SaveSettings();
        }

        private void DeleteProfile()
        {
            if (SelectedProfile is null)
            {
                return;
            }

            int index = Profiles.IndexOf(SelectedProfile);
            Profiles.Remove(SelectedProfile);

            if (Profiles.Count == 0)
            {
                Profiles.Add(CreateDefaultProfile());
            }

            SelectedProfile = Profiles[MathCompat.Clamp(index, 0, Profiles.Count - 1)];
            SaveSettings();
        }

        private void InsertParameterToken(bool isVertical)
        {
            if (SelectedProfile is null || string.IsNullOrWhiteSpace(SelectedParameterName))
            {
                return;
            }

            string token = "{" + SelectedParameterName + "}";
            if (isVertical)
            {
                SelectedProfile.VerticalViewNamePattern += token;
            }
            else
            {
                SelectedProfile.HorizontalViewNamePattern += token;
            }
        }

        private bool CanUseDocument()
        {
            return !_isBusy && _gateway.HasActiveDocument();
        }

        private bool CanRun()
        {
            return !_isBusy
                && _gateway.HasActiveDocument()
                && SelectedProfile is not null
                && SelectedBeams.Count > 0
                && (SelectedProfile.CreateVerticalSection || SelectedProfile.CreateHorizontalSection);
        }

        private bool CanInsertParameterToken()
        {
            return !_isBusy
                && SelectedProfile is not null
                && !string.IsNullOrWhiteSpace(SelectedParameterName);
        }

        private void LoadProfilesFromSettings()
        {
            Profiles.Clear();
            foreach (BeamViewSectionProfile profile in _settings.Profiles)
            {
                Profiles.Add(profile.Clone());
            }

            if (Profiles.Count == 0)
            {
                Profiles.Add(CreateDefaultProfile());
            }

            SelectedProfile = Profiles.FirstOrDefault(
                x => string.Equals(x.ProfileName, _settings.LastSelectedProfileName, StringComparison.CurrentCultureIgnoreCase)
            ) ?? Profiles.First();
        }

        private BeamViewSectionProfile CreateDefaultProfile()
        {
            BeamViewSectionProfile profile = new();
            ApplyProjectDefaults(profile);
            return profile;
        }

        private void ApplyProjectDefaultsToProfiles()
        {
            foreach (BeamViewSectionProfile profile in Profiles)
            {
                ApplyProjectDefaults(profile);
            }
        }

        private void ApplyProjectDefaults(BeamViewSectionProfile profile)
        {
            if (string.IsNullOrWhiteSpace(profile.VerticalViewSectionName))
            {
                profile.VerticalViewSectionName = ViewFamilyTypes.FirstOrDefault()?.Name ?? string.Empty;
            }

            if (string.IsNullOrWhiteSpace(profile.HorizontalViewSectionName))
            {
                profile.HorizontalViewSectionName = ViewFamilyTypes.FirstOrDefault()?.Name ?? string.Empty;
            }

            if (string.IsNullOrWhiteSpace(profile.VerticalViewTemplateName))
            {
                profile.VerticalViewTemplateName = ViewTemplates.FirstOrDefault()?.Name ?? string.Empty;
            }

            if (string.IsNullOrWhiteSpace(profile.HorizontalViewTemplateName))
            {
                profile.HorizontalViewTemplateName = ViewTemplates.FirstOrDefault()?.Name ?? string.Empty;
            }

            if (string.IsNullOrWhiteSpace(profile.VerticalDimensionTypeName))
            {
                profile.VerticalDimensionTypeName = DimensionTypes.FirstOrDefault()?.Name ?? string.Empty;
            }

            if (string.IsNullOrWhiteSpace(profile.HorizontalDimensionTypeName))
            {
                profile.HorizontalDimensionTypeName = DimensionTypes.FirstOrDefault()?.Name ?? string.Empty;
            }
        }

        private static void ReplaceCollection<T>(ObservableCollection<T> target, IEnumerable<T> items)
        {
            target.Clear();
            foreach (T item in items)
            {
                target.Add(item);
            }
        }

    }
}
