// Project: vtools-core
// Component: Progress reporting
// Purpose: Displays operation progress through WPF and the Revit 2022 progress form.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System;
using System.Windows;
using VToolsV4.Core.ViewModels;

#if REVIT_NETFRAMEWORK
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Threading;
using WinForms = System.Windows.Forms;
#endif

namespace VToolsV4.Core.Views
{
    /// <summary>
    /// Interaction logic for ProgressView.xaml
    /// Shared progress dialog for all tools
    /// </summary>
    public partial class ProgressView : Window
    {
#if REVIT_NETFRAMEWORK
        private const int StartupTimeoutMilliseconds = 3000;
        private const int ShutdownTimeoutMilliseconds = 2000;

        private readonly object _formLock = new();
        private readonly object _stateLock = new();
        private readonly ProgressViewModel _viewModel;
        private readonly ManualResetEventSlim _windowReady = new(false);
        private ProgressSnapshot _latestState;
        private Thread? _windowThread;
        private Revit2022ProgressForm? _form;
        private Exception? _startupException;

        public ProgressView()
            : this(new ProgressViewModel())
        {
        }

        public ProgressView(ProgressViewModel viewModel)
        {
            _viewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));
            UpdateLatestState(_viewModel.CreateSnapshot());
            _viewModel.SnapshotChanged += OnViewModelSnapshotChanged;
            _viewModel.PropertyChanged += OnViewModelPropertyChanged;
        }

        /// <summary>
        /// Get the ViewModel for this view
        /// </summary>
        public ProgressViewModel? ViewModel => _viewModel;

        public new void Show()
        {
            if (_windowThread?.IsAlive == true)
            {
                PostUpdate();
                return;
            }

            _startupException = null;
            _windowReady.Reset();
            _windowThread = new Thread(RunProgressForm)
            {
                IsBackground = true,
                Name = "VTools Revit Progress"
            };
            _windowThread.SetApartmentState(ApartmentState.STA);
            _windowThread.Start();

            if (!_windowReady.Wait(StartupTimeoutMilliseconds))
            {
                Debug.WriteLine("Progress window did not finish starting within the timeout.");
                return;
            }

            if (_startupException is not null)
            {
                Debug.WriteLine($"Progress window failed to start: {_startupException}");
                return;
            }

            UpdateLatestState(_viewModel.CreateSnapshot());
            PostUpdate();
        }

        public new void Close()
        {
            if (_windowThread is null)
            {
                _viewModel.SnapshotChanged -= OnViewModelSnapshotChanged;
                _viewModel.PropertyChanged -= OnViewModelPropertyChanged;
                return;
            }

            if (!_windowReady.IsSet)
            {
                _windowReady.Wait(StartupTimeoutMilliseconds);
            }

            Revit2022ProgressForm? form = GetForm();
            form?.PostClose();

            if (_windowThread.IsAlive && !_windowThread.Join(ShutdownTimeoutMilliseconds))
            {
                Debug.WriteLine("Progress window did not close within the timeout.");
            }

            _viewModel.PropertyChanged -= OnViewModelPropertyChanged;
            _viewModel.SnapshotChanged -= OnViewModelSnapshotChanged;
        }

        private void OnViewModelSnapshotChanged(ProgressSnapshot snapshot)
        {
            UpdateLatestState(snapshot);
            PostUpdate();
        }

        private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            UpdateLatestState(_viewModel.CreateSnapshot());
            PostUpdate();
        }

        private void RunProgressForm()
        {
            try
            {
                WinForms.Application.EnableVisualStyles();

                Revit2022ProgressForm form = new(GetLatestState, ExecuteCancel);
                lock (_formLock)
                {
                    _form = form;
                }

                form.Shown += (_, _) =>
                {
                    form.ApplyState(GetLatestState());
                    _windowReady.Set();
                };

                form.FormClosed += (_, _) =>
                {
                    lock (_formLock)
                    {
                        if (ReferenceEquals(_form, form))
                        {
                            _form = null;
                        }
                    }
                };

                WinForms.Application.Run(form);
            }
            catch (Exception ex)
            {
                _startupException = ex;
                _windowReady.Set();
            }
            finally
            {
                lock (_formLock)
                {
                    _form = null;
                }

                _windowReady.Set();
            }
        }

        private void ExecuteCancel()
        {
            if (_viewModel.CancelCommand.CanExecute(null))
            {
                _viewModel.CancelCommand.Execute(null);
            }

            UpdateLatestState(_viewModel.CreateSnapshot());
            PostUpdate();
        }

        private Revit2022ProgressForm? GetForm()
        {
            lock (_formLock)
            {
                return _form;
            }
        }

        private void PostUpdate()
        {
            Revit2022ProgressForm? form = GetForm();
            form?.PostUpdate();
        }

        private void UpdateLatestState(ProgressSnapshot state)
        {
            lock (_stateLock)
            {
                _latestState = state;
            }
        }

        private ProgressSnapshot GetLatestState()
        {
            lock (_stateLock)
            {
                return _latestState;
            }
        }

        private sealed class Revit2022ProgressForm : WinForms.Form
        {
            private static readonly Color PrimaryColor = Color.FromArgb(255, 193, 7);
            private static readonly Color PrimaryTextColor = Color.FromArgb(33, 33, 33);
            private static readonly Color SecondaryTextColor = Color.FromArgb(102, 102, 102);

            private readonly Func<ProgressSnapshot> _stateProvider;
            private readonly WinForms.Label _titleLabel;
            private readonly WinForms.Label _messageLabel;
            private readonly ProgressStrip _progressBar;
            private readonly WinForms.Label _statusLabel;
            private readonly WinForms.Button _cancelButton;
            private readonly WinForms.Timer _refreshTimer;
            private readonly object _postLock = new();
            private bool _updatePosted;

            public Revit2022ProgressForm(Func<ProgressSnapshot> stateProvider, Action cancelAction)
            {
                _stateProvider = stateProvider ?? throw new ArgumentNullException(nameof(stateProvider));

                Text = LocalizationManager.Instance.GetString("Progress_Title");
                TopMost = true;
                ShowInTaskbar = false;
                StartPosition = WinForms.FormStartPosition.CenterScreen;
                FormBorderStyle = WinForms.FormBorderStyle.FixedToolWindow;
                MaximizeBox = false;
                MinimizeBox = false;
                ClientSize = new System.Drawing.Size(500, 250);
                BackColor = Color.White;

                WinForms.Panel borderPanel = new()
                {
                    Dock = WinForms.DockStyle.Fill,
                    BackColor = PrimaryColor,
                    Padding = new WinForms.Padding(2)
                };

                WinForms.TableLayoutPanel layout = new()
                {
                    Dock = WinForms.DockStyle.Fill,
                    BackColor = Color.White,
                    ColumnCount = 1,
                    RowCount = 5,
                    Padding = new WinForms.Padding(24)
                };

                layout.ColumnStyles.Add(new WinForms.ColumnStyle(WinForms.SizeType.Percent, 100));
                layout.RowStyles.Add(new WinForms.RowStyle(WinForms.SizeType.Absolute, 42));
                layout.RowStyles.Add(new WinForms.RowStyle(WinForms.SizeType.Absolute, 54));
                layout.RowStyles.Add(new WinForms.RowStyle(WinForms.SizeType.Absolute, 26));
                layout.RowStyles.Add(new WinForms.RowStyle(WinForms.SizeType.Absolute, 36));
                layout.RowStyles.Add(new WinForms.RowStyle(WinForms.SizeType.Percent, 100));

                _titleLabel = new WinForms.Label
                {
                    Dock = WinForms.DockStyle.Fill,
                    AutoEllipsis = true,
                    Font = new System.Drawing.Font("Segoe UI", 14F, System.Drawing.FontStyle.Bold),
                    ForeColor = PrimaryColor,
                    TextAlign = ContentAlignment.MiddleCenter,
                    UseMnemonic = false
                };

                _messageLabel = new WinForms.Label
                {
                    Dock = WinForms.DockStyle.Fill,
                    AutoEllipsis = true,
                    Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Regular),
                    ForeColor = PrimaryTextColor,
                    TextAlign = ContentAlignment.MiddleCenter,
                    UseMnemonic = false
                };

                _progressBar = new ProgressStrip
                {
                    Dock = WinForms.DockStyle.Fill,
                    Margin = new WinForms.Padding(0, 5, 0, 7)
                };

                _statusLabel = new WinForms.Label
                {
                    Dock = WinForms.DockStyle.Fill,
                    AutoEllipsis = true,
                    Font = new System.Drawing.Font("Segoe UI", 8.5F, System.Drawing.FontStyle.Regular),
                    ForeColor = SecondaryTextColor,
                    TextAlign = ContentAlignment.MiddleCenter,
                    UseMnemonic = false
                };

                _cancelButton = new WinForms.Button
                {
                    Anchor = WinForms.AnchorStyles.None,
                    BackColor = Color.White,
                    FlatStyle = WinForms.FlatStyle.Flat,
                    ForeColor = PrimaryColor,
                    Size = new System.Drawing.Size(100, 34),
                    Text = LocalizationManager.Instance.GetString("Cancel"),
                    UseVisualStyleBackColor = false,
                    Visible = false
                };
                _cancelButton.FlatAppearance.BorderColor = PrimaryColor;
                _cancelButton.FlatAppearance.BorderSize = 1;
                _cancelButton.Click += (_, _) => cancelAction();

                layout.Controls.Add(_titleLabel, 0, 0);
                layout.Controls.Add(_messageLabel, 0, 1);
                layout.Controls.Add(_progressBar, 0, 2);
                layout.Controls.Add(_statusLabel, 0, 3);
                layout.Controls.Add(_cancelButton, 0, 4);

                borderPanel.Controls.Add(layout);
                Controls.Add(borderPanel);

                _refreshTimer = new WinForms.Timer { Interval = 100 };
                _refreshTimer.Tick += (_, _) =>
                {
                    ApplyState(_stateProvider());
                    _progressBar.AdvanceMarquee();
                };
            }

            public void ApplyState(ProgressSnapshot state)
            {
                Text = string.IsNullOrWhiteSpace(state.Title)
                    ? LocalizationManager.Instance.GetString("Progress_Title")
                    : state.Title;
                _titleLabel.Text = state.Title;
                _messageLabel.Text = string.IsNullOrWhiteSpace(state.StatusText)
                    ? state.Message
                    : state.StatusText;
                _statusLabel.Text = state.IsIndeterminate ? string.Empty : $"{state.ProgressValue}%";

                _progressBar.SetState(state.ProgressValue, state.IsIndeterminate);

                _cancelButton.Visible = state.CanCancel;
                _cancelButton.Enabled = state.CanCancel && !state.IsCancelled;

                _titleLabel.Refresh();
                _messageLabel.Refresh();
                _progressBar.Update();
                _statusLabel.Refresh();
                Update();
            }

            public void PostUpdate()
            {
                if (IsDisposed || !IsHandleCreated)
                {
                    return;
                }

                lock (_postLock)
                {
                    if (_updatePosted)
                    {
                        return;
                    }

                    _updatePosted = true;
                }

                try
                {
                    Action updateAction = () =>
                    {
                        try
                        {
                            ApplyState(_stateProvider());
                        }
                        finally
                        {
                            lock (_postLock)
                            {
                                _updatePosted = false;
                            }
                        }
                    };

                    if (InvokeRequired)
                    {
                        BeginInvoke(updateAction);
                    }
                    else
                    {
                        updateAction();
                    }
                }
                catch (InvalidOperationException)
                {
                    lock (_postLock)
                    {
                        _updatePosted = false;
                    }

                    // The form may be closing while a long Revit operation is finishing.
                }
            }

            public void PostClose()
            {
                if (IsDisposed)
                {
                    return;
                }

                try
                {
                    if (IsHandleCreated && InvokeRequired)
                    {
                        BeginInvoke(new Action(Close));
                    }
                    else
                    {
                        Close();
                    }
                }
                catch (InvalidOperationException)
                {
                    // Ignore close races during Revit shutdown or tool completion.
                }
            }

            protected override void OnShown(EventArgs e)
            {
                base.OnShown(e);
                ApplyState(_stateProvider());
                _refreshTimer.Start();
            }

            protected override void OnFormClosed(WinForms.FormClosedEventArgs e)
            {
                _refreshTimer.Stop();
                _refreshTimer.Dispose();
                base.OnFormClosed(e);
            }

            private sealed class ProgressStrip : WinForms.Control
            {
                private readonly Color _trackColor = Color.FromArgb(230, 230, 230);
                private int _value;
                private bool _isIndeterminate = true;
                private int _marqueeOffset;

                public ProgressStrip()
                {
                    SetStyle(
                        WinForms.ControlStyles.AllPaintingInWmPaint
                        | WinForms.ControlStyles.OptimizedDoubleBuffer
                        | WinForms.ControlStyles.ResizeRedraw
                        | WinForms.ControlStyles.UserPaint,
                        true);
                    Height = 14;
                }

                public void SetState(int value, bool isIndeterminate)
                {
                    int clampedValue = Math.Max(0, Math.Min(100, value));
                    if (_value == clampedValue && _isIndeterminate == isIndeterminate)
                    {
                        return;
                    }

                    _value = clampedValue;
                    _isIndeterminate = isIndeterminate;
                    Invalidate();
                }

                public void AdvanceMarquee()
                {
                    if (!_isIndeterminate || ClientSize.Width <= 0)
                    {
                        return;
                    }

                    _marqueeOffset = (_marqueeOffset + Math.Max(8, ClientSize.Width / 20)) % Math.Max(1, ClientSize.Width);
                    Invalidate();
                }

                protected override void OnPaint(WinForms.PaintEventArgs e)
                {
                    base.OnPaint(e);

                    Rectangle bounds = ClientRectangle;
                    if (bounds.Width <= 0 || bounds.Height <= 0)
                    {
                        return;
                    }

                    using SolidBrush trackBrush = new(_trackColor);
                    e.Graphics.FillRectangle(trackBrush, bounds);

                    Rectangle fillBounds = _isIndeterminate
                        ? GetMarqueeBounds(bounds)
                        : new Rectangle(bounds.X, bounds.Y, bounds.Width * _value / 100, bounds.Height);

                    if (fillBounds.Width > 0)
                    {
                        using SolidBrush fillBrush = new(PrimaryColor);
                        e.Graphics.FillRectangle(fillBrush, fillBounds);
                    }
                }

                private Rectangle GetMarqueeBounds(Rectangle bounds)
                {
                    int marqueeWidth = Math.Max(60, bounds.Width / 3);
                    int travelWidth = bounds.Width + marqueeWidth;
                    int x = bounds.X + (_marqueeOffset % travelWidth) - marqueeWidth;
                    return new Rectangle(x, bounds.Y, marqueeWidth, bounds.Height);
                }
            }
        }
#else
        public ProgressView()
        {
            InitializeComponent();
            DataContext = new ProgressViewModel();
        }

        public ProgressView(ProgressViewModel viewModel)
        {
            InitializeComponent();
            DataContext = viewModel;
        }

        /// <summary>
        /// Get the ViewModel for this view
        /// </summary>
        public ProgressViewModel? ViewModel => DataContext as ProgressViewModel;
#endif
    }
}
