// Project: vtools-core
// Component: Tool1 sample
// Purpose: Coordinates sample work item input, scoring progress, and decision results in the tool window.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

#if DEBUG
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using VToolsV4.Core;
using VToolsV4.Core.ViewModels;
using VToolsV4.Tool1.Models;
using VToolsV4.Tool1.Services;
using VToolsV4.Tool1.UseCases;
using static VToolsV4.Core.LocalizationManager;

namespace VToolsV4.Tool1.ViewModels
{
    public class Tool1ViewModel : ViewModelBase
    {
        private const int ProgressStepDelayMs = 500;
        private readonly ProcessBusinessLogicUseCase _processUseCase;
        private readonly IRevitContext _revitContext;
        private CancellationTokenSource? _run;
        private string _inputText = string.Empty;
        private string _status = Translate("Tool1_ResultsPlaceholder");
        private string _revitInfo = string.Empty;
        private int _progress;
        private bool _isBusy;
        private IReadOnlyList<Tool1Decision> _decisions = [];
        private IReadOnlyList<string> _warnings = [];

        public Tool1ViewModel(IRevitContext revitContext)
            : this(revitContext, new Tool1Model(), null, null)
        {
        }

        public Tool1ViewModel(IRevitContext revitContext, Tool1Model model, ITool1Service? service, ProcessBusinessLogicUseCase? processUseCase)
        {
            _revitContext = revitContext;
            _processUseCase = processUseCase ?? new ProcessBusinessLogicUseCase(service ?? new Tool1Service(model));

            ExecuteCommand = new RelayCommand(async _ => await ExecuteAsync(),
                _ => !IsBusy && !string.IsNullOrWhiteSpace(InputText));
            LoadSampleCommand = new RelayCommand(_ => InputText =
                "Item A | priority=high | risk=high | effort=2" + Environment.NewLine +
                "Item B | priority=low | risk=low | effort=1", _ => !IsBusy);
            CancelCommand = new RelayCommand(_ => CancelRun(), _ => _run?.IsCancellationRequested == false);
            CloseCommand = new RelayCommand(parameter => (parameter as Window)?.Close());
        }

        public string InputText
        {
            get => _inputText;
            set
            {
                if (SetProperty(ref _inputText, value))
                {
                    CommandManager.InvalidateRequerySuggested();
                }
            }
        }

        public string Status
        {
            get => _status;
            private set => SetProperty(ref _status, value);
        }

        public string RevitInfo
        {
            get => _revitInfo;
            private set => SetProperty(ref _revitInfo, value);
        }

        public int Progress
        {
            get => _progress;
            private set => SetProperty(ref _progress, value);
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

        public IReadOnlyList<Tool1Decision> Decisions
        {
            get => _decisions;
            private set => SetProperty(ref _decisions, value);
        }

        public IReadOnlyList<string> Warnings
        {
            get => _warnings;
            private set => SetProperty(ref _warnings, value);
        }

        public ICommand ExecuteCommand { get; }
        public ICommand LoadSampleCommand { get; }
        public ICommand CancelCommand { get; }
        public ICommand CloseCommand { get; }

        public void CancelRun()
        {
            _run?.Cancel();
            CommandManager.InvalidateRequerySuggested();
        }

        private async Task ExecuteAsync()
        {
            using var run = new CancellationTokenSource();
            _run = run;
            IsBusy = true;
            Decisions = [];
            Warnings = [];
            RevitInfo = string.Empty;
            string input = InputText;

            try
            {
                await ShowStepAsync(25, "Tool1_BusinessLogicScenario", run.Token);
                BusinessRuleResult evaluation = _processUseCase.Execute(input);

                await ShowStepAsync(50, "Tool1_Progress_GettingRevitInfo", run.Token);
                var (documentName, revitVersion) = await _revitContext.Executor.RunAsync(app =>
                {
                    var document = app.ActiveUIDocument?.Document;
                    var adapter = _revitContext.Api;
                    var info = document is null ? null : adapter.GetDocumentInfo(document);
                    string title = info is not null && info.TryGetValue("Title", out var value)
                        ? value
                        : string.Empty;
                    return (title, adapter.RevitVersion);
                });
                run.Token.ThrowIfCancellationRequested();

                await ShowStepAsync(75, "Tool1_Progress_ProcessingAdapter", run.Token);
                RevitInfo = string.IsNullOrWhiteSpace(documentName)
                    ? Translate("Tool1_RevitVersionDetail", revitVersion)
                    : Translate("Tool1_RevitInfo", documentName, revitVersion);
                Decisions = evaluation.Decisions;
                Warnings = evaluation.Warnings;
                Progress = 100;
                Status = evaluation.Summary;
            }
            catch (OperationCanceledException) when (run.IsCancellationRequested)
            {
                Status = Translate("Common_CanceledByUser");
            }
            catch (Exception ex)
            {
                Status = Translate("Common_ErrorDetail", ex.Message);
            }
            finally
            {
                _run = null;
                IsBusy = false;
            }
        }

        private Task ShowStepAsync(int progress, string statusKey, CancellationToken cancellationToken)
        {
            Progress = progress;
            Status = Translate(statusKey);
            return Task.Delay(ProgressStepDelayMs, cancellationToken);
        }
    }
}
#endif
