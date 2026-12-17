// Project: vtools-core
// Component: Revit command infrastructure
// Purpose: Provides the common entry point and window lifecycle for Revit tool commands.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Interop;
using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using VToolsV4.Core.Logging;
using static VToolsV4.Core.LocalizationManager;

namespace VToolsV4.Core
{
    /// <summary>
    /// Base class for all external commands using RevitHandler pattern
    /// </summary>
    [Transaction(TransactionMode.Manual)]
    [Regeneration(RegenerationOption.Manual)]
    public abstract class BaseCommand : IExternalCommand
    {
        private static readonly Dictionary<Type, WeakReference<Window>> OpenWindows = [];

        protected IRevitContext? RevitContext { get; private set; }

        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            string commandName = GetType().Name;
            ILogManager log = LogManagerProvider.Current;
            try
            {
                log.Info(LogFeatures.App, $"Command starting: {commandName}.");
                RevitContext = new RevitContext(commandData.Application);
                log.Info(LogFeatures.App, $"Revit context created for command: {commandName}.");
                log = LogManagerProvider.GetForVersion(RevitContext.GetRevitVersion());
                log.Info(
                    LogFeatures.App,
                    $"Executing command: {commandName}. Active document: {RevitContext.GetActiveDocumentTitle()}."
                );

                var windowType = GetWindowType();
                log.Info(LogFeatures.App, $"Window key resolved for command: {commandName}. Key: {windowType.FullName}.");

                if (TryActivateExistingWindow(windowType, log))
                {
                    log.Info(LogFeatures.App, $"Activated existing window for command: {commandName}.");
                    return Result.Succeeded;
                }

                log.Info(LogFeatures.App, $"Creating window for command: {commandName}.");
                var window = CreateWindow();
                log.Info(LogFeatures.App, $"Window created for command: {commandName}. Window is null: {window == null}.");
                if (window != null)
                {
                    RegisterWindow(windowType, window, commandName, log);
                    AttachRevitOwner(window, commandData.Application, commandName, log);

                    // Modeless WPF window so Revit Idling / handlers keep working
                    log.Info(LogFeatures.App, $"Showing window for command: {commandName}.");
                    window.Show();
                    window.Activate();
                    log.Info(LogFeatures.App, $"Opened window for command: {commandName}.");
                }

                return Result.Succeeded;
            }
            catch (Exception ex)
            {
                log.Error(LogFeatures.App, $"Command failed: {commandName}.", ex);
                message = BuildCommandFailureMessage(ex);
                return Result.Failed;
            }
        }

        /// <summary>
        /// Create and return the WPF window for this command
        /// </summary>
        protected abstract Window CreateWindow();

        private static string BuildCommandFailureMessage(Exception exception)
        {
            Exception current = exception;
            while (current.InnerException is not null)
            {
                current = current.InnerException;
            }

            if (ReferenceEquals(current, exception))
            {
                return exception.Message;
            }

            return exception.Message + Environment.NewLine + Translate("Core_InnerError", current.Message);
        }

        /// <summary>
        /// Allows a derived command to override the window type used for single-instance tracking.
        /// Default is the runtime type returned by CreateWindow().
        /// </summary>
        protected virtual Type GetWindowType() => GetType();

        private static bool TryActivateExistingWindow(Type windowType, ILogManager log)
        {
            if (!OpenWindows.TryGetValue(windowType, out var weakRef))
            {
                return false;
            }

            if (!weakRef.TryGetTarget(out var existingWindow) || existingWindow == null)
            {
                OpenWindows.Remove(windowType);
                log.Info(LogFeatures.App, $"Removed stale window reference: {windowType.Name}.");
                return false;
            }

            if (!existingWindow.IsVisible)
            {
                OpenWindows.Remove(windowType);
                log.Info(LogFeatures.App, $"Removed hidden window reference: {windowType.Name}.");
                return false;
            }

            if (existingWindow.WindowState == WindowState.Minimized)
            {
                existingWindow.WindowState = WindowState.Normal;
            }

            existingWindow.Activate();
            existingWindow.Topmost = true;
            existingWindow.Topmost = false;
            existingWindow.Focus();

            return true;
        }

        private static void RegisterWindow(Type windowType, Window window, string commandName, ILogManager log)
        {
            OpenWindows[windowType] = new WeakReference<Window>(window);
            window.Closed += (_, _) =>
            {
                OpenWindows.Remove(windowType);
                log.Info(LogFeatures.App, $"Closed window for command: {commandName}.");
            };
        }

        private static void AttachRevitOwner(Window window, UIApplication application, string commandName, ILogManager log)
        {
            try
            {
                IntPtr mainWindowHandle = application.MainWindowHandle;
                if (mainWindowHandle == IntPtr.Zero)
                {
                    log.Info(LogFeatures.App, $"Skipped owner attach for command: {commandName}. Revit handle is zero.");
                    return;
                }

                new WindowInteropHelper(window).Owner = mainWindowHandle;
                window.ShowInTaskbar = false;
                log.Info(LogFeatures.App, $"Attached Revit owner for command: {commandName}. Handle: {mainWindowHandle}.");
            }
            catch (Exception ex)
            {
                log.Error(LogFeatures.App, $"Failed to attach Revit owner for command: {commandName}.", ex);
            }
        }
    }
}
