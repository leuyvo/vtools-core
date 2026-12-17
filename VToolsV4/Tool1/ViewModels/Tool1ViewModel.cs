// Project: vtools-core
// Component: Tool1 sample
// Purpose: Coordinates sample work item input, scoring progress, and decision results in the tool window.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

#if DEBUG
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using VToolsV4.Core;
using VToolsV4.Core.ViewModels;
using VToolsV4.Core.Views;
using VToolsV4.Tool1.Models;
using VToolsV4.Tool1.Services;
using VToolsV4.Tool1.UseCases;
using static VToolsV4.Core.LocalizationManager;

namespace VToolsV4.Tool1.ViewModels
{
    /// <summary>
    /// ViewModel for Tool 1
    /// </summary>
    public class Tool1ViewModel : ViewModelBase
    {
        private readonly Tool1Model _model;
        private readonly ITool1Service _service;
        private readonly ProcessBusinessLogicUseCase _processUseCase;
        private string _inputText;
        private string _resultText;
        private readonly IRevitContext _revitContext;

        // Progress step delay for demonstration purposes
        private const int ProgressStepDelayMs = 500;

        public Tool1ViewModel(IRevitContext revitContext)
            : this(revitContext, new Tool1Model(), null!, null!)
        {
        }

        public Tool1ViewModel(IRevitContext revitContext, Tool1Model model, ITool1Service service, ProcessBusinessLogicUseCase processUseCase)
        {
            _revitContext = revitContext;
            _model = model;
            _service = service ?? new Tool1Service(_model);
            _processUseCase = processUseCase ?? new ProcessBusinessLogicUseCase(_service);
            _inputText = "";
            _resultText = LocalizationManager.Instance.GetString("Tool1_ResultsPlaceholder");

            // Initialize commands
            ExecuteCommand = new RelayCommand(OnExecute, CanExecute);
            CloseCommand = new RelayCommand(OnClose);
        }

        public string InputText
        {
            get => _inputText;
            set => SetProperty(ref _inputText, value);
        }

        public string ResultText
        {
            get => _resultText;
            set => SetProperty(ref _resultText, value);
        }

        public ICommand ExecuteCommand { get; }
        public ICommand CloseCommand { get; }

        private bool CanExecute(object? parameter)
        {
            return !string.IsNullOrWhiteSpace(InputText);
        }

        private async void OnExecute(object? parameter)
        {
            // Create and show progress dialog
            var progressViewModel = new ProgressViewModel
            {
                Title = LocalizationManager.Instance.GetString("Progress_Title"),
                Message = LocalizationManager.Instance.GetString("Tool1_Description"),
                CanCancel = true,
                IsIndeterminate = false
            };

            var progressView = new ProgressView(progressViewModel);
            progressView.Show();

            try
            {
                // Step 1: Process business logic
                progressViewModel.UpdateProgress(25, LocalizationManager.Instance.GetString("Tool1_BusinessLogicScenario"));
                await Task.Delay(ProgressStepDelayMs); // Simulate some work

                var evaluation = _processUseCase.Execute(InputText);

                if (progressViewModel.IsCancelled)
                {
                    ResultText = LocalizationManager.Instance.GetString("Progress_Cancelling");
                    return;
                }

                // Step 2: Get Revit context
                progressViewModel.UpdateProgress(50, LocalizationManager.Instance.GetString("Tool1_Progress_GettingRevitInfo"));
                await Task.Delay(ProgressStepDelayMs); // Simulate some work

                if (progressViewModel.IsCancelled)
                {
                    ResultText = LocalizationManager.Instance.GetString("Progress_Cancelling");
                    return;
                }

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

                if (progressViewModel.IsCancelled)
                {
                    ResultText = LocalizationManager.Instance.GetString("Progress_Cancelling");
                    return;
                }

                // Step 3: Process with adapter (on UI thread)
                progressViewModel.UpdateProgress(75, LocalizationManager.Instance.GetString("Tool1_Progress_ProcessingAdapter"));
                await Task.Delay(ProgressStepDelayMs); // Simulate some work

                if (progressViewModel.IsCancelled)
                {
                    ResultText = LocalizationManager.Instance.GetString("Progress_Cancelling");
                    return;
                }

                ResultText = BuildResultText(documentName, revitVersion, evaluation);

                // Step 4: Complete
                progressViewModel.UpdateProgress(100, LocalizationManager.Instance.GetString("Tool1_Progress_Complete"));
                await Task.Delay(ProgressStepDelayMs); // Show completion briefly
            }
            catch (System.Exception ex)
            {
                ResultText = $"{LocalizationManager.Instance.GetString("Error")}: {ex.Message}";
            }
            finally
            {
                progressView.Close();
            }
        }

        private void OnClose(object? parameter)
        {
            if (parameter is Window window)
            {
                window.Close();
            }
        }

        private string BuildResultText(string documentName, string revitVersion, BusinessRuleResult evaluation)
        {
            var loc = LocalizationManager.Instance;
            var builder = new StringBuilder();
            builder.AppendLine(loc.GetString("Tool1_BusinessLogicScenario"));

            if (!string.IsNullOrWhiteSpace(documentName))
            {
                builder.AppendLine(Translate("Tool1_DocumentDetail", documentName));
            }
            
            builder.AppendLine(Translate("Tool1_RevitVersionDetail", revitVersion));

            builder.AppendLine(evaluation.Summary);

            if (evaluation.Decisions.Count > 0)
            {
                builder.AppendLine(loc.GetString("Tool1_DecisionDetails"));
                foreach (var decision in evaluation.Decisions)
                {
                    builder.AppendLine($"- {decision}");
                }
            }

            if (evaluation.Warnings.Count > 0)
            {
                builder.AppendLine(loc.GetString("Tool1_Warnings"));
                foreach (var warning in evaluation.Warnings)
                {
                    builder.AppendLine($"- {warning}");
                }
            }

            return builder.ToString();
        }
    }
}
#endif
