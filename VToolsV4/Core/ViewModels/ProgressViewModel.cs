// Project: vtools-core
// Component: Progress reporting
// Purpose: Maintains progress counts and status text and produces snapshots for display.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System;
using System.Threading;
using System.Windows.Input;

namespace VToolsV4.Core.ViewModels
{
    internal readonly struct ProgressSnapshot
    {
        public ProgressSnapshot(
            string title,
            string message,
            int progressValue,
            bool isIndeterminate,
            bool canCancel,
            bool isCancelled,
            string statusText)
        {
            Title = title ?? string.Empty;
            Message = message ?? string.Empty;
            ProgressValue = MathCompat.Clamp(progressValue, 0, 100);
            IsIndeterminate = isIndeterminate;
            CanCancel = canCancel;
            IsCancelled = isCancelled;
            StatusText = statusText ?? string.Empty;
        }

        public string Title { get; }

        public string Message { get; }

        public int ProgressValue { get; }

        public bool IsIndeterminate { get; }

        public bool CanCancel { get; }

        public bool IsCancelled { get; }

        public string StatusText { get; }
    }

    /// <summary>
    /// ViewModel for the shared progress form
    /// This form can be used by all tools to show progress during long operations
    /// </summary>
    public class ProgressViewModel : ViewModelBase
    {
        private string _title;
        private string _message;
        private int _progressValue;
        private bool _isIndeterminate;
        private bool _canCancel;
        private bool _isCancelled;
        private string _statusText;

        public ProgressViewModel()
        {
            _title = LocalizationManager.Instance.GetString("Progress_Title");
            _message = LocalizationManager.Instance.GetString("Progress_Message");
            _progressValue = 0;
            _isIndeterminate = true;
            _canCancel = false;
            _isCancelled = false;
            _statusText = "";

            // Initialize commands
            CancelCommand = new RelayCommand(OnCancel, CanExecuteCancel);
        }

        /// <summary>
        /// Title of the progress dialog
        /// </summary>
        public string Title
        {
            get => _title;
            set
            {
                if (SetProperty(ref _title, value))
                {
                    NotifySnapshotChanged();
                }
            }
        }

        /// <summary>
        /// Main message displayed in the progress dialog
        /// </summary>
        public string Message
        {
            get => _message;
            set
            {
                if (SetProperty(ref _message, value))
                {
                    NotifySnapshotChanged();
                }
            }
        }

        /// <summary>
        /// Progress value (0-100)
        /// </summary>
        public int ProgressValue
        {
            get => _progressValue;
            set
            {
                if (SetProperty(ref _progressValue, value))
                {
                    NotifySnapshotChanged();
                }
            }
        }

        /// <summary>
        /// Whether the progress bar is indeterminate (spinning animation)
        /// </summary>
        public bool IsIndeterminate
        {
            get => _isIndeterminate;
            set
            {
                if (SetProperty(ref _isIndeterminate, value))
                {
                    NotifySnapshotChanged();
                }
            }
        }

        /// <summary>
        /// Whether the user can cancel the operation
        /// </summary>
        public bool CanCancel
        {
            get => _canCancel;
            set
            {
                if (SetProperty(ref _canCancel, value))
                {
                    // Trigger command re-evaluation
                    CommandManager.InvalidateRequerySuggested();
                    NotifySnapshotChanged();
                }
            }
        }

        /// <summary>
        /// Whether the operation has been cancelled by the user
        /// </summary>
        public bool IsCancelled
        {
            get => Volatile.Read(ref _isCancelled);
            private set
            {
                if (Volatile.Read(ref _isCancelled) == value)
                {
                    return;
                }

                Volatile.Write(ref _isCancelled, value);
                OnPropertyChanged();
                NotifySnapshotChanged();
            }
        }

        /// <summary>
        /// Status text shown below the progress bar
        /// </summary>
        public string StatusText
        {
            get => _statusText;
            set
            {
                if (SetProperty(ref _statusText, value))
                {
                    NotifySnapshotChanged();
                }
            }
        }

        public ICommand CancelCommand { get; }

        internal event Action<ProgressSnapshot>? SnapshotChanged;

        internal ProgressSnapshot CreateSnapshot()
        {
            return new ProgressSnapshot(
                Title,
                Message,
                ProgressValue,
                IsIndeterminate,
                CanCancel,
                IsCancelled,
                StatusText);
        }

        private bool CanExecuteCancel(object? parameter)
        {
            return CanCancel && !IsCancelled;
        }

        private void OnCancel(object? parameter)
        {
            IsCancelled = true;
            StatusText = LocalizationManager.Instance.GetString("Progress_Cancelling");
            CanCancel = false; // Disable cancel button after clicking
            NotifySnapshotChanged();
        }

        /// <summary>
        /// Update progress with a specific value (0-100)
        /// </summary>
        public void UpdateProgress(int value, string? status = null)
        {
            IsIndeterminate = false;
            ProgressValue = MathCompat.Clamp(value, 0, 100);

            // Set status text - either custom or default percentage
            if (!string.IsNullOrEmpty(status))
            {
                StatusText = status!;
            }
            else
            {
                StatusText = $"{ProgressValue}%";
            }

            NotifySnapshotChanged();
        }

        /// <summary>
        /// Update progress message
        /// </summary>
        public void UpdateMessage(string message)
        {
            Message = message;
            NotifySnapshotChanged();
        }

        /// <summary>
        /// Reset the progress dialog to initial state
        /// </summary>
        public void Reset()
        {
            ProgressValue = 0;
            IsIndeterminate = true;
            IsCancelled = false;
            StatusText = "";
            Message = LocalizationManager.Instance.GetString("Progress_Message");
            NotifySnapshotChanged();
        }

        private void NotifySnapshotChanged()
        {
            SnapshotChanged?.Invoke(CreateSnapshot());
        }
    }
}
